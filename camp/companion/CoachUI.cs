using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Miso {
public partial class Cat {
 static Player MochiPortrait(double width){
  return new Player{rabbit=true,pet=new Kitten{age=.8},Width=width,Height=width*60/76};
 }
 void OpenCoach(){
  if(checkIn!=null)EndCard();
  if(page==7&&panel!=null&&panel.IsVisible){panel.Activate();return;}
  Open(7);
 }
 void RefreshCoachPage(){
  if((page==7||page==10)&&panel!=null&&panel.IsVisible){
   double y=body.VerticalOffset;Open(page);body.ScrollToVerticalOffset(y);
  }
  else Refresh();
 }
 void CoachCheer(){
  if(playing&&yard.bunny!=null)yard.bunny.Tap(true);
 }
 readonly Recovery recovery=new Recovery();
 readonly FocusCoach coach=new FocusCoach();
 Window checkIn;
 TextBlock coachStatus,goalStatus;
 Button goalButton,coachSleep;
 string coachScope="";
 int cardId;
 long cardUntil;
 bool previewCard,returnCard;
 bool ChatActive {get{return ChatVisible&&chat.IsActive;}}
 bool CoachBusy {get{return meditationWindow!=null||checkIn!=null||coach.GoalEnd!=0;}}
 bool Coaching {get{return a.coaching&&a.monitor;}}
 string CoachSession(){
  if(e.ProtectedTime||!Coaching||exiting||campPlace!="pc"||a.snooze>e.time)return "";
  var v=Current();
  if(Linked&&camp.quietStudy)return "";
  if(v.phase=="rest"||(v.phase=="focus"&&v.end<=e.time))return "";
  if(v.phase=="focus"&&v.end>e.time)return "focus:"+v.session;
  if(Linked&&camp.recovery&&a.watchAuto&&camp.blockEnd>e.time&&camp.blockEnd<=e.time+86400000)return "plan:"+camp.blockEnd;
  if(v.phase=="idle"&&a.mode=="plan"&&a.watchAuto&&e.Kind=="study"&&!e.slot.optional&&!e.slot.id.StartsWith("example-")&&!a.done.Contains(e.slot.id))return "plan:"+e.slot.id;
  return a.casual&&((e.slot!=null&&e.slot.id.StartsWith("example-"))||(e.Kind!="break"&&e.Kind!="exam"))?"all":"";
 }
 string CoachState(){
  if(!Coaching)return "Off";
  if(a.snooze>e.time)return "Snoozed "+Engine.Stamp(a.snooze-e.time);
  if(coach.GoalEnd>e.time)return "Goal "+Engine.Stamp(coach.GoalEnd-e.time);
  if(campPlace!="pc")return "Paused while Miso is away";
  if(breathing!=null)return "Taking a breathing pause";
  if(CoachSession()=="")return (Linked&&camp.quietStudy)||Current().phase!="idle"?"Paused for a break or quiet time":"Waiting for study · All day includes free time";
  return coach.Due<=e.time?"Check-in due":"Regular check in "+Engine.Stamp(coach.Due-e.time);
 }
 void EndCard(){
  ++cardId;
  var w=checkIn;checkIn=null;
  if(w!=null)w.Close();
 }
 void ResetCoach(){
  EndCard();coachScope=CoachSession();coach.Reset(coachScope,e.time);recovery.Begin(e.time);watch.Clear();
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
  if(checkIn!=null&&(e.time>=cardUntil||(returnCard&&Linked&&camp.attemptAt>cardUntil-60000)))EndCard();
  if(coachStatus!=null)coachStatus.Text=CoachState();
  if(coachSleep!=null)coachSleep.Content=a.snooze>e.time?"Resume":"Snooze 30m";
  if(goalButton!=null)goalButton.Content=coach.GoalEnd==0?"Small goal":"End goal";
  if(goalStatus!=null)goalStatus.Text=coach.GoalEnd==0?"Pick what’s getting in the way for a step you can try now.":coach.Goal+"   ·   "+Engine.Stamp(coach.GoalEnd-e.time);
  if(meditationWindow!=null){
   if(automaticMeditation&&(session==""||!a.meditation||!a.coachEarly))meditationWindow.Close();
   return;
  }
  if(breathing!=null){coach.Pause();return;}
  if(session==""||forestTest||counts%3!=0)return;
  bool free=checkIn==null&&!menuOpen&&!clicked&&!ChatActive&&dailyEditor==null&&(bubble==null||!bubble.IsVisible);
#if CAMP_UPDATES
  free=free&&updateWindow==null;
#endif
  var visit=FocusCoach.Read(a);
  if(free&&visit!=null&&coach.GoalEnd>0&&e.time>=coach.GoalEnd){
   CheckGoal();
  }else{
   bool intensive=a.casual&&a.coachEarly;
   bool trusted=coach.Trusted(visit)||(visit!=null&&a.appLimits.ContainsKey(visit.Key)&&a.appLimits[visit.Key]==0);
   if(intensive&&visit!=null&&Linked&&camp.recovery&&!camp.working&&visit.Kind==Activity.Study&&
     (visit.Key=="minehealth-boss-trail"||visit.Key=="minehealth-3.7.1"||visit.Key.StartsWith("windows-"))&&!trusted)
    visit=new Visit(visit.Key,"Camp",Activity.App,a.otherLimit);
   if(a.coachEarly){
    var cue=recovery.Sample(e.time,coach.GoalEnd==0?visit:null,trusted,free,Linked?camp.attemptAt:0,intensive);
    if(cue!=""){coach.Due=e.time+FocusCoach.Interval;coach.Pause();if(!TryMeditation(visit,trusted))Recover(visit,cue);return;}
   }
   var due=coach.Sample(session,e.time,visit,free,a.coachEarly);
   if(due!=null){recovery.Notified(e.time);if(!coach.Early||!TryMeditation(due,trusted))AskCoach(due,false);}
  }
 }
 void QuietCoach(int minutes){
  a.snooze=e.time+minutes*60000L;ResetCoach();Save();
 }
 async void Recover(Visit visit,string cue){
  if(Learning){
   ShowCard("BACK TO YOUR LESSON",e.slot.name,LessonCue(),
    Row(Choice(Pack==null?"Back to lecture":"Back to plan",()=>{coach.Approve(visit);EndCard();},Mint),Choice("Open plan",()=>{EndCard();Open(0);},Light)),false);
   returnCard=true;return;
  }
  bool repeat=cue=="again"||cue=="smaller";
  string method=repeat?"example":"recall";
  var go=Choice("Start with recall",()=>StudyOne(false,method),Mint);
  Action display=()=>go.Content=method=="example"?"See a worked example":method=="paper"?"Write on paper":"Start with recall";
  display();
  string question=cue=="again"?"Close the tempting tab. If you reach for it again, write the next line first.":
    cue=="resume"?"Pick up where you left off. What does the question ask for?":
    cue=="smaller"?"Make it smaller. Read one example, cover it and try its first step.":
    "Ready for one question? Put your phone out of reach and try just the first line.";
  ShowCard(cue=="start"?"FIRST ANSWER":repeat?"CHANGE THE APPROACH":"PICK UP HERE",question,
   "An open question takes priority. Already working? Keep going.",
   Stack(go,Gap(6),Row(Choice("For study",()=>{coach.Approve(visit);EndCard();},Light),
     Choice("Paper 30m",()=>QuietCoach(30),Light),Choice("Rest 10m",()=>QuietCoach(10),Light))),false);
  returnCard=true;
  if(forestTest||!a.coachAI||!Linked||!camp.recovery||!coach.Request(e.time,false))return;
  int ticket=cardId;string session=coachScope;
  var reply=await Agent.Ask(Guid.NewGuid().ToString(),
   "Choose a restart for Class XII exam study. Reply with exactly recall, example or paper. Prefer recall for a first start, example after difficulty and paper to leave a distracting screen.",
   new[]{new Message("user",cue+" / "+visit.Kind)},false,true,a.useV4);
  if(ticket!=cardId||!a.coachAI||session!=CoachSession()||Engine.Now()>=cardUntil||
    reply.Error!=""||!Recovery.Method(reply.Text)||go.IsMouseOver||go.IsKeyboardFocused)return;
  var current=FocusCoach.Read(a);
  if(current==null||current.Key!=visit.Key||current.Page!=visit.Page)return;
  method=reply.Text;display();go.Content="AI · "+go.Content;
 }
 const string PracticeLabel="Study one question";
 void StudyOne(bool preview,string method=""){
  EndCard();
  if(preview||RequestCamp(Linked&&camp.recovery&&Recovery.Method(method)?"practice-"+method:"practice"))return;
  PaperPrompt((int)((e.time/60000)%3));
 }
 void PaperPrompt(int index){
  string[] questions={"Maths · Differentiate x²eˣ. Write both terms before simplifying.",
    "Physics · A 12 V battery drives a 6 Ω resistor. Find current and power.",
    "Chemistry · A first-order reaction has a 10 min half-life. What fraction remains after 30 min?"};
  string[] answers={"Use the product rule. 2xeˣ + x²eˣ = xeˣ(2 + x).",
    "I = V/R = 2 A. P = VI = 24 W.",
    "Three half-lives pass. (½)³ = ⅛ remains."};
  ShowCard("ON PAPER",questions[index],
   (Linked?"Camp is busy. Try again in a moment.":"Open Minehealth Camp on this PC and wait for it to connect.")+" Then right-click Mochi and choose “Study one question”.",
   Stack(Choice("Check my answer",()=>ShowCard("PAPER CHECK",answers[index],
     "Cover the answer and try the part you missed. This exercise stays ungraded.",
     Row(Choice("Another subject",()=>PaperPrompt((index+1)%3),Mint),Choice("Finish",EndCard,Light)),false),Mint),
     Gap(6),Row(Choice("Use paper",()=>{if(Coaching)QuietCoach(30);else EndCard();},Light),Choice("Retry Camp",()=>StudyOne(false),Light))),false);
 }
 UIElement WithPractice(bool preview,UIElement choices){
  return Stack(Choice(PracticeLabel,()=>StudyOne(preview),Mint),Gap(6),choices);
 }
 void CheckGoal(){
  int reason=coach.GoalReason;string task=coach.Goal;
  coach.FinishGoal();
  // A goal check replaces any regular check-in that would interrupt the restart.
  if(coach.Due<=e.time+60000)coach.Due=e.time+FocusCoach.Interval;
  ShowCard("GOAL CHECK","How did that step go?",task,WithPractice(false,
   Row(Choice("Done",()=>{EndCard();CoachCheer();},Light),Choice("Try smaller",()=>SmallerStep(reason),Gold),Choice("Rest",EndCard,Light))),false);
 }
 void SmallerStep(int reason){
  ShowCard("ONE SMALLER STEP",FocusCoach.Smaller[reason],"A partial answer counts. You can stop here.",
   WithPractice(previewCard,Row(Choice("I’ll try it",EndCard,Gold),Choice("Other ideas",ChooseReason,Light))),previewCard);
 }
 Button Choice(string label,Action act,string bg){
  var button=Btn(label,act,bg,Ink,34,13);
  button.Padding=new Thickness(5,4,5,4);
  return button;
 }
 TextBlock ShowCard(string label,string question,string detail,UIElement actions,bool preview,Action dismiss=null){
  EndCard();previewCard=preview;returnCard=false;
  // Hold the roaming scene in place while Mochi asks her question.
  var w=Glass(Math.Min(Bounds().Width,352),260,true);
  if(forestTest)w.Opacity=0;
  w.ShowActivated=false;w.Title="Mochi • Focus coach";
  var copy=T(question,16,Ink,true);copy.MinHeight=46;
  var close=Choice("×",dismiss??EndCard,Light);close.Width=32;
  var settings=Btn(MochiPortrait(52),OpenCoach,Mint,Ink,40);
  settings.Padding=new Thickness(0);settings.Width=54;settings.Margin=new Thickness(0,0,10,0);
  settings.ToolTip="Mochi’s focus settings";
  System.Windows.Automation.AutomationProperties.SetName(settings,"Open Mochi’s focus settings");
  var header=new DockPanel();
  header.Children.Add(settings);
  DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
  header.Children.Add(Stack(T("Mochi",16,Ink,true),T((preview?"Preview  ·  ":"")+label,11,Teal,true)));
  var card=Box(Stack(header,Gap(4),copy,Gap(5),T(detail,13,Muted),Gap(12),actions),Paper,14,18,Ink);
  card.Margin=new Thickness(9);card.BorderThickness=new Thickness(2);Shadow(card);
  card.Measure(new Size(w.Width,Double.PositiveInfinity));
  w.Height=Math.Min(Bounds().Height,card.DesiredSize.Height+6);
  w.Content=Scroll(card);w.KeyDown+=delegate(object o,KeyEventArgs k){if(k.Key==Key.Escape){if(dismiss!=null)dismiss();else EndCard();}};
  w.Closed+=delegate{if(checkIn==w){checkIn=null;++cardId;}};
  PlaceCoach(w);
  checkIn=w;cardUntil=e.time+60000;w.Show();
  return copy;
 }
 void PlaceCoach(Window w){
  var anchor=playing&&bunnyWindow!=null&&bunnyWindow.IsVisible?bunnyWindow:mini;
  double y=anchor.Top-w.Height+8;
  Place(w,anchor.Left+(anchor.Width-w.Width)/2,y<Bounds().Top?anchor.Top+anchor.Height-6:y);
 }
 async void Refine(TextBlock copy,Activity kind,int reason,bool over){
  if(forestTest||previewCard||!a.coachAI||CoachSession()==""||!coach.Request(e.time,reason>=0))return;
  int ticket=cardId;string session=coachScope;
  var turn=new Message("user",FocusCoach.Prompt(kind,reason,over));
  var reply=await Agent.Ask(Guid.NewGuid().ToString(),FocusCoach.Instructions,new[]{turn},false,true,a.useV4);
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
   w.Height=Math.Min(Bounds().Height,card.DesiredSize.Height+6);PlaceCoach(w);
  }
 }
 void AskCoach(Visit v,bool preview){
  if(!preview&&Learning){Recover(v,"resume");return;}
  bool study=v.Kind==Activity.Study;
  int used=preview?6:coach.Used;
  bool over=!study&&used>=v.Minutes;
  string question=study?"Nice work showing up. What’s one idea you can recall?":
   v.Kind==Activity.Video?"Is this video useful for your study goal, or is it time to switch back?":
   over?"Is this still important for studying, or would a small step help?":"Is this what you meant to spend time on right now?";
  string detail=study?"A short pause to recall it can help it stick.":v.Label+"   ·   "+(used==0?"<1":used.ToString())+" min of "+v.Minutes+" min"+(over?"   ·   Limit reached":"");
  if(!preview&&coach.OtherLimits>0)detail+="\n"+(coach.OtherLimits==1?"One other app reached its limit.":coach.OtherLimits+" other apps reached their limits.");
  var actions=Row(Choice(study?"On track":"For study",()=>{if(!preview&&!study)coach.Approve(v);EndCard();if(!preview)CoachCheer();},Light),
   Choice("I’m stuck",ChooseReason,Gold),Choice("On break",()=>{if(preview)EndCard();else QuietCoach(10);},Light));
  bool early=!preview&&coach.Early;
  var copy=ShowCard(early?"RETURN   /   SOFT LIMIT":"30 MIN   /   CHECK-IN",question,detail,WithPractice(preview,actions),preview);
  if(!early)Refine(copy,v.Kind,-1,over);
 }
 void ChooseReason(){
  var choices=FocusCoach.Reasons.Select((reason,i)=>Choice(reason,()=>SuggestGoal(i),i==0||i==3?Mint:Light)).ToArray();
  ShowCard("A SMALL RESET","What’s making it hard to focus?","Pick the closest answer for a small next step.",
    Stack(Row(choices[0],choices[1]),Gap(6),Row(choices[2],choices[3]),Gap(6),Row(choices[4],choices[5])),previewCard);
 }
 void SuggestGoal(int reason){
  int minutes=FocusCoach.Durations[reason];bool preview=previewCard;
  bool timed=preview||CoachSession()!="";
  TextBlock task=null;
  Action start=()=>{
   if(!preview&&timed&&CoachSession()!=""){coach.StartGoal(task.Text,reason,e.time);CoachCheer();}
   EndCard();
  };
  task=ShowCard("YOUR NEXT STEP",FocusCoach.Steps[reason],preview?"Preview only.":timed?"Choose a check-in or close this card to try it on your own.":"Try this on your own. No timer or check-in.",
   WithPractice(preview,Row(Choice(timed?"Check in "+minutes+"m":"I’ll try it",start,Gold),Choice("Smaller",()=>SmallerStep(reason),Light),Choice("Back",ChooseReason,Light))),preview);
  Refine(task,Activity.Study,reason,false);
 }
 void BeginSmallGoal(){
  if(coach.GoalEnd>0){Tell("A goal is running. Use End goal to finish it first.");return;}
  previewCard=false;ChooseReason();
 }
 UIElement CoachLink(){
  return Btn("Mochi   ·   Focus coach   →",OpenCoach,Mint,Ink,37,14);
 }
 CheckBox CoachSwitch(){
  return Check("Enable focus coach",Coaching,x=>{
   a.coaching=x;a.monitor=x;a.snooze=0;
   if(!x){a.coachAI=false;a.casual=false;}
   ResetCoach();Save();RefreshCoachPage();
  });
 }
 CheckBox EarlySwitch(){
  var early=Check("Early limits and quick returns",a.coachEarly,x=>{a.coachEarly=x;ResetCoach();Save();RefreshCoachPage();});
  early.IsEnabled=Coaching;
  return early;
 }
 CheckBox BreathingSwitch(){
  var meditate=Check("Offer a 30-second breathing reset",a.meditation,x=>{a.meditation=x;Save();});
  meditate.IsEnabled=Coaching&&a.coachEarly;
  return meditate;
 }
 UIElement CoachPage(){
  coachStatus=T(CoachState(),13,Mint,true);
  var hero=Box(Pair(Stack(T("MOCHI   /   FOCUS COACH",12,Gold,true),Gap(4),T("Focus check-ins",20,White,true),Gap(3),coachStatus),MochiPortrait(92)),Ink,14,16,Ink);
  var active=CoachSwitch();
  var scheduled=Check("Include scheduled study",a.watchAuto,x=>{a.watchAuto=x;ResetCoach();Save();});
  var all=Check("All day, except during breaks and pauses",a.casual,x=>{a.casual=x;ResetCoach();Save();});
  var ai=Check("Ask with AI using my Command Code credits",a.coachAI,x=>{a.coachAI=x;EndCard();Save();});
  scheduled.IsEnabled=all.IsEnabled=ai.IsEnabled=Coaching;
  var early=EarlySwitch();
  var meditate=BreathingSwitch();
  goalStatus=T("Pick what’s getting in the way for a step you can try now.",13,Muted);
  var goal=goalButton=Btn(coach.GoalEnd==0?"Small goal":"End goal",()=>{
   if(coach.GoalEnd>0){coach.FinishGoal();Tell("Goal cleared. Your study timer stays the same.");return;}
   BeginSmallGoal();},Gold,Ink,35,13);
  var preview=Btn("Preview",()=>AskCoach(new Visit("youtube","YouTube",Activity.Video,a.videoLimit),true),Light,Ink,35,13);
  var sleep=coachSleep=Btn(a.snooze>e.time?"Resume":"Snooze 30m",()=>{a.snooze=a.snooze>e.time?0:e.time+FocusCoach.Interval;ResetCoach();Save();Open(7);},Light,Ink,35,13);
  sleep.IsEnabled=Coaching;
  var limits=Stack(T("Time per app",17,Ink,true),Gap(4),T("Soft limits in minutes per 30-minute window. Mochi asks about the current app and never blocks it.",13,Muted),Gap(6));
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
  return Padded(Choice(PracticeLabel,()=>StudyOne(false),Mint),Gap(8),hero,Gap(8),Box(Stack(active,T("Every 30 minutes during focus timers.",13,Muted),scheduled,early,T("After sustained video or social activity, try one step. Up to two rapid prompts per 15 minutes.",13,Muted),
    meditate,T("With early limits, sustained video or social use can bring up a calming screen every 30 minutes at most. Supported videos may pause. Esc closes it. Resume playback yourself.",13,Muted),
    Gap(5),Choice("Breathe with the pets now",()=>StartMeditation(null),Mint),Gap(6),all,T("With quick returns, also checks time in editors, other apps and Camp outside study. Choose For study to keep working. Paper 30m silences checks.",13,Muted),T("Counts foreground time locally every 3 seconds using app names and browser titles. Skips idle time except full-screen YouTube. No screenshots or activity log.",13,Muted),Gap(4),ai,
    T("AI can choose recall, an example or paper. It gets only category, reset type, limit status or preset answer. Local questions work offline. "+(Store.Key()==""?"Add a key in Settings for AI.":""),13,Muted)),White,11),Gap(9),
    Row(preview,goal,sleep),Gap(6),goalStatus,Gap(10),Box(limits),Gap(9),Box(custom),Gap(10),Btn("AI model and key settings",()=>{Open(3);body.ScrollToEnd();},Ink,White));
 }
}
}
