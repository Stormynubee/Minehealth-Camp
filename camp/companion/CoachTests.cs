using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Miso {
public partial class Cat {
 static void CheckCoach(){
  var c=new Cat(true);var a=c.a;
  Require(FocusCoach.Instructions.Contains("Mochi")&&!FocusCoach.Instructions.Contains("Miso"),"dedicated bunny persona");
  Require(!c.MochiDoubleTap(1)&&c.MochiDoubleTap(1.01)&&!c.MochiDoubleTap(1.02)&&!c.MochiDoubleTap(10),"Mochi double-tap and expiry");
  c.e.partnerUntil=c.e.time+600000;
  Require(c.CoachSession()==""&&!a.coachAI,"coach is a separate opt-in");
  a.monitor=a.coaching=a.coachAI=true;
  c.e.Begin("focus",45);
  Require(c.CoachSession().StartsWith("focus:"),"personal study");
  c.e.Pause();Require(c.CoachSession()=="","pause");
  c.e.Reset();c.camp=new CampForest.View{phase="focus",session="linked",end=c.e.time+60000};
  Require(c.CoachSession()=="focus:linked","linked study");
  c.camp.phase="rest";Require(c.CoachSession()=="","study-only break");
  a.casual=true;Require(c.CoachSession()=="all","all day");
  c.campPlace="phone";Require(c.CoachSession()=="","travelling");
  c.campPlace="pc";a.snooze=c.e.time+300000;Require(c.CoachSession()=="","snooze");a.snooze=0;
  var v=FocusCoach.Classify(a,"chrome","Private title - YouTube - Chrome");
  var other=FocusCoach.Classify(a,"firefox","Another clip - YouTube");
  var notes=FocusCoach.Classify(a,"msedge","Physics lecture - YouTube — Microsoft Edge");
  Require(v.Kind==Activity.Video&&notes.Kind==Activity.Study&&v.Page!=other.Page,"learning or video");
  Require(FocusCoach.CountIdleVideo("chrome","Video - YouTube",true)&&!FocusCoach.CountIdleVideo("chrome","Video - YouTube",false)&&!FocusCoach.CountIdleVideo("notepad","YouTube",true),"full-screen video exception");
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
  coach.StartGoal(FocusCoach.Steps[0],3,start);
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
  c.EndCard();
  c.panel=Glass(432,708,false);c.panel.Opacity=0;
  c.PetMenu(Pet.Mochi).Items.OfType<MenuItem>().First().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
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
