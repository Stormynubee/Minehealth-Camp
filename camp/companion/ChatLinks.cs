using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Documents;

namespace Miso {
public partial class Cat {
 sealed class ChatLink {
  internal int start;
  internal string label;
  internal Uri uri;
 }
 public class LinkPreview {
  public string title="",description="";
 }
 static readonly Regex linkPattern=new Regex(@"(?:^|(?<=[\s([{<""'“‘]))(?:https?://|www\.)[^\s<>""“”‘’\x00-\x1f\x7f-\x9f\u202a-\u202e\u2066-\u2069]+",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 static string TrimLink(string value){
  const string opening="([{",closing=")]}",punctuation=".,!?;:'…";
  int end=value.Length;
  while(end>0){
   char c=value[end-1];
   if(punctuation.IndexOf(c)<0){
    int pair=closing.IndexOf(c);
    if(pair<0||value.Take(end).Count(ch=>ch==c)<=value.Take(end).Count(ch=>ch==opening[pair]))break;
   }
   end--;
  }
  return value.Substring(0,end);
 }
 static IEnumerable<ChatLink> ChatLinks(string text){
  foreach(Match match in linkPattern.Matches(text)){
   string label=TrimLink(match.Value);
   string href=label.StartsWith("www.",StringComparison.OrdinalIgnoreCase)?"https://"+label:label;
   Uri uri;
   if(href.Contains("\\")||!Uri.TryCreate(href,UriKind.Absolute,out uri)||uri.Host==""||uri.UserInfo!="")continue;
   if(uri.Scheme==Uri.UriSchemeHttps||uri.Scheme==Uri.UriSchemeHttp)yield return new ChatLink{start=match.Index,label=label,uri=uri};
  }
 }
 static string ExpandChatText(string text){
  var expanded=new StringBuilder();int start=0;
  foreach(var link in ChatLinks(text)){
   expanded.Append(ExpandAliases(ExpandPackNames(text.Substring(start,link.start-start))));
   expanded.Append(link.label);start=link.start+link.label.Length;
  }
  return expanded.Append(ExpandAliases(ExpandPackNames(text.Substring(start)))).ToString();
 }
 void OpenChatLink(Uri uri){
  try{Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
  catch{ChatTell("Couldn’t open the website.");}
 }
 Hyperlink InlineChatLink(ChatLink link){
  var control=new Hyperlink(new Run(link.label)){Foreground=C(ChatAccent),ToolTip=link.uri.AbsoluteUri};
  control.Click+=delegate{OpenChatLink(link.uri);};
  return control;
 }
 FrameworkElement ChatLinkCard(ChatLink link,LinkPreview preview){
  string host=link.uri.IdnHost+(link.uri.IsDefaultPort?"":":"+link.uri.Port);
  var heading=T(String.IsNullOrEmpty(preview==null?null:preview.title)?link.label:preview.title,14,ChatInk,true);
  heading.TextWrapping=TextWrapping.Wrap;
  var content=Stack(T(host+"  ↗",11,ChatAccent),heading);
  if(preview!=null&&!String.IsNullOrEmpty(preview.description)){
   var summary=T(preview.description,12,ChatDim);
   summary.TextWrapping=TextWrapping.Wrap;
   content.Children.Add(summary);
  }
  var card=Btn(content,delegate{OpenChatLink(link.uri);},ChatSubtle,ChatInk,0);
  card.Height=Double.NaN;card.MinHeight=42;card.MaxWidth=320;card.Padding=new Thickness(10,5,10,5);
  card.HorizontalContentAlignment=HorizontalAlignment.Left;card.HorizontalAlignment=HorizontalAlignment.Left;
  card.Margin=new Thickness(0,7,0,0);card.ToolTip=link.uri.AbsoluteUri;
  AutomationProperties.SetName(card,"Open website "+host);
  return card;
 }

 static bool PublicPreviewAddress(IPAddress address){
  byte[] bytes=address.GetAddressBytes();int first=bytes[0],second=bytes[1];
  if(bytes.Length==16)return (first&224)==32&&!(first==32&&second==2);
  return first>0&&first<224&&first!=10&&first!=127&&!(first==100&&second>=64&&second<=127)
   &&!(first==169&&second==254)&&!(first==172&&second>=16&&second<=31)
   &&!(first==192&&(second==0||second==168))&&!(first==198&&(second==18||second==19));
 }
 // Send looks up a bounded HTML prefix on this PC. Received links only render
 // the metadata already in the encrypted message.
 static async Task<string> ChatLinkMarkup(ChatLink link){
  if(link==null||link.uri.Scheme!=Uri.UriSchemeHttps||!link.uri.IsDefaultPort||link.uri.HostNameType!=UriHostNameType.Dns
    ||!link.uri.IdnHost.Contains(".")||link.uri.IdnHost.EndsWith(".local",StringComparison.OrdinalIgnoreCase))return "";
  using(var stop=new CancellationTokenSource(2300)){
   var token=stop.Token;
   var job=Task.Run(()=>{
    try{
     if(Dns.GetHostAddresses(link.uri.IdnHost).Any(ip=>!PublicPreviewAddress(ip))||token.IsCancellationRequested)return "";
     var request=(HttpWebRequest)WebRequest.Create(new UriBuilder(link.uri){Fragment=""}.Uri);
     request.AllowAutoRedirect=false;request.Proxy=null;request.UseDefaultCredentials=false;
     request.Timeout=1700;request.ReadWriteTimeout=900;request.Accept="text/html";
     using(token.Register(request.Abort))
     using(var response=(HttpWebResponse)request.GetResponse()){
      if(response.StatusCode!=HttpStatusCode.OK||!response.ContentType.Split(';')[0].Trim().Equals("text/html",StringComparison.OrdinalIgnoreCase))return "";
      using(var stream=response.GetResponseStream())
      using(var result=new MemoryStream()){
       var buffer=new byte[2048];
       while(result.Length<32768&&!token.IsCancellationRequested){
        int count=stream.Read(buffer,0,Math.Min(buffer.Length,32768-(int)result.Length));
        if(count==0)break;
        result.Write(buffer,0,count);
       }
       return Convert.ToBase64String(result.ToArray());
      }
     }
    }catch{return "";}
   });
   return await Task.WhenAny(job,Task.Delay(2400))==job?await job:"";
  }
 }
}
}
