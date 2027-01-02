using System;
using System.Linq;
using CampForest;
using System.Windows;
using System.Windows.Controls;

namespace Miso {
public partial class Cat {
 static System.Collections.Generic.IEnumerable<DependencyObject> CoachControls(DependencyObject root){
  yield return root;
  foreach(var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
   foreach(var item in CoachControls(child))yield return item;
 }
 static void CheckCoach(){
  var c=new Cat(true);var a=c.a;
  Require(FocusCoach.Instructions.Contains("Mochi")&&!FocusCoach.Instructions.Contains("Miso"),"dedicated bunny persona");
  Require(!c.MochiDoubleTap(1)&&c.MochiDoubleTap(1.01)&&!c.MochiDoubleTap(1.02)&&!c.MochiDoubleTap(10),"Mochi double-tap and expiry");
  c.e.partnerUntil=c.e.time+600000;
  Require(a.monitor&&a.coaching&&!a.coachAI,"local coach defaults");
  a.monitor=a.coaching=a.coachAI=true;
  c.e.Begin("focus",45);
  Require(c.CoachSession().StartsWith("focus:"),"personal study");
  c.a.forestWatch=c.e.Scope;
  Require(c.ForestNudgesAllowed(),"coach preserves personal session guard");
  c.e.Pause();Require(!c.ForestNudgesAllowed(),"pause suspends guard");Require(c.CoachSession()=="","pause");
  c.e.Reset();c.camp=new CampForest.View{phase="focus",session="linked",end=c.e.time+60000};
  Require(c.CoachSession()=="focus:linked","linked study");
  c.camp.watch=true;
  Require(c.ForestNudgesAllowed(),"coach preserves an opted-in linked forest alert");
  c.camp.watch=false;
  Require(!c.ForestNudgesAllowed(),"no forest alerts without session opt-in");
  c.camp.phase="rest";Require(c.CoachSession()=="","study-only break");
  a.casual=true;Require(c.CoachSession()=="","all-day coach respects breaks");
  c.camp.phase="focus";c.camp.end=0;Require(c.CoachSession()=="","all-day coach respects pause");
  c.camp.phase="idle";a.watchAuto=false;Require(c.CoachSession()=="all","all day");
  c.campPlace="phone";Require(c.CoachSession()=="","travelling");
  c.campPlace="pc";a.snooze=c.e.time+300000;Require(c.CoachSession()=="","snooze");a.snooze=0;
  var v=FocusCoach.Classify(a,"chrome","Private title - YouTube - Chrome");
  var other=FocusCoach.Classify(a,"firefox","Another clip - YouTube");
  var notes=FocusCoach.Classify(a,"msedge","Physics lecture - YouTube — Microsoft Edge");
  Require(v.Kind==Activity.Video&&notes.Kind==Activity.Study&&v.Page!=other.Page,"learning or video");
  Require(FocusCoach.CountIdleVideo("chrome","Video - YouTube",true)&&!FocusCoach.CountIdleVideo("chrome","Video - YouTube",false)&&!FocusCoach.CountIdleVideo("notepad","YouTube",true),"full-screen video exception");
  Require(FocusCoach.Classify(a,"minehealth-3.7.1","").Kind==Activity.Study,"extracted desktop launcher");
  Require(FocusCoach.Classify(a,"chromium","Shorts - YouTube").Kind==Activity.Video,"Chromium video");
  Require(FocusCoach.Classify(a,"brave","Shorts - YouTube").Kind==Activity.Video,"shorts");
  Require(FocusCoach.Classify(a,"discordptb","").Minutes==2,"Discord allocation");
  Require(FocusCoach.Classify(a,"logonui","")==null,"lock screen");
  Require(FocusCoach.ProcessKey(" Demo Game.EXE ")=="demo game"&&FocusCoach.ProcessKey("C:\\private")=="" ,"process validation");
  a.appLimits["demo game"]=7;a.appLimits["local notes"]=0;
  Require(FocusCoach.Classify(a,"demo game","").Minutes==7&&FocusCoach.Classify(a,"local notes","").Kind==Activity.Study,"custom limits");
  Require(!Store.Portable(a).Contains("demo game")&&!Store.Portable(a).Contains("coaching"),"no exported coach history or settings");
  var coach=c.coach;long start=1000000,interval=1800000;
  for(int i=0;i<600;i++)Require(coach.Sample("all",start+i*3000,i>=100&&i<200?notes:v,true)==null,"early check-in");
  Require(coach.Sample("all",start+interval,v,true)==v&&coach.Used==24,"cumulative window and exact 30 minutes");
  var recovery=new Recovery();recovery.Begin(start);
  for(int i=0;i<60;i++)Require(recovery.Sample(start+i*3000,v,false,true,0,false)=="","no premature start");
  Require(recovery.Sample(start+180000,v,false,true,0,false)=="start","missed start without timer");
  for(int i=61;i<160;i++)Require(recovery.Sample(start+i*3000,v,false,true,start+183000,false)=="","recovery cooldown");
  Require(recovery.Sample(start+480000,v,false,true,start+183000,false)=="again","attempt then distraction");
  for(int i=161;i<360;i++)Require(recovery.Sample(start+i*3000,v,false,true,0,false)=="","rolling prompt cap");
  Require(recovery.Sample(start+1080000,v,false,true,0,false)=="smaller","no evidence after a prompt");
  recovery=new Recovery();recovery.Begin(start);
  var editor=FocusCoach.Classify(a,"code","");
  for(int i=0;i<120;i++)Require(recovery.Sample(start+i*3000,i<60?editor:v,i>=60,true,0,false)=="","editor or approved research");
  Require(recovery.Sample(start+900000,v,false,true,0,false)=="","sleep cannot count as drift");
  for(int i=1;i<=20;i++)Require(recovery.Sample(start+900000+i*3000,v,false,true,0,false)==(i==20?"resume":""),"sustained detour");
  recovery=new Recovery();recovery.Begin(start);
  for(int i=0;i<=60;i++)Require(recovery.Sample(start+i*3000,editor,false,true,0,true)==(i==60?"start":""),"intensive editor check");
  Require(Recovery.Method("example")&&!Recovery.Method("open")&&!Recovery.Method("paper reset"),"closed strategy list");
  var fast=new FocusCoach();
  var shortVisit=new Visit("social","Feed",Activity.Social,1);
  for(int i=0;i<20;i++)Require(fast.Sample("focus",start+i*3000,shortVisit,true,true)==null,"respect early threshold");
  Require(fast.Sample("focus",start+60000,shortVisit,true,true)==shortVisit&&fast.Early,"early return when limit reached");
  for(int i=21;i<620;i++)Require(fast.Sample("focus",start+i*3000,shortVisit,true,true)==null,"no repeated reminders");
  Require(fast.Sample("focus",start+interval+60000,notes,true,true).Kind==Activity.Study&&!fast.Early,"ordinary check resumes");
  var switched=new FocusCoach();
  for(int i=0;i<600;i++)switched.Sample("all",start+i*3000,v,true);
  Require(switched.Sample("all",start+interval,notes,true).Kind==Activity.Study&&switched.OtherLimits==1,"remember earlier soft limits");
  coach.Approve(v);
  Require(coach.Sample("all",start+2*interval,null,true)==null,"idle");
  Require(coach.Sample("all",start+2*interval+3000,v,true).Kind==Activity.Study,"study override");
  Require(coach.Sample("all",start+4*interval,other,false)==null,"busy");
  Require(coach.Sample("all",start+4*interval+3000,other,true)==other&&coach.Used==0,"different page, sleep excluded");
  Require(coach.Request(start,false)&&!coach.Request(start+interval-1,false)&&coach.Request(start+interval,false),"AI interval");
  Require(coach.Request(start,true)&&!coach.Request(start+100,true),"goal limit");
  Require(FocusCoach.Usable("Is this helping?",true)&&!FocusCoach.Usable("See https://example.org?",true)&&!FocusCoach.Usable("Not a question",true),"fallback");
  Require(!FocusCoach.Prompt(v.Kind,-1,true).Contains("Private")&&!FocusCoach.Prompt(v.Kind,-1,true).Contains("chrome"),"coarse prompt");
  for(int i=0;i<FocusCoach.Reasons.Length;i++){
   coach.StartGoal(FocusCoach.Steps[i],i,start);
   Require(coach.GoalReason==i&&FocusCoach.Smaller[i].Length>0&&FocusCoach.Smaller[i]!=coach.Goal,"distinct smaller step");
  }
  coach.StartGoal(FocusCoach.Steps[0],0,start);
  Require(coach.GoalEnd==start+180000&&c.CoachBusy,"goal clock");
  coach.FinishGoal();Require(!c.CoachBusy,"goal finished");
  c.ResetCoach();
  Draw(c.Page(7),432,708,"coach");
  c.MakeMini(true);
  c.AskCoach(v,true);
  Require(c.CoachBusy&&c.previewCard,"question");
  Draw((UIElement)c.checkIn.Content,352,(int)c.checkIn.Height,"question");
  c.ChooseReason();Draw((UIElement)c.checkIn.Content,352,(int)c.checkIn.Height,"reasons");
  c.SuggestGoal(1);Draw((UIElement)c.checkIn.Content,352,(int)c.checkIn.Height,"goal");
  Action<string> click=label=>CoachControls(c.checkIn.Content as DependencyObject).OfType<Button>()
   .Single(b=>Object.Equals(b.Content,label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  var commands=c.PetMenu(Pet.Mochi).Items.OfType<MenuItem>().ToDictionary(x=>System.Windows.Automation.AutomationProperties.GetName(x));
  string home=Bus.Home;
  try{
   Bus.Home=System.IO.Path.GetFullPath("qa/coach-bus");Bus.Clear(Bus.Ask);
   click(PracticeLabel);
   Require(!c.CoachBusy&&Bus.Read(Bus.Ask,7)=="","preview practice stays local");
   coach.StartGoal(FocusCoach.Steps[4],4,start);c.CheckGoal();click("Try smaller");
   Require(coach.GoalReason==-1&&coach.GoalEnd==0&&CoachControls(c.checkIn.Content as DependencyObject).OfType<TextBlock>().Any(t=>t.Text==FocusCoach.Smaller[4]),"recover the same obstacle without another timer");
   click(PracticeLabel);
   var request=Bus.Get<Request>(Bus.Ask,7,true);
   Require(!c.CoachBusy&&request!=null&&request.cmd=="practice"&&request.session=="linked","practice from recovery");
   c.camp.recovery=true;c.camp.quietStudy=true;
   Require(c.CoachSession()=="","imported break");
   c.camp.quietStudy=false;c.camp.blockEnd=c.e.time+60000;a.watchAuto=true;
   Require(c.CoachSession().StartsWith("plan:"),"imported study without timer");
   c.Recover(v,"again");click("Paper 30m");
   Require(c.CoachSession()==""&&a.snooze>c.e.time,"quiet paper");
   a.snooze=0;c.commandSent=0;c.Recover(v,"smaller");click("See a worked example");
   Require(Bus.Get<Request>(Bus.Ask,7,true).cmd=="practice-example","strategy handoff");
   c.camp=null;a.monitor=a.coaching=a.coachAI=false;
   commands[PracticeLabel].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   click("Check my answer");click("Another subject");click("Use paper");
   commands["Small goal"].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   click(FocusCoach.Reasons[2]);click("I’ll try it");
   Require(!c.CoachBusy&&!a.monitor&&!a.coaching&&!a.coachAI&&Bus.Read(Bus.Ask,7)=="","manual offline help without consent changes");
   a.monitor=a.coaching=true;c.ResetCoach();
  }finally{Bus.Home=home;}
  c.panel=Glass(432,708,false);c.panel.Opacity=0;
  commands["Focus coach settings"].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  Require(c.page==7&&c.coachStatus!=null&&c.goalButton!=null&&c.panel.IsVisible,"Mochi menu opens full coach");
  Require(c.PetMenu(Pet.Mochi).Items.OfType<MenuItem>().Any(x=>System.Windows.Automation.AutomationProperties.GetName(x)=="Pause coach"),"pause from Mochi");
  c.panel.Close();
  c.AskCoach(v,false);int ticket=c.cardId;
  a.monitor=false;c.CoachBeat();
  Require(c.cardId!=ticket&&!c.CoachBusy,"disabling cancels pending card");
  c.mini.Close();
 }
}
}
