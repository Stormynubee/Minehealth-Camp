using System;
using System.Linq;
using System.Net;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Miso {
public class Answer {public string Text="",Error="";}
public class Agent {
 // The framework compiler otherwise defaults to SSL3 / TLS 1.0. Setting this
 // to 0 breaks the handshake on .NET Framework, so require TLS 1.2.
 static Agent(){
  try{ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;}
  catch(NotSupportedException){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls;}
 }
 public static string Transport(WebExceptionStatus status){
  switch(status){
   case WebExceptionStatus.NameResolutionFailure:return "Windows could not find api.commandcode.ai. Check your internet or DNS, then retry.";
   case WebExceptionStatus.ProxyNameResolutionFailure:return "Windows could not reach your proxy. Check proxy settings.";
   case WebExceptionStatus.TrustFailure:return "Windows could not verify Command Code’s certificate. Check your system clock and network.";
   case WebExceptionStatus.SecureChannelFailure:return "Windows could not open a secure connection to Command Code. Check Windows updates or your proxy.";
   case WebExceptionStatus.Timeout:return Friendly(408);
   case WebExceptionStatus.ConnectFailure:return "Command Code connection blocked or offline. Check your network or firewall.";
   case WebExceptionStatus.KeepAliveFailure:case WebExceptionStatus.ConnectionClosed:case WebExceptionStatus.ReceiveFailure:case WebExceptionStatus.SendFailure:
    return "The connection dropped before the reply arrived.";
   default:return Friendly(0);
  }
 }
 public const string Id="deepseek/deepseek-v4.1-flash";
 public const string Alternative="deepseek/deepseek-v4-flash";
 public static string Label(bool v4){return v4?"DeepSeek V4 Flash":"DeepSeek V4.1 Flash";}
 const string Api="https://api.commandcode.ai/provider/v1/";
 public static string Friendly(int n){
   switch(n){
    case 401:return "Key rejected. Update it in Settings.";
    case 402:return "Command Code credits are unavailable.";
    case 403:return "Check Provider API and model access on your plan.";
    case 404:return "This provider route or model is unavailable.";
    case 429:return "Rate limit reached. Try again later.";
    case 400:return "Request declined. Start a new chat or switch Flash versions in Settings.";
    case 413:return "Message too large. Start a new chat or turn off schedule sharing.";
    case 408:case 504:return "Command Code timed out. Try a shorter message.";
    case 500:case 502:case 503:return "Command Code is temporarily unavailable. Try again later.";
    default:return n==0?"Can’t reach Command Code right now.":"Command Code returned HTTP "+n+".";
   }
 }
 // A dropped response can still mean a billed completion. Only repeat a
 // catalog read or a connection that failed before an HTTP request was sent.
 internal static T Attempt<T>(bool readOnly,Func<T> send){
  try{return send();}
  catch(WebException ex){
   bool dropped=ex.Status==WebExceptionStatus.KeepAliveFailure||ex.Status==WebExceptionStatus.ConnectionClosed||
    ex.Status==WebExceptionStatus.ReceiveFailure||ex.Status==WebExceptionStatus.SendFailure;
   if(ex.Response!=null||!(ex.Status==WebExceptionStatus.ConnectFailure||(readOnly&&dropped)))throw;
   return send();
  }
 }
 static Dictionary<string,object> Request(string route,string auth,string session,object body){
  return Attempt(body==null,()=>Send(route,auth,session,body));
 }
 static Dictionary<string,object> Send(string route,string auth,string session,object body){
   var q=(HttpWebRequest)WebRequest.Create(Api+route);
   q.Method=body==null?"GET":"POST";q.Accept="application/json";q.AllowAutoRedirect=false;
   // Chats can sit idle longer than the proxy's connection lifetime.
   q.Timeout=body==null?10000:90000;q.ReadWriteTimeout=q.Timeout;q.KeepAlive=false;q.UserAgent="Miso/3.7.0";q.ServicePoint.Expect100Continue=false;
   q.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   q.Headers[HttpRequestHeader.Authorization]="Bearer "+auth;
   q.Headers["CommandCode-Session-Id"]=session;
   if(body!=null){
    byte[] json=Encoding.UTF8.GetBytes(Store.Json().Serialize(body));q.ContentType="application/json";q.ContentLength=json.Length;
    using(var stream=q.GetRequestStream())stream.Write(json,0,json.Length);
   }
   using(var r=(HttpWebResponse)q.GetResponse())using(var reader=new StreamReader(r.GetResponseStream(),Encoding.UTF8)){
    if(r.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
    return Store.Json().Deserialize<Dictionary<string,object>>(reader.ReadToEnd());
   }
 }
 public static Answer Parse(Dictionary<string,object> root){
  var list=(System.Collections.IList)root["choices"];var msg=(Dictionary<string,object>)((Dictionary<string,object>)list[0])["message"];
  var s=(msg["content"] as string??"").Trim();
  if(s.Length==0||Store.LooksPrivate(s))return new Answer{Error="No readable reply. Try a shorter prompt."};
  return new Answer{Text=s.Length>6500?s.Substring(0,6500):s};
 }
 public static Task<Answer> Ask(string session,string system,Message[] turns,bool test=false,bool mini=false,bool v4=false){
  return Task.Run(delegate(){
   var auth=Store.Key();
   string modelId=v4?Alternative:Id;
   if(String.IsNullOrWhiteSpace(session))session=Guid.NewGuid().ToString();
   if(String.IsNullOrWhiteSpace(auth))return new Answer{Error="Add a Command Code key in Settings."};
   try{
    if(test){
      var catalog=Request("models",auth,session,null);
      bool match=((System.Collections.IEnumerable)catalog["data"]).OfType<Dictionary<string,object>>().Any(x=>x.ContainsKey("id")&&(x["id"] as string)==modelId);
      if(!match)return new Answer{Error=Label(v4)+" is unavailable. Try the other Flash version in Settings."};
      system="Reply only with OK.";turns=new[]{new Message("user","Connection check")};
    }
    var wire=new List<object>{new{role="system",content=system}};
    bool hasImage=false;
    foreach(var m in turns){
     if(!String.IsNullOrEmpty(m.image)){
      hasImage=true;
      wire.Add(new{role=m.role,content=new object[]{new{type="text",text=m.content},new{type="image_url",image_url=new{url=m.image}}}});
     }else wire.Add(new{role=m.role,content=m.content});
    }
    var result=Parse(Request("chat/completions",auth,session,new{model=modelId,messages=wire,max_tokens=test?512:mini?400:hasImage?3000:1800,stream=false}));
    if(test&&result.Error=="")result.Text="Connected to "+Label(v4)+".";
    return result;
   }catch(WebException ex){
     if(ex.Response==null)return new Answer{Error=Transport(ex.Status)};
     using(var res=ex.Response as HttpWebResponse){return new Answer{Error=Friendly(res==null?0:(int)res.StatusCode)};}
   }catch(IOException){
     return new Answer{Error=Transport(WebExceptionStatus.ReceiveFailure)};
   }catch{return new Answer{Error="Couldn’t read the provider response. Check the connection in Settings."};}
  });
 }
}
}
