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
 static double PetScale(int size){return new[]{1.3,2,2.8,1.0,.75}[size];}
 enum Pet {Miso,Pip,Mochi}
 sealed class Kitten {
  public double x,y,vx,vy,step,pat,huff,land,age,pace,rest;
  public double facing=1;
  public int face=1;
  public const double Stride=26,Landing=.68;
  public double grip,pull,hang,fall,impact,bat,duck,attention,lean,skip;
  public double point,pointX=51,pointY=42,visitor;
  public double sip=-1;
  public bool launched,arrived;
  public int wall;
  double curiosity,cooldown;
  public void ResetClimb(){
   grip=pull=hang=0;wall=0;launched=arrived=false;
  }
  public void Plant(){
   ResetClimb();
   vx=vy=fall=land=impact=pace=bat=duck=lean=attention=skip=0;
   point=curiosity=visitor=swipe=0;sip=-1;
  }
  // A little curiosity, one paw, then settle. A parked pointer cannot
  // retrigger the gesture. Targets are in the facing sprite's own grid.
  public void Pointer(double dt,double px,double py,bool over){
   bool close=over&&px>=44&&px<=69&&py>=23&&py<=50&&rest<.1&&pace<.1&&!Reacting&&grip==0;
   if(!close)curiosity=0;
   else{
    curiosity+=dt;
    pointX+=Fit(px-pointX,-45*dt,45*dt);
    pointY+=Fit(py-pointY,-45*dt,45*dt);
   }
   cooldown=Math.Max(0,cooldown-dt);
   double aim=cooldown==0?PoseWeight(curiosity,.18,.57,.8,1.27):0;
   point+=Fit(aim-point,-dt*4,dt*4);
   if(curiosity>=1.27)cooldown=2;
  }
  // The same gait drives horizontal and vertical travel. Roll onto the
  // wall from a standstill and tuck the feet back under the body on release.
  public void Ascend(double dt,double top,double unit,int edge){
   Relax(false,dt);age+=dt;
   wall=edge;Look(edge);
   facing+=Fit(face-facing,-dt*4,dt*4);
   vx=vy=land=impact=fall=0;
   if(face*facing<.98)return;
   pull+=dt;
   grip=Ease(pull/.68);
   double remaining=Math.Max(0,top-y);
   double rate=Math.Min(112,52+31*unit)*Ease((pull-.42)/.55)*(.35+.65*Ease(remaining/32));
   double distance=Math.Min(remaining,rate*dt);
   y+=distance;
   step=(step+distance/(Stride*unit*.81))%1;
   pace+=Fit(Math.Min(1,distance/(dt*44))-pace,-dt*3,dt*4);
   if(y>=top&&grip==1)hang+=dt;
  }
  public void Release(double dt,double target,double width,double height,double unit){
   launched=true;
   grip=Math.Max(0,grip-dt*2.5);
   double duration=Math.Max(.12,2*y/Math.Max(1,Math.Sqrt(vy*vy+2*810*y)-vy));
   double speed=Math.Min(245,Math.Abs(target-x)/duration);
   vx=Math.Sign(target-x)*speed;
   double next=Fit(x+vx*dt,0,width);
   Move(dt,x,0,width,height,unit);
   x=next;
   if(y>0)fall=Math.Min(fall,1-grip);
   else{grip=0;arrived=true;}
  }
  // Inertia is used only after a drag. Edge impacts lose energy and a
  // grounded slide comes to rest through friction, independent of tick rate.
  public bool Coast(double dt,double width,double height,double unit){
   double speed=vx,up=vy;
   Move(dt,x,0,width,height,unit);
   if(y>=height&&up>0)vy=-up*.22;
   double decay=y>0?.45:5.8;
   double remaining=Math.Exp(-decay*dt);
   double next=x+speed*(1-remaining)/decay;
   vx=speed*remaining;
   if(next<0||next>width){
    next=next<0?-next*.30:width-(next-width)*.30;
    vx*=-.30;
   }
   x=Fit(next,0,width);
   if(Math.Abs(vx)<4)vx=0;
   if(vx!=0)Look(Math.Sign(vx));
   return y==0&&vy==0&&vx==0&&land==0;
  }
  public const double SwipeDuration=1.05;
  public double swipe;
  double lastTap;
  int taps;
  public bool Reacting {get{return pat+huff+swipe>0;}}
  public double Hop {get{return (1-grip)*pace*(1-Ease(rest))*Math.Pow(Math.Sin(Math.PI*step),2);}}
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
   if(facing*face<.6)want=0;
   if(Reacting||speed==0)vx=0;
   else vx+=Fit(want-vx,-accel*dt,accel*dt);
   double old=x;
   if(Math.Abs(dx)<=Math.Abs(vx*dt)&&vx*dx>=0){x+=dx;vx=0;}
   else x=Fit(x+vx*dt,0,width);
   double pixels=Math.Abs(x-old)/unit;
   if(y==0&&vy<=0)step=(step+pixels/(Stride+12*Fit((Math.Abs(vx)-65)/85,0,1)))%1;
   pace+=Fit(Math.Min(1,Math.Abs(vx)/54)-pace,-dt*4,dt*5);
   if(hold){vy=pace=0;fall=impact=land=0;return;}
   if(y==0&&vy<=0)fall=0;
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
 enum Game{Stroll,Stalk,Leap,Nap,Meet,Spar,Truce,Chase,Catch,Climb,Perch,Tricks,Slide}
 sealed class Yard {
  public readonly Kitten cat=new Kitten();
  public Kitten pal=new Kitten{step=.32,age=1.4},bunny;
  public bool friend;
  public Kitten Animal(Pet who){return who==Pet.Mochi?bunny:who==Pet.Pip?pal:cat;}
  // Sort once at the start of a scene. The same neighbours stay together
  // when the group turns, regardless of which companions were invited.
  readonly Kitten[] line=new Kitten[3];
  int count,heading,turn,wall;
  double origin,span;
  public int Count {get{return 1+(friend?1:0)+(bunny==null?0:1);}}
  void LineUp(){
   count=1;line[0]=cat;
   if(friend)line[count++]=pal;
   if(bunny!=null)line[count++]=bunny;
   for(int i=1;i<count;i++)for(int j=i;j>0&&line[j].x<line[j-1].x;j--){
    Kitten swap=line[j];line[j]=line[j-1];line[j-1]=swap;
   }
  }
  public void InviteBunny(double width,double height,double size){
   double left=friend?Math.Min(cat.x,pal.x):cat.x,right=friend?Math.Max(cat.x,pal.x):cat.x;
   int side=left>width-right?-1:1;
   bunny=new Kitten{age=2.1,face=-side,facing=-side,x=Fit((side<0?left:right)+side*size*.96,0,width)};
  }
  public Game game;
  public double elapsed,goal,ball,ballHeight,velocity,rise,spin;
  public const double Watch=4.2,Sleep=18,Wake=14,WalkSpeed=59;
  public bool Watching {get{return game==Game.Stalk||game==Game.Leap;}}
  public bool Quiet {get{
   if(game!=Game.Nap||elapsed<3.8||elapsed>Wake-.4)return false;
   for(int i=0;i<count;i++)if(line[i].rest<1||line[i].Reacting||line[i].y>0)return false;
   return true;
  }}
  public void Start(Game next,double width){
   LineUp();span=width;
   if(next==Game.Meet&&count==1)next=Game.Chase;
   game=next;elapsed=visitUntil=napUntil=0;
   for(int i=0;i<count;i++){
    Kitten k=line[i];
    if(next==Game.Perch||next==Game.Slide)k.Plant();
    else k.ResetClimb();
    k.bat=k.duck=k.lean=0;
    if(next!=Game.Leap)k.attention=k.skip=0;
   }
   double left=line[0].x,right=width-line[count-1].x;
   if(heading==0||left<150||right<150||next==Game.Chase||next==Game.Stalk)heading=left>right?-1:1;
   wall=left<right?-1:1;
   goal=Fit(cat.x+heading*(320+turn%3*45),0,width);
   origin=line[heading<0?0:count-1].x;
   if(next==Game.Chase){
    ball=origin;spin=velocity=0;ballHeight=0;rise=0;
    receiver=heading<0?0:count-1;passes=rallyLength=0;hold=0;prepared=false;
   }
  }
  public double Flight {get{return game==Game.Leap?Watch+elapsed:elapsed;}}
  public double FlyX(double size){
   double t=Flight;
   return Fit(origin+heading*(size*(.36+.21*(1-Ease(t/2.4)))+9*Math.Sin(t*1.65)+112*Ease((t-Watch+.4)/2)),0,span)+size/2;
  }
  public double FlyY(double size){
   double t=Flight;
   return size*.78+30*(1-Ease(t/2.4))+8*Math.Sin(t*2)+76*Ease((t-Watch+.35)/.95)+45*Ease((t-Watch-1.6)/1.4);
  }
  public static double StillTime(double t,int index){return (t+(index==1?18:index==2?33:0))%55;}
  public static double Butterfly(double clock){return PoseWeight(clock,10,11.5,17.4,19);}
  // Manual requests interrupt a nap gently and invite one local visitor
  // per pet, staggered without synchronising their later idle cycles.
  double visitUntil,napUntil;
  public void VisitButterfly(){visitUntil=elapsed+11;napUntil=0;}
  public void LieDown(){
   napUntil=elapsed+13;visitUntil=0;
   for(int i=0;i<count;i++)line[i].pat=line[i].huff=line[i].swipe=0;
  }
  static void Settle(Kitten k,double dt,double width,double height,double size,bool nap){
   k.Relax(nap,dt);k.Move(dt,k.x,0,width,height,size/76);
  }
  double Gap(double width,double size,double ratio){return Math.Min(size*ratio,width/Math.Max(1,count-1));}
  // Keep an already separated neighbour's space while turning. Pets that
  // were dragged together are free to walk apart instead of teleporting.
  void Walk(int i,double target,double speed,double dt,double width,double height,double size,double room){
   Kitten k=line[i];
   if(i>0)target=Math.Max(target,Math.Min(k.x,line[i-1].x+room));
   if(i<count-1)target=Math.Min(target,Math.Max(k.x,line[i+1].x-room));
   k.Relax(false,dt);
   k.Move(dt,target,speed,width,height,size/76,k==bunny);
  }
  bool Arrange(double center,double gap,double speed,double dt,double width,double height,double size){
   double left=Fit(center-(count-1)*gap/2,0,width-(count-1)*gap);
   bool ready=true;
   for(int i=0;i<count;i++){
    double dest=left+i*gap;
    Walk(i,dest,speed,dt,width,height,size,gap*.84);
    Kitten k=line[i];
    if(Math.Abs(k.x-dest)>1||k.y>0||k.land>0)ready=false;
   }
   return ready;
  }
  void Climb(double dt,double width,double height,double size){
   // Queue at the nearest wall. Clear a whole body before the next pet
   // turns up. The lowest pet pushes off first into the farthest lane.
   double unit=size/76,gap=Gap(width,size,.97);
   double spacing=Math.Min(size*.91,height/(count+.25));
   bool done=true;
   for(int rank=0;rank<count;rank++){
    int i=wall<0?rank:count-1-rank;
    Kitten k=line[i];
    double edge=wall<0?0:width,top=height-rank*spacing;
    double landing=edge-wall*rank*gap;
    if(k.arrived){
     Walk(i,landing,82,dt,width,height,size,0);
     done&=k.land==0&&Math.Abs(k.x-landing)<1;
     continue;
    }
    done=false;
    Kitten ahead=rank==0?null:line[i+wall];
    Kitten behind=rank==count-1?null:line[i-wall];
    if(k.launched||k.hang>=1.45&&(behind==null||behind.arrived&&Math.Abs(behind.x-edge)>(rank+.85)*gap)){
     k.Release(dt,landing,width,height,unit);
    }else if(k.wall!=0||Math.Abs(k.x-edge)<.5&&k.y==0&&k.land==0&&(ahead==null||ahead.y>=spacing)){
     k.x=edge;k.Ascend(dt,top,unit,wall);
    }else{
     double dest=edge;
     if(ahead!=null&&ahead.y<spacing)dest=Fit(ahead.x-wall*gap,0,width);
     Walk(i,dest,102,dt,width,height,size,0);
    }
   }
   if(done)Start(Game.Tricks,width);
  }
  int receiver,passes,rallyLength;
  double hold,contact;
  bool prepared;
  public Kitten Receiver {get{return line[receiver];}}
  // The ball's centre can travel beyond the centre of the outermost pet.
  // Its window is 34 DIPs square, independent of the current pet size.
  public static double ToyEdge(double size){return size/2-17;}
  public static double ToyTop(double size,double height){return height+PetHeight(size)-BallFloor(size)*2;}
  public void Toss(double x,double y,double vx,double vy,double width,double height,double size){
   Start(Game.Chase,width);
   heading=vx==0?(x>width/2?1:-1):Math.Sign(vx);
   receiver=heading<0?0:count-1;
   ball=Fit(x,-ToyEdge(size),width+ToyEdge(size));ballHeight=Fit(y,0,ToyTop(size,height));
   velocity=Fit(vx,-560,560);rise=Fit(vy,-380,440);prepared=true;
  }
  void Roll(double dt,double width,double height,double size){
   spin=(spin+velocity*dt*360/(Math.PI*BallSize(size)))%360;
   ball+=velocity*dt;
   double edge=ToyEdge(size),top=ToyTop(size,height);
   if(ball< -edge||ball>width+edge){velocity*=-.54;ball=Fit(ball,-edge,width+edge);}
   ballHeight+=(rise-380*dt)*dt;rise-=760*dt;
   if(ballHeight>top){ballHeight=top;rise=-Math.Abs(rise)*.34;}
   if(ballHeight<=0){
    ballHeight=0;rise=rise< -63?-rise*.43:0;
    velocity*=Math.Exp(-dt*(rise==0?4.4:1.3));
    if(Math.Abs(velocity)<2)velocity=0;
   }
  }
  public static double BallSize(double size){return Fit(size*.206,13,31);}
  public static double BallFloor(double size){return BallSize(size)/2;}
  // Pick a reachable receiving position once the bounce is over. On a
  // narrow desktop the middle pet may be the only one that fits. In that
  // case the first neighbour returns the pass before it travels to the end.
  void ChooseReceiver(double width,double gap,double offset){
   double best=Double.PositiveInfinity;
   // Break ties in favour of the leading pet. On a wide screen several
   // lineups fit, but the others would have to run straight past the yarn.
   for(int rank=0;rank<count;rank++){
    int i=heading>0?count-1-rank:rank;
    double x=Fit(ball-heading*offset,i*gap,width-(count-1-i)*gap);
    double error=Math.Abs(ball-x-heading*offset);
    if(error+.001<best){best=error;receiver=i;}
   }
   if(receiver==0&&count>1)heading=-1;
   if(receiver==count-1&&count>1)heading=1;
   rallyLength=count+(receiver>0&&receiver<count-1?1:0);
  }
  void Rally(double dt,double width,double height,double size){
   double gap=Math.Min(width/count,size*1.23),offset=Math.Min(gap*.38,size*.345);
   Kitten k=Receiver;
   if(!prepared){
    k.Look(heading);
    k.bat=k.y==0&&k.facing*heading>.98?PoseWeight(elapsed,.08,.39,.49,.74):0;
    ball=Fit(k.x+heading*offset,0,width);ballHeight=k.y;
    if(elapsed>.62&&k.y==0&&k.facing*heading>.98){
     prepared=true;rise=225;velocity=heading*202;
    }
   }
   if(prepared&&hold==0){
    if(passes==0)Roll(dt,width,height,size);
    else{
     double distance=velocity*dt;
     ball+=distance;spin=(spin+distance*360/(Math.PI*BallSize(size)))%360;
    }
   }
   if(passes==0){
    if(prepared)k.bat=Math.Max(0,k.bat-dt*5);
    if(prepared&&rallyLength==0&&ballHeight==0&&rise==0&&Math.Abs(velocity)<8){
     k.bat=0;velocity=0;ChooseReceiver(width,gap,offset);k=Receiver;
    }
    // The lead pet collects the loose ball. The whole group follows.
    double anchor=Fit(ball-heading*offset,receiver*gap,width-(count-1-receiver)*gap);

    int face=ball>=anchor?1:-1;
    if(prepared&&elapsed>.4){
     if(!Arrange(anchor+(count-1-2*receiver)*gap/2,gap,136,dt,width,height,size))return;
    }else{
     for(int i=0;i<count;i++)Settle(line[i],dt,width,height,size,false);
     return;
    }
    k.Look(face);
    if(rallyLength==0||k.facing*face<.95||Math.Abs(k.x-ball)>size*.43)return;
    contact=ball;passes=1;hold=.001;
   }else{
    for(int i=0;i<count;i++){
     Kitten pet=line[i];
     if(pet!=k)pet.Look(Math.Sign(ball-pet.x));
     Settle(pet,dt,width,height,size,false);
    }
   }
   double dx=ball-k.x;
   if(hold==0){
    if(Math.Abs(dx)>offset+1&&velocity*dx<0)return;
    velocity=rise=ballHeight=0;contact=ball=k.x+heading*offset;hold=.001;
   }
   hold+=dt;
   bool last=passes>=rallyLength;
   int toward=receiver==0?1:receiver==count-1?-1:-heading;
   if(!last&&hold>.84){
    // Carry the ball across the toes during the turn, before the next pass.
    double u=Ease((hold-.84)/.76);
    k.Look(toward);
    double next=contact+(k.x+toward*offset-contact)*u;
    spin=(spin+(next-ball)*360/(Math.PI*BallSize(size)))%360;
    ball=next;
   }
   if(Math.Abs(ball-k.x)<=size*.43&&ballHeight<2)
    k.bat=last?PoseWeight(hold,0,.42,2.15,2.85):PoseWeight(hold,0,.4,.75,1.06)+PoseWeight(hold,1.48,1.72,1.8,2.06);
   if(last){
    if(game!=Game.Catch){game=Game.Catch;elapsed=0;}
    if(hold>3.1)Start(Game.Nap,width);
   }else if(hold>=2.06){
    k.bat=0;hold=0;receiver+=toward;heading=-toward;passes++;
    double distance=Math.Abs(Receiver.x-k.x)-2*offset;
    velocity=-heading*Math.Max(25,distance/.78);
    rise=0;Receiver.Look(heading);
   }
  }
  void Partners(double dt,double width,double height,double size){
   // Change partners only with both paws planted. The centre animal turns
   // between neighbours. Require a real, aligned partner before a touch.
   double local=elapsed%6.8;
   int pair=Math.Min(count-2,(int)(elapsed/6.8));
   for(int i=0;i<count;i++){
    Kitten k=line[i];k.bat=k.duck=k.lean=0;
    k.Look(i<=pair?1:-1);
    Settle(k,dt,width,height,size,false);
   }
   Kitten a=line[pair],b=line[pair+1];
   if(b.x-a.x<=size*.76&&a.y==0&&b.y==0&&a.facing>.96&&b.facing<-.96){
    if(game==Game.Spar){
     a.bat=Player.Bat(local,false);b.bat=Player.Bat(local,true);
     a.duck=Player.Bat(local-.14,true);b.duck=Player.Bat(local-.14,false);
    }else a.lean=b.lean=PoseWeight(local,.65,1.6,3.4,4.8);
   }
   if(game==Game.Spar&&elapsed>6.8*(count-1))Start(Game.Truce,width);
   else if(game==Game.Truce&&elapsed>5.2)Start(Game.Stroll,width);
  }
  void Slide(double dt,double width,double height,double size){
   bool done=true;
   for(int i=0;i<count;i++)done&=line[i].Coast(dt,width,height,size/76);
   LineUp();
   // Exchange a little momentum on contact. Use a short spring to separate
   // a pet dropped on its neighbour, leaving deliberate perches untouched.
   double gap=Gap(width,size,.79);
   for(int i=1;i<count;i++){
    Kitten a=line[i-1],b=line[i];
    double overlap=gap-(b.x-a.x);
    if(overlap<=.25||Math.Abs(a.y-b.y)>size*.54)continue;
    if(a.vx>b.vx){
     double impulse=(a.vx-b.vx)*.61;
     a.vx-=impulse;b.vx+=impulse;
    }
    double push=overlap*(1-Math.Exp(-9*dt));
    double l=Fit(push*.5,push-(width-b.x),a.x);
    a.x-=l;b.x+=push-l;
    done=false;
   }
   if(done)Start(Game.Nap,width);
  }
  public void Step(double dt,double width,double height,double size,bool watch=false){
   if(dt<=0)return;
   if(count!=Count||line[0]==null||width!=span)Start(game==Game.Perch?Game.Perch:Game.Stroll,width);
   double unit=size/76;
   if(game==Game.Perch){
    elapsed+=dt;
    for(int i=0;i<count;i++){
     Kitten k=line[i];double clock=StillTime(elapsed,k==cat?0:k==pal?1:2);
     k.x=Fit(k.x,0,width);k.y=Fit(k.y,0,height);
     // Suppress a scheduled fly-by already in progress when the visitor
     // leaves. The next one must enter from the beginning of its arc.
     k.visitor=visitUntil>elapsed?Fit(21+elapsed-visitUntil-i*.8,10,19):
      visitUntil>0&&clock>10&&clock<19&&elapsed-visitUntil<clock-10?19:clock;
     k.Relax(napUntil>elapsed||visitUntil<=elapsed&&clock>39&&clock<52,dt,true);
     k.Move(dt,k.x,0,width,height,unit,false,true);
    }
    return;
   }
   bool reacting=false;
   for(int i=0;i<count;i++)reacting|=line[i].Reacting;
   if(game==Game.Slide){
    elapsed+=dt;
    Slide(dt,width,height,size);
    return;
   }
   if(reacting||watch&&game==Game.Stroll){
    for(int i=0;i<count;i++){
     Kitten k=line[i];
     k.Relax(game==Game.Nap&&elapsed<Wake,dt);
     k.Move(dt,k.x,0,width,height,unit,false,k.grip>0&&!k.launched);
    }
    return;
   }
   elapsed+=dt;
   if(game==Game.Climb){Climb(dt,width,height,size);return;}
   if(game==Game.Chase||game==Game.Catch){Rally(dt,width,height,size);return;}
   if(game==Game.Spar||game==Game.Truce){Partners(dt,width,height,size);return;}
   double gap=Gap(width,size,.96);
   if(game==Game.Meet){
    if(Arrange((line[0].x+line[count-1].x)/2,Gap(width,size,.68),106,dt,width,height,size))Start(Game.Spar,width);
    return;
   }
   if(game==Game.Stroll){
    int lead=Array.IndexOf(line,cat,0,count);
    if(Arrange(goal+(count-1-2*lead)*gap/2,gap,WalkSpeed,dt,width,height,size))
     Start(turn%2==0?Game.Stalk:Game.Nap,width);
    return;
   }
   if(Watching){
    for(int i=0;i<count;i++){
     Kitten k=line[i];k.Look(heading);
     double delay=(heading>0?count-1-i:i)*.34;
     double local=Flight-Watch-delay;
     k.attention=PoseWeight(Flight,0,1,Watch+1.1,Watch+2.6);
     k.skip=PoseWeight(local,-1.05,-.22,0,.24);
     if(game==Game.Leap&&local>0&&local<=dt+1e-8&&k.y==0)k.vy=k==bunny?268:304;
     Settle(k,dt,width,height,size,false);
    }
    if(game==Game.Stalk&&elapsed>=Watch){
     game=Game.Leap;elapsed=0;
    }
    else if(game==Game.Leap&&elapsed>=2.8)Start(Game.Nap,width);
    return;
   }
   for(int i=0;i<count;i++)Settle(line[i],dt,width,height,size,game==Game.Nap&&elapsed>1+i*.32&&elapsed<Wake);
   if(game==Game.Nap&&elapsed>Sleep){
    turn++;
    Start(turn%4==2?Game.Climb:turn%4==3?Game.Chase:count>1&&turn%4==1?Game.Meet:Game.Stroll,width);
   }else if(game==Game.Tricks&&elapsed>21)Start(Game.Stroll,width);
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
 double Range {get{return Math.Max(0,ground.Width-mini.Width);}}
 double Floor {get{return Math.Max(0,ground.Height-mini.Height);}}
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
  if(throwing&&toy!=null)toy.ReleaseMouseCapture();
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
   yard.cat.x=mini.Left-ground.Left;
   yard.cat.facing=yard.cat.face=yard.cat.x>Range/2?-1:1;
   yard.cat.y=Math.Max(0,ground.Bottom-mini.Height-mini.Top);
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
   yard.pal.y=0;
  }
  yard.friend=a.showPip;
  if(!a.showPip)yard.pal=new Kitten{step=.32,age=1.4};
  SyncBunny();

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
   playClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(16)};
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
  k.x=Fit(left-ground.Left,0,Range);k.y=Fit(ground.Bottom-mini.Height-top,0,Floor);
 }
 void RememberSpots(){
  var area=ground;
  a.left=area.Left+yard.cat.x;a.top=area.Bottom-mini.Height-yard.cat.y;
  if(yard.friend){a.pipLeft=area.Left+yard.pal.x;a.pipTop=area.Bottom-mini.Height-yard.pal.y;}
  if(yard.bunny!=null){a.mochiLeft=area.Left+yard.bunny.x;a.mochiTop=area.Bottom-mini.Height-yard.bunny.y;}
 }
 void SetRoaming(bool roam){
  a.roam=roam;
  if(!roam&&playing)RememberSpots();
  if(playing){
   yard.Start(roam?Game.Stroll:Game.Perch,Range);
   if(!roam){
    if(toy!=null)toy.Hide();
    PaintPet(lead,yard.cat,mini,a.coat);
    if(yard.friend&&friendArt!=null)PaintPet(friendArt,yard.pal,friendWindow,(a.coat+2)%5);
    if(yard.bunny!=null&&bunnyArt!=null)PaintPet(bunnyArt,yard.bunny,bunnyWindow,0);
   }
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
  double hop=art.rabbit&&yard.game!=Game.Perch&&k.grip==0?k.Hop*mini.Width*.064:0;
  Place(w,ground.Left+k.x,ground.Bottom-w.Height-k.y-hop);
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
   var scene=new Grid{ClipToBounds=true};scene.Children.Add(art);scene.Children.Add(update=UpdateMark());
   update.Visibility=misoUpdate.Visibility;
   w.Content=scene;
   if(!rabbit)TrackStar(w);
   BindDrag(w,who,null);
   w.MouseRightButtonUp+=delegate{Menu(who);};
  }
  w.Width=mini.Width;w.Height=mini.Height;w.Topmost=a.onTop;
  FitSprite(art,mini.Width/76,57);
  PaintPet(art,pet,w,(a.coat+2)%5);
  if(!w.IsVisible)w.Show();
 }
 void TrackPointer(Window window,Kitten k,double dt){
  bool over=window!=null&&window.IsVisible&&window.IsMouseOver&&
   (yard.game==Game.Perch||yard.game==Game.Stroll&&k.y==0);
  var p=over?Mouse.GetPosition(window):new Point();
  double unit=mini.Width/76;
  k.Pointer(dt,k.facing<0?76-p.X/unit:p.X/unit,(p.Y-ThoughtHeight)/unit,over&&p.Y>=ThoughtHeight);
 }
 void Advance(){
  if(!CanPlay()){StopPlay();return;}
  double dt=Math.Min(playClock.Interval.TotalMilliseconds>80?.12:.055,playback.Elapsed.TotalSeconds);playback.Restart();
  ReadFloor();
  if(menuOpen||clicked||throwing||checkIn!=null)return;
  // Resting cats only need the sprite cadence. Wake immediately on a tap.
  playClock.Interval=TimeSpan.FromMilliseconds(yard.Quiet?88:16);
  // Give the pointer a moment to catch a moving cat, without freezing a new
  // game or leaving a hidden friend waiting for the mouse to move.
  bool hover=mini.IsMouseOver||(friendWindow!=null&&friendWindow.IsMouseOver)||(bunnyWindow!=null&&bunnyWindow.IsMouseOver);
  hoverTime=hover?hoverTime+dt:0;
  bool watch=hover&&hoverTime<1.2&&yard.elapsed>0&&yard.game==Game.Stroll&&yard.cat.y==0&&yard.pal.y==0
     &&!yard.cat.Reacting&&!yard.pal.Reacting;
  // A common time scale keeps toy physics, footfalls and poses in sync.
  double sceneTime=dt*.62;
  yard.Step(sceneTime,Range,Floor,mini.Width,watch);
  TrackPointer(mini,yard.cat,sceneTime);
  if(yard.friend)TrackPointer(friendWindow,yard.pal,sceneTime);
  if(yard.bunny!=null)TrackPointer(bunnyWindow,yard.bunny,sceneTime);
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
    BindThrow();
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
    x=yard.ball+mini.Width/2;y=Yard.BallFloor(mini.Width)+yard.ballHeight;
    opacity=yard.game==Game.Catch?1-Ease((yard.elapsed-2.35)/.7):Ease(yard.elapsed/.32);
   }
   toyArt.Width=toyArt.Height=yard.Watching?Fit(mini.Width*.23,18,32):Yard.BallSize(mini.Width);
   toy.Opacity=forestTest?0:opacity;
   toy.Height=yard.Watching?34:Yard.BallSize(mini.Width);
   Place(toy,ground.Left+x-17,ground.Bottom-y-toy.Height/2);
   if(!toy.IsVisible)toy.Show();
  }else if(toy!=null&&toy.IsVisible)toy.Hide();
 }
 void PetAction(int pose){
  if(!playing){Play(pose);return;}
  if(pose==4){yard.cat.Pat();return;}
  if(!a.roam){
   // Both actions preserve the three independent anchors.
   if(pose==3)yard.LieDown();else yard.Start(Game.Perch,Range);
  }else yard.Start(pose==3?Game.Nap:Game.Tricks,Range);
 }
 void StartGame(Game game){
  var reason=PlayBlock();
  if(reason!=null){Tell(reason);return;}
  if(!a.roam&&game==Game.Stalk){
   Hide();if(bubble!=null)bubble.Hide();
   if(!playing)BeginPlay(Game.Perch);
   yard.VisitButterfly();return;
  }
  a.roam=true;SavePetChoices();Hide();
  if(bubble!=null)bubble.Hide();
  BeginPlay(game);
 }
 double lastMochiTap=Double.NegativeInfinity;
 bool MochiDoubleTap(double now){
  bool open=now>=lastMochiTap&&now-lastMochiTap<=System.Windows.Forms.SystemInformation.DoubleClickTime/1000.0;
  lastMochiTap=open?Double.NegativeInfinity:now;
  return open;
 }
 // Sample real elapsed time in work-area units. A pause before release
 // means "place it here" even after a fast drag.
 sealed class ThrowSpeed {
  double at,x,y;
  public double vx,vy;
  public void Begin(double left,double top,double now){x=left;y=top;at=now;vx=vy=0;}
  public void Sample(double left,double top,double now){
   double dt=now-at;if(dt<.005)return;
   double weight=1-Math.Exp(-dt*21);
   vx+=weight*(Fit((left-x)/dt,-850,850)-vx);
   vy+=weight*(Fit((y-top)/dt,-750,750)-vy);
   at=now;x=left;y=top;
  }
  public double Release(double now){return 1-Ease((now-at-.035)/.10);}
 }
 static double Seconds(){return Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;}
 bool throwing;
 void BindThrow(){
  var speed=new ThrowSpeed();
  Point start=new Point();bool moved=false;
  toy.MouseLeftButtonDown+=delegate{
   start=new Point(toy.Left,toy.Top);speed.Begin(toy.Left,toy.Top,Seconds());
   press=Mouse.GetPosition(toy);
   moved=false;throwing=toy.CaptureMouse();
  };
  toy.MouseMove+=delegate{
   if(!throwing||yard.Watching)return;
   var p=Mouse.GetPosition(toy);
   double x=toy.Left+p.X-press.X,y=toy.Top+p.Y-press.Y;
   if(!moved&&Math.Abs(x-start.X)+Math.Abs(y-start.Y)<8)return;
   moved=true;Place(toy,x,y);speed.Sample(toy.Left,toy.Top,Seconds());
  };
  toy.MouseLeftButtonUp+=delegate{
   if(!throwing)return;
   toy.ReleaseMouseCapture();
   if(!moved){BeginPlay(yard.Watching?Game.Stalk:Game.Chase);return;}
   double scale=speed.Release(Seconds());
   yard.Toss(toy.Left+17-ground.Left-mini.Width/2,ground.Bottom-toy.Top-toy.Height/2-Yard.BallFloor(mini.Width),
    speed.vx*scale,speed.vy*scale,Range,Floor,mini.Width);
  };
  toy.LostMouseCapture+=delegate{throwing=false;};
 }
 void BindDrag(Window w,Pet who,Border pill){
  var speed=new ThrowSpeed();
  bool tag=false;
  w.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs ev){
   tag=pill!=null&&pill.IsMouseOver;speed.Begin(w.Left,w.Top,Seconds());
   press=w.PointToScreen(ev.GetPosition(w));initial=new Point(w.Left,w.Top);moving=false;clicked=w.CaptureMouse();
  };
  w.MouseMove+=delegate(object sender,MouseEventArgs ev){
   if(!clicked||!w.IsMouseCaptured||ev.LeftButton!=MouseButtonState.Pressed)return;
   var delta=PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice.Transform(w.PointToScreen(ev.GetPosition(w))-press);
   if(!moving&&delta.Length>4){
    moving=true;
    if(playing){
     var held=yard.Animal(who);
     held.Plant();
     var art=who==Pet.Miso?lead:who==Pet.Pip?friendArt:bunnyArt;
     art.game=Game.Perch;art.t=0;art.InvalidateVisual();
    }
   }
   if(moving){Place(w,initial.X+delta.X,initial.Y+delta.Y);speed.Sample(w.Left,w.Top,Seconds());if(bubble!=null)bubble.Hide();}
  };
  w.MouseLeftButtonUp+=delegate{
   if(!clicked||!w.IsMouseCaptured)return;
   clicked=false;w.ReleaseMouseCapture();
   if(moving){lastMochiTap=Double.NegativeInfinity;double scale=speed.Release(Seconds());Drop(w,who,speed.vx*scale,speed.vy*scale);if(checkIn!=null)PlaceCoach(checkIn);return;}
   if(playing&&!tag){
    if(who==Pet.Mochi&&MochiDoubleTap(Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency)){OpenCoach();return;}
    yard.Animal(who).Tap(who==Pet.Mochi);
    playClock.Interval=TimeSpan.FromMilliseconds(16);
    return;
   }
   if(panel!=null&&panel.IsVisible)Hide();else Open(0);
  };
  w.LostMouseCapture+=delegate{clicked=false;};
 }
 void Drop(Window w,Pet who,double vx=0,double vy=0){
  if(playing){
   var k=yard.Animal(who);
   k.x=w.Left-ground.Left;k.y=ground.Bottom-w.Height-w.Top;
   k.Plant();
   if(!a.roam){RememberSpots();SavePetChoices();}
   else{
    yard.Start(Game.Slide,Range);
    k.vx=Fit(vx,-470,470);k.vy=Fit(vy,-430,340);
    if(k.y==0&&k.vy<0)k.vy=0;
   }
  }else if(who==Pet.Miso){a.left=mini.Left;a.top=mini.Top;Save();}
 }
}
}
