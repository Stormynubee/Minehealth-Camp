using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;

namespace Miso {
public partial class Cat {
 // Coordinates in work-area DIPs. Height is measured up from the floor.
 sealed class Kitten {
  public double x,y,vy,step,pat,huff,land,roll;
  public int face=1;
  public bool walking;
  public void Tap(){
   if(pat>1.15||huff>0){huff=1.65;pat=0;vy=305;}
   else{pat=1.8;vy=215;}
  }
  public void Move(double dt,double target,double speed,double width,double height){
   pat=Math.Max(0,pat-dt);huff=Math.Max(0,huff-dt);land=Math.Max(0,land-dt);roll=Math.Max(0,roll-dt);
   double dx=target-x;
   walking=Math.Abs(dx)>1&&speed>0&&pat+huff+roll==0;
   if(walking){
    face=Math.Sign(dx);
    double travel=Math.Min(Math.Abs(dx),dt*speed);
    x+=travel*face;step+=travel*.063;
   }
   x=Fit(x,0,width);
   if(y>0||vy>0){
    vy-=1280*dt;y+=vy*dt;
    if(y>=height){y=height;vy=Math.Min(0,vy);}
    if(y<=0){
     y=0;land=.18;
     vy=vy< -350?-vy*.31:0;
    }
   }
  }
 }
 enum Game{Stroll,Stalk,Leap,Nap,Meet,Spar,Truce,Chase}
 sealed class Yard {
  public readonly Kitten cat=new Kitten();
  public Kitten pal=new Kitten();
  public bool friend;
  public Game game;
  public double elapsed,goal,ball,ballHeight,velocity,rise;
  int turn,heading;
  public void Start(Game next,double width){
   game=next;elapsed=0;
   if(heading==0)heading=cat.x>width*.5?-1:1;
   if(cat.x<100)heading=1;
   else if(cat.x>width-100)heading=-1;
   goal=Fit(cat.x+heading*(next==Game.Stroll?320+turn%3*45:210),0,width);
   if(next==Game.Chase){
    ball=cat.x;ballHeight=24;rise=470;velocity=cat.x>width*.5?-540:540;
   }
  }
  public void Step(double dt,double width,double height,double size){
   elapsed+=dt;
   double dist=size*.55;
   double x=cat.x,b=pal.x,speed=0;
   switch(game){
    case Game.Stroll:
     x=goal;speed=92;
     b=goal+(goal>cat.x?-size:size);
     if(Math.Abs(x-cat.x)<2||elapsed>5)Start(Game.Stalk,width);
     break;
    case Game.Stalk:
     cat.face=goal>cat.x?1:-1;
     if(elapsed>.95){Start(Game.Leap,width);cat.vy=475;if(friend)pal.vy=345;}
     break;
    case Game.Leap:
     x=goal;speed=275;
     if(elapsed>.75)Start(Game.Nap,width);
     break;
    case Game.Nap:
     if(elapsed>6){
      turn++;
      Start(friend&&turn%2==1?Game.Meet:turn%3==0?Game.Chase:Game.Stroll,width);
     }
     break;
    case Game.Meet:
     dist=Math.Min(width,dist);
     double center=Fit((cat.x+pal.x)/2,dist/2,width-dist/2);
     x=center-dist/2;b=center+dist/2;speed=280;
     if(Math.Abs(cat.x-x)+Math.Abs(pal.x-b)<3&&cat.y+pal.y<1)Start(Game.Spar,width);
     break;
    case Game.Spar:
     cat.face=1;pal.face=-1;
     if(elapsed>=2.1){pal.roll=.62;pal.vy=275;Start(Game.Truce,width);}
     break;
    case Game.Truce:
     if(elapsed>3.4)Start(Game.Stroll,width);
     break;
    case Game.Chase:
     ball+=velocity*dt;rise-=1160*dt;ballHeight+=rise*dt;
     if(ball<0||ball>width){velocity*=-.74;ball=Fit(ball,0,width);}
     if(ballHeight<=0){ballHeight=0;rise=rise< -90?-rise*.56:0;velocity*=.82;}
     ballHeight=Math.Min(height,ballHeight);
     x=ball;b=ball+(pal.x>ball?dist:-dist);speed=320;
     if(elapsed>.32&&Math.Abs(cat.x-ball)<75&&cat.y==0&&ballHeight>30)cat.vy=340;
     if((elapsed>.55&&Math.Abs(cat.x-ball)<14&&ballHeight<25)||elapsed>5){
      cat.roll=.68;cat.vy=230;Start(Game.Nap,width);
     }
     break;
   }
   cat.Move(dt,x,speed,width,height);
   if(friend)pal.Move(dt,Fit(b,0,width),speed,width,height);
  }
 }

 // Draw the original coat with a separate stride, raised paws and expression.
 sealed class Player:FrameworkElement {
  public Kitten pet;
  public Game game;
  public int coat;
  public double t;
  public bool second;
  public Player(){
   ClipToBounds=true;
   RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
   RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
  }
  static void Block(DrawingContext d,double x,double y,double w,double h,string color){
   d.DrawRectangle(C(color),null,new Rect(Math.Round(x),Math.Round(y),w,h));
  }
  static void Paw(DrawingContext d,double x,double y){
   Block(d,x-1,y-1,9,6,Ink);Block(d,x,y-2,7,8,Ink);
   Block(d,x,y,7,4,Paper);Block(d,x+1,y-1,5,6,Paper);Block(d,x+2,y+1,3,2,"#F59093");
  }
  static void Spark(DrawingContext d,double x,double y,string c){
   Block(d,x-1,y-4,2,8,Ink);Block(d,x-4,y-1,8,2,Ink);
   Block(d,x,y-3,1,6,c);Block(d,x-3,y,6,1,c);
  }
  protected override void OnRender(DrawingContext d){
   if(pet==null)return;
   var k=pet;
   bool mad=k.huff>0,happy=k.pat>0||game==Game.Truce;
   bool fight=game==Game.Spar&&!mad&&!happy;
   bool sleep=game==Game.Nap&&t>1.15&&!mad&&!happy;
   bool run=k.walking&&!mad&&!happy;
   int pose=mad?0:happy?4:sleep?3:game==Game.Stalk?8:0;
   int f=mad?0:(int)(t*8)%12;
   double stride=run?Math.Sin(k.step):0;
   double squash=k.land>0?1-.16*Math.Sin(k.land*Math.PI/.18):game==Game.Stalk?.83:1;
   double swat=fight?Math.Max(0,Math.Sin(t*10+(second?Math.PI:0))):0;
   double hop=run?Math.Abs(stride)*2:0;
   d.PushTransform(new ScaleTransform(ActualWidth/76,ActualHeight/60));
   if(k.face<0)d.PushTransform(new ScaleTransform(-1,1,38,30));
   d.PushTransform(new TranslateTransform(mad?Math.Sin(t*41)*1.6:swat*4,-hop));
   d.PushTransform(new ScaleTransform(1+(1-squash)*.45,squash,38,54));
   if(k.roll>0)d.PushTransform(new RotateTransform(360*k.roll/.68,38,30));
   if(run){
    // The tail trails the motion. The hind feet plant before the front pair.
    d.PushTransform(new ScaleTransform(-1,1,38,30));
    d.DrawImage(Frame(coat,7,f),new Rect(-1,1,76,55));
    d.Pop();
   }else d.DrawImage(Frame(coat,pose,f),new Rect(0,0,76,60));
   if(run||k.y>0){
    Paw(d,25+stride*5,49+Math.Min(0,stride)*4);
    Paw(d,44-stride*5,49-Math.Max(0,stride)*4);
    if(run&&k.y<1){Block(d,6,52,6,2,Paper);Block(d,3,48,3,2,Blush);}
   }
   if(mad){
    for(int i=0;i<4;i++){
     Block(d,21+i*2,18+i,3,2,Ink);Block(d,46-i*2,18+i,3,2,Ink);
     Block(d,55+i%2*6,6+i/2*6,3,3,"#FF5545");
    }
    Block(d,57,4,2,4,Red);Block(d,60,12,2,5,Red);
    Paw(d,42,39+Math.Sin(t*18)*4);
   }
   if(fight){
    Paw(d,44+swat*12,42-swat*16);
    if(swat>.75){Spark(d,60,21,Gold);Spark(d,56,11,White);}
   }
   if(game==Game.Stalk||game==Game.Leap){
    double y=15+Math.Sin(t*8)*6;
    string wing=second?"#FF96BC":"#76F5ED";
    Block(d,62,y,2,7,Ink);Block(d,58,y-1,4,4,wing);Block(d,64,y-1,4,4,wing);
    Block(d,60,y+4,2,2,Gold);Block(d,64,y+4,2,2,Gold);
   }
   if(k.roll>0)d.Pop();
   d.Pop();d.Pop();if(k.face<0)d.Pop();d.Pop();
  }
 }

 Yard yard=new Yard();
 Window friendWindow,toy;
 Player lead,friendArt;
 DispatcherTimer playClock;
 Stopwatch playback=new Stopwatch();
 bool playing,menuOpen;
 double hoverTime;
 double Range {get{return Math.Max(0,Bounds().Width-mini.Width);}}
 double Floor {get{return Math.Max(0,Bounds().Height-mini.Height);}}
 string PlayBlock(){
  if(!forestTest&&!SystemParameters.ClientAreaAnimation)return "Turn on Windows animation effects to enable play.";
  if(campPlace!="pc")return "Bring Miso back to this PC to play.";
  if(hasLetter)return "Read your partner’s note to resume play.";
  if(a.pausePlayOnFocus){
   var session=Current();
   if((session.phase=="focus"&&session.end>e.time)||e.partnerUntil>e.time)
    return "Turn off Pause play during focus in My cat to play while the timer runs.";
  }
  return null;
 }
 bool CanPlay(){
  return a.roam&&!exiting&&mini.IsVisible&&PlayBlock()==null
   &&(panel==null||!panel.IsVisible||page==2)&&(bubble==null||!bubble.IsVisible);
 }
 void StopPlay(){
  if(playClock!=null)playClock.Stop();
  if(friendWindow!=null&&friendWindow.IsVisible)friendWindow.Hide();
  if(toy!=null&&toy.IsVisible)toy.Hide();
  if(lead!=null)lead.Visibility=Visibility.Collapsed;
  if(miniPet!=null)miniPet.Visibility=Visibility.Visible;
  bool restore=playing&&!clicked;playing=false;
  if(restore)ResizeCat();
 }
 void BeginPlay(Game game){
  if(!CanPlay())return;
  if(!playing){
   yard=new Yard();
   yard.cat.x=mini.Left-Bounds().Left;
   yard.cat.y=Math.Max(0,Bounds().Bottom-mini.Height-mini.Top);
   playing=true;
   miniPet.Visibility=Visibility.Hidden;lead.Visibility=Visibility.Visible;
  }
  if(a.buddy&&!yard.friend){
   yard.pal.x=Fit(yard.cat.x+(yard.cat.x>Range/2?-230:230),0,Range);
   yard.pal.y=Math.Min(320,Floor);
  }
  yard.friend=a.buddy;
  if(!a.buddy)yard.pal=new Kitten();
  yard.Start(game,Range);
  if(playClock==null){
   playClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(33)};
   playClock.Tick+=delegate{Advance();};
  }
  hoverTime=0;playback.Restart();playClock.Start();
 }
 void CheckPlay(){
  if(!CanPlay()){if(playing)StopPlay();return;}
  if(clicked||menuOpen)return;
  if(playing&&yard.friend!=a.buddy)BeginPlay(a.buddy?Game.Meet:Game.Stroll);
  else if(!playing&&actionTo<Engine.Now())BeginPlay(Game.Stroll);
 }
 void PaintPet(Player art,Kitten k,Window w,int coat){
  art.coat=coat;art.pet=k;art.t=yard.elapsed;art.game=yard.game;art.InvalidateVisual();
  Place(w,Bounds().Left+k.x,Bounds().Bottom-w.Height-k.y);
 }
 void Advance(){
  if(!CanPlay()){StopPlay();return;}
  double dt=Math.Min(playClock.Interval.TotalMilliseconds>80?.12:.055,playback.Elapsed.TotalSeconds);playback.Restart();
  if(menuOpen||clicked)return;
  // Resting cats only need the sprite cadence. Wake immediately on a tap.
  playClock.Interval=TimeSpan.FromMilliseconds(yard.game==Game.Nap&&yard.elapsed>1.2&&yard.cat.y+yard.pal.y==0&&yard.cat.pat+yard.pal.pat+yard.cat.huff+yard.pal.huff==0?110:33);
  // Give the pointer a moment to catch a moving cat, without freezing a new
  // game or leaving a hidden friend waiting for the mouse to move.
  bool hover=mini.IsMouseOver||(friendWindow!=null&&friendWindow.IsMouseOver);
  hoverTime=hover?hoverTime+dt:0;
  if(hover&&hoverTime<1.2&&yard.elapsed>0&&yard.game==Game.Stroll&&yard.cat.y==0&&yard.pal.y==0
     &&yard.cat.pat+yard.cat.huff+yard.pal.pat+yard.pal.huff==0)return;
  yard.Step(dt,Range,Floor,mini.Width);
  PaintPet(lead,yard.cat,mini,a.coat);
  if(yard.friend){
   if(friendWindow==null){
    friendWindow=Glass(mini.Width,mini.Height,a.onTop);friendWindow.Title="Pip • Study cat";friendWindow.ShowActivated=false;if(forestTest)friendWindow.Opacity=0;
    friendArt=new Player{second=true,Cursor=Cursors.Hand,ToolTip="Pip · pat me or double-tap to tease"};
    friendWindow.Content=friendArt;
    BindDrag(friendWindow,true,null);
    friendWindow.MouseRightButtonUp+=delegate{Menu();};
   }
   friendWindow.Width=mini.Width;friendWindow.Height=mini.Height;friendWindow.Topmost=a.onTop;
   friendArt.Height=mini.Height-26;friendArt.VerticalAlignment=VerticalAlignment.Top;
   PaintPet(friendArt,yard.pal,friendWindow,(a.coat+2)%5);
   if(!friendWindow.IsVisible)friendWindow.Show();
  }else if(friendWindow!=null&&friendWindow.IsVisible)friendWindow.Hide();
  if(yard.game==Game.Chase){
   if(toy==null){
    toy=Glass(34,34,a.onTop);toy.Title="Miso • Yarn";toy.ShowActivated=false;if(forestTest)toy.Opacity=0;toy.Cursor=Cursors.Hand;
    toy.Content=Box(T("≋",19,White,true,true),"#E95081",0,17,Ink);
    toy.MouseLeftButtonUp+=delegate{BeginPlay(Game.Chase);};
   }
   toy.Topmost=a.onTop;
   Place(toy,Bounds().Left+yard.ball+mini.Width/2-17,Bounds().Bottom-58-yard.ballHeight);
   if(!toy.IsVisible)toy.Show();
  }else if(toy!=null&&toy.IsVisible)toy.Hide();
 }
 void StartGame(Game game,bool buddy){
  var reason=PlayBlock();
  if(reason!=null){Tell(reason);return;}
  a.roam=true;a.buddy=buddy;if(!forestTest)Save();Hide();
  if(bubble!=null)bubble.Hide();
  BeginPlay(game);
 }
 void BindDrag(Window w,bool pip,Border pill){
  bool tag=false;
  w.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs ev){
   tag=pill!=null&&pill.IsMouseOver;
   press=w.PointToScreen(ev.GetPosition(w));initial=new Point(w.Left,w.Top);moving=false;clicked=w.CaptureMouse();
  };
  w.MouseMove+=delegate(object sender,MouseEventArgs ev){
   if(!clicked||!w.IsMouseCaptured||ev.LeftButton!=MouseButtonState.Pressed)return;
   var delta=PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice.Transform(w.PointToScreen(ev.GetPosition(w))-press);
   if(delta.Length>4)moving=true;
   if(moving){Place(w,initial.X+delta.X,initial.Y+delta.Y);if(bubble!=null)bubble.Hide();}
  };
  w.MouseLeftButtonUp+=delegate{
   if(!clicked||!w.IsMouseCaptured)return;
   clicked=false;w.ReleaseMouseCapture();
   if(moving){Drop(w,pip);return;}
   if(hasLetter){Open(7);return;}
   if(playing&&!tag){(pip?yard.pal:yard.cat).Tap();return;}
   if(panel!=null&&panel.IsVisible)Hide();else Open(0);
  };
  w.LostMouseCapture+=delegate{clicked=false;};
 }
 void Drop(Window w,bool pip){
  if(playing){
   var k=pip?yard.pal:yard.cat;
   k.x=w.Left-Bounds().Left;k.y=Bounds().Bottom-w.Height-w.Top;
   k.vy=0;yard.Start(Game.Nap,Range);
  }else if(!pip){a.left=mini.Left;a.top=mini.Top;Save();}
 }
}
}
