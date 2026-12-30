using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Miso {
public partial class Cat {
 readonly FocusCoach coach=new FocusCoach();
 Window checkIn;
 TextBlock coachStatus,goalStatus;
 Button goalButton;
 string coachScope="";
 int cardId;
 long cardUntil;
 bool previewCard;
 bool CoachBusy {get{return checkIn!=null||coach.GoalEnd!=0;}}
 bool Coaching {get{return a.coaching&&a.monitor;}}
 string CoachSession(){
  if(!Coaching||exiting||campPlace!="pc"||a.snooze>e.time)return "";
  if(a.casual)return "all";
  var v=Current();
  if(v.phase=="focus"&&v.end>e.time)return "focus:"+v.session;
  if(v.phase!="idle"||a.mode!="plan"||!a.watchAuto||e.Kind!="study"||e.slot.optional||a.done.Contains(e.slot.id))return "";
  return "plan:"+e.slot.id;
 }
 string CoachState(){
  if(!Coaching)return "Off";
  if(a.snooze>e.time)return "Snoozed";
  if(coach.GoalEnd>e.time)return "Goal "+Engine.Stamp(coach.GoalEnd-e.time);
  if(CoachSession()=="")return "Resting";
  return coach.Due<=e.time?"Check-in due":"Next in "+Engine.Stamp(coach.Due-e.time);
 }
 void EndCard(){
  ++cardId;
  var w=checkIn;checkIn=null;
  if(w!=null)w.Close();
 }
 void ResetCoach(){
  EndCard();coachScope=CoachSession();coach.Reset(coachScope,e.time);watch.Clear();
 }
 void CoachBeat(){
  string session=CoachSession();
  if(session!=coachScope){
   ResetCoach();
   if(session!=""&&a.snooze>0&&a.snooze<=e.time){
    if(e.time-a.snooze<5000)coach.Due=e.time;
    a.snooze=0;
   }
  }
  if(checkIn!=null&&e.time>=cardUntil)EndCard();
  if(coachStatus!=null)coachStatus.Text=CoachState();
  if(goalButton!=null)goalButton.Content=coach.GoalEnd==0?"Small goal":"End goal";
  if(goalStatus!=null)goalStatus.Text=coach.GoalEnd==0?"A small goal can help you restart.":coach.Goal+"   ·   "+Engine.Stamp(coach.GoalEnd-e.time);
  if(session==""||forestTest||counts%3!=0)return;
  bool free=checkIn==null&&!menuOpen&&!clicked&&!ChatVisible&&(bubble==null||!bubble.IsVisible);
#if CAMP_UPDATES
  free=free&&updateWindow==null;
#endif
  var visit=FocusCoach.Read(a);
  if(free&&visit!=null&&coach.GoalEnd>0&&e.time>=coach.GoalEnd){
   string task=coach.Goal;coach.FinishGoal();
   ShowCard("Goal check","How did that step go?",task,Row(Choice("Done",()=>{EndCard();Play(4);},Mint),Choice("Try smaller",ChooseReason,Gold)),false);
  }else{
   var due=coach.Sample(session,e.time,visit,free);
   if(due!=null)AskCoach(due,false);
  }
 }
 Button Choice(string label,Action act,string bg){
  return Btn(label,act,bg,Ink,34,13);
 }
 TextBlock ShowCard(string label,string question,string detail,UIElement actions,bool preview){
  EndCard();previewCard=preview;
  if(playing)StopPlay();
  var w=Glass(Math.Min(Bounds().Width,352),260,true);
  if(forestTest)w.Opacity=0;
  w.ShowActivated=false;w.Title="Miso • Focus coach";
  var copy=T(question,16,Ink,true);copy.MinHeight=46;
  var close=Choice("×",EndCard,Light);close.Width=32;
  var header=Pair(Pair(T(preview?"PREVIEW   /   "+label:label,13,Teal,true),Pic(Frame(a.coat,4,1),48,38)),close);
  var card=Box(Stack(header,Gap(4),copy,Gap(5),T(detail,13,Muted),Gap(12),actions),Paper,14,18,Ink);
  card.Margin=new Thickness(9);card.BorderThickness=new Thickness(2);Shadow(card);
  card.Measure(new Size(w.Width,Double.PositiveInfinity));
  w.Height=Math.Min(Bounds().Height,card.DesiredSize.Height+6);
  w.Content=Scroll(card);w.KeyDown+=delegate(object o,KeyEventArgs k){if(k.Key==Key.Escape)EndCard();};
  w.Closed+=delegate{if(checkIn==w){checkIn=null;++cardId;}};
  double y=mini.Top-w.Height+8;
  Place(w,mini.Left+(mini.Width-w.Width)/2,y<Bounds().Top?mini.Top+mini.Height-6:y);
  checkIn=w;cardUntil=e.time+60000;w.Show();
  return copy;
 }
 async void Refine(TextBlock copy,Activity kind,int reason,bool over){
  if(forestTest||previewCard||!a.coachAI||CoachSession()==""||!coach.Request(e.time,reason>=0))return;
  int ticket=cardId;string session=coachScope;
  var turn=new Message("user",FocusCoach.Prompt(kind,reason,over));
  var reply=await Agent.Ask(Guid.NewGuid().ToString(),Store.Read("coach")+" "+FocusCoach.Instructions,new[]{turn},false,true,a.useV4);
  if(ticket!=cardId||!a.coachAI||session!=CoachSession()||Engine.Now()>=cardUntil||reply.Error!=""||!FocusCoach.Usable(reply.Text,reason<0))return;
  // A reply must belong to the question still on screen.
  if(reason<0&&kind!=Activity.Study){
   var current=FocusCoach.Read(a);
   if(current==null||current.Kind!=kind)return;
  }
  copy.Text=reply.Text;
  var w=checkIn;
  if(w!=null){
   var card=(Border)((ScrollViewer)w.Content).Content;card.Measure(new Size(w.Width,Double.PositiveInfinity));
   w.Height=Math.Min(Bounds().Height,card.DesiredSize.Height+6);Place(w,w.Left,w.Top);
  }
 }
 void AskCoach(Visit v,bool preview){
  bool study=v.Kind==Activity.Study;
  int used=preview?6:coach.Used;
  bool over=!study&&used>=v.Minutes;
  string question=study?"Nice work showing up. What’s one idea you can recall?":
   v.Kind==Activity.Video?"Is this video useful for your study goal, or is it time to switch back?":
   over?"Is this still important for studying, or would a small step help?":"Is this what you meant to spend time on right now?";
  string detail=study?"A short pause to recall it can help it stick.":v.Label+"   ·   "+(used==0?"<1":used.ToString())+" min of "+v.Minutes+" min"+(over?"   ·   Limit reached":"");
  if(!preview&&coach.OtherLimits>0)detail+="\n"+(coach.OtherLimits==1?"One other app reached its limit.":coach.OtherLimits+" other apps reached their limits.");
  var actions=Row(Choice(study?"On track":"For study",()=>{if(!preview&&!study)coach.Approve(v);EndCard();Play(4);},Mint),
   Choice("I’m stuck",ChooseReason,Gold),Choice("On break",EndCard,Light));
  var copy=ShowCard("30 MIN   /   CHECK-IN",question,detail,actions,preview);
  Refine(copy,v.Kind,-1,over);
 }
 void ChooseReason(){
  var choices=FocusCoach.Reasons.Select((reason,i)=>Choice(reason,()=>SuggestGoal(i),i==0||i==3?Mint:Light)).ToArray();
  ShowCard("A SMALL RESET","What’s making it hard to focus?","Pick the closest answer for a small next step.",
    Stack(Row(choices[0],choices[1]),Gap(6),Row(choices[2],choices[3])),previewCard);
 }
 void SuggestGoal(int reason){
  int minutes=FocusCoach.Durations[reason];bool preview=previewCard;
  TextBlock task=null;
  Action<int> start=mins=>{
   if(!preview&&CoachSession()!=""){
    coach.StartGoal(task.Text,mins,e.time);
    Play(4);
   }
   EndCard();
  };
  task=ShowCard("YOUR NEXT STEP",FocusCoach.Steps[reason],"This goal runs alongside your timer. "+(preview?"Preview only.":"I’ll check back when it ends."),
   Row(Choice("Start "+minutes+" min",()=>start(minutes),Gold),Choice("Just 1 min",()=>start(1),Mint),Choice("Back",ChooseReason,Light)),preview);
  Refine(task,Activity.Study,reason,false);
 }
 UIElement CoachLink(){
  return Btn("Focus coach   ·   "+(Coaching?(a.casual?"Every 30 min":"Study only"):"Set up")+"   →",()=>Open(7),Mint,Ink,37,14);
 }
 UIElement CoachPage(){
  coachStatus=T(CoachState(),13,Mint,true);
  var hero=Box(Pair(Stack(T("FOCUS COACH",12,Gold,true),Gap(4),T("A pause every 30 min",19,White,true),Gap(3),coachStatus),Pic(Frame(a.coat,1,3),82,65)),Ink,14,16,Ink);
  var active=Check("Enable focus coach",Coaching,x=>{
   a.coaching=x;a.monitor=x;a.snooze=0;a.watchAuto=true;
   if(!x){a.coachAI=false;a.casual=false;}
   ResetCoach();Save();Open(7);
  });
  var all=Check("All day, including outside study sessions",a.casual,x=>{a.casual=x;ResetCoach();Save();});
  var ai=Check("Ask with AI using my Command Code credits",a.coachAI,x=>{a.coachAI=x;EndCard();Save();});
  all.IsEnabled=ai.IsEnabled=Coaching;
  goalStatus=T("A small goal can help you restart.",13,Muted);
  var goal=goalButton=Btn(coach.GoalEnd==0?"Small goal":"End goal",()=>{if(CoachSession()==""){Tell("Enable the coach during study or choose all day.");return;}
   if(coach.GoalEnd>0){coach.FinishGoal();Tell("Goal cleared. Your study timer stays the same.");return;}
   previewCard=false;ChooseReason();},Gold,Ink,35,13);
  var preview=Btn("Preview",()=>AskCoach(new Visit("youtube","YouTube",Activity.Video,a.videoLimit),true),Light,Ink,35,13);
  var sleep=Btn(a.snooze>e.time?"Resume":"Snooze 30m",()=>{a.snooze=a.snooze>e.time?0:e.time+FocusCoach.Interval;ResetCoach();Save();Open(7);},Light,Ink,35,13);
  sleep.IsEnabled=Coaching;
  var limits=Stack(T("Time per app",17,Ink,true),Gap(4),T("Soft limits in minutes per 30-minute window. Miso asks about the current app and never blocks it.",13,Muted),Gap(6));
  Action<string,int,Action<int>> line=(name,value,write)=>{
   var current=T(value+" min",14,Ink,true,true);current.Width=62;
   Action<int> adjust=delta=>{value=Store.Bound(value+delta,1,30);write(value);current.Text=value+" min";Save();};
   var buttons=Row(Choice("−",()=>adjust(-1),Light),current,Choice("+",()=>adjust(1),Mint));
   buttons.Width=178;limits.Children.Add(Pair(T(name,14,Ink,true),buttons));limits.Children.Add(Gap(6));
  };
  line("YouTube",a.videoLimit,x=>a.videoLimit=x);line("Discord",a.discordLimit,x=>a.discordLimit=x);
  line("Other social apps",a.socialLimit,x=>a.socialLimit=x);line("Other browsing",a.browserLimit,x=>a.browserLimit=x);
  line("Other apps",a.otherLimit,x=>a.otherLimit=x);
  var nameBox=Input("",63);nameBox.ToolTip="Process name, for example Spotify.exe";
  var minsBox=Input("5",2);minsBox.Width=58;
  var custom=Stack(T("App exceptions",16,Ink,true),Gap(4),T("Enter a process name like Spotify.exe and 1–30 minutes. Use 0 for a study app. An exception overrides automatic detection.",13,Muted),Gap(8));
  Action redraw=()=>{double y=body.VerticalOffset;Open(7);body.ScrollToVerticalOffset(y);};
  var add=Btn("Save",()=>{
   string key=FocusCoach.ProcessKey(nameBox.Text);int minutes;
   if(key==""||!int.TryParse(minsBox.Text,out minutes)||minutes<0||minutes>30){Tell("Use a process name and 0–30 minutes.");return;}
   if(a.appLimits.Count>=40&&!a.appLimits.ContainsKey(key)){Tell("Remove an exception before adding another.");return;}
   a.appLimits[key]=minutes;Save();redraw();
  },Mint);
  var tools=Row(minsBox,add);tools.Width=144;custom.Children.Add(Pair(nameBox,tools));
  foreach(var rule in a.appLimits.OrderBy(x=>x.Key)){
   var key=rule.Key;
   custom.Children.Add(Gap(5));
   custom.Children.Add(Pair(T(key+"   ·   "+(rule.Value==0?"Study":rule.Value+" min"),13,Ink,true),Choice("Remove",()=>{a.appLimits.Remove(key);Save();redraw();},Blush)));
  }
  return Padded(hero,Gap(8),Box(Stack(active,T("During focus timers and scheduled study.",13,Muted),all,T("Counts foreground time locally every 3 seconds using app names and browser titles. Skips idle time except full-screen YouTube. No screenshots or activity log.",13,Muted),Gap(4),ai,
    T("AI receives a category, limit status and any preset answer. Local questions work offline. "+(Store.Key()==""?"Add a key in Settings for AI.":""),13,Muted)),White,11),Gap(9),
    Row(preview,goal,sleep),Gap(6),goalStatus,Gap(10),Box(limits),Gap(9),Box(custom),Gap(10),Btn("Back to Settings",()=>Open(3),Ink,White));
 }
}
}
