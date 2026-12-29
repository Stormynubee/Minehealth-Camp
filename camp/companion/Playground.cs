using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;

namespace Miso {
public partial class Cat {
 // Coordinates in work-area DIPs. The stride is measured in sprite pixels.
 sealed class Kitten {
  public double x,y,vx,vy,step,pat,huff,land,roll,age,pace,rest;
  public double facing=1;
  public int face=1;
  public const double Stride=26;
  public void Tap(){
   if(pat>1.15||huff>0){huff=1.65;pat=0;vy=305;}
   else{pat=1.8;vy=215;}
  }
  public void Relax(bool nap,double dt){
   rest=Fit(rest+dt*(nap&&pat+huff==0&&y==0?1.7:-3.2),0,1);
  }
  public void Look(int side){
   if(side!=0)face=side;
  }
  public void Move(double dt,double target,double speed,double width,double height,double unit){
   age+=dt;
   pat=Math.Max(0,pat-dt);huff=Math.Max(0,huff-dt);land=Math.Max(0,land-dt);
   roll=Math.Max(0,roll-dt);
   double dx=Fit(target,0,width)-x;
   // Start softly, brake before the target and pass through zero on reversals.
   double accel=speed>100?1700:460;
   double want=Math.Sign(dx)*Math.Min(speed,Math.Sqrt(2*accel*Math.Abs(dx)));
   if(pat+huff+roll>0||speed==0)vx=0;
   else vx+=Fit(want-vx,-accel*dt,accel*dt);
   double old=x;
   if(Math.Abs(dx)<=Math.Abs(vx*dt)&&vx*dx>=0){x+=dx;vx=0;}
   else x=Fit(x+vx*dt,0,width);
   if(Math.Abs(vx)>5)Look(Math.Sign(vx));
   // Turn through a forward-looking pose before swapping the silhouette.
   facing+=Fit(face-facing,-dt*8,dt*8);
   double pixels=Math.Abs(x-old)/unit;
   // Lengthen the stride for a sprint instead of rapidly cycling tiny steps.
   if(y==0&&vy<=0)step=(step+pixels/(Stride+18*Fit((Math.Abs(vx)-100)/150,0,1)))%1;
   pace+=Fit(Math.Min(1,Math.Abs(vx)/65)-pace,-dt*6,dt*8);
   if(y>0||vy>0){
    vy-=1280*dt;y+=vy*dt;
    if(y>=height){y=height;vy=Math.Min(0,vy);}
    if(y<=0){
     y=0;land=.23;
     vy=vy< -350?-vy*.26:0;
    }
   }
  }
 }
 enum Game{Stroll,Stalk,Leap,Nap,Meet,Spar,Truce,Chase}
 sealed class Yard {
  public readonly Kitten cat=new Kitten();
  public Kitten pal=new Kitten{step=.32,age=1.4};
  public bool friend;
  public Game game;
  public double elapsed,goal,ball,ballHeight,velocity,rise,spin;
  int turn,heading;
  public int side=1;
  public void Start(Game next,double width){
   game=next;elapsed=0;
   if(next==Game.Stroll||next==Game.Meet||next==Game.Chase)side=pal.x<cat.x?-1:1;
   if(heading==0)heading=cat.x>width*.5?-1:1;
   double left=friend?Math.Min(cat.x,pal.x):cat.x;
   double right=friend?Math.Max(cat.x,pal.x):cat.x;
   if(left<120||right>width-120)heading=left<width-right?1:-1;
   goal=Fit(cat.x+heading*(next==Game.Stroll?320+turn%3*45:210),0,width);
   if(next==Game.Chase){
    ball=cat.x;spin=0;ballHeight=24;rise=440;velocity=cat.x>width*.5?-490:490;
   }
  }
  public void Step(double dt,double width,double height,double size,bool watch=false){
   if(watch&&game==Game.Stroll){
    // Let the pointer catch up. Idle movement continues during the pause.
    cat.Move(dt,cat.x,0,width,height,size/76);
    if(friend)pal.Move(dt,pal.x,0,width,height,size/76);
    return;
   }
   elapsed+=dt;
   double gap=friend?Math.Min(size*.96,width):0;
   // Reserve space on Pip's side, even when the pair reach a screen edge.
   double x=cat.x,b=pal.x,speed=0;
   double end=Fit(goal,side<0?gap:0,side>0?width-gap:width);
   switch(game){
    case Game.Stroll:
     x=end;speed=83;b=x+side*gap;
     if((Math.Abs(x-cat.x)<1&&(!friend||Math.Abs(b-pal.x)<1))||elapsed>6)Start(Game.Stalk,width);
     break;
    case Game.Stalk:
     cat.Look(heading);pal.Look(heading);
     if(elapsed>.95){Start(Game.Leap,width);cat.vy=455;if(friend)pal.vy=370;}
     break;
    case Game.Leap:
     x=end;b=x+side*gap;speed=250;
     if(elapsed>.82)Start(Game.Nap,width);
     break;
    case Game.Nap:
     if(elapsed>6){
      turn++;
      Start(friend&&turn%2==1?Game.Meet:turn%3==0?Game.Chase:Game.Stroll,width);
     }
     break;
    case Game.Meet:
     double dist=Math.Min(width,size*.69);
     double center=Fit((cat.x+pal.x)/2,dist/2,width-dist/2);
     x=center-side*dist/2;b=center+side*dist/2;speed=248;
     if(Math.Abs(cat.x-x)+Math.Abs(pal.x-b)<2&&cat.y+pal.y<1)Start(Game.Spar,width);
     break;
    case Game.Spar:
     cat.Look(side);pal.Look(-side);
     if(elapsed>=2.1){pal.roll=.68;pal.vy=275;Start(Game.Truce,width);}
     break;
    case Game.Truce:
     if(elapsed>3.4)Start(Game.Stroll,width);
     break;
    case Game.Chase:
     // Keep the yarn within Miso's reach without sending Pip through Miso.
     double limit=side>0?width-gap:width,min=side<0?gap:0;
     spin=(spin+velocity*dt*3.4)%360;
     ball+=velocity*dt;rise-=1160*dt;ballHeight+=rise*dt;
     if(ball<min||ball>limit){velocity=(ball<min?1:-1)*Math.Abs(velocity)*.74;ball=Fit(ball,min,limit);}
     if(ballHeight<=0){ballHeight=0;rise=rise< -90?-rise*.56:0;velocity*=Math.Pow(.82,dt*30);}
     ballHeight=Math.Min(height,ballHeight);
     x=ball;b=ball+side*gap;speed=290;
     if(elapsed>.32&&Math.Abs(cat.x-ball)<75&&cat.y==0&&ballHeight>30)cat.vy=340;
     if((elapsed>.55&&Math.Abs(cat.x-ball)<14&&ballHeight<25)||elapsed>5){
      cat.roll=.68;cat.vy=230;Start(Game.Nap,width);
     }
     break;
   }
   bool resting=game==Game.Nap&&elapsed>.68&&elapsed<5.6;
   cat.Relax(resting,dt);pal.Relax(resting,dt);
   cat.Move(dt,x,speed,width,height,size/76);
   if(friend)pal.Move(dt,b,speed,width,height,size/76);
  }
 }

 Yard yard=new Yard();
 Window friendWindow,toy;
 Player lead,friendArt;
 readonly RotateTransform yarnSpin=new RotateTransform();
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
   yard.cat.facing=yard.cat.face=yard.cat.x>Range/2?-1:1;
   yard.cat.y=Math.Max(0,Bounds().Bottom-mini.Height-mini.Top);
   playing=true;
   miniPet.Visibility=Visibility.Hidden;lead.Visibility=Visibility.Visible;
  }
  if(a.buddy&&!yard.friend){
   yard.pal.x=Fit(yard.cat.x+(yard.cat.x>Range/2?-230:230),0,Range);
   yard.pal.facing=yard.pal.face=yard.cat.face;
   yard.pal.y=Math.Min(320,Floor);
  }
  yard.friend=a.buddy;
  if(!a.buddy)yard.pal=new Kitten{step=.32,age=1.4};
  yard.Start(game,Range);
  if(playClock==null){
   playClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(22)};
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
  playClock.Interval=TimeSpan.FromMilliseconds(yard.game==Game.Nap&&yard.elapsed>1.3&&yard.elapsed<5.5&&yard.cat.y+yard.pal.y==0&&yard.cat.pat+yard.pal.pat+yard.cat.huff+yard.pal.huff==0?110:22);
  // Give the pointer a moment to catch a moving cat, without freezing a new
  // game or leaving a hidden friend waiting for the mouse to move.
  bool hover=mini.IsMouseOver||(friendWindow!=null&&friendWindow.IsMouseOver);
  hoverTime=hover?hoverTime+dt:0;
  bool watch=hover&&hoverTime<1.2&&yard.elapsed>0&&yard.game==Game.Stroll&&yard.cat.y==0&&yard.pal.y==0
     &&yard.cat.pat+yard.cat.huff+yard.pal.pat+yard.pal.huff==0;
  yard.Step(dt,Range,Floor,mini.Width,watch);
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
   friendArt.Height=lead.ActualHeight>0?lead.ActualHeight:mini.Height-26;friendArt.VerticalAlignment=VerticalAlignment.Top;
   PaintPet(friendArt,yard.pal,friendWindow,(a.coat+2)%5);
   if(!friendWindow.IsVisible)friendWindow.Show();
  }else if(friendWindow!=null&&friendWindow.IsVisible)friendWindow.Hide();
  if(yard.game==Game.Chase){
   if(toy==null){
    toy=Glass(34,34,a.onTop);toy.Title="Miso • Yarn";toy.ShowActivated=false;if(forestTest)toy.Opacity=0;toy.Cursor=Cursors.Hand;
    var ball=Pic(Player.Yarn(),30,30);
    ball.RenderTransformOrigin=new Point(.5,.5);ball.RenderTransform=yarnSpin;
    toy.Content=ball;
    toy.MouseLeftButtonUp+=delegate{BeginPlay(Game.Chase);};
   }
   toy.Topmost=a.onTop;yarnSpin.Angle=yard.spin;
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
   if(playing&&!tag){
    (pip?yard.pal:yard.cat).Tap();
    playClock.Interval=TimeSpan.FromMilliseconds(22);
    return;
   }
   if(panel!=null&&panel.IsVisible)Hide();else Open(0);
  };
  w.LostMouseCapture+=delegate{clicked=false;};
 }
 void Drop(Window w,bool pip){
  if(playing){
   var k=pip?yard.pal:yard.cat;
   k.x=w.Left-Bounds().Left;k.y=Bounds().Bottom-w.Height-w.Top;
   k.vy=k.vx=k.pace=0;yard.Start(Game.Nap,Range);
  }else if(!pip){a.left=mini.Left;a.top=mini.Top;Save();}
 }
}
}
