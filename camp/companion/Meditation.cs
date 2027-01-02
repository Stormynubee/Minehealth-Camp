using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Miso {
public partial class Cat {
 Window meditationWindow;
 bool automaticMeditation;
 long meditationAfter;

 bool MeditationReady(Visit visit,bool trusted){
  return Coaching&&a.coachEarly&&a.meditation&&!trusted&&visit!=null&&visit.Minutes>0&&
   (visit.Kind==Activity.Video||visit.Kind==Activity.Social)&&e.time>=meditationAfter&&
   meditationWindow==null&&(!playing||yard.game==Game.Nap||yard.game==Game.Perch||yard.game==Game.Stroll);
 }
 bool TryMeditation(Visit visit,bool trusted){
  if(!MeditationReady(visit,trusted)||visit.Window==IntPtr.Zero||FocusCoach.GetForegroundWindow()!=visit.Window)return false;
  StartMeditation(visit);
  return meditationWindow!=null;
 }
 [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")]
 static extern IntPtr SendPause(IntPtr window,uint message,IntPtr source,IntPtr command,uint flags,uint timeout,out UIntPtr result);
 [DllImport("user32.dll",EntryPoint="SetWindowPos")]
 static extern bool PlaceReset(IntPtr window,IntPtr order,int x,int y,int width,int height,uint flags);

 void StartMeditation(Visit visit){
  if(meditationWindow!=null||exiting)return;
  EndCard();
  var screen=visit==null?System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position):
   System.Windows.Forms.Screen.FromHandle(visit.Window);
  var area=screen.WorkingArea;
  var w=new Window{Title="Breathe with Miso",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
   ShowInTaskbar=false,Topmost=true,Background=C("#122338"),Width=Bounds().Width,Height=Bounds().Height};
  w.SourceInitialized+=delegate{
   PlaceReset(new WindowInteropHelper(w).Handle,IntPtr.Zero,area.Left,area.Top,area.Width,area.Height,0x14);
  };
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
  var clock=new Stopwatch();
  Action<double> frame;
  w.Content=MeditationScene(w.Close,out frame);
  w.PreviewKeyDown+=(sender,args)=>{if(args.Key==Key.Escape){args.Handled=true;w.Close();}};
  w.Deactivated+=delegate{if(w.IsVisible)w.Close();};
  w.Closed+=delegate{timer.Stop();meditationWindow=null;automaticMeditation=false;};
  timer.Tick+=delegate{
   double seconds=clock.Elapsed.TotalSeconds;
   if(seconds>=30)w.Close();else frame(seconds);
  };
  // WM_APPCOMMAND, MEDIA_PAUSE only. A toggle could start a stopped player.
  if(visit!=null&&visit.Kind==Activity.Video&&FocusCoach.GetForegroundWindow()==visit.Window){
   UIntPtr ignored;
   SendPause(visit.Window,0x319,visit.Window,new IntPtr(47<<16),2,100,out ignored);
  }
  meditationAfter=e.time+FocusCoach.Interval;
  automaticMeditation=visit!=null;meditationWindow=w;
  coach.Pause();recovery.Begin(e.time);
  w.Show();
  if(!w.IsVisible)return;
  if(!w.IsActive&&!w.Activate()){w.Close();return;}
  clock.Start();timer.Start();
 }

 static double BreathSize(double seconds){
  double t=seconds%10;
  return Ease(t<4?t/4:(10-t)/6);
 }
 Grid MeditationScene(Action close,out Action<double> frame,int cycles=3){
  var sky=new Grid{Background=new RadialGradientBrush(C("#29575D").Color,C("#101C33").Color){
   Center=new Point(.5,.42),GradientOrigin=new Point(.5,.42),RadiusX=.65,RadiusY=.8}};
  var halo=new Grid{Width=332,Height=332,RenderTransformOrigin=new Point(.5,.5)};
  var scale=new ScaleTransform();halo.RenderTransform=scale;
  for(int i=0;i<3;i++){
   double d=330-i*42;
   halo.Children.Add(new Ellipse{Width=d,Height=d,Stroke=C("#69BBEBDC"),StrokeThickness=1.4,
    Fill=C(i==2?"#36F8D9A2":"#0FE1FFF1")});
  }
  var scene=new Grid{Height=348};
  scene.Children.Add(halo);
  var pets=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,
   VerticalAlignment=VerticalAlignment.Center};
  var cat=new Player{game=Game.Perch,coat=a.coat,pet=new Kitten{rest=1},Width=152,Height=120};
  var bunny=MochiPortrait(130);bunny.game=Game.Perch;bunny.pet.rest=1;bunny.pet.face=-1;bunny.pet.facing=-1;
  bunny.Margin=new Thickness(-34,17,0,0);
  var pip=new Player{game=Game.Perch,coat=(a.coat+2)%5,pet=new Kitten{rest=1,face=-1,facing=-1},Width=138,Height=110};
  pip.Margin=new Thickness(-28,8,0,0);
  pets.Children.Add(cat);pets.Children.Add(bunny);
  if(a.showPip)pets.Children.Add(pip);
  scene.Children.Add(pets);
  var cue=T("",38,Paper,true,true);
  var guide=T("",19,"#D3E9E4",false,true);
  var count=T("",14,Mint,true,true);
  var done=Btn("Back to my screen    ·    Esc",close,Mint,Ink,46,16);done.Width=252;
  var center=Stack(count,Gap(8),scene,Gap(4),cue,Gap(8),guide,Gap(32),done);
  center.Width=530;center.Margin=new Thickness(16,28,16,28);
  sky.Children.Add(new Viewbox{StretchDirection=StretchDirection.DownOnly,Child=center});
  string[] prompts={"Let your shoulders drop.","Feel the ground beneath your feet.","Choose one small thing to return to."};
  bool animate=SystemParameters.ClientAreaAnimation;
  int last=-1;
  frame=seconds=>{
   int step=Math.Min(cycles*10-1,(int)seconds);
   if(last!=step){
    last=step;count.Text="BREATH   "+(step/10+1)+"   /   "+cycles+"       ·       "+(cycles*10-step)+"s";
    cue.Text=step%10<4?"Breathe in":"Breathe out";
    guide.Text=prompts[step/10%prompts.Length];
   }
   if(!animate)return;
   scale.ScaleX=scale.ScaleY=.73+.27*BreathSize(seconds);
   cat.t=seconds;bunny.t=seconds+.55;pip.t=seconds+1.25;
   cat.InvalidateVisual();bunny.InvalidateVisual();if(a.showPip)pip.InvalidateVisual();
  };
  frame(0);return sky;
 }
}
}
