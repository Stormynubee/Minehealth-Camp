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
 // Keep the original saved indices for Tiny, Regular and Big cat.
 static double PetScale(int size){return new[]{1.3,2,2.8,1.0}[size];}
 enum Pet {Miso,Pip,Mochi}
 sealed class Kitten {
  public double x,y,vx,vy,step,pat,huff,land,age,pace,rest;
  public double facing=1;
  public int face=1;
  public const double Stride=26,Landing=.56;
  public double grip,pull,hang,fall,impact;
  double climbTime;
  bool released;
  public void ResetClimb(){
   climbTime=grip=pull=hang=0;released=false;
  }
  // Rise in alternating pulls. The paw cycle follows the same clock as
  // the window, so the cat hangs between strokes even on a slow desktop.
  public bool Climb(double dt,double delay,double width,double height,double unit){
   Relax(false,dt);
   if(released){
    hang+=dt;
    Move(dt,x,0,width,height,unit);
    grip=(1-Ease((hang-1.83)/.43))*Ease(y/44);
    fall=Math.Min(fall,1-grip);
    return y==0&&land==0;
   }
   Move(dt,x,0,width,height,unit,false,true);
   climbTime+=dt;
   double t=climbTime-delay;
   grip=Ease(t/.72);
   if(t<.55)return false;
   if(y<height&&hang==0){
    double beat=Math.Min(dt,t-.55)/.52;
    double old=pull;
    pull+=beat;
    double travel=beat-.82*(Math.Sin(2*Math.PI*pull)-Math.Sin(2*Math.PI*old))/(2*Math.PI);
    y=Math.Min(height,y+travel*(36+17*unit));
    if(y<height)return false;
   }
   y=height;hang+=dt;
   if(hang>=1.83){released=true;vy=0;}
   return false;
  }
  public const double SwipeDuration=1.05;
  public double swipe;
  double lastTap;
  int taps;
  public bool Reacting {get{return pat+huff+swipe>0;}}
  public double Hop {get{return pace*(1-Ease(rest))*Math.Pow(Math.Sin(Math.PI*step),2);}}
  public void Tap(bool bunny=false){
   // Count per animal, using real time even if the mouse is held or play pauses.
   TapAt(Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency,bunny);
  }
  public void TapAt(double now,bool bunny=false){
   if(swipe>0)return;
   taps=bunny||now-lastTap>.6?1:taps+1;
   lastTap=now;
   pat=huff=0;
   // Small bobs keep even the Mini sprite under a stationary fingertip.
   if(taps==1)Pat(bunny);
   else if(taps==2){huff=2.35;vy=115;}
   else{swipe=SwipeDuration;taps=0;vy=Math.Min(0,vy);}
  }
  public void Pat(bool bunny=false){
   if(swipe>0)return;
   huff=0;pat=3;vy=bunny?115:95;
  }
  public void Relax(bool nap,double dt,bool pinned=false){
   rest=Fit(rest+dt*(nap&&!Reacting&&(pinned||y==0)?.92:-1.5),0,1);
  }
  public void Look(int side){
   if(side!=0)face=side;
  }
  public void Move(double dt,double target,double speed,double width,double height,double unit,bool hopping=false,bool hold=false){
   age+=dt;swipe=Math.Max(0,swipe-dt);
   pat=Math.Max(0,pat-dt);huff=Math.Max(0,huff-dt);land=Math.Max(0,land-dt);
   double dx=Fit(target,0,width)-x;
   double accel=hopping?640:speed>90?490:210;
   // Plant the feet and turn through the front view before striding away.
   if(speed>0&&Math.Abs(dx)>1)Look(Math.Sign(dx));
   facing+=Fit(face-facing,-dt*4,dt*4);
   double want=Math.Sign(dx)*Math.Min(speed,Math.Sqrt(2*accel*Math.Abs(dx)));
   if(!hopping&&facing*face<.6)want=0;
   if(Reacting||speed==0)vx=0;
   else vx+=Fit(want-vx,-accel*dt,accel*dt);
   double old=x;
   if(Math.Abs(dx)<=Math.Abs(vx*dt)&&vx*dx>=0){x+=dx;vx=0;}
   else x=Fit(x+vx*dt,0,width);
   double pixels=Math.Abs(x-old)/unit;
   if(y==0&&vy<=0)step=(step+pixels/(Stride+12*Fit((Math.Abs(vx)-65)/85,0,1)))%1;
   pace+=Fit(Math.Min(1,Math.Abs(vx)/54)-pace,-dt*4,dt*5);
   if(hold){vy=0;fall=impact=land=0;return;}
   if(y>0||vy>0){
    impact=0;
    // Let the paws come back under the body before impact, even on a
    // tall monitor. Cap the descent so the final pose lasts several frames.
    double next=Math.Max(-690,vy-810*dt);
    y+=(vy+next)*.5*dt;vy=next;
    fall=Ease((-vy-45)/265)*Ease(y/Math.Max(52,-vy*.25));
    if(y>=height){y=height;vy=Math.Min(0,vy);}
    if(y<=0){impact=Ease((-vy-160)/460);y=vy=fall=0;land=Landing;}
   }
  }
 }
 enum Game{Stroll,Stalk,Leap,Nap,Meet,Spar,Truce,Chase,Catch,Climb,Perch,Tricks}
 sealed class Yard {
  public readonly Kitten cat=new Kitten();
  public Kitten pal=new Kitten{step=.32,age=1.4};
  public bool friend;
  public Kitten bunny;
  int bunnySide;
  public Kitten Animal(Pet who){return who==Pet.Mochi?bunny:who==Pet.Pip?pal:cat;}
  double Margin(double width,double size){
   return bunny==null?0:Math.Min(size*.92,width/(friend?2:1));
  }
  double Edge(int direction){
   return !friend?cat.x:direction<0?Math.Min(cat.x,pal.x):Math.Max(cat.x,pal.x);
  }
  public void SeatBunny(double width,double size){
   // Prefer the side chosen by the drop, unless only the other side has room.
   double left=Edge(-1),right=width-Edge(1);
   if(bunny==null||Math.Min(left,right)<Margin(width,size))bunnySide=left>right?-1:1;
   else bunnySide=bunny.x<(Edge(-1)+Edge(1))*.5?-1:1;
  }
  public void InviteBunny(double width,double height,double size){
   SeatBunny(width,size);
   bunny=new Kitten{age=.8,face=-bunnySide,facing=-bunnySide,y=Math.Min(height,75)};
   bunny.x=Fit(Edge(bunnySide)+bunnySide*Margin(width,size),0,width);
  }
  void Follow(double dt,double width,double height,double size,bool hold){
   if(bunny==null)return;
   // Leave a space outside the pair, even as they turn, meet or chase yarn.
   double target=Edge(bunnySide)+bunnySide*Margin(width,size);
   bool nap=game==Game.Nap&&elapsed>1.5&&elapsed<Wake;
   double speed=hold||bunny.Reacting?0:Math.Min(175,Math.Abs(target-bunny.x)*9);
   if(speed<4){speed=0;bunny.Look(-bunnySide);}
   bunny.Relax(nap&&speed==0,dt);
   bunny.Move(dt,target,speed,width,height,size/76,true);
  }
  public Game game;
  public double elapsed,goal,ball,ballHeight,velocity,rise,spin;
  public const double Watch=2.65,Sleep=12,Wake=9.2;
  public const double WalkSpeed=59;
  int turn,heading;
  double origin;
  public int side=1;
  public bool Watching {get{return game==Game.Stalk||game==Game.Leap;}}
  public bool Quiet {get{return game==Game.Nap&&elapsed>2.5&&elapsed<Wake-.5
     &&cat.y+pal.y==0&&!cat.Reacting&&!pal.Reacting
     &&(bunny==null||bunny.y==0&&bunny.rest==1&&!bunny.Reacting);}}
  public void Start(Game next,double width){
   game=next;elapsed=0;
   cat.ResetClimb();pal.ResetClimb();
   if(next==Game.Stroll||next==Game.Meet||next==Game.Chase||next==Game.Stalk){
    side=pal.x<cat.x?-1:1;
    if(heading==0)heading=cat.x>width*.5?-1:1;
    double left=Edge(-1),right=Edge(1);
    if(bunny!=null){left=Math.Min(left,bunny.x);right=Math.Max(right,bunny.x);}
    if(left<150||right>width-150)heading=left<width-right?1:-1;
    goal=Fit(cat.x+heading*(next==Game.Stroll?320+turn%3*45:106),0,width);
    origin=Edge(heading);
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
  static void Perch(Kitten k,double dt,double width,double height,double size,double clock){
   k.x=Fit(k.x,0,width);k.y=Fit(k.y,0,height);
   k.Relax(clock%36>26&&clock%36<34,dt,true);
   k.Move(dt,k.x,0,width,height,size/76,false,true);
  }
  public void Step(double dt,double width,double height,double size,bool watch=false){
   if(game==Game.Perch){
    elapsed+=dt;
    Perch(cat,dt,width,height,size,elapsed);
    if(friend)Perch(pal,dt,width,height,size,elapsed+12);
    if(bunny!=null)Perch(bunny,dt,width,height,size,elapsed+6);
    return;
   }
   if(game==Game.Climb){
    elapsed+=dt;
    bool done=cat.Climb(dt,0,width,height,size/76);
    if(friend)done=pal.Climb(dt,.72,width,height,size/76)&&done;
    Follow(dt,width,height,size,true);
    if(done)Start(Game.Tricks,width);
    return;
   }
   if((watch&&game==Game.Stroll)||cat.Reacting||(friend&&pal.Reacting)||(bunny!=null&&bunny.Reacting)){
    // Hold the scene during a pat, but keep breathing and falling.
    cat.Relax(game==Game.Nap&&elapsed<Wake,dt);cat.Move(dt,cat.x,0,width,height,size/76);
    if(friend){pal.Relax(game==Game.Nap&&elapsed<Wake,dt);pal.Move(dt,pal.x,0,width,height,size/76);}
    Follow(dt,width,height,size,true);
    return;
   }
   elapsed+=dt;
   double margin=Margin(width,size);
   double left=bunnySide<0?margin:0,right=width-(bunnySide>0?margin:0);
   double gap=friend?Math.Min(size*.96,right-left):0;
   double x=cat.x,b=pal.x,speed=0;
   double min=side<0?left+gap:left,max=side>0?right-gap:right;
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
      Start(turn%4==2?Game.Climb:turn%4==3?Game.Chase:friend&&turn%4==1?Game.Meet:Game.Stroll,width);
     }
     break;
    case Game.Tricks:
     if(elapsed>14.8)Start(Game.Stroll,width);
     break;
    case Game.Meet:
     double dist=Math.Min(right-left,size*.73);
     double center=Fit((cat.x+pal.x)/2,left+dist/2,right-dist/2);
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
   Follow(dt,width,height,size,false);
  }
 }

 Yard yard=new Yard();
 Window friendWindow,bunnyWindow,toy;
 Border bunnyUpdate;
 Player lead,friendArt,bunnyArt;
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
  return !exiting&&(checkIn==null||playing)&&mini.IsVisible&&PlayBlock()==null
   &&(panel==null||!panel.IsVisible||page==2)&&(bubble==null||!bubble.IsVisible);
 }
 void StopPlay(){
  if(playClock!=null)playClock.Stop();
  if(friendWindow!=null&&friendWindow.IsVisible)friendWindow.Hide();
  if(bunnyWindow!=null&&bunnyWindow.IsVisible)bunnyWindow.Hide();
  if(toy!=null&&toy.IsVisible)toy.Hide();
  if(lead!=null)lead.Visibility=Visibility.Collapsed;
  if(miniPet!=null)miniPet.Visibility=Visibility.Visible;
  lastMochiTap=Double.NegativeInfinity;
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
  }
  if(a.showPip&&!yard.friend){
   int side=yard.cat.x>Range/2?-1:1;
   if(yard.bunny!=null){
    int free=yard.bunny.x<yard.cat.x?1:-1;
    if((free>0?Range-yard.cat.x:yard.cat.x)>=mini.Width*.96)side=free;
   }
   yard.pal.x=Fit(yard.cat.x+side*Math.Min(230,mini.Width*1.25),0,Range);
   yard.pal.facing=yard.pal.face=yard.cat.face;
   yard.pal.y=Math.Min(110,Floor);
  }
  yard.friend=a.showPip;
  if(!a.showPip)yard.pal=new Kitten{step=.32,age=1.4};
  SyncBunny();
  if(yard.bunny!=null)yard.SeatBunny(Range,mini.Width);
  if(!a.roam){
   if(yard.friend){
    if(a.pipLeft>=0)Anchor(yard.pal,a.pipLeft,a.pipTop);
    else yard.pal.y=yard.cat.y;
   }
   game=Game.Perch;
  }
  yard.Start(game,Range);
  // Give WPF a complete first frame, even if a menu delays the first tick.
  PaintPet(lead,yard.cat,mini,a.coat);
  miniPet.Visibility=Visibility.Hidden;lead.Visibility=Visibility.Visible;
  if(playClock==null){
   playClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(22)};
   playClock.Tick+=delegate{Advance();};
  }
  hoverTime=0;playback.Restart();playClock.Start();
 }
 // Keep an open My cat panel in sync with a pet’s right-click menu.
 event Action petChoicesChanged;
 void SavePetChoices(){
  if(!forestTest)Save();
  if(petChoicesChanged!=null)petChoicesChanged();
 }
 void Anchor(Kitten k,double left,double top){
  k.x=Fit(left-Bounds().Left,0,Range);k.y=Fit(Bounds().Bottom-mini.Height-top,0,Floor);
 }
 void RememberSpots(){
  var area=Bounds();
  a.left=area.Left+yard.cat.x;a.top=area.Bottom-mini.Height-yard.cat.y;
  if(yard.friend){a.pipLeft=area.Left+yard.pal.x;a.pipTop=area.Bottom-mini.Height-yard.pal.y;}
  if(yard.bunny!=null){a.mochiLeft=area.Left+yard.bunny.x;a.mochiTop=area.Bottom-mini.Height-yard.bunny.y;}
 }
 void SetRoaming(bool roam){
  a.roam=roam;
  if(!roam&&playing)RememberSpots();
  if(playing){
   if(roam&&yard.bunny!=null)yard.SeatBunny(Range,mini.Width);
   yard.Start(roam?Game.Stroll:Game.Perch,Range);
  }
  SavePetChoices();CheckPlay();
 }
 void SetCompanion(Pet who,bool on,bool shortcut=false){
  if(who==Pet.Pip)a.showPip=on;else a.bunny=on;
  SavePetChoices();
  string reason=PlayBlock();
  if(on&&reason!=null){Tell(reason);return;}
  if(shortcut&&on&&!playing&&page!=2){
   Hide();
   if(bubble!=null)bubble.Hide();
  }
  if(!CanPlay()||(!playing&&!on))return;
  if(who==Pet.Pip||!playing)BeginPlay(who==Pet.Pip&&on?Game.Meet:Game.Stroll);
  else SyncBunny();
 }
 void SyncBunny(){
  if(!a.bunny){
   yard.bunny=null;
   if(bunnyWindow!=null&&bunnyWindow.IsVisible)bunnyWindow.Hide();
  }
  else if(yard.bunny==null){
   yard.InviteBunny(Range,Floor,mini.Width);
   if(!a.roam){
    if(a.mochiLeft>=0)Anchor(yard.bunny,a.mochiLeft,a.mochiTop);
    else yard.bunny.y=yard.cat.y;
   }
  }
 }
 void CheckPlay(){
  if(!CanPlay()){if(playing)StopPlay();return;}
  if(clicked||menuOpen)return;
  if(playing&&yard.friend!=a.showPip)BeginPlay(a.showPip?Game.Meet:Game.Stroll);
  else if(playing)SyncBunny();
  else if(actionTo<Engine.Now())BeginPlay(Game.Stroll);
 }
 void PaintPet(Player art,Kitten k,Window w,int coat){
  art.coat=coat;art.pet=k;art.t=yard.elapsed;art.game=yard.game;art.InvalidateVisual();
  double hop=art.rabbit?k.Hop*mini.Width*.08:0;
  Place(w,Bounds().Left+k.x,Bounds().Bottom-w.Height-k.y-hop);
 }
 void Companion(Pet who,ref Window w,ref Player art,ref Border update){
  Kitten pet=yard.Animal(who);
  if(pet==null||(who==Pet.Pip&&!yard.friend)){
   if(w!=null&&w.IsVisible)w.Hide();
   return;
  }
  bool rabbit=who==Pet.Mochi;
  if(w==null){
   w=Glass(mini.Width,mini.Height,a.onTop);w.Title=rabbit?"Mochi • Focus coach":"Pip • Study cat";
   w.ShowActivated=false;if(forestTest)w.Opacity=0;
   art=new Player{second=!rabbit,rabbit=rabbit,Cursor=Cursors.Hand,
     ToolTip=rabbit?"Mochi · double-tap for focus settings or right-click for quick actions":"Pip · pat, double-tap for a huff or triple-tap for a paw swipe"};
   var scene=new Grid();scene.Children.Add(art);scene.Children.Add(update=UpdateMark());
   update.Visibility=misoUpdate.Visibility;
   w.Content=scene;
   if(!rabbit)TrackStar(w);
   BindDrag(w,who,null);
   w.MouseRightButtonUp+=delegate{Menu(who);};
  }
  w.Width=mini.Width;w.Height=mini.Height;w.Topmost=a.onTop;
  art.Height=lead.ActualHeight>0?lead.ActualHeight:mini.Height-26;art.VerticalAlignment=VerticalAlignment.Top;
  PaintPet(art,pet,w,(a.coat+2)%5);
  if(!w.IsVisible)w.Show();
 }
 void Advance(){
  if(!CanPlay()){StopPlay();return;}
  double dt=Math.Min(playClock.Interval.TotalMilliseconds>80?.12:.055,playback.Elapsed.TotalSeconds);playback.Restart();
  if(menuOpen||clicked||checkIn!=null)return;
  // Resting cats only need the sprite cadence. Wake immediately on a tap.
  playClock.Interval=TimeSpan.FromMilliseconds(yard.Quiet?110:22);
  // Give the pointer a moment to catch a moving cat, without freezing a new
  // game or leaving a hidden friend waiting for the mouse to move.
  bool hover=mini.IsMouseOver||(friendWindow!=null&&friendWindow.IsMouseOver)||(bunnyWindow!=null&&bunnyWindow.IsMouseOver);
  hoverTime=hover?hoverTime+dt:0;
  bool watch=hover&&hoverTime<1.2&&yard.elapsed>0&&yard.game==Game.Stroll&&yard.cat.y==0&&yard.pal.y==0
     &&!yard.cat.Reacting&&!yard.pal.Reacting;
  // A common time scale keeps toy physics, footfalls and poses in sync.
  yard.Step(dt*.76,Range,Floor,mini.Width,watch);
  PaintPet(lead,yard.cat,mini,a.coat);
  Companion(Pet.Pip,ref friendWindow,ref friendArt,ref pipUpdate);
  Companion(Pet.Mochi,ref bunnyWindow,ref bunnyArt,ref bunnyUpdate);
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
 void PetAction(int pose){
  if(!playing){Play(pose);return;}
  if(pose==4){yard.cat.Pat();return;}
  if(!a.roam){
   // Seek to the wave or sleep section without moving anyone.
   yard.elapsed=pose==3?26:0;
  }else yard.Start(pose==3?Game.Nap:Game.Tricks,Range);
 }
 void StartGame(Game game,bool buddy){
  var reason=PlayBlock();
  if(reason!=null){Tell(reason);return;}
  a.roam=true;a.showPip=buddy;SavePetChoices();Hide();
  if(bubble!=null)bubble.Hide();
  BeginPlay(game);
 }
 double lastMochiTap=Double.NegativeInfinity;
 bool MochiDoubleTap(double now){
  bool open=now>=lastMochiTap&&now-lastMochiTap<=System.Windows.Forms.SystemInformation.DoubleClickTime/1000.0;
  lastMochiTap=open?Double.NegativeInfinity:now;
  return open;
 }
 void BindDrag(Window w,Pet who,Border pill){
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
   if(moving){lastMochiTap=Double.NegativeInfinity;Drop(w,who);if(checkIn!=null)PlaceCoach(checkIn);return;}
   if(playing&&!tag){
    if(who==Pet.Mochi&&MochiDoubleTap(Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency)){OpenCoach();return;}
    yard.Animal(who).Tap(who==Pet.Mochi);
    playClock.Interval=TimeSpan.FromMilliseconds(22);
    return;
   }
   if(panel!=null&&panel.IsVisible)Hide();else Open(0);
  };
  w.LostMouseCapture+=delegate{clicked=false;};
 }
 void Drop(Window w,Pet who){
  if(playing){
   var k=yard.Animal(who);
   k.x=w.Left-Bounds().Left;k.y=Bounds().Bottom-w.Height-w.Top;
   k.vy=k.vx=k.pace=0;
   if(yard.bunny!=null)yard.SeatBunny(Range,mini.Width);
   if(!a.roam){RememberSpots();SavePetChoices();}
   else yard.Start(Game.Nap,Range);
  }else if(who==Pet.Miso){a.left=mini.Left;a.top=mini.Top;Save();}
 }
}
}
