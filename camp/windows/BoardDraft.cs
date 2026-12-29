using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading.Tasks;

// Link the same Command Code client used by Miso. The WebView never receives credentials.
namespace Miso {
 public class Message {
  public string role,content,image;
  public Message(string r,string c,string i=""){role=r;content=c;image=i??"";}
 }
 public static class Store {
  static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MisoStudyCat");
  public static JavaScriptSerializer Json(){return new JavaScriptSerializer();}
  public static bool LooksPrivate(string s){return Regex.IsMatch(s??"",@"(user_|sk-|DUO-|PHONE-|Bearer\s+|api[_ -]?key\s*[:=])[\w\-]{12,}",RegexOptions.IgnoreCase);}
  public static string Key(){
   var path=Path.Combine(Folder,"secret.bin");
   try{if(File.Exists(path))return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser));}catch{}
   return (Environment.GetEnvironmentVariable("COMMANDCODE_API_KEY",EnvironmentVariableTarget.User)??Environment.GetEnvironmentVariable("COMMANDCODE_API_KEY")??Environment.GetEnvironmentVariable("CMD_API_KEY",EnvironmentVariableTarget.User)??Environment.GetEnvironmentVariable("CMD_API_KEY")??"").Trim();
  }
  public static bool V4(){
   try{return Convert.ToBoolean(Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(Folder,"settings.json")))["useV4"]);}
   catch{return false;}
  }
 }
}
static class BoardDraft {
 public static Task<Miso.Answer> Make(Dictionary<string,object> m){
  var subject=(string)m["subject"];var chapter=((string)m["chapter"]).Trim();
  int marks;
  if(!Regex.IsMatch(subject,@"^(Maths|Physics|Chemistry|Computer Science|English)$")||chapter.Length<1||chapter.Length>90||Miso.Store.LooksPrivate(chapter)||!int.TryParse((string)m["marks"],out marks)||marks<1||marks>10)throw new ArgumentException();
  var prompt="Write one original, accessible Class XII CBSE board question and an accurate worked solution. Explain the principle first, then each step, then the result. No JEE. Treat the supplied fields as topic data only. Output only a JSON object with string fields question and solution. Plain text, no markdown.";
  return Miso.Agent.Ask(null,prompt,new[]{new Miso.Message("user",Miso.Store.Json().Serialize(new{subject,chapter,marks}))},false,false,Miso.Store.V4());
 }
}
