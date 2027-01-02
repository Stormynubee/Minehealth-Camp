using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Miso {
public partial class Cat {
 static long WaterTestTime(string text){return DateTimeOffset.Parse(text).ToUnixTimeMilliseconds();}
 static void WaterTestClose(Cat c){
  c.StopPlay();
  c.exiting=true;
  if(c.waterCueWindow!=null){c.waterCueWindow.Close();c.waterCueWindow=null;}
  if(c.mini!=null){c.mini.Close();c.mini=null;}
 }
 static void CheckWater(){
  var hashes=new HashSet<int>();
  foreach(int coat in new[]{0,1,2,3,4})
   foreach(int face in new[]{-1,1}){
    var art=new Player{pet=new Kitten{age=10.9,sip=10,facing=face},coat=coat,game=Game.Perch,t=1};
    int wp=art.WaterPixels(),vp=art.VisiblePixels();
    Require(wp>0&&vp>700,"water art visible "+coat+" "+face+" w="+wp+" v="+vp);
    var calm=new Player{pet=new Kitten{age=10.9,facing=face},coat=coat,game=Game.Perch,t=1};
    Require(calm.WaterPixels()==0&&calm.VisiblePixels()>700,"calm art stays clean");
   }
  foreach(double elapsed in new[]{.15,.45,.9,1.3,1.8,2.2,2.8,3.2,3.55}){
   var frame=new Player{pet=new Kitten{age=20+elapsed,sip=20},coat=0,game=Game.Perch,t=1};
   Require(frame.WaterPixels()>0,"sip frame "+elapsed);
   Require(frame.VisiblePixels()>700,"sip silhouette "+elapsed);
   hashes.Add(frame.FrameChecksum());
  }
  Require(hashes.Count>=5,"drinking animation has distinct pixel frames");
  var finished=new Player{pet=new Kitten{age=24,sip=20},coat=0,game=Game.Perch,t=1};
  Require(finished.WaterPixels()==0,"bowl clears after sip");
  var drop=(System.Windows.Media.Imaging.BitmapSource)Player.WaterDrop();
  Require(drop!=null&&drop.PixelWidth==17&&drop.PixelHeight==17,"pixel water drop cue");

  var c=new Cat(true);
  c.waterTestMotionSet=true;c.waterTestMotion=false;
  long start=WaterTestTime("2026-12-25T23:00:00+05:30");
  c.e.Tick(start);
  Require(c.e.a.mode=="plan"&&c.e.slot==null,"quiet plan window");
  long quiet=c.waterLastCue;
  for(int m=1;m<=120;m++){c.e.Tick(start+m*60000L);c.WaterBeat();Require(c.waterLastCue==quiet,"no reminder outside study");}
  c.e.Tick(start);
  c.e.Begin("focus",120);
  Require(c.e.Span==7200000L,"120 minute timer");
  long last=c.waterLastCue;
  var marks=new List<long>();
  for(int sec=1;sec<=7221;sec++){
   long now=start+sec*1000L;
   c.e.Tick(now);c.WaterBeat();
   if(c.waterLastCue!=last){last=c.waterLastCue;marks.Add(now-start);}
  }
  Require(marks.SequenceEqual(new long[]{1800000,3600000,5400000,7200000}),"30/60/90/120 hydration marks");
  Require(c.waterCueWindow!=null&&!c.waterCueWindow.IsVisible,"short cue clears");
  Require(c.waterCueBody!=null&&c.waterCueBody.Text==WaterText,"gentle reminder text");
  string copy=WaterText.ToLowerInvariant();
  Require(!copy.Contains("must")&&!copy.Contains("drink")&&!copy.Contains("log"),"optional reminder without demand");
  var preferences=Store.Json().Deserialize<System.Collections.Generic.Dictionary<string,object>>(Store.Json().Serialize(c.a));
  Require(preferences.Remove("petWater")&&Store.Json().Serialize(preferences).IndexOf("water",StringComparison.OrdinalIgnoreCase)<0,"only water preference persists");
  c.a.petWater=false;
  c.waterLastCue=-1;
  c.WaterDue(WaterPeriod);
  Require(c.waterLastCue==-1,"disabled water cue");
  WaterTestClose(c);

  var slot=new Entry{id="custom-lecture-2027-02-01-600",kind="study",start=600,end=720,name="Lecture",shortName="Lecture",task="Watch",subject="Physics"};
  var c2=new Cat(true);
  c2.waterTestMotionSet=true;c2.waterTestMotion=false;
  long baseTime=WaterTestTime("2027-02-01T10:00:00+05:30");
  c2.e.Tick(baseTime);
  var lectureDay=new Day{date="2027-02-01",note="",brief="",entries=new[]{slot}};
  c2.e.day=lectureDay;c2.e.slot=slot;
  Require(c2.e.a.mode=="plan","lecture plan mode");
  last=c2.waterLastCue;
  var slotMarks=new List<long>();
  for(int sec=1;sec<=7221;sec++){
   long now=baseTime+sec*1000L;
   c2.e.Tick(now);
   if(now<baseTime+720*60000L){c2.e.day=lectureDay;c2.e.slot=slot;}
   else{c2.e.day=new Day{date="2027-02-01",note="",brief="",entries=new Entry[0]};c2.e.slot=null;}
   c2.WaterBeat();
   if(c2.waterLastCue!=last){last=c2.waterLastCue;slotMarks.Add(now-baseTime);}
  }
  Require(slotMarks.SequenceEqual(new long[]{1800000,3600000,5400000,7200000}),"lecture slot 30/60/90/120");
  WaterTestClose(c2);

  var c3=new Cat(true);
  c3.waterTestMotionSet=true;c3.waterTestMotion=false;
  long example=WaterTestTime("2026-12-25T11:56:00+05:30");
  c3.e.Tick(example);
  Require(c3.e.slot!=null&&c3.e.slot.kind=="study"&&c3.e.slot.id.StartsWith("example-"),"bundled example slot");
  quiet=c3.waterLastCue;
  for(int sec=0;sec<=1805;sec++){
   c3.e.Tick(example+sec*1000L);c3.WaterBeat();
   Require(c3.waterLastCue==quiet,"ordinary study plan stays quiet");
  }
  WaterTestClose(c3);

  var c4=new Cat(true);
  c4.waterTestMotionSet=true;c4.waterTestMotion=false;
  long examStart=WaterTestTime("2027-02-01T10:00:00+05:30");
  var exam=new Entry{id="custom-lecture-exam-1",kind="exam",start=600,end=720,name="Exam",shortName="Exam",task="",subject="Physics"};
  var examDay=new Day{date="2027-02-01",note="",brief="",entries=new[]{exam}};
  c4.e.Tick(examStart);c4.e.Begin("focus",120);
  last=c4.waterLastCue;
  for(int sec=1;sec<=2400;sec++){
   long now=examStart+sec*1000L;
   c4.e.Tick(now);c4.e.day=examDay;c4.e.slot=exam;c4.WaterBeat();
   Require(c4.waterLastCue==last,"no hydration reminder during exam");
  }
  var afterExam=new List<long>();
  for(int sec=2401;sec<=3607;sec++){
   long now=examStart+sec*1000L;
   c4.e.Tick(now);c4.e.day=new Day{date="2027-02-01",note="",brief="",entries=new Entry[0]};c4.e.slot=null;c4.WaterBeat();
   if(c4.waterLastCue!=last){last=c4.waterLastCue;afterExam.Add(now-examStart);}
  }
  Require(afterExam.SequenceEqual(new long[]{3600000}),"exam backlog skipped before next mark");
  WaterTestClose(c4);

  var c5=new Cat(true);
  c5.waterTestMotionSet=true;c5.waterTestMotion=false;
  long s5=WaterTestTime("2026-12-25T23:00:00+05:30");
  c5.e.Tick(s5);c5.e.Begin("focus",120);
  c5.e.Tick(s5+1000);c5.WaterBeat();
  long wake=s5+95*60000L;
  c5.e.Tick(wake);c5.WaterBeat();
  Require(c5.waterLastCue==wake,"single catch-up after sleep");
  Require(c5.waterNext==120*60000L,"resume skips missed backlog");
  long held=c5.waterLastCue;
  c5.WaterBeat();Require(c5.waterLastCue==held,"no duplicate catch-up");
  WaterTestClose(c5);

  var c6=new Cat(true);
  c6.waterTestMotionSet=true;c6.waterTestMotion=false;
  c6.e.Tick(s5);c6.e.Begin("focus",120);
  c6.e.Tick(s5+1000);c6.WaterBeat();
  c6.e.Tick(s5+120*60000L);c6.WaterBeat();
  Require(c6.waterLastCue==-1,"no reminder on wake after timer ended");
  WaterTestClose(c6);

  var c7=new Cat(true);
  c7.waterTestMotionSet=true;c7.waterTestMotion=false;
  c7.e.Tick(s5);c7.e.Begin("focus",120);
  for(int sec=1;sec<=1740;sec++){c7.e.Tick(s5+sec*1000L);c7.WaterBeat();}
  Require(c7.waterLastCue==-1,"no early reminder");
  c7.e.Pause();
  long pausedAt=c7.e.time;
  for(int m=1;m<=120;m++){
   c7.e.Tick(pausedAt+m*60000L);c7.WaterBeat();
   Require(c7.waterLastCue==-1,"paused timer stays quiet");
  }
  c7.e.Pause();
  long resumeAt=c7.e.time,resumed=resumeAt+60000L;
  for(int sec=1;sec<=61;sec++){
   long now=resumeAt+sec*1000L;
   c7.e.Tick(now);c7.WaterBeat();
   if(sec<60)Require(c7.waterLastCue==-1,"no premature resume cue");
   else Require(c7.waterLastCue==resumed,"30 active minutes after resume");
  }
  WaterTestClose(c7);

  var c8=new Cat(true);
  c8.MakeMini(true);c8.mini.Opacity=0;c8.mini.Show();
  c8.waterTestMotionSet=true;c8.waterTestMotion=false;
  long p0=WaterTestTime("2026-12-25T23:00:00+05:30");
  c8.e.Tick(p0);c8.e.Begin("focus",120);
  c8.a.pausePlayOnFocus=true;
  c8.e.Tick(p0+30*60000L);c8.WaterBeat();
  Require(c8.waterLastCue==p0+30*60000L,"fallback cue at 30 minutes");
  Require(c8.waterCueWindow!=null&&c8.waterCueWindow.IsVisible,"gentle hydration cue visible");
  Require(c8.waterCueBody!=null&&c8.waterCueBody.Text==WaterText,"optional water wording");
  Require(c8.waterBadge!=null&&c8.waterBadge.Visibility==Visibility.Visible,"unobtrusive static drop cue");
  Require(c8.yard.cat.sip<0,"reduced motion avoids cat animation");
  c8.e.Tick(p0+30*60000L+WaterVisible+1);c8.WaterBeat();
  Require(c8.waterCueWindow!=null&&!c8.waterCueWindow.IsVisible,"cue disappears after short pause");
  Require(c8.waterBadge==null||c8.waterBadge.Visibility!=Visibility.Visible,"badge disappears with cue");
  WaterTestClose(c8);

  var c9=new Cat(true);
  c9.MakeMini(true);c9.mini.Opacity=0;c9.mini.Show();
  c9.waterTestMotionSet=true;c9.waterTestMotion=true;
  long q0=WaterTestTime("2026-12-25T23:00:00+05:30");
  c9.e.Tick(q0);c9.e.Begin("focus",120);
  c9.a.roam=false;c9.BeginPlay(Game.Stroll);
  Require(c9.playing&&c9.yard.game==Game.Perch,"pinned play setup");
  c9.yard.Start(Game.Perch,c9.Range);
  c9.yard.cat.x=40;c9.yard.cat.y=30;
  c9.e.Tick(q0+30*60000L);c9.WaterBeat();
  Require(c9.waterLastCue==q0+30*60000L,"animated cue at 30 minutes");
  Require(c9.yard.cat.sip==c9.yard.cat.age,"sip animation starts on Miso");
  Require(c9.waterBadge==null||c9.waterBadge.Visibility!=Visibility.Visible,"animation uses primary cue");
  for(int i=0;i<60;i++)c9.yard.Step(1.0/30,c9.Range,c9.Floor,c9.mini.Width);
  Require(c9.yard.cat.x==40&&c9.yard.cat.y==30,"pinned perch holds through sip");
  c9.yard.cat.sip=-1;
  c9.a.pausePlayOnFocus=true;
  c9.e.Tick(q0+60*60000L);c9.WaterBeat();
  Require(c9.waterCueWindow!=null&&c9.waterCueWindow.IsVisible,"paused play reminder visible");
  Require(c9.waterBadge!=null&&c9.waterBadge.Visibility==Visibility.Visible,"paused play alternate cue");
  Require(c9.yard.cat.sip<0,"paused play skips cat animation");
  WaterTestClose(c9);

  var c10=new Cat(true);
  c10.waterTestMotionSet=true;c10.waterTestMotion=false;
  long r0=WaterTestTime("2026-12-25T23:00:00+05:30");
  c10.e.Tick(r0);
  c10.camp=new CampForest.View{session="lecture-live",phase="focus",minutes=120,end=r0+120*60000L};
  var campMarks=new List<long>();
  last=c10.waterLastCue;
  for(int i=1;i<=4;i++){
   long now=r0+i*30*60000L;
   c10.e.Tick(now);
   if(i<4)c10.camp.end=r0+120*60000L;
   else{c10.camp.phase="rest";c10.camp.end=0;}
   c10.WaterBeat();
   if(c10.waterLastCue!=last){last=c10.waterLastCue;campMarks.Add(now-r0);}
  }
  Require(campMarks.SequenceEqual(new long[]{1800000,3600000,5400000,7200000}),"linked forest timer 30/60/90/120");
  WaterTestClose(c10);

  var c11=new Cat(true);
  c11.waterTestMotionSet=true;c11.waterTestMotion=false;
  c11.e.Tick(r0);
  c11.camp=new CampForest.View{session="fixture",phase="focus",minutes=120,end=r0+120*60000L};
  c11.e.Tick(r0+29*60000L);c11.WaterBeat();
  Require(c11.waterLastCue==-1,"no early linked timer cue");
  c11.camp.end=0;c11.camp.left=91*60000L;
  c11.e.Tick(r0+149*60000L);c11.WaterBeat();
  Require(c11.waterLastCue==-1,"paused linked timer stays quiet");
  long resume=r0+149*60000L;
  c11.camp.end=resume+91*60000L;
  c11.e.Tick(resume+60000L);c11.WaterBeat();
  Require(c11.waterLastCue==resume+60000L,"linked timer resumes at active 30 minute mark");
  WaterTestClose(c11);

  var c12=new Cat(true);
  c12.e.Tick(r0);c12.e.Begin("focus",25);c12.WaterBeat();
  c12.e.Tick(r0+25*60000L);c12.checkIn=new Window();c12.WaterBeat();
  Require(c12.waterLastCue==-1&&c12.waterDeferredUntil>0,"short round queues behind coach");
  c12.EndCard();c12.e.Tick(r0+26*60000L);c12.WaterBeat();
  Require(c12.waterLastCue==c12.e.time&&c12.waterDeferredUntil==0,"delivered once after coach");
  WaterTestClose(c12);

  var c13=new Cat(true);
  slot.id="custom-timetable-study";
  c13.e.Tick(baseTime+45*60000L);c13.e.slot=slot;c13.WaterBeat();
  Require(c13.waterLastCue==-1&&c13.waterNext==60*60000L,"custom study joined mid-block");
  c13.e.Tick(baseTime+60*60000L);c13.e.slot=slot;c13.WaterBeat();
  Require(c13.waterLastCue==c13.e.time,"edited timetable hydration");
  c13.camp=new CampForest.View{phase="focus",session="linked",end=0,left=60000,minutes=25};
  c13.e.Tick(baseTime+90*60000L);c13.e.slot=slot;c13.WaterBeat();
  Require(c13.waterLastCue==baseTime+60*60000L,"linked pause overrides lecture");
  WaterTestClose(c13);
 }
}
}
