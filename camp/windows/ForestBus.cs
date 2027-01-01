using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
namespace CampForest {
public class View {
 public string session="",phase="idle"; public long end,left;
 public bool joint,watch,share,paired,online,invited;
 public int[] totals;
 public bool recovery,working,quietStudy,requestInbox;
 public long blockEnd,attemptAt;
 public int minutes,tree,total; public int[] recent=new int[0];
}
public class Request {
 public string session="",cmd="";public int minutes,tree;
}
public static class Bus {
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp");
 public const string Frame="camp-forest.json",Ask="miso-forest.json",Effect="camp-petal.txt",Ready="miso-ready.txt";
 public static string Location(string key){return Path.Combine(Home,key);}
 // An edited calendar never overwrites a user's imported lecture-plan.json.
 // Bind the copy to the original file version so a new import wins immediately.
 public static string PlanSource(){
  var file=new FileInfo(Location("lecture-plan.json"));
  return file.Exists?file.LastWriteTimeUtc.Ticks.ToString():"0";
 }
 public static string EditedPlan(string source){return Location("timetable-"+source+".json");}
 public static void MirrorPlan(string source,string body){
  if(source!=PlanSource())throw new IOException();
  string path=EditedPlan(source);
  if(String.IsNullOrEmpty(body)){File.Delete(path);return;}
  if(System.Text.Encoding.UTF8.GetByteCount(body)>1048576||!body.StartsWith("["))throw new InvalidDataException();
  if(File.Exists(path)&&File.ReadAllText(path)==body)return;
  Directory.CreateDirectory(Home);
  string temp=path+"."+Guid.NewGuid()+".tmp";
  try{
   File.WriteAllText(temp,body);
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }finally{File.Delete(temp);}
 }
 public static string Read(string key,int seconds,bool take=false){
  try{
   var file=new FileInfo(Location(key));if(!file.Exists||file.Length>6000)return "";
   double age=(DateTime.UtcNow-file.LastWriteTimeUtc).TotalSeconds;
   if(age < -2 ||age>=seconds)return "";
   string data=File.ReadAllText(file.FullName);
   if(take)File.Delete(file.FullName);
   return data;
  }catch{return "";}
 }
 public static void Clear(string key){try{File.Delete(Location(key));}catch{}}
 public static bool Send(string key,string s){
  try{
   if(s.Length>6000)return false;
   Directory.CreateDirectory(Home);
   string p=Location(key);
   File.WriteAllText(p+".new",s);
   if(File.Exists(p))File.Replace(p+".new",p,null);else File.Move(p+".new",p);
   return true;
  }catch{return false;}
 }
 public static bool Notify(string kind){
   return Read(Ready,7)=="here"&&Send(Effect,kind);
 }
 public static T Get<T>(string key,int ttl,bool take=false) where T:class{
  try{
   string body=Read(key,ttl,take);if(body=="")return null;
   return new JavaScriptSerializer{MaxJsonLength=6000,RecursionLimit=6}.Deserialize<T>(body);
  }catch{return null;}
 }
}
}
