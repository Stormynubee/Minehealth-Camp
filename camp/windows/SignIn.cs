using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace CampForest {
// Windows sign-in belongs to this Windows user. No preference travels through Room.
internal sealed class SignIn {
 readonly bool pet;
 internal readonly string Link;
 internal string LastError="";
 internal SignIn(bool pet,string folder=null){
  this.pet=pet;
  folder=folder??Environment.GetFolderPath(Environment.SpecialFolder.Startup);
  Link=String.IsNullOrEmpty(folder)?"":Path.Combine(folder,pet?"Miso Study Cat.lnk":"Minehealth Boss Trail.lnk");
 }
 internal bool Enabled {get{return File.Exists(Link);}}
 bool Recognized(string target){
  return Regex.IsMatch(Path.GetFileName(target),pet?@"^miso(?:-\d+(?:\.\d+){0,2})?\.exe$":
    @"^(?:Minehealth(?:-Boss-Trail|-\d+\.\d+\.\d+)?|windows-\d+)\.exe$",RegexOptions.IgnoreCase);
 }
 internal bool Set(bool enable,string target){
  try{
   if(Link=="")return false;
   if(!enable&&!Enabled)return true;
   if(enable&&(!File.Exists(target)||!Path.IsPathRooted(target)))return false;
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic link=shell.CreateShortcut(Link);
   if(Enabled&&!Recognized((string)link.TargetPath))return false;
   if(!enable){File.Delete(Link);return !Enabled;}
   string args=pet?"--signin":"";
   if(String.Equals(link.TargetPath,target,StringComparison.OrdinalIgnoreCase)&&link.Arguments==args)return true;
   link.TargetPath=target;link.WorkingDirectory=Path.GetDirectoryName(target);
   link.Arguments=args;link.IconLocation=target+",0";
   link.Description=pet?"Miso study cat":"Minehealth Boss Trail";
   link.Save();
   dynamic saved=shell.CreateShortcut(Link);
   return Enabled&&String.Equals(saved.TargetPath,target,StringComparison.OrdinalIgnoreCase)&&saved.Arguments==args;
  }catch(Exception ex){LastError=ex.GetType().Name+" 0x"+ex.HResult.ToString("X8");return false;}
 }
 // Only refresh existing shortcuts after the updater has selected this process.
 internal void Refresh(){
  if(Enabled)Set(true,Assembly.GetExecutingAssembly().Location);
 }
}
}
