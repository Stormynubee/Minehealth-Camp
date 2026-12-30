using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Media;

namespace Miso {
public partial class Cat {
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
 const int GWL_EXSTYLE=-20,WS_EX_TRANSPARENT=0x20,WS_EX_TOOLWINDOW=0x80,WS_EX_NOACTIVATE=0x08000000;
 static SoundPlayer meowPlayer;
 static MemoryStream meowStream;
 Window meowMoon;
 DispatcherTimer meowTrack;
 TranslateTransform meowBob;
 long meowMoonUntil;
 public static Canvas MoonIcon(int cell=3){
  int cols=22,rows=18;
  var canvas=new Canvas{Width=cols*cell,Height=rows*cell,SnapsToDevicePixels=true};
  for(int y=0;y<rows;y++){
   for(int x=0;x<cols;x++){
    double cx=x-7.0,cy=y-9.0;
    bool outer=cx*cx+cy*cy<=6.35*6.35;
    double ix=x-10.0,iy=y-7.7;
    bool cut=ix*ix+iy*iy<=5.55*5.55;
    bool filled=outer&&!cut;
    if(!filled)continue;
    bool edge=false;
    for(int dy=-1;dy<=1&&!edge;dy++)for(int dx=-1;dx<=1;dx++){
     if(dx==0&&dy==0)continue;
     int nx=x+dx,ny=y+dy;
     double ox=nx-7.0,oy=ny-9.0;
     bool o=ox*ox+oy*oy<=6.35*6.35;
     double dx2=nx-10.0,dy2=ny-7.7;
     bool c=dx2*dx2+dy2*dy2<=5.55*5.55;
     if(!(o&&!c)){edge=true;break;}
    }
    string color;
    if(edge)color=Ink;
    else{
     double cutDist=Math.Sqrt(ix*ix+iy*iy)-5.55;
     color=cutDist<1.15&&y<10?"#FFF3BF":x+y>21?"#EFA354":Gold;
    }
    var r=new Rectangle{Width=cell,Height=cell,Fill=C(color)};
    Canvas.SetLeft(r,x*cell);Canvas.SetTop(r,y*cell);canvas.Children.Add(r);
   }
  }
  int[][] stars={new[]{17,3,1},new[]{18,4,0},new[]{16,4,0},new[]{17,5,0},new[]{19,10,1},new[]{18,11,0},new[]{20,11,0},new[]{19,12,0},new[]{15,15,0}};
  foreach(var s in stars){
   var r=new Rectangle{Width=cell,Height=cell,Fill=C(s[2]==1?"#FFF3BF":Gold)};
   Canvas.SetLeft(r,s[0]*cell);Canvas.SetTop(r,s[1]*cell);canvas.Children.Add(r);
  }
  canvas.Effect=new DropShadowEffect{BlurRadius=9,Opacity=.34,ShadowDepth=2,Color=Color.FromRgb(38,22,44)};
  return canvas;
 }
 void PlayMeowSound(string id){
  if(forestTest||ChatLockActive)return;
  try{
   int pick=1;
   if(!String.IsNullOrEmpty(id)){
    int sum=0;foreach(char c in id)sum+=c;
    pick=((sum & 1)==0) ? 1 : 2;
   }
   if(meowPlayer!=null)meowPlayer.Dispose();if(meowStream!=null)meowStream.Dispose();
   meowStream=new MemoryStream(Store.Bytes("meow"+pick));
   meowPlayer=new SoundPlayer(meowStream);
   meowPlayer.Play();
  }catch{}
 }
 static void ClickThrough(Window w){
  try{
   var h=new WindowInteropHelper(w).Handle;
   int style=GetWindowLong(h,GWL_EXSTYLE);
   SetWindowLong(h,GWL_EXSTYLE,style|WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE);
  }catch{}
 }
 Window star;
 static Grid StarIcon(bool pulse){
  var host=new Grid{Width=52,Height=52,IsHitTestVisible=false};
  var glow=new Ellipse{Fill=new RadialGradientBrush(Color.FromArgb(245,255,224,106),Color.FromArgb(0,255,174,62))};
  host.Children.Add(glow);
  if(pulse)glow.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.56,1,TimeSpan.FromSeconds(1.6)){
   AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
  string[] pixels={
   "......#......",
   ".....#w#.....",
   ".....#y#.....",
   "....#wyg#....",
   ".###wwyyg###.",
   "#wwwwyyggggg#",
   ".#yyygggggo#.",
   "..#ygggggo#..",
   "...#ggggo#...",
   "..#ygggggo#..",
   "..#gg###go#..",
   "..#o#...#o#..",
   "..##.....##.."
  };
  var art=new Canvas{Width=26,Height=26,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  RenderOptions.SetEdgeMode(art,EdgeMode.Aliased);
  for(int y=0;y<pixels.Length;y++)for(int x=0;x<pixels[y].Length;x++){
   char p=pixels[y][x];if(p=='.')continue;
   var r=new Rectangle{Width=2,Height=2,Fill=C(p=='#'?Ink:p=='w'?"#FFFDE7":p=='y'?"#FFF394":p=='g'?Gold:"#EE9142")};
   Canvas.SetLeft(r,2*x);Canvas.SetTop(r,2*y);art.Children.Add(r);
  }
  host.Children.Add(art);
  return host;
 }
 void TrackStar(Window cat){
  cat.IsVisibleChanged+=delegate{RefreshStar();};
  cat.LocationChanged+=delegate{if(a.starLit&&cat==MeowTarget())RefreshStar();};
  cat.SizeChanged+=delegate{if(a.starLit&&cat==MeowTarget())RefreshStar();};
 }
 void RefreshStar(){
  if(exiting)return;
  var target=MeowTarget();
  if(ChatLockActive||!a.starLit||target==null||!target.IsVisible){
   if(star!=null&&star.IsVisible){star.Hide();star.Content=null;}
   return;
  }
  if(star==null){
   star=Glass(52,52,a.onTop);star.ShowActivated=false;
   if(forestTest)star.Opacity=0;
   star.SourceInitialized+=delegate{ClickThrough(star);};
  }
  if(star.Topmost!=a.onTop)star.Topmost=a.onTop;
  double x=target.Left+target.Width/2;
  if(meowMoon!=null&&meowMoon.IsVisible)x+=x+78<=Bounds().Right?52:-52;
  Place(star,x-star.Width/2,target.Top-34);
  if(!star.IsVisible){
   star.Content=StarIcon(!forestTest&&SystemParameters.ClientAreaAnimation);
   star.Show();
  }
 }
 Window MeowTarget(){
  if(friendWindow!=null&&friendWindow.IsVisible)return friendWindow;
  return mini;
 }
 void PlaceMeowMoon(){
  if(meowMoon==null)return;
  Window target=MeowTarget();
  if(target==null)return;
  Place(meowMoon,target.Left+target.Width/2-meowMoon.Width/2,target.Top-meowMoon.Height+Math.Min(12,target.Height*.14));
 }
 void ShowMeowMoon(){
  if(exiting||ChatLockActive)return;
  if(meowMoon==null){
   meowMoon=Glass(108,94,true);meowMoon.ShowActivated=false;meowMoon.Title="Miso • Meow";meowMoon.ShowInTaskbar=false;meowMoon.WindowStartupLocation=WindowStartupLocation.Manual;
   meowMoon.IsVisibleChanged+=delegate{RefreshStar();};
   var host=new Grid{Width=108,Height=94,Opacity=forestTest?0:1};
   var icon=MoonIcon(4);icon.HorizontalAlignment=HorizontalAlignment.Center;icon.VerticalAlignment=VerticalAlignment.Bottom;icon.Margin=new Thickness(0,0,0,8);
   host.Children.Add(icon);
   meowBob=new TranslateTransform();
   host.RenderTransform=meowBob;
   meowMoon.Content=host;
   meowTrack=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)};
   meowTrack.Tick+=delegate{
    if(meowMoon==null||!meowMoon.IsVisible)return;
    if(Engine.Now()>=meowMoonUntil){meowTrack.Stop();meowMoon.Hide();return;}
    PlaceMeowMoon();
   };
  }
  PlaceMeowMoon();
  meowMoonUntil=Engine.Now()+4600;
  meowMoon.Show();
  ClickThrough(meowMoon);
  if(SystemParameters.ClientAreaAnimation){
   var fade=new DoubleAnimationUsingKeyFrames();
   fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
   fade.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(260)),new QuadraticEase{EasingMode=EasingMode.EaseOut}));
   fade.KeyFrames.Add(new LinearDoubleKeyFrame(1,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3950))));
   fade.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(4500)),new QuadraticEase{EasingMode=EasingMode.EaseIn}));
   fade.FillBehavior=FillBehavior.Stop;
   meowMoon.BeginAnimation(UIElement.OpacityProperty,fade);
   var bob=new DoubleAnimationUsingKeyFrames();
   bob.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
   bob.KeyFrames.Add(new EasingDoubleKeyFrame(-6,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)),new SineEase{EasingMode=EasingMode.EaseOut}));
   bob.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1300)),new SineEase{EasingMode=EasingMode.EaseInOut}));
   bob.KeyFrames.Add(new EasingDoubleKeyFrame(-5,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2400)),new SineEase{EasingMode=EasingMode.EaseInOut}));
   bob.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3500)),new SineEase{EasingMode=EasingMode.EaseInOut}));
   bob.FillBehavior=FillBehavior.Stop;
   meowBob.BeginAnimation(TranslateTransform.YProperty,bob);
  }else meowMoon.Opacity=1;
  meowTrack.Start();
 }
 void SilenceChatAlerts(){
  if(meowTrack!=null)meowTrack.Stop();
  if(meowMoon!=null&&meowMoon.IsVisible)meowMoon.Hide();
  try{if(meowPlayer!=null)meowPlayer.Stop();}catch{}
 }
 void ReceiveMeow(string id,int coat){
  if(ChatLockActive){QueueChatBreakMeow(id,coat);return;}
  PlayMeowSound(id);
  if(!forestTest)Play(4);
  ShowMeowMoon();
 }
 public static UIElement MoonForTest(){return MoonIcon(3);}
}
}
