using System;
using System.Windows;
using System.Windows.Controls;

namespace Miso {
public partial class Cat {
 void OpenFeatures(){Open(10);}
 UIElement FeaturesPage(){
  var goals=Box(Stack(T("Daily goals",17,Ink,true),
   T("At your first available moment each day (IST) while Miso runs.",13,Muted),
   Check("Ask about my goals each day",a.morningGoals,on=>{a.morningGoals=on;Save();}),
   Check("Share today’s goals with my partner",a.shareMorningGoals,ChangeGoalSharing),
   Gap(5),Btn("Today’s goals",OpenDailyGoals,Mint)));

  var outside=Check("All day outside breaks and pauses",a.casual,x=>{a.casual=x;ResetCoach();Save();RefreshCoachPage();});
  outside.IsEnabled=Coaching;
  var focus=Box(Stack(T("Focus & breathing",17,Ink,true),CoachSwitch(),
   (coachStatus=T(CoachState(),13,Teal,true)),
   T("Mochi checks app names and browser titles locally during study. Adjust timing and exceptions in coach settings.",13,Muted),
   Check("Include scheduled study",a.watchAuto,on=>{a.watchAuto=on;ResetCoach();Save();}),
   EarlySwitch(),BreathingSwitch(),
   T("Automatic resets need the coach and early limits. You can breathe with the pets anytime.",13,Muted),
   outside,
   Gap(8),Row(Btn("Coach settings",OpenCoach,Mint),Btn("Breathe now",()=>StartMeditation(null)))));

  var roam=Check("Roam the desktop",a.roam,SetRoaming);
  var pip=Check("Bring Pip along",a.showPip,on=>SetCompanion(Pet.Pip,on));
  var mochi=Check("Bring Mochi along",a.bunny,on=>SetCompanion(Pet.Mochi,on));
  Action sync=()=>{roam.IsChecked=a.roam;pip.IsChecked=a.showPip;mochi.IsChecked=a.bunny;};
  var pets=Box(Stack(T("Desktop pets",17,Ink,true),roam,pip,mochi,
   Check("Keep cat on top",a.onTop,on=>{a.onTop=on;mini.Topmost=on;RefreshStar();Save();}),
   Check("Pause play during focus",a.pausePlayOnFocus,on=>{a.pausePlayOnFocus=on;Save();CheckPlay();}),
   Gap(5),Row(Btn("Pet & phone",()=>Open(2)),Btn("Emotes",OpenEmotes))));
  pets.Loaded+=delegate{petChoicesChanged+=sync;sync();};
  pets.Unloaded+=delegate{petChoicesChanged-=sync;};

  var study=Box(Stack(T("Study & forest",17,Ink,true),
   Check("Water reminders every 30 study minutes",a.petWater,on=>{
    a.petWater=on;
    if(!on){HideWaterCue();waterSipPending=false;if(waterBadge!=null)waterBadge.Visibility=Visibility.Collapsed;}
    Save();
   }),
   T("A 20–29 minute study round gets a water break at the end. For daytime alerts, open Camp → Alarms.",13,Muted),
   Check("Chime when a timer ends",!a.quiet,on=>{a.quiet=!on;Save();}),
   Check("Show a tree by the floating cat",a.showTree,on=>{a.showTree=on;Save();Refresh();}),
   Check("Animate tree and nudge effects",a.forestMotion,on=>{a.forestMotion=on;Save();Refresh();}),
   Gap(5),Row(Btn("Focus forest",()=>Open(5)),Btn("Day plan",()=>Open(4)))));
  return Padded(T("Features",22,Ink,true),Gap(10),goals,Gap(10),focus,Gap(10),pets,Gap(10),study,
   Gap(10),Row(Btn("AI study chat",()=>Open(1)),Btn("App settings",()=>Open(3),Ink,White)));
 }
}
}
