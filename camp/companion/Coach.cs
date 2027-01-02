using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Miso {
// The sampler discards the title before returning. No activity is written to State.
internal enum Activity { App, Browser, Video, Social, Study }
internal sealed class Visit {
 internal IntPtr Window;
 internal readonly string Key,Label;
 internal readonly Activity Kind;
 internal readonly int Minutes,Page;
 internal Visit(string key,string label,Activity kind,int minutes,int page=0){
  Key=key;Label=label;Kind=kind;Minutes=minutes;Page=page;
 }
}
// Session evidence stays in memory. A window switch is neither a lapse nor
// a completed exercise. Require consecutive, recent samples in each direction.
internal sealed class Recovery {
 long last,started,drift,study,checkedAt,previousPrompt,olderPrompt;
 bool returned,prompted,wasDrift;
 internal void Begin(long now){
  last=drift=study=checkedAt=0;started=now;returned=prompted=wasDrift=false;
 }
 internal void Notified(long now){
  prompted=true;returned=false;drift=0;olderPrompt=previousPrompt;previousPrompt=now;
 }
 internal string Sample(long now,Visit v,bool trusted,bool available,long attempt,bool intensive){
  if(attempt>=started&&attempt>checkedAt&&attempt<=now){
   checkedAt=attempt;returned=true;drift=0;
  }
  long dt=now-last;last=now;
  if(v==null||dt<=0||dt>5000){study=drift=0;wasDrift=false;if(v==null){last=0;return "";}}
  bool detour=!trusted&&(v.Kind==Activity.Social||v.Kind==Activity.Video||
    (intensive&&(v.Kind==Activity.Browser||v.Kind==Activity.App||v.Key=="code"||v.Key=="devenv")));
  if(trusted||(!detour&&v.Kind==Activity.Study)){
   study=study==0?now:study;
   if(now-study>=60000)returned=true;
  }else study=0;
  if(!detour){drift=0;wasDrift=false;return "";}
  if(wasDrift&&dt>0&&dt<=5000)drift+=dt;
  wasDrift=true;
  long threshold=returned?60000:v.Kind==Activity.Video||v.Kind==Activity.Social?90000:180000;
  if(!available||drift<threshold||(!returned&&now-started<180000)||
    (previousPrompt>0&&now-previousPrompt<300000)||(olderPrompt>0&&now-olderPrompt<900000))return "";
  string cue=prompted?(returned?"again":"smaller"):returned?"resume":"start";
  Notified(now);return cue;
 }
 internal static bool Method(string s){return s=="recall"||s=="example"||s=="paper";}
}
internal sealed class FocusCoach {
 static readonly string[] browsers={"msedge","chrome","brave","firefox","opera","vivaldi","arc","zen","thorium","librewolf","waterfox","opera_gx","arc-browser","duckduckgo","floorp","comet","chromium","brave-browser"};
 static readonly string[] tools={"onenote","onenotem","winword","powerpnt","excel","acrord32","acrobat","anki","obsidian","code","devenv","notion","sumatrapdf"};
 static readonly string[] social={"discord","discordptb","discordcanary","telegram","instagram","tiktok","reddit","whatsapp","snapchat","facebook","twitch"};
 static readonly Regex learning=new Regex(@"\b(lecture[s]?|revision|tutorial|classroom|chapter|syllabus|lesson[s]?|homework|study with me|khan academy|google (docs|sheets|slides|scholar)|ncert|neet|jee|calculus|algebra|physics|chemistry|biology|practice problems|flashcards|quizlet|coursera|edx)\b",RegexOptions.IgnoreCase);
 static readonly Regex video=new Regex(@"\byoutube\b",RegexOptions.IgnoreCase);
 static readonly Regex feed=new Regex(@"\b(instagram|discord|reddit|facebook|tiktok|twitch|whatsapp)\b",RegexOptions.IgnoreCase);
 static readonly Regex shorts=new Regex(@"\bshorts\b",RegexOptions.IgnoreCase);
 internal static string ProcessKey(string raw){
  string key=Regex.Replace((raw??"").Trim().ToLowerInvariant(),@"\.exe$","");
  return Regex.IsMatch(key,@"^[\p{L}\d_][\p{L}\d ._()+-]{0,62}$")&&!Store.LooksPrivate(key)?key:"";
 }
 internal static Visit Classify(State a,string proc,string title){
  if(String.IsNullOrEmpty(proc)||proc=="lockapp"||proc=="logonui"||proc=="explorer"||proc=="searchhost"||proc=="shellexperiencehost"||proc=="startmenuexperiencehost"||proc=="applicationframehost")return null;
  int minutes=0;
  bool custom=a.appLimits!=null&&a.appLimits.TryGetValue(proc,out minutes);
  bool browser=browsers.Contains(proc);
  if(browser)title=title??"";
  else title="";
  int page=title.GetHashCode();
  if(custom)return new Visit(proc,proc,minutes==0?Activity.Study:Activity.App,Store.Bound(minutes,0,30),page);
  bool yt=proc=="youtube"||video.IsMatch(title);
  if((!yt||!shorts.IsMatch(title))&&(learning.IsMatch(title)||tools.Contains(proc)||proc=="minehealth-boss-trail"||proc=="minehealth-3.7.1"||Regex.IsMatch(proc,@"^windows-\d{5,}$")))
   return new Visit(proc,"Study tools",Activity.Study,0,page);
  if(yt)return new Visit("youtube","YouTube",Activity.Video,a.videoLimit,page);
  if((proc.StartsWith("discord",StringComparison.Ordinal)&&social.Contains(proc))||Regex.IsMatch(title,@"\bdiscord\b",RegexOptions.IgnoreCase))
   return new Visit("discord","Discord",Activity.Social,a.discordLimit,page);
  var site=feed.Match(title);
  if(site.Success)return new Visit(site.Value.ToLowerInvariant(),site.Value,Activity.Social,a.socialLimit,page);
  if(social.Contains(proc))return new Visit(proc,proc,Activity.Social,a.socialLimit);
  return new Visit(proc,browser?"Browser":proc,browser?Activity.Browser:Activity.App,browser?a.browserLimit:a.otherLimit,page);
 }

 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder title,int count);
 [StructLayout(LayoutKind.Sequential)] struct Input {public uint size,tick;}
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Input input);
 [StructLayout(LayoutKind.Sequential)] struct Area {public int left,top,right,bottom;}
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Area rect);
 static bool Fullscreen(IntPtr h){
  Area rect;
  var screen=System.Windows.Forms.Screen.FromHandle(h).Bounds;
  return GetWindowRect(h,out rect)&&rect.left<=screen.Left&&rect.right>=screen.Right&&rect.top<=screen.Top&&rect.bottom>=screen.Bottom;
 }
 internal static bool CountIdleVideo(string proc,string title,bool fullscreen){
  return fullscreen&&(proc=="youtube"||(browsers.Contains(proc)&&video.IsMatch(title)));
 }
 static readonly int self=Process.GetCurrentProcess().Id;
 internal static Visit Read(State a){
  try{
   var input=new Input{size=8};
   if(!GetLastInputInfo(ref input))return null;
   bool idle=unchecked((uint)Environment.TickCount-input.tick)>120000;
   IntPtr h=GetForegroundWindow();uint id;GetWindowThreadProcessId(h,out id);
   if(id==0||id==self||(idle&&!Fullscreen(h)))return null;
   using(var p=Process.GetProcessById((int)id)){
    var proc=p.ProcessName.ToLowerInvariant();
    string title="";
    if(browsers.Contains(proc)){
     var buf=new StringBuilder(512);GetWindowText(h,buf,buf.Capacity);title=buf.ToString();
    }
    // A full-screen lecture or video often runs without input for an entire interval.
    if(idle&&!CountIdleVideo(proc,title,true))return null;
    var visit=GetForegroundWindow()==h?Classify(a,proc,title):null;
    if(visit!=null)visit.Window=h;
    return visit;
   }
  }catch{return null;}
 }

 // Count local foreground time, then ask once per interval, never on an app switch.
 // No catch-up bursts after sleep. A delayed check waits for active input.
 internal const long Interval=30*60000L;
 readonly Dictionary<string,long> spent=new Dictionary<string,long>();
 readonly HashSet<string> reached=new HashSet<string>();
 readonly Dictionary<string,int> approved=new Dictionary<string,int>();
 string previous="",scope="";
 long last,nextQuestion,nextGoal,lastCheck;
 bool studying;
 internal long Due,GoalEnd;
 internal string Goal="";
 internal int GoalReason=-1;
 internal int Used,OtherLimits;
 internal bool Early;
 internal void Pause(){previous="";last=0;}
 internal void Reset(string session,long now){
  Pause();scope=session;spent.Clear();reached.Clear();approved.Clear();Due=now+Interval;FinishGoal();Used=OtherLimits=0;
 }
 internal bool Trusted(Visit v){
  int page;return v!=null&&approved.TryGetValue(v.Key,out page)&&page==v.Page;
 }
 internal void Approve(Visit v){if(approved.Count>=40)approved.Clear();approved[v.Key]=v.Page;spent.Remove(v.Key);reached.Remove(v.Key);Pause();}
 internal void StartGoal(string task,int reason,long now){
  Goal=task;GoalReason=reason;GoalEnd=now+Durations[reason]*60000L;Pause();
 }
 internal void FinishGoal(){Goal="";GoalEnd=0;GoalReason=-1;}
 internal bool Request(long now,bool goal){
  if(goal){if(now<nextGoal)return false;nextGoal=now+300000;}
  else{if(now<nextQuestion)return false;nextQuestion=now+Interval;}
  return true;
 }
 internal Visit Sample(string session,long now,Visit v,bool canPrompt,bool early=false){
  if(scope!=session||Due==0||Due>now+Interval)Reset(session,now);
  if(v==null||session==""){Pause();return null;}
  int allowed;
  bool focus=v.Kind==Activity.Study||(approved.TryGetValue(v.Key,out allowed)&&allowed==v.Page);
  long elapsed=now-last;
  if(elapsed<=0||elapsed>5000||previous=="")elapsed=0;
  long used;
  spent.TryGetValue(v.Key,out used);
  if(!focus&&previous==v.Key&&!studying)spent[v.Key]=used+=elapsed;
  if(!focus){
   if(used>=v.Minutes*60000L)reached.Add(v.Key);
   else reached.Remove(v.Key);
  }
  previous=v.Key;last=now;studying=focus;
  if(!canPrompt||GoalEnd!=0)return null;
  // The first over-limit visit in an enabled session can bring the
  // ordinary check forward. Never stack prompts after a pause or restart.
  bool atLimit=early&&!focus&&v.Minutes>0&&used>=v.Minutes*60000L;
  if(now<Due&&(!atLimit||(lastCheck>0&&now-lastCheck<Interval)))return null;
  Early=now<Due;lastCheck=now;
  Due=now+Interval;Used=(int)Math.Min(30,used/60000);
  if(!focus)reached.Remove(v.Key);
  OtherLimits=reached.Count;reached.Clear();spent.Clear();
  if(focus)return new Visit("study","Study tools",Activity.Study,0);
  return v;
 }
 internal static readonly string[] Reasons={"Too much","I’m tired","My mind’s blank","I’m tempted","Scared to fail","I’m confused"};
 internal static readonly string[] Steps={
  "Cover the rest of the page. Read one question and underline what you need to find.",
  "Read one short paragraph. Look away and say the gist in your own words.",
  "Peek at one heading, hide it and jot down two words you remember. Check your notes.",
  "Write the distraction on a ‘later’ list. If it pops up again, point to the next line and read it.",
  "Make a rough guess in the margin. Check one part and mark what you’d change.",
  "Cover a worked solution. Predict the first step, then uncover just that line and compare."
 };
 internal static readonly string[] Smaller={
  "Circle the word that says what to do, like ‘find’ or ‘explain’. That’s enough.",
  "Mark where to pick up after a break. Rest if you need to.",
  "Look at one key word, cover it and say it once.",
  "Write ‘later’ and the name of the distraction. Leave it on the page.",
  "Write ‘Maybe…’ and one possible answer. It can stay private.",
  "Put a question mark beside the first symbol or word you don’t understand."
 };
 internal static readonly int[] Durations={3,2,3,2,3,5};
 internal static string Prompt(Activity kind,int reason,bool overLimit){
  if(reason>=0)return "The student chose "+Reasons[reason]+". Suggest one concrete study action that fits in "+Durations[reason]+" minutes. Start with a verb.";
  if(kind==Activity.Study)return "Study tools are active. Encourage the student and ask one question ending in ? about what they learned or their next step.";
  return "Activity category: "+kind+". "+(overLimit?"Above the soft time goal. ":"Allow for breaks. ")+"Ask ONE kind question ending in ? about whether this activity matters for their study goal right now.";
 }
 internal const string Instructions="You are Mochi, a friendly bunny and focus coach. Never ask for personal details or claim to know more than the activity category. Help the student stay focused on studying. Respect free time. Respect useful research, fatigue and breaks. Never shame, guilt, demand an answer, tell them to block or close apps, or claim to see content. Reply with a single plain English sentence of at most 95 characters. No markup, links, names or emojis.";
 internal static bool Usable(string text,bool question){
  return !String.IsNullOrWhiteSpace(text)&&text.Length<=110&&!Store.LooksPrivate(text)&&!Regex.IsMatch(text,@"[<>\r\n*#]|https?://|www\.",RegexOptions.IgnoreCase)&&(!question||text.EndsWith("?"));
 }
}
}
