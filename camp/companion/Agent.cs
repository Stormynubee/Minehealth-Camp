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
 public const string Id="deepseek/deepseek-v4.1-flash";
 const string Api="https://api.commandcode.ai/provider/v1/";
 public static string Friendly(int n){
   switch(n){
    case 401:return "Key rejected. Update it in Settings.";
    case 402:return "Command Code credits are unavailable.";
    case 403:return "Check Provider API and model access on your plan.";
    case 404:return "This provider route or model is unavailable.";
    case 429:return "Rate limit reached. Try again later.";
    case 400:return "The provider declined the request. Check model access.";
    default:return n==0?"Can’t reach Command Code right now.":"Command Code returned HTTP "+n+".";
   }
 }
 static Dictionary<string,object> Request(string route,string auth,string session,object body){
   var q=(HttpWebRequest)WebRequest.Create(Api+route);
   q.Method=body==null?"GET":"POST";q.Accept="application/json";q.AllowAutoRedirect=false;
   q.Timeout=body==null?10000:45000;q.ReadWriteTimeout=q.Timeout;q.KeepAlive=true;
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
 public static Task<Answer> Ask(string session,string system,Message[] turns,bool test=false,bool mini=false){
  return Task.Run(delegate(){
   var auth=Store.Key();
   if(String.IsNullOrWhiteSpace(auth))return new Answer{Error="Add a Command Code key in Settings."};
   try{
    if(test){
      var catalog=Request("models",auth,session,null);
      bool match=((System.Collections.IEnumerable)catalog["data"]).OfType<Dictionary<string,object>>().Any(x=>x.ContainsKey("id")&&(x["id"] as string)==Id);
      if(!match)return new Answer{Error="V4.1 Flash isn’t in the current model list. No substitute was selected."};
      system="Reply only with OK.";turns=new[]{new Message("user","Connection check")};
    }
    var msgs=new List<Message>{new Message("system",system)};msgs.AddRange(turns);
    var result=Parse(Request("chat/completions",auth,session,new{model=Id,messages=msgs,max_tokens=test?120:mini?200:1400,stream=false}));
    if(test&&result.Error=="")result.Text="Connected to DeepSeek V4.1 Flash.";
    return result;
   }catch(WebException ex){
     using(var res=ex.Response as HttpWebResponse){return new Answer{Error=Friendly(res==null?0:(int)res.StatusCode)};}
   }catch{return new Answer{Error="Couldn’t read the provider response. Check the connection in Settings."};}
  });
 }
}
}
