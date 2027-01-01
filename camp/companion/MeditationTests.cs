using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Miso {
public partial class Cat {
 static void CheckMeditation(){
  var c=new Cat(true);
  var video=new Visit("youtube","YouTube",Activity.Video,3);
  var social=new Visit("discord","Discord",Activity.Social,2);
  c.a.monitor=c.a.coaching=true;
  Require(c.MeditationReady(video,false),"breathing enabled by default");
  c.a.meditation=false;
  Require(!c.MeditationReady(video,false),"breathing can be disabled");
  c.a.meditation=true;
  Require(c.MeditationReady(video,false)&&c.MeditationReady(social,false),"video and social recovery");
  Require(!c.MeditationReady(video,true)&&!c.MeditationReady(null,false)&&
   !c.MeditationReady(new Visit("lecture","Lecture",Activity.Study,3),false)&&
   !c.MeditationReady(new Visit("youtube","YouTube",Activity.Video,0),false),"trusted and exempt visits");
  Require(!c.TryMeditation(video,false),"no automatic intervention without a live foreground window");
  c.meditationAfter=c.e.time+FocusCoach.Interval;
  Require(!c.MeditationReady(video,false),"cooldown");
  c.meditationAfter=c.e.time;
  Require(c.MeditationReady(video,false),"cooldown expires");
  c.a.coachEarly=false;
  Require(!c.MeditationReady(video,false)&&!Store.Portable(c.a).Contains("meditation"),"local early coach only");
  c.a.monitor=c.a.coaching=c.a.meditation=false;
  Require(BreathSize(0)==0&&BreathSize(4)==1&&BreathSize(10)==0&&BreathSize(12)==BreathSize(17),"gentle four in, six out");
  bool closed=false;
  Action<double> frame;
  c.a.showPip=true;
  var view=c.MeditationScene(()=>closed=true,out frame);
  frame(4);
  Draw(view,960,640,"meditation");
  Require(CoachControls(view).OfType<TextBlock>().Any(t=>t.Text=="Breathe out"),"guided exhale");
  frame(20);
  Require(CoachControls(view).OfType<TextBlock>().Any(t=>t.Text=="Breathe in"),"third breath");
  CoachControls(view).OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(closed&&!c.a.monitor&&!c.a.coaching&&!c.a.meditation,"manual dismissal keeps monitoring off");
 }
}
}
