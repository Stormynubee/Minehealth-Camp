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
 // Durations are in seconds. Smoothly enter a pose, hold it, then ease out.
 static double Ease(double u){u=Fit(u,0,1);return u*u*(3-2*u);}
 static double PoseWeight(double t,double start,double peak,double release,double end){
  return Ease((t-start)/(peak-start))*(1-Ease((t-release)/(end-release)));
 }
 sealed class Kitten {
  public double x,y,vx,vy,step,pat,huff,land,age,pace,rest;
  public double facing=1;
  public int face=1;
  public const double Stride=26,Landing=.38;
  public bool Reacting {get{return pat+huff>0;}}
  public void Tap(){
   if(pat>2.35||huff>0){huff=2.35;pat=0;vy=198;}
   else{pat=3;vy=145;}
  }
  public void Relax(bool nap,double dt){
   rest=Fit(rest+dt*(nap&&!Reacting&&y==0?.92:-1.5),0,1);
  }
  public void Look(int side){
   if(side!=0)face=side;
  }
  public void Move(double dt,double target,double speed,double width,double height,double unit){
   age+=dt;
   pat=Math.Max(0,pat-dt);huff=Math.Max(0,huff-dt);land=Math.Max(0,land-dt);
   double dx=Fit(target,0,width)-x;
   double accel=speed>90?490:210;
   // Plant the feet and turn through the front view before striding away.
   if(speed>0&&Math.Abs(dx)>1)Look(Math.Sign(dx));
   facing+=Fit(face-facing,-dt*4,dt*4);
   double want=Math.Sign(dx)*Math.Min(speed,Math.Sqrt(2*accel*Math.Abs(dx)));
   if(facing*face<.6)want=0;
   if(Reacting||speed==0)vx=0;
   else vx+=Fit(want-vx,-accel*dt,accel*dt);
   double old=x;
   if(Math.Abs(dx)<=Math.Abs(vx*dt)&&vx*dx>=0){x+=dx;vx=0;}
   else x=Fit(x+vx*dt,0,width);
   double pixels=Math.Abs(x-old)/unit;
   if(y==0&&vy<=0)step=(step+pixels/(Stride+12*Fit((Math.Abs(vx)-65)/85,0,1)))%1;
   pace+=Fit(Math.Min(1,Math.Abs(vx)/54)-pace,-dt*4,dt*5);
   if(y>0||vy>0){
    y+=vy*dt-405*dt*dt;vy-=810*dt;
    if(y>=height){y=height;vy=Math.Min(0,vy);}
    if(y<=0){y=vy=0;land=Landing;}
   }
  }
 }
 enum Game{Stroll,Stalk,Leap,Nap,Meet,Spar,Truce,Chase,Catch}
 sealed class Yard {
  public readonly Kitten cat=new Kitten();
  public Kitten pal=new Kitten{step=.32,age=1.4};
  public bool friend;
  public Game game;
  public double elapsed,goal,ball,ballHeight,velocity,rise,spin;
  public const double Watch=2.65,Sleep=12,Wake=9.2;
  public const double WalkSpeed=59;
  int turn,heading;
  double origin;
  public int side=1;
  public bool Watching {get{return game==Game.Stalk||game==Game.Leap;}}
  public bool Quiet {get{return game==Game.Nap&&elapsed>2.5&&elapsed<Wake-.5
     &&cat.y+pal.y==0&&!cat.Reacting&&!pal.Reacting;}}
  public void Start(Game next,double width){
   game=next;elapsed=0;
   if(next==Game.Stroll||next==Game.Meet||next==Game.Chase||next==Game.Stalk){
    side=pal.x<cat.x?-1:1;
    if(heading==0)heading=cat.x>width*.5?-1:1;
    double left=friend?Math.Min(cat.x,pal.x):cat.x;
    double right=friend?Math.Max(cat.x,pal.x):cat.x;
    if(left<150||right>width-150)heading=left<width-right?1:-1;
    goal=Fit(cat.x+heading*(next==Game.Stroll?320+turn%3*45:106),0,width);
    origin=heading>0?right:left;
   }
   if(next==Game.Chase){
    ball=cat.x;spin=0;ballHeight=24;rise=295;velocity=cat.x>width*.5?-256:256;
   }
  }
  // One butterfly for both cats. Its path stays in desktop coordinates
  // while the cats leave the ground, and its wings keep time across takeoff.
  public double Flight {get{return game==Game.Leap?Watch+elapsed:elapsed;}}
  public double FlyX(double size){
   double t=Flight;
   return origin+size/2+heading*(size*(.44+.28*(1-Ease(t/1.6)))+9*Math.Sin(t*2.2)+143*Ease((t-2.25)/1.55));
  }
  public double FlyY(double size){
   double t=Flight;
   return 26+size*.78+36*(1-Ease(t/1.6))+9*Math.Sin(t*3)+86*Ease((t-2.3)/.75)+55*Ease((t-3.6)/1.3);
  }
  public void Step(double dt,double width,double height,double size,bool watch=false){
   if((watch&&game==Game.Stroll)||cat.Reacting||(friend&&pal.Reacting)){
    // Hold the scene during a pat, but keep breathing and falling.
    cat.Relax(game==Game.Nap&&elapsed<Wake,dt);cat.Move(dt,cat.x,0,width,height,size/76);
    if(friend){pal.Relax(game==Game.Nap&&elapsed<Wake,dt);pal.Move(dt,pal.x,0,width,height,size/76);}
    return;
   }
   elapsed+=dt;
   double gap=friend?Math.Min(size*.96,width):0;
   double x=cat.x,b=pal.x,speed=0;
   double min=side<0?gap:0,max=side>0?width-gap:width;
   double end=Fit(goal,min,max);
   switch(game){
    case Game.Stroll:
     x=end;speed=WalkSpeed;b=x+side*gap;
     if((Math.Abs(x-cat.x)<1&&(!friend||Math.Abs(b-pal.x)<1))||elapsed>10)
      Start(turn%2==0?Game.Stalk:Game.Nap,width);
     break;
    case Game.Stalk:
     cat.Look(heading);pal.Look(heading);
     if(elapsed>=Watch){Start(Game.Leap,width);cat.vy=352;}
     break;
    case Game.Leap:
     if(friend&&elapsed>=.22&&elapsed-dt<.22)pal.vy=311;
     x=end;b=x+side*gap;speed=127;
     if(elapsed>2.4)Start(Game.Nap,width);
     break;
    case Game.Nap:
     if(elapsed>Sleep){
      turn++;
      Start(turn%4==3?Game.Chase:friend&&turn%4==1?Game.Meet:Game.Stroll,width);
     }
     break;
    case Game.Meet:
     double dist=Math.Min(width,size*.73);
     double center=Fit((cat.x+pal.x)/2,dist/2,width-dist/2);
     x=center-side*dist/2;b=center+side*dist/2;speed=108;
     if(Math.Abs(cat.x-x)+Math.Abs(pal.x-b)<2&&cat.y+pal.y<1)Start(Game.Spar,width);
     break;
    case Game.Spar:
     cat.Look(side);pal.Look(-side);
     if(elapsed>=5.5)Start(Game.Truce,width);
     break;
    case Game.Truce:
     if(elapsed>4.6)Start(Game.Stroll,width);
     break;
    case Game.Chase:
     // Let the yarn lose speed with each bounce. Only the ball rotates.
     spin=(spin+velocity*dt*1.85)%360;
     ball+=velocity*dt;rise-=760*dt;ballHeight+=rise*dt;
     if(ball<min||ball>max){velocity=(ball<min?1:-1)*Math.Abs(velocity)*.65;ball=Fit(ball,min,max);}
     if(ballHeight<=0){ballHeight=0;rise=rise< -75?-rise*.52:0;velocity*=Math.Pow(.88,dt*30);}
     ballHeight=Math.Min(height,ballHeight);
     if(elapsed>.48){x=ball;b=ball+side*gap;speed=148;}
     if((elapsed>1.2&&Math.Abs(cat.x-ball)<size*.25&&ballHeight<2&&Math.Abs(velocity)<25)||elapsed>10){
      Start(Game.Catch,width);
     }
     break;
    case Game.Catch:
     ball+=(cat.x+cat.face*size*.28-ball)*Math.Min(1,dt*7);
     ballHeight=Math.Max(0,ballHeight-dt*100);
     if(elapsed>2.25)Start(Game.Nap,width);
     break;
   }
   bool resting=game==Game.Nap&&elapsed>.85&&elapsed<Wake;
   cat.Relax(resting,dt);pal.Relax(resting&&elapsed>1.3,dt);
   // A trailing cat waits for the other to finish turning after a truce
   // or a rebound. Never squeeze them together while the leader pivots.
   if(friend&&speed>0&&game!=Game.Meet){
    double room=Math.Min(gap*.86,Math.Abs(pal.x-cat.x));
    if(side>0){x=Math.Min(x,pal.x-room);b=Math.Max(b,cat.x+room);}
    else{x=Math.Max(x,pal.x+room);b=Math.Min(b,cat.x-room);}
   }
   cat.Move(dt,x,speed,width,height,size/76);
   if(friend)pal.Move(dt,b,speed,width,height,size/76);
  }
 }

 Yard yard=new Yard();
 Window friendWindow,toy;
 Player lead,friendArt;
 Image toyArt;
 ImageSource yarn;
 ImageSource[] wings;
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
   yard.pal.y=Math.Min(110,Floor);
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
  playClock.Interval=TimeSpan.FromMilliseconds(yard.Quiet?110:22);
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
    var scene=new Grid();scene.Children.Add(friendArt);scene.Children.Add(pipUpdate=UpdateMark());
    friendWindow.Content=scene;
    TrackStar(friendWindow);
    BindDrag(friendWindow,true,null);
    friendWindow.MouseRightButtonUp+=delegate{Menu(true);};
   }
   friendWindow.Width=mini.Width;friendWindow.Height=mini.Height;friendWindow.Topmost=a.onTop;
   friendArt.Height=lead.ActualHeight>0?lead.ActualHeight:mini.Height-26;friendArt.VerticalAlignment=VerticalAlignment.Top;
   PaintPet(friendArt,yard.pal,friendWindow,(a.coat+2)%5);
   if(!friendWindow.IsVisible)friendWindow.Show();
  }else if(friendWindow!=null&&friendWindow.IsVisible)friendWindow.Hide();
  if(yard.Watching||yard.game==Game.Chase||yard.game==Game.Catch){
   if(toy==null){
    toy=Glass(34,34,a.onTop);toy.ShowActivated=false;toy.Cursor=Cursors.Hand;
    yarn=Player.Yarn();wings=Player.Wings();
    toyArt=Pic(yarn,30,30);
    toyArt.RenderTransformOrigin=new Point(.5,.5);toyArt.RenderTransform=yarnSpin;
    toy.Content=toyArt;
    toy.MouseLeftButtonUp+=delegate{BeginPlay(yard.Watching?Game.Stalk:Game.Chase);};
   }
   toy.Topmost=a.onTop;
   double x,y,opacity;
   if(yard.Watching){
    toy.Title="Miso • Butterfly";
    double t=yard.Flight;
    toyArt.Source=wings[(int)Math.Round(1.5+1.5*Math.Cos(t*11))];
    yarnSpin.Angle=0;
    x=yard.FlyX(mini.Width);y=yard.FlyY(mini.Width);
    opacity=PoseWeight(t,0,.55,Yard.Watch+1.4,Yard.Watch+2.4);
   }else{
    toy.Title="Miso • Yarn";toyArt.Source=yarn;yarnSpin.Angle=yard.spin;
    x=yard.ball+mini.Width/2;y=41+yard.ballHeight;
    opacity=yard.game==Game.Catch?1-Ease((yard.elapsed-1.75)/.5):1;
   }
   toy.Opacity=forestTest?0:opacity;
   Place(toy,Bounds().Left+x-17,Bounds().Bottom-y-17);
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
