using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Linq;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Miso {
public class Entry {
 public string[] extras,retryCodes; public PcmStep[] steps; public string phase; public string id,kind,subject,name,shortName,task,@ref; public string[] questions;
 public int start,end,credit;
 public bool keep,optional;
 public string Label(){return keep?"KEEP":optional?"+ EXTRA":kind=="study"?"CORE":kind=="exam"?"EXAM":kind=="away"?"RESERVED":"BREAK";}
 public string Range(){return Format(start)+"–"+Format(end);}
 public static string Format(int t){return (t/60).ToString("00")+":"+(t%60).ToString("00");}
}
public class Day {public bool edited; public PcmPack pcm; public string mock; public int maximum; public string date,note,brief,exam; public string[] check; public Entry[] entries;}
public class Message {public string role,content,image;public Message(string r,string text,string img=""){role=r;content=text;image=img??"";}}
public class Pocket {
 public string schema="miso.1",name="Miso",mode="plan",origin="";
 public int coat=0,work=90,rest=20,rounds=0;
 public long end=0,paused=0,span=0;
 public List<string> done=new List<string>();
}
public class State: Pocket {
 public string lectureVersion="";
 public int size=1,tone=0;
 public int seed=0,growing=0,forestMinutes=90,grown=0;
 public string forestWatch="";
 public List<int> harvest=new List<int>();
 // Older versions wrote buddy=false even when the user never chose it.
 // Start both friends enabled once, then persist each choice independently.
 public bool roam=true,showPip=true,bunny=true,pausePlayOnFocus=false;
 public bool showTree=true,forestMotion=true,allBrowsers=false;
 public bool monitor=true,edge=true,discord=true,watchAuto=true,quiet=false,onTop=true,pep=false,casual=false;
 public bool coaching=true,coachAI=false,coachEarly=true;
 public bool meditation=true;
 public bool morningGoals=true,shareMorningGoals=true,petWater=true;
 public string morningAsked="",privateGoalDay="";
 public long morningLater;
 public DailyGoal[] privateGoals=new DailyGoal[0];
 public int videoLimit=3,discordLimit=2,socialLimit=3,browserLimit=10,otherLimit=10;
 public Dictionary<string,int> appLimits=new Dictionary<string,int>();
 public string extra="", context="",grant="",grantedScope="";
 public bool onboarded=false,useV4=false,sendPlan=false;
 public long snooze=0;
 public bool night=true;
 public string shortcut="";
 public string[] breatheSeen=new string[0];
 public string lastGift="";
 public long breatheQuietUntil;
 public long meowAt=0;
 public string meowSeen="",starId="";
 public bool starLit;
 public string[] hiddenChat=new string[0];
 public double left=-1,top=-1;
 public double pipLeft=-1,pipTop=-1,mochiLeft=-1,mochiTop=-1;
}
public static class Store{
 public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=4000000};}
 public static byte[] Bytes(string n){using(Stream st=Assembly.GetExecutingAssembly().GetManifestResourceStream(n)){using(var m=new MemoryStream()){st.CopyTo(m);return m.ToArray();}}}
 public static string Read(string n){return Encoding.UTF8.GetString(Bytes(n));}
 public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MisoStudyCat");
 public static string FileOf(string n){return Path.Combine(Folder,n);}
 public static bool Save(State a){
   try{Directory.CreateDirectory(Folder);string p=FileOf("settings.json");File.WriteAllText(p+".new",Json().Serialize(a));
    if(File.Exists(p))File.Replace(p+".new",p,null);else File.Move(p+".new",p);return true;
   }catch{return false;}
 }
 public static State Load(){
  try{
  var json=Json();
  var fields=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(FileOf("settings.json")));
  State a=json.ConvertToType<State>(fields);if(a==null)throw new Exception();
  // Earlier builds always wrote the old breathing default. The next save
  // includes morningGoals, so later breathing choices survive every reload.
  if(!fields.ContainsKey("morningGoals")&&fields.ContainsKey("coaching")&&fields.ContainsKey("monitor")&&a.coaching&&a.monitor)
   a.meditation=true;
  a.coat=Bound(a.coat,0,4);a.size=Bound(a.size,0,4);a.tone=Bound(a.tone,0,2);a.work=Bound(a.work,1,180);a.rest=Bound(a.rest,1,90);
  if(a.appLimits==null)a.appLimits=new Dictionary<string,int>();
  a.videoLimit=Bound(a.videoLimit,1,30);a.discordLimit=Bound(a.discordLimit,1,30);a.socialLimit=Bound(a.socialLimit,1,30);
  a.browserLimit=Bound(a.browserLimit,1,30);a.otherLimit=Bound(a.otherLimit,1,30);
  if(a.done==null)a.done=new List<string>();
  if(a.harvest==null)a.harvest=new List<int>();
  a.harvest=a.harvest.Where(x=>x>=0&&x<4).Take(12).ToList();
  a.seed=Bound(a.seed,0,3);a.growing=Bound(a.growing,0,3);
  if(!new[]{25,45,60,90,120}.Contains(a.forestMinutes))a.forestMinutes=90;
  return a;}catch{return new State();}
 }
 public static int Bound(int val,int lo,int hi){return Math.Max(lo,Math.Min(hi,val));}
 public static string overridePath {get{return FileOf("secret.bin");}}
 public static string Key(){
   try{if(File.Exists(overridePath))return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(overridePath),null,DataProtectionScope.CurrentUser));}catch{}
   return (Environment.GetEnvironmentVariable("COMMANDCODE_API_KEY",EnvironmentVariableTarget.User)??Environment.GetEnvironmentVariable("COMMANDCODE_API_KEY")??Environment.GetEnvironmentVariable("CMD_API_KEY",EnvironmentVariableTarget.User)??Environment.GetEnvironmentVariable("CMD_API_KEY")??"").Trim();
 }
 public static void SetKey(string s){
  if(s.Length==0){if(File.Exists(overridePath))File.Delete(overridePath);return;}
  if(s.Length<16||Regex.IsMatch(s,@"\s"))throw new ArgumentException();
  Directory.CreateDirectory(Folder);
  File.WriteAllBytes(overridePath,ProtectedData.Protect(Encoding.UTF8.GetBytes(s),null,DataProtectionScope.CurrentUser));
 }
 public static bool LooksPrivate(string s){return Regex.IsMatch(s??"",@"(user_|sk-|DUO-|PHONE-|Bearer\s+|api[_ -]?key\s*[:=])[\w\-]{12,}",RegexOptions.IgnoreCase);}
 public static string Portable(Pocket a){
  return Json().Serialize(new Pocket{name=a.name,coat=a.coat,work=a.work,rest=a.rest,done=a.done,rounds=a.rounds,mode=a.mode,end=a.end,paused=a.paused,span=a.span,origin=a.origin})
  .Replace("<",@"\u003c").Replace(">",@"\u003e").Replace("&",@"\u0026");
 }
 public static string Phone(Pocket a){return LecturePlan.Embed("phone").Replace("$PROFILE$",Portable(a));}
}
public class Engine{
 public static bool PrivatePlan{get;private set;}
 static string planStamp;
 public static bool LoadLectures(){
  try{
   string source=CampForest.Bus.PlanSource();
   var file=new FileInfo(CampForest.Bus.EditedPlan(source));
   string stamp=source+"/"+(file.Exists?file.LastWriteTimeUtc.Ticks.ToString():"0");
   if(stamp==planStamp)return false;
   var days=file.Exists?LecturePlan.Read(file.FullName,true):LecturePlan.Read(CampForest.Bus.Location("lecture-plan.json"));
   if(days==null){
    if(file.Exists||source!="0"){
     if(planStamp!=null)return false;
     days=LecturePlan.Read(CampForest.Bus.Location("lecture-plan.json"));
    }else if(PrivatePlan){
     Days=Store.Json().Deserialize<Day[]>(Store.Read("plan"));
     All=Days.SelectMany(d=>d.entries).Where(b=>b.kind=="study").ToArray();
     PrivatePlan=false;
    }
   }
   if(days!=null)UseLectures(days);
   planStamp=stamp;
   return true;
  }catch{return false;}
 }
 internal static void UseLectures(Day[] days){
  Days=days;All=days.SelectMany(d=>d.entries).Where(b=>b.kind=="study").ToArray();PrivatePlan=true;
 }
 public static Day[] Days=Store.Json().Deserialize<Day[]>(Store.Read("plan"));
 public static Entry[] All=Days.SelectMany(d=>d.entries).Where(e=>e.kind=="study").ToArray();
 public State a; public Entry slot;public Day day;
 public long time;public DateTime ist;public string note="";
 public Engine(State s){a=s;}
 public static long Now(){return (DateTime.UtcNow.Ticks-621355968000000000L)/10000;}
 public static DateTime India(long t){return new DateTime(1970,1,1).AddMilliseconds(t).AddMinutes(330);}
 public string Scope{get{return a.mode=="plan"?(slot==null?"free"+ist.ToString("yyyyMMdd"):slot.id):a.mode+a.origin;}}
 public string Kind{get{return a.mode!="plan"?a.mode:slot==null?"free":slot.kind;}}
 public bool ProtectedTime{get{return slot!=null&&slot.id.StartsWith("custom-lecture-pb-")&&(slot.kind!="study"||slot.phase=="Mock");}}
 public long partnerUntil;
 public bool OnDuty{get{if(ProtectedTime)return false;if(time<partnerUntil&&time>=a.snooze)return true;return a.monitor&&time>=a.snooze&&a.paused==0&&(Kind=="focus"||(a.casual&&Kind=="free")||(a.watchAuto&&Kind=="study"&&!a.done.Contains(slot.id)&&!slot.optional));}}
 public long Left{get{
  if(a.mode!="plan")return Math.Max(0,a.paused>0?a.paused:a.end-time);
  return slot==null?a.work*60000:Math.Max(0,slot.end*60000L-(long)ist.TimeOfDay.TotalMilliseconds);
 }}
 public long Span{get{return a.mode!="plan"?Math.Max(1,a.span):slot==null?a.work*60000L:(slot.end-slot.start)*60000L;}}
 public static string Stamp(long ms){long secs=Math.Max(0,(ms+999)/1000);return (secs/60).ToString("00")+":"+(secs%60).ToString("00");}
 public bool Tick(long n){
  time=n;ist=India(n);var date=ist.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
  day=Days.FirstOrDefault(d=>d.date==date);double min=ist.TimeOfDay.TotalMinutes;slot=day==null?null:day.entries.FirstOrDefault(e=>e.start<=min&&min<e.end);
  if(a.mode!="plan"&&a.paused==0&&time>=a.end){
    if(a.mode=="focus"){
      a.rounds++;a.grown++;a.harvest.Insert(0,a.growing);
      if(a.harvest.Count>12)a.harvest.RemoveRange(12,a.harvest.Count-12);
      a.forestWatch="";
      long until=a.end+a.rest*60000L;
      if(until>time){Begin("break",a.rest);a.end=until;note="Paws off the keyboard. Your break starts now.";return true;}
    }
    Reset();note="Timer finished. Shall we look at the plan?";return true;
  }
  return false;
 }
 public void Begin(string m,int mins){a.forestWatch="";if(m=="focus")a.growing=a.seed;a.mode=m;a.span=mins*60000L;a.paused=0;a.end=time+a.span;a.origin=time.ToString(CultureInfo.InvariantCulture);}
 public void Reset(){a.forestWatch="";a.mode="plan";a.span=a.end=a.paused=0;a.origin="";}
 public void Pause(){
    if(a.mode=="plan")return;
    if(a.paused==0)a.paused=Math.Max(Left,1);else{a.end=time+a.paused;a.paused=0;}
 }
 public void Toggle(Entry e){if(e!=null&&e.kind=="study"&&!a.done.Remove(e.id))a.done.Add(e.id);}
 public string Headline{get{return a.mode=="focus"?"Independent focus":a.mode=="break"?"Personal break":slot!=null?slot.name:"Ready when you are";}}
 public string Instruction{get{return a.mode=="plan"?(slot==null?"Start a personal timer or browse the original study calendar.":slot.task+(String.IsNullOrEmpty(slot.@ref)?"":"  ·  "+slot.@ref)):a.mode=="focus"?"One target. Keep a scratchpad for unrelated ideas. Your personal break follows automatically.":"Water, a short walk or NSDR. The original schedule stays in place.";}}
 public string Next(){
    if(day==null)return "Custom Pomodoro available";
    var d=day.entries.FirstOrDefault(b=>b.start>ist.TimeOfDay.TotalMinutes);
    return d==null?"End of the study day":Entry.Format(d.start)+"   "+d.shortName;
 }
 public static string Numbers(int[] a){
  if(a==null||a.Length!=20||a.Any(n=>n<0||n>99999999))return "";
  string[] keys={"water glasses","water goal","completed to-dos","task goal","focus sessions","session goal","quiet minutes","quiet goal in minutes","focus minutes","open tasks","habits checked","available habits","scheduled water reminders","other alarms","NSDR minutes","yoga nidra minutes","meditation minutes","streak in days","level","lifetime XP"};
  return "\nMinehealth totals today (IST, zero goals are off, reminders are not actual drinks): "+String.Join(", ",keys.Select((key,i)=>key+" "+a[i]))+".";
 }
 public string Context(){
  var sb=new StringBuilder(Store.Read("coach"));
  sb.AppendLine("\nYour name is "+a.name+". Tone: "+new[]{"gentle","friendly","direct"}[a.tone]+". Current IST "+ist.ToString("ddd d MMM yyyy HH:mm",CultureInfo.InvariantCulture)+".");
  sb.AppendLine("Current mode: "+Kind+". "+Headline+" / "+Instruction+". "+Stamp(Left)+" remaining. "+(a.paused>0?"Paused.":""));
  if(day!=null){sb.AppendLine("Today's plan: "+day.note);foreach(var x in day.entries)sb.AppendLine(x.Range()+" "+x.Label()+" "+x.subject+" "+x.name+(a.done.Contains(x.id)?" [done]":""));}
  sb.AppendLine("Original calendar overview: "+String.Join(" | ",Days.Select(d=>d.date+" "+d.brief)));
  sb.AppendLine("Completed scheduled blocks: "+a.done.Count+". Personal focus rounds: "+a.rounds+".");
  if(!String.IsNullOrWhiteSpace(a.context))sb.AppendLine("Student preference for this chat: "+a.context);
  return sb.ToString();
 }
 public string Local(string q){
   string s=q.ToLowerInvariant();
   if(s.Contains("distra")||s.Contains("stuck")||s.Contains("start")||s.Contains("focus"))return Kind=="break"?"Guard this break. Stand up for water and let your eyes rest.":"Close just one distraction. Give me two minutes on the first line of “"+Headline+"”. I’ll stay here.";
   if(s.Contains("break")||s.Contains("next"))return "On the chart next · "+Next()+". Your countdown is "+Stamp(Left)+".";
   if(s.Contains("quiz")&&day!=null&&day.check!=null)return day.check[0]+"  Ask me for the answer when you’re ready.";
   if(s.Contains("answer")&&day!=null&&day.check!=null)return day.check[1];
   if(s.Contains("keep")||s.Contains("behind"))return "Keep the KEEP sessions first. Use one + for one missed block. "+(day==null?"Don’t double up.":day.note);
   if(s.Contains("progress"))return a.done.Count+" study blocks marked, "+a.rounds+" personal focus rounds. One paw at a time.";
   return "I can still help with your plan, a quick quiz, or what to do next. Right now · "+Instruction;
 }
 public void Merge(string raw,bool timer){
   if(raw.Length>2000000)throw new InvalidDataException();
   var job=Store.Json().Deserialize<Pocket>(raw);
   var ids=All.Select(x=>x.id).ToList();
   if(job==null||job.schema!="miso.1"||job.done==null||job.name==null||job.name.Length>18||Store.LooksPrivate(job.name)||job.coat<0||job.coat>=5)throw new InvalidDataException();
   if(timer&&(!new[]{"focus","break","plan"}.Contains(job.mode)||job.span>10800000||job.paused>job.span||job.span<0||job.paused<0||job.end>time+10800000||job.end<0))throw new InvalidDataException();
   a.done=a.done.Union(job.done.Where(x=>ids.Contains(x))).ToList();
   a.name=job.name;a.coat=job.coat;a.rounds=Math.Max(a.rounds,job.rounds);
   a.work=Store.Bound(job.work,1,180);a.rest=Store.Bound(job.rest,1,90);
   if(timer){a.mode=job.mode;a.span=job.span;a.paused=job.paused;a.end=job.end;a.origin="hand"+time;Tick(time);}
 }
}
public class Watch {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [StructLayout(LayoutKind.Sequential)] struct Input {public uint size,tick;}
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Input i);
 public static bool RecentlyActive(){
  Input input=new Input{size=8};
  return GetLastInputInfo(ref input)&&unchecked((uint)Environment.TickCount-input.tick)<30000&&GetForegroundWindow()!=IntPtr.Zero;
 }
 public static string Foreground(){
  try{
    Input i=new Input{size=8};
    if(!GetLastInputInfo(ref i)||unchecked((uint)Environment.TickCount-i.tick)>120000)return "";
    uint id;GetWindowThreadProcessId(GetForegroundWindow(),out id);if(id==0)return "";
    using(var p=Process.GetProcessById((int)id))return p.ProcessName.ToLowerInvariant();
  }catch{return "";}
 }
 string last="",scope="";long since=0,cool=0;
 public void Clear(){last="";since=0;}
 public static string Match(State a,string app){
  if(a.edge&&app=="msedge")return "Edge";
  if(a.discord&&(app=="discord"||app=="discordcanary"||app=="discordptb"))return "Discord";
  foreach(string x in (a.extra??"").ToLowerInvariant().Split(','))
    if(x.Trim().Length>0&&Regex.Replace(x.Trim(),@"\.exe$","")==app)return app;
  return "";
 }
 public string Sample(Engine e,string app){
  if(!e.OnDuty){Clear();return "";}
  if(e.Scope!=scope){Clear();scope=e.Scope;cool=0;}
  var a=e.a;var current=Match(a,app);
  if(current==""||a.grantedScope==scope&&a.grant.Split('|').Contains(current)){Clear();return "";}
  if(current!=last||e.time-since<0){last=current;since=e.time;return "";}
  int[] grace=current=="Edge"?new[]{300,180,90}:new[]{120,75,40};
  if(e.time<cool||e.time-since<grace[a.tone]*1000L)return "";
  cool=e.time+new[]{18,12,8}[a.tone]*60000L;since=e.time;return current;
 }
 public void Allow(Engine e,string app){
  if(e.a.grantedScope!=e.Scope)e.a.grant="";
  e.a.grantedScope=e.Scope;e.a.grant+="|"+app;Clear();
 }
}
}
