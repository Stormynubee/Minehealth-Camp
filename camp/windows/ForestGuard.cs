using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Diagnostics;


using System.Runtime.InteropServices;
namespace Minehealth {
sealed class ForestGuard{
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder title,int count);
 [StructLayout(LayoutKind.Sequential)] struct Input{public uint size; public uint tick;}
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Input input);
 static readonly int self=Process.GetCurrentProcess().Id;
 static readonly string[] defaults={"discord","discordptb","discordcanary","robloxplayerbeta","steam","telegram","instagram","tiktok","youtube","reddit"};
 static readonly string[] browsers={"msedge","chrome","brave","firefox","opera","vivaldi","arc","zen","thorium","librewolf","msedgewebview2"};
 long until,since,cool,last;string key="";string[] extra=new string[0];bool all;
 public void Set(long end,string session,string list,bool browser){
 if(key!=session||until!=end){since=last=cool=0;}
 key=session;until=end;all=browser;
 extra=list.ToLowerInvariant().Split(',').Select(s=>s.Trim().Replace(".exe","")).Where(s=>s!="").Take(20).ToArray();
 }
 public bool Match(string proc,string title){
 if(defaults.Contains(proc)||extra.Contains(proc)||all&&browsers.Contains(proc))return true;
 return System.Text.RegularExpressions.Regex.IsMatch(title,@"(^|\s[-—–|]\s|\)\s)YouTube(?: Music| Shorts)?(?:\s*[-—–|]|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 }
 public bool Sample(long now,bool found){
 if(now>=until||!found){since=0;return false;}
 if(last==0||now-last>5000||now<last)since=0;
 last=now;
 if(since==0)since=now;
 if(now-since<30000||now<cool)return false;
 cool=now+300000;return true;
 }
 public string Poll(){
 long now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
 if(now>=until||now+10860000<until)return "";
 try{
 var h=GetForegroundWindow();uint id;GetWindowThreadProcessId(h,out id);
 Input input=new Input{size=8};
 if(id==0||id==self||!GetLastInputInfo(ref input)||unchecked((uint)Environment.TickCount-input.tick)>120000){since=0;return "";}
 using(var p=Process.GetProcessById((int)id)){
 var name=p.ProcessName.ToLowerInvariant();
 var buf=new StringBuilder(1024);GetWindowText(h,buf,buf.Capacity);
 return Sample(now,Match(name,buf.ToString()))?key:"";
 }
 }catch{since=0;return "";}
 }
 public static void Verify(){
 var g=new ForestGuard();g.Set(600000,"x","mygame.exe",false);
 if(!g.Match("custom","Lecture - YouTube - Browser")||!g.Match("mygame","")||g.Match("chrome","Docs")||g.Match("notepad","Notes about YouTube"))throw new Exception("Guard match");
 for(int i=1;i<=30;i++)if(g.Sample(i*1000,true))throw new Exception("early");
 if(!g.Sample(31000,true)||g.Sample(32000,true)||g.Sample(600000,true))throw new Exception("Guard grace");
 }
}
}
