using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Miso {
public partial class Cat {
 // One small, reusable pixel canvas per pet. Draw the far legs behind the
 // torso, then the near legs, collar and face. All layers share one grid.
 sealed partial class Player:FrameworkElement {
  public Kitten pet;
  public Game game;
  public int coat;
  public double t;
  public bool second,rabbit;
  const int W=76,H=60;
  const double Tau=Math.PI*2;
  // A saved desktop position is a perch, even halfway up a monitor.
  double Clinging {get{return game==Game.Climb?Ease(pet.grip):0;}}
  double Falling {get{return game==Game.Perch||pet.y<=0||pet.vy>=0?0:pet.fall*(1-Clinging);}}
  double Still {get{return Yard.StillTime(t,rabbit?2:second?1:0);}}
  double BugTime {get{return pet.visitor!=0?pet.visitor:Still;}}
  double Visitor {get{return game==Game.Perch?Yard.Butterfly(BugTime)*(1-Ease(pet.rest)):0;}}
  double FollowBug {get{return Visitor*Math.Sin((BugTime-10)*1.14);}}
  void VisitorArt(){
   double amount=Visitor;
   if(amount<=0)return;
   double phase=BugTime-10;
   int x=R(38+FollowBug*30),y=R(6+3*Math.Sin(phase*2.28)+5*(1-amount));
   int wing=R((1.8+1.2*Math.Sin(phase*9))*amount);
   if(wing>0)for(int i=-1;i<=1;i+=2){
    Oval(x+i*(wing+1),y-1,wing,3,Outline);
    Oval(x+i*(wing+1),y-1,wing-1,2,0x52DFD0);
    Oval(x+i*2,y+2,1,1,0x388BBD);
    Dot(x+i*(wing+1),y-2,Ivory);
   }
   Bar(x,y-2,1,5,Outline);Dot(x,y,Sun);
  }
  readonly uint[] pixels=new uint[W*H];
  readonly WriteableBitmap bitmap=new WriteableBitmap(W,H,96,96,PixelFormats.Bgra32,null);
  const uint Outline=0x352338,Cream=0xFFF6E4,Ivory=0xFFFCF3,Milk=0xF6D3BD,
    Rose=0xFF8798,Peach=0xFFB89D,Berry=0xB64962,Sun=0xFFC342,Shine=0xFFF69C,
    AquaDeep=0x2A6C92,Aqua=0x46B5D8,AquaMid=0x77DDF1,AquaFoam=0xBDF6FF,
    Porcelain=0xF4FBFB,PorcelainShade=0xC8DFE6;
  public const double SipTime=3.9;
  sealed class Fur {
   public readonly uint main,light,shade,patch,stripe,band,rim,iris;
   public Fur(uint m,uint l,uint s,uint p,uint a,uint b,uint r,uint i){
    main=m;light=l;shade=s;patch=p;stripe=a;band=b;rim=r;iris=i;
   }
  }
  static readonly Fur[] coats={
   new Fur(0xFFF1D3,0xFFFCED,0xE6AA7D,0xFFA148,0x70434A,0x128979,0x72F3CF,0x539382),
   new Fur(0xFFB75A,0xFFDB8C,0xDE703B,0xF68833,0xB74724,0x3468AC,0x77E0FF,0x52918E),
   new Fur(0x46415D,0x655D80,0x302B45,0x38324D,0x292438,0xCB3452,0xFF7C79,0xDC8853),
   new Fur(0xB9CBDB,0xE1EDF3,0x75829F,0x8799B6,0x55607F,0x8551B5,0xEBBAFF,0x6D86CD),
   new Fur(0xFFD2DB,0xFFE6E3,0xE88FAB,0xFF9BB2,0xA66998,0x168E86,0x81F8C8,0xC16B97)
  };
  Fur fur;
  bool Patches { get {return coat==0||coat==4;} }
  public static ImageSource Paw(){
   var art=new Player();
   foreach(int r in new[]{2,1}){
    uint color=r==2?Outline:Peach;
    art.Oval(5,4,r,r+1,color);art.Oval(11,4,r,r+1,color);
    art.Oval(2,8,r,r,color);art.Oval(14,8,r,r,color);
    art.Oval(8,12,r+3,r+2,r==2?Outline:Rose);
   }
   art.bitmap.WritePixels(new Int32Rect(0,0,W,H),art.pixels,W*4,0);
   var paw=new CroppedBitmap(art.bitmap,new Int32Rect(0,0,17,17));
   paw.Freeze();return paw;
  }
  // A small wound ball with a loose strand, at the same pixel pitch as the cat.
  public static ImageSource Yarn(){
   var art=new Player();
   art.Oval(8,8,8,8,Outline);
   art.Oval(8,8,7,7,Berry);
   art.Oval(8,7,6,6,0xF45487);
   for(int i=0;i<3;i++){
    art.Stroke(3+i*2,11+i,10+i*2,4+i,1,Berry);
    for(int j=0;j<8;j++)art.Dot(3+i*2+j,11+i-j,0xFFA9BD);
   }
   art.Bar(5,3,3,1,Peach);art.Dot(4,4,Ivory);
   art.Bar(2,14,3,1,Rose);art.Bar(0,15,3,1,Berry);
   art.bitmap.WritePixels(new Int32Rect(0,0,W,H),art.pixels,W*4,0);
   var ball=new CroppedBitmap(art.bitmap,new Int32Rect(0,0,17,17));
   ball.Freeze();return ball;
  }
  public static ImageSource WaterDrop(){
   var art=new Player();
   art.Bar(7,2,3,1,Outline);art.Bar(6,3,5,1,Outline);art.Bar(5,4,7,2,Outline);
   art.Oval(8,10,5,4,Outline);
   art.Bar(7,4,3,3,Aqua);art.Oval(8,10,4,3,Aqua);
   art.Oval(8,11,3,2,AquaMid);
   art.Bar(6,8,2,2,AquaFoam);art.Dot(6,7,Ivory);art.Dot(9,12,AquaDeep);
   art.bitmap.WritePixels(new Int32Rect(0,0,W,H),art.pixels,W*4,0);
   var drop=new CroppedBitmap(art.bitmap,new Int32Rect(0,0,17,17));
   drop.Freeze();return drop;
  }
  public Player(){
   ClipToBounds=true;
   RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
   RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
  }
  static int R(double x){return (int)Math.Round(x);}
  void Bar(int x,int y,int width,int height,uint c){
   int right=Math.Min(W,x+width),bottom=Math.Min(H,y+height);
   for(int j=Math.Max(0,y);j<bottom;j++)
    for(int i=Math.Max(0,x);i<right;i++)pixels[j*W+i]=0xFF000000|c;
  }
  void Dot(int x,int y,uint c){
   if(x>=0&&x<W&&y>=0&&y<H)pixels[y*W+x]=0xFF000000|c;
  }
  // Strokes stamp many identical ovals per frame. Share their rounded
  // scanline widths across pets, keeping the original math for unusual sizes.
  const int Radii=19,Rows=2*Radii-1;
  static readonly byte[] ovalWidths=BuildOvalWidths();
  static int HalfWidth(int rx,int ry,int i){
   return R(rx*Math.Sqrt(1-i*i/(double)(ry*ry+ry)));
  }
  static byte[] BuildOvalWidths(){
   var widths=new byte[Radii*Radii*Rows];
   for(int rx=0;rx<Radii;rx++)for(int ry=1;ry<Radii;ry++){
    int start=(rx*Radii+ry)*Rows;
    for(int i=-ry;i<=ry;i++)widths[start+i+ry]=(byte)HalfWidth(rx,ry,i);
   }
   return widths;
  }
  void Oval(int x,int y,int rx,int ry,uint c){
   if(rx<0||rx>=Radii||ry<=0||ry>=Radii){
    for(int i=-ry;i<=ry;i++){
     int w=HalfWidth(rx,ry,i);
     Bar(x-w,y+i,2*w+1,1,c);
    }
    return;
   }
   int start=(rx*Radii+ry)*Rows,top=y-ry,bottom=Math.Min(H,y+ry+1);
   for(int row=Math.Max(0,top);row<bottom;row++){
    int w=ovalWidths[start+row-top],offset=row*W;
    int end=offset+Math.Min(W,x+w+1);
    for(int p=offset+Math.Max(0,x-w);p<end;p++)pixels[p]=0xFF000000|c;
   }
  }
  void Stroke(int x,int y,int u,int v,int radius,uint c){
   int n=Math.Max(1,Math.Max(Math.Abs(x-u),Math.Abs(y-v)));
   for(int i=0;i<=n;i++)Oval(x+(u-x)*i/n,y+(v-y)*i/n,radius,radius,c);
  }
  void Spark(int x,int y,uint c){
   Bar(x-1,y-2,3,5,Outline);Bar(x-2,y-1,5,3,Outline);
   Bar(x,y-2,1,5,c);Bar(x-2,y,5,1,c);Dot(x,y,Ivory);
  }
  void Heart(int x,int y){
   for(int i=-1;i<=1;i+=2)Oval(x+i*2,y,2,2,Outline);
   for(int j=0;j<=4;j++)Bar(x-4+j,y+j,9-j*2,1,Outline);
   for(int i=-1;i<=1;i+=2)Oval(x+i*2,y,1,1,Rose);
   for(int j=0;j<=3;j++)Bar(x-3+j,y+j,7-j*2,1,j<2?0xFF6083u:0xDB345Eu);
   Dot(x-2,y-1,Ivory);
  }

  // Segments follow the preceding bend with increasing lag toward the tip.
  void Tail(double time,int baseY,double rest,double airborne,bool angry){
   double wave=Math.Sin(time*1.75)+.35*Math.Sin(time*2.9);
   double curl=angry?Math.Sin(time*7)*2:wave*3;
   double fold=1-Math.Abs(pet.facing);
   double bend=5+Math.Sin(time*1.75+.8)*2;
   int tipX=R(11+curl+4*rest);
   int tipY=R(20+Math.Sin(time*1.4)*3+rest*17+airborne*4-Clinging*4-Falling*11);
   for(int layer=0;layer<2;layer++){
    for(int j=0;j<=24;j++){
     double u=j/24.0,v=1-u;
     int x=R(22*v*v*v+3*9*v*v*u+3*bend*v*u*u+tipX*u*u*u);
     x=R(x+(38-x)*fold);
     int y=R(baseY*v*v*v+3*(baseY+3)*v*v*u+3*(tipY+6)*v*u*u+tipY*u*u*u);
     int r=(j<6?3:4)-layer;
     uint color=j>17?Cream:j>15?Milk:j>11||j<7?fur.stripe:fur.patch;
     Oval(x,y,r,r,layer==0?Outline:color);
     if(layer==1&&j>7)Dot(x-2,y,j>17?Ivory:fur.main);
    }
   }
   Bar(R(tipX+(38-tipX)*fold)-1,tipY-2,3,1,Ivory);
  }
  // The paw travels backwards one sprite pixel per pixel of travel while
  // planted. Its return follows a lifted arc, with the toes trailing at lift-off.
  public static double Plant(double phase){
   double u=Fit((phase-.56)/.44,0,1);
   return phase<.56?.28-phase:-.28+.56*u*u*(3-2*u);
  }
  void Leg(int hip,int y,bool front,bool near,double air,double rest,double swat,double pose=0,double px=0,double py=0){
   hip+=R((33-hip)*(1-Math.Abs(pet.facing))*.5);
   double phase=(pet.step+(near?0:.5)+(front?.77:0))%1;
   double lift=Math.Sin(Math.PI*Fit((phase-.56)/.44,0,1));
   double walk=pet.pace*(1-air)*(1-rest);
   double dir=front?1:-1;
   int x=hip+(near?0:5)+R(Plant(phase)*Kitten.Stride*walk+dir*(rest*2+air*(near?6:1))+swat*22);
   // As the near paw lifts, carry the weight on its opposite paw.
   // Otherwise both visible feet clear the floor during part of a stride.
   double depth=near?0:2;
   if(!near&&walk>0){
    double opposite=(phase+.5)%1;
    double rise=5*walk*Math.Sin(Math.PI*Fit((opposite-.56)/.44,0,1));
    depth*=1-Fit(rise*2,0,1);
   }
   int foot=R(53-depth-lift*5*walk-air*(near?5:8)-swat*(game==Game.Catch||game==Game.Chase?5:11));
   if(front){
    x+=R((px-x)*pose);foot+=R((py-foot)*pose);
    hip+=R(((near?46:29)-hip)*pose);
   }else{
    hip+=R((near?13:1)*Falling);
    x+=R((near?18:-4)*Falling);
   }
   int joint=R((hip+x)*.5-dir*(1.6+lift*walk*2)),knee=Math.Min(foot-2,y+6)+R(swat*5);
   if(front&&pose>0){
    joint+=R((x+(near?1:-1)-joint)*pose);
    knee+=R(((y+foot)*.5+3-knee)*pose);
   }
   uint leg=near?fur.main:fur.shade;
   for(int layer=0;layer<2;layer++){
    uint c=layer==0?Outline:leg;
    Stroke(hip,y,joint,knee,4-layer,c);
    Stroke(joint,knee,x,foot-1,3-layer,c);
    Oval(x+1,foot,4-layer,3-layer,layer==0?Outline:near?Cream:Milk);
   }
   if(front&&pose>.45&&foot<47){
    Oval(x,foot,5,4,Outline);Oval(x,foot,4,3,Cream);
    Oval(x,foot+1,2,1,Rose);
    Dot(x-3,foot-1,Rose);Dot(x,foot-2,Rose);Dot(x+3,foot-1,Rose);
    return;
   }
   if(near){
    Oval(hip,y-1,3,4,leg);
    if(!front){
     Bar(hip-2,y-3,4,1,fur.light);
     Bar(hip-3,y,3,1,fur.patch);Bar(hip-3,y+2,2,1,fur.patch);
    }
    Bar(x-1,foot-2,4,1,Ivory);
    Bar(x,foot+1,1,2,Milk);Bar(x+2,foot+1,1,2,Milk);
    if(swat>.3&&game!=Game.Nap){Bar(x,foot,3,2,Rose);Dot(x-1,foot-1,Rose);Dot(x+3,foot-1,Rose);}
   }
  }
  void Body(int y,int depth){
   int center=38-R(4*Math.Abs(pet.facing));
   Oval(center,y,18,depth,Outline);
   Oval(center,y,17,depth-1,fur.shade);
   Oval(center,y-1,16,depth-2,fur.main);
   Oval(37,y+3,12,depth-4,Milk);Oval(38,y+2,11,depth-4,Cream);
   Oval(25,y-3,6,depth-5,Patches?fur.stripe:fur.patch);
   for(int i=0;i<3;i++)Bar(29+4*i,y-depth+1,2,4-i,fur.stripe);
   Bar(24,y-depth+2,5,1,Patches?fur.main:fur.light);
   Bar(21,y-depth+3,3,1,fur.light);
  }
  void Collar(int x,int y,double swing){
   Oval(x,y,10,3,Outline);Oval(x,y,9,2,fur.band);
   Bar(x-7,y,15,1,fur.rim);
   x+=R(swing);y+=4;
   Oval(x,y,3,3,Outline);Oval(x,y,2,2,Sun);
   Bar(x-1,y-1,2,1,Shine);Bar(x,y+1,1,2,0x9F552D);Dot(x+1,y,Ivory);
  }
  void Ear(int x,int y,int side,int flick,uint c){
   // Small folded tufts and two tones of pink inside each ear.
   for(int j=0;j<=13;j++){
    int outer=x+side*(R((13-j)*flick/13.0)+j/5);
    int w=3+j;
    int l=side<0?outer:outer-w+1;
    Bar(l,y+j,w,1,Outline);
    if(j>0)Bar(l+1,y+j,w-2,1,c);
    if(j>=3&&j<12){
     Bar(side<0?l+3:l+w-j,y+j,j-2,1,Berry);
     if(j>=5)Bar(side<0?l+4:l+w-j+1,y+j,j-4,1,Rose);
    }
   }
   Bar(x-side*3,y+7,2,2,Peach);
   Bar(x-side*2,y+2,2,1,fur.light);
  }
  void Eye(int x,int y,bool shut,bool happy,bool mad,int gaze){
   if(shut||happy){
    int curve=happy?-1:1;
    Bar(x-4,y,8,1,Outline);Bar(x-2,y+curve,5,1,Outline);
    Dot(x-4,y-curve,Outline);Dot(x+3,y-curve,Outline);
    return;
   }
   Oval(x,y,4,4,coat==2?Milk:Ivory);
   x+=gaze;
   Oval(x,y,3,4,Outline);
   Bar(x-2,y+2,5,1,fur.iris);Bar(x-1,y+3,3,1,fur.iris);
   Bar(x-2,y-3,3,3,Ivory);Dot(x+2,y+1,Ivory);
   if(mad)Bar(x-3,y-4,7,2,fur.main);
  }
  void Face(int x,int y,double time,bool nap,bool happy,bool mad,double profile,double mouth,int gaze){
   int flick=(time%6.7<.54)?R(3*Math.Sin(time%6.7*11.6)):0;
   Ear(x+15,y-20,1,mad?3:R(3*Falling),Patches?fur.stripe:fur.patch);
   Ear(x-16,y-21,-1,mad?4:flick+R(3*Falling),fur.patch);
   // Hand-stepped cheek silhouette. Keep the bib and muzzle light across coats.
   int shift=R(3*profile);
   for(int j=-15;j<=13;j++){
    int half=j< -11?9+(j+15)*2:j< -7?17:j<0?18:j<6?19:19-(j-5)*(j-5)/5;
    for(int i=-half;i<=half;i++){
     uint c=fur.main;
     int a=i-shift;
     if(j< -2&&Patches&&Math.Abs(a)>j+14)c=i<0?fur.patch:fur.stripe;
     if(!Patches&&j< -6-Math.Abs(a)/2&&Math.Abs(a)<6&&(Math.Abs(a)<2||Math.Abs(a)>3))c=fur.stripe;
     if(j< -12&&Math.Abs(i)>6)c=fur.light;
     if(j==-13&&i>=-9&&i<=-5)c=fur.light;
     if(j>=2&&j<=5&&Math.Abs(i)>15)c=fur.light;
     if((Patches||coat==2)&&Math.Abs(a)<Math.Min(14,(j+10)*.95))c=Cream;
     if(j>4&&Math.Abs(a)<Math.Min(13,j+4))c=Cream;
     if(j>=11)c=coat==2?fur.light:fur.shade;
     if(j==10&&Math.Abs(a)<8)c=Ivory;
     if(Math.Abs(i)>=half-((j< -11||j>=8)?1:0)||j==13||j==-15)c=Outline;
     Dot(x+i,y+j,c);
    }
   }
   for(int side=-1;side<=1;side+=2){
    int edge=x+side*17;
    Bar(edge-1,y-4,3,1,fur.stripe);Bar(edge-1,y-1,3,1,fur.stripe);
    Bar(x+side*20-2,y+4,5,1,Outline);
    Bar(x+side*18-2,y+5,5,1,fur.main);
    Bar(x+side*18-2,y+7,5,1,Outline);
    Bar(x+side*20-1,y+8,3,1,Outline);
    Bar(x+side*16-2,y+5,4,1,Peach);
   }
   Bar(x-9,y-14,4,1,fur.light);Dot(x-10,y-13,fur.light);
   x+=shift;
   bool shut=nap||(!mad&&((time+1.7)%4.3<.13||(time+1.7)%4.3>4.24));
   for(int s=-1;s<=1;s+=2){
    int eye=x+s*8;
    Eye(eye,y+1,shut,happy,mad,gaze!=0?gaze:profile>.55?1:0);
    Bar(eye-2,y+6,5,1,Rose);Bar(eye-1,y+5,3,1,Peach);
    if(mad)for(int i=0;i<4;i++)Bar(eye+s*(3-i*2)-1,y-5+i,3,2,Outline);
   }
   Bar(x-2,y+4,5,1,Berry);Bar(x-1,y+4,3,1,Rose);Bar(x-1,y+5,3,1,Berry);
   Dot(x,y+6,Outline);
   if(mouth>.15){
    int r=R(3*mouth);
    Oval(x,y+8,1+r,r+1,Outline);Oval(x,y+9,Math.Max(1,r-1),r/2,Rose);
   }else if(happy){Bar(x-2,y+7,5,3,Outline);Bar(x-1,y+8,3,2,Rose);}
   else{
    for(int s=-1;s<=1;s+=2){
     Dot(x+s,y+7,Outline);Dot(x+s*2,y+7,Outline);Dot(x+s*3,y+(mad?8:6),Outline);
    }
   }
  }
  public static ImageSource[] Wings(){
   var frames=new ImageSource[4];
   for(int n=0;n<frames.Length;n++){
    var art=new Player();
    for(int side=-1;side<=1;side+=2){
     int x=8+side*(2+n);
     art.Oval(x,6,1+n,4,Outline);art.Oval(x,6,n,3,0x52DFD0);
     art.Bar(x-1,4,2,2,0xB9FFF2);
     art.Oval(8+side*3,11,2,3,Outline);art.Oval(8+side*3,11,1,2,0x388BBD);
     art.Dot(8+side*3,12,Shine);
     art.Stroke(8,6,8+side*2,2,0,Outline);
     art.Dot(8+side*2,1,Sun);
    }
    art.Bar(7,6,3,6,Outline);art.Bar(8,7,1,4,Sun);
    art.bitmap.WritePixels(new Int32Rect(0,0,W,H),art.pixels,W*4,0);
    frames[n]=new CroppedBitmap(art.bitmap,new Int32Rect(0,0,17,17));
    frames[n].Freeze();
   }
   return frames;
  }
  // Each paw lifts, holds and returns before the other kitten answers.
  public static double Bat(double t,bool second){
   double beat=t-(second?1.53:0);
   return PoseWeight(beat,.75,1.21,1.42,1.98)+PoseWeight(beat,3.89,4.35,4.56,5.12);
  }
  // The wrist winds up beside the bell, sweeps out and curls under the chin.
  // Draw over the cheek so the pads stay visible on every coat.
  void Swipe(int body,double beat,double wind,double reach,double lift){
   int x=R(43-5*wind+22*reach+4*lift),y=R(53-11*lift-13*reach+wind);
   int elbow=R(41+11*reach-5*wind),joint=R(body+9-5*lift-2*reach);
   int radius=4+R(2*lift);
   for(int layer=0;layer<2;layer++){
    uint arm=layer==0?Outline:fur.main;
    Stroke(42,body+2,elbow,joint,4-layer,arm);
    Stroke(elbow,joint,x,y,3-layer,arm);
    Oval(x,y,radius-layer,radius-layer,layer==0?Outline:Cream);
   }
   Bar(x-2,y-radius+1,5,1,Ivory);
   if(lift>.35){
    Oval(x,y+1,2,1,Berry);Bar(x-1,y,3,2,Rose);
    for(int i=-1;i<=1;i++)Bar(x+3*i-1,y-4+Math.Abs(i),2,2,Rose);
   }
   if(beat>.3&&beat<.52){
    int trail=x-9;
    Bar(trail-3,y+5,6,1,Ivory);Bar(trail-6,y+7,7,1,Shine);Bar(trail-1,y+9,4,1,Peach);
   }
   if(beat>.37&&beat<.59){Spark(71,20,Sun);Spark(65,16,Ivory);}
  }

  const uint Fluff=0xFFF9EE,Biscuit=0xEAAA73,Apricot=0xFAD6AE;
  // Each ear has its own flexible centreline. The tips follow each landing
  // a little later than the brow and the far ear leans forward for a listen.
  void RabbitEar(int x,int y,int side,double bend,double fold){
   for(int layer=0;layer<3;layer++){
    for(int j=0;j<=20;j++){
     double u=j/20.0;
     int cx=x+side*R(u*3+bend*u*u);
     int cy=y-R((19-11*fold)*u+2*Math.Sin(Math.PI*u));
     int r=4+(j>=6&&j<=17?1:0);
     if(layer==0)Oval(cx,cy,r,r,Outline);
     else if(layer==1)Oval(cx,cy,r-1,r-1,side<0&&j>13?Biscuit:Fluff);
     else if(j<17)Oval(cx,cy,r-3,r-3,j>12?0xF38990u:0xFFB2B2u);
    }
   }
  }
  void RabbitPaw(int x,int y,bool pads){
   Oval(x,y,4,4,Outline);Oval(x,y,3,3,Apricot);Oval(x,y-1,3,2,Fluff);
   if(pads){Bar(x-1,y,3,2,Rose);Dot(x-2,y-1,Rose);Dot(x,y-2,Rose);Dot(x+2,y-1,Rose);}
   else{Dot(x-1,y+2,Biscuit);Dot(x+1,y+2,Biscuit);}
  }
  void Rabbit(){
   double age=pet.age,profile=Math.Abs(pet.facing);
   double nap=Ease(pet.rest),walk=game==Game.Perch?0:pet.pace*(1-nap);
   double bat=game==Game.Perch?0:Math.Max(pet.bat,.81*pet.duck);
   double response=pet.point*(1-nap);
   double interest=Visitor+pet.attention;
   double hop=game==Game.Perch?0:pet.Hop;
   double air=game==Game.Perch?0:Math.Max(hop,Ease(pet.y/20)*(1-Clinging));
   double bounce=game==Game.Perch?0:Math.Sin(pet.land*Math.PI/Kitten.Landing);
   double breathe=Math.Sin(age*1.85);
   double pat=pet.pat>0?PoseWeight(3-pet.pat,0,.16,1.55,2.35):0;
   double free=(1-walk)*(1-nap)*(1-pat)*(1-air)*(1-interest)*(1-response)*(1-Clinging);
   if(game!=Game.Perch&&game!=Game.Tricks&&game!=Game.Nap)free=0;
   double wash=PoseWeight(age%19,3.05,3.95,6.25,7.1)*free;
   double sniff=PoseWeight(age%19,10.2,11.3,14.3,15.5)*free;
   int body=R(44+2*nap+bounce*2-3*air+.5*breathe+pet.skip*3+pet.duck*2);
   int x=R(38+profile*5+2*hop-2*wash+FollowBug*4+pet.lean*3+bat*2),y=R(32+breathe*.75+6*nap+3*bounce-3*air+2*wash-3*sniff-2*interest+pet.skip*4+pet.duck*3);
   int hip=R(33-profile*4),tail=hip-15;
   int puff=body-2+R(Math.Sin(age*4)*1.3-hop*3);
   for(int layer=0;layer<2;layer++)for(int i=0;i<6;i++){
    double a=Tau*i/6;
    Oval(tail+R(3*Math.Sin(a)),puff-R(3*Math.Cos(a)),4-layer,4-layer,layer==0?Outline:Apricot);
   }
   Oval(tail,puff-1,5,4,Ivory);Oval(tail-4,puff,2,2,Ivory);
   Oval(35,body,17,11,Outline);Oval(35,body,16,10,Apricot);Oval(35,body-1,15,9,Fluff);
   Oval(hip-2,body+1,9,8,Biscuit);Oval(hip-2,body,8,7,Apricot);
   Bar(hip-6,body-4,5,1,Fluff);Bar(hip-7,body-3,3,1,Fluff);
   int heel=hip-1-R(6*air)+R(Kitten.Stride*Plant(pet.step)*walk*Clinging);
   int foot=R(53-5*air-4*Clinging*walk*Math.Sin(Math.PI*Fit((pet.step-.56)/.44,0,1)));
   Oval(heel,foot,7,3,Outline);Oval(heel,foot,6,2,Fluff);
   Bar(heel+2,foot,1,2,Milk);Bar(heel+4,foot,1,2,Milk);
   for(int s=-1;s<=1;s+=2){
    double tick=(age+(s<0?.38:0))%5.4;
    double flick=PoseWeight(tick,.08,.23,.29,.62);
    double fold=Fit(.87*nap+.32*air+.24*bounce+.24*flick,0,1);
    double bend=(s<0?3:-1)+1.2*Math.Sin(age*2.5+s)+12*fold+4*flick+3*pat+sniff*(6+3*Math.Sin(age*5+s));
    RabbitEar(x+s*8,Math.Max(24,y-7),s,bend,fold);
   }
   // The reaching foreleg passes behind the chin, in front of the chest.
   int wrist=x+6+R(air*4),wristY=R(52-6*air);
   if(air>0){
    Stroke(x+1,body,wrist,wristY,3,Outline);Stroke(x+1,body,wrist,wristY,2,Fluff);
   }
   // A knotted mint neckerchief peeks out below the cheeks.
   Oval(x-4,y+11,11,4,Outline);Oval(x-4,y+11,10,3,0x298C85);Bar(x-12,y+12,16,1,0x77EAC2);
   int knot=x-14;
   Oval(knot,y+13,3,3,Outline);Oval(knot,y+13,2,2,0x58DAB0);Dot(knot-1,y+12,Ivory);
   Oval(x,y,18,13,Outline);Oval(x,y,17,12,Apricot);Oval(x,y-1,17,11,Fluff);
   for(int s=-1;s<=1;s+=2){
    Oval(x+12*s,y+3,7,7,Outline);Oval(x+12*s,y+3,6,6,Apricot);Oval(x+12*s,y+2,6,6,Fluff);
   }
   Oval(x,y+2,15,9,Fluff);
   // Tiny daisy tucked behind one ear.
   int flower=x-13,fy=y-9;
   for(int layer=0;layer<2;layer++)for(int i=0;i<5;i++){
    double a=Tau*i/5;
    Oval(flower+R(4*Math.Sin(a)),fy-R(4*Math.Cos(a)),3-layer,3-layer,layer==0?Outline:Ivory);
   }
   Oval(flower,fy,3,3,Ivory);Oval(flower,fy,2,2,0xF49436);Bar(flower-1,fy-1,3,2,Shine);
   int mid=x+R(2*profile);
   bool shut=nap>.48||wash>.4||(age+.2)%4.65<.14;
   for(int s=-1;s<=1;s+=2){
    int eye=mid+s*8+R(1.6*FollowBug+response);
    if(shut||pat>.4){
     Bar(eye-3,y+1,7,1,Outline);Bar(eye-2,y+(pat>.4?0:2),5,1,Outline);
    }else{
     Oval(eye,y,4,5,Outline);Oval(eye,y,3,4,0x53354A);
     Bar(eye-2,y+3,5,1,0xC07762);Bar(eye-1,y+4,3,1,Biscuit);
     Bar(eye-2,y-3,3,3,Ivory);Dot(eye+2,y+1,Ivory);Dot(eye+1,y+1,Ivory);
    }
    Oval(eye+s*3,y+6,3,1,0xFFA5A3);Bar(eye+s*3-1,y+5,3,1,Peach);
   }
   int nose=y+4+R(Math.Sin(age*11)*(.56+sniff));
   Bar(mid-2,nose,5,1,Berry);Bar(mid-1,nose,3,1,Rose);Bar(mid-1,nose+1,3,1,Berry);
   Dot(mid,nose+2,Outline);Dot(mid-1,nose+3,Outline);Dot(mid+1,nose+3,Outline);
   if(pat>.4){Bar(mid-2,nose+3,5,3,Outline);Bar(mid-1,nose+4,3,2,Rose);}
   for(int s=-1;s<=1;s+=2){
    double rub=wash*(11+2*Math.Sin(7*age+s)),wave=pat*(s>0?8+2*Math.Sin(age*6):5);
    int px=x+s*6+R(air*4+wave*s*.7);
    int py=R(52-6*air-rub-wave+nap);
    double gait=(pet.step+(s>0?.48:.98))%1;
    px+=R(Kitten.Stride*Plant(gait)*walk*Clinging);
    py-=R(5*Clinging*walk*Math.Sin(Math.PI*Fit((gait-.56)/.44,0,1)));
    if(s>0){
     px+=R(14*bat+(pet.pointX-px)*response);
     py-=R((game==Game.Spar?11:3)*bat+(py-pet.pointY)*response);
     if(response+bat>0){
      Stroke(x+6,body,px,py,3,Outline);Stroke(x+6,body,px,py,2,Fluff);
     }
    }
    RabbitPaw(px,py,wave>6||s>0&&response+bat>.5);
   }
   if(pat>.2){Heart(14,12+R(Math.Sin(age*4)));Spark(9,19,Shine);}
  }
  void Paint(){
   Array.Clear(pixels,0,pixels.Length);
   if(rabbit)Rabbit();else PaintCat();
   VisitorArt();
   bitmap.WritePixels(new Int32Rect(0,0,W,H),pixels,W*4,0);
  }
  public int VisiblePixels(){
   Paint();
   int count=0;
   foreach(uint pixel in pixels)if(pixel!=0)count++;
   return count;
  }
  public int WaterPixels(){
   Paint();
   int count=0;
   foreach(uint pixel in pixels){
    uint c=pixel&0xFFFFFF;
    if(c==Aqua||c==AquaMid||c==AquaDeep||c==AquaFoam||c==Porcelain||c==PorcelainShade)count++;
   }
   return count;
  }
  public int FrameChecksum(){
   Paint();
   int hash=17;
   foreach(uint pixel in pixels)hash=unchecked(hash*31+(int)(pixel&0xFFFFFF));
   return hash;
  }
  void SipBowl(int x,int y,double elapsed,double slurp){
   double arrive=PoseWeight(elapsed,0,.16,3.15,3.68);
   if(arrive<=0)return;
   int py=y+R(Math.Sin(elapsed*5.2)*slurp);
   Oval(x,py+4,9,2,Outline);
   Oval(x,py+3,8,2,Outline);
   Oval(x,py+2,7,2,Porcelain);
   Bar(x-5,py+3,10,1,PorcelainShade);
   Oval(x,py+1,9,2,Outline);
   Oval(x,py+1,8,1,Porcelain);
   Oval(x,py+1,7,1,Aqua);
   Bar(x-4,py+1,4,1,AquaFoam);
   Dot(x-5,py+1,Ivory);Dot(x+3,py+2,AquaDeep);
   double lap=slurp*(.55+.45*Math.Sin((elapsed-1.0)*14));
   if(lap>.25){
    int r=R(2+2*Math.Abs(Math.Sin(elapsed*5.5)));
    Dot(x-r,py+1,AquaFoam);Dot(x+r-1,py+1,AquaFoam);
   }
  }
  void SipTongue(int x,int y,double elapsed,double dip,double slurp){
   if(dip<=.72||slurp<=.05)return;
   double lap=slurp*(.56+.44*Math.Sin((elapsed-1.05)*15.2));
   if(lap>.08){
    int reach=R(1+3*lap);
    Bar(x+1,y+9,1,reach,Rose);
    Dot(x+1,y+9+reach,Berry);
    if(lap>.55){
     int dx=55+R(4*Math.Sin(elapsed*6.2));
     int dy=45-R(2*lap+2*Math.Abs(Math.Sin(elapsed*5.1)));
     Dot(dx,dy,AquaFoam);Dot(dx+1,dy+1,AquaMid);
    }
   }
   if(elapsed>2.85&&elapsed<3.65){
    int glint=R((elapsed-2.85)*18);
    if(glint<4){Dot(61-glint,43,AquaFoam);Dot(62-glint,44,Aqua);}
   }
  }
  void PaintCat(){
   var k=pet;
   fur=coats[coat];
   double time=k.age;
   double sipElapsed=k.sip>=0?time-k.sip:-1;
   bool sipOn=sipElapsed>=0&&sipElapsed<SipTime&&!k.Reacting&&(game==Game.Perch||k.y<=0);
   double dip=sipOn?PoseWeight(sipElapsed,.05,.62,2.75,3.5):0;
   double slurp=sipOn?PoseWeight(sipElapsed,.72,1.05,2.3,2.68):0;
   double beat=Kitten.SwipeDuration-k.swipe;
   double wind=PoseWeight(beat,0,.2,.24,.39),reach=PoseWeight(beat,.24,.425,.49,.81);
   double lift=PoseWeight(beat,0,.22,.63,Kitten.SwipeDuration);
   bool mad=k.huff>0||k.swipe>.28,happy=k.pat>0||(game==Game.Truce&&!k.Reacting);
   double air=game==Game.Perch?0:Ease(k.y/32)*(1-Clinging);
   // Space out small, grounded actions with time to return to neutral.
   // Neither the wave nor the full face-covering trick runs on a perch.
   double idle=game==Game.Perch?Still:game==Game.Tricks?(t+(second?8:0))%21:-1;
   double free=(1-Ease(k.rest))*(1-air)*(k.Reacting?0:1)*(1-k.point);
   free*=(1-Math.Min(1,Math.Max(dip,slurp)));
   bool pinned=game==Game.Perch;
   if(pinned)free*=1-Visitor;
   if(game==Game.Tricks)free*=PoseWeight(t,0,.7,20,21);
   double wave=pinned?0:free*PoseWeight(idle,.7,1.6,3.4,4.3);
   double wash=free*(pinned?PoseWeight(idle,2,3.25,6.6,7.9):PoseWeight(idle,5,6,8.7,9.7));
   double yawn=free*(pinned?PoseWeight(idle,32,33.3,34.5,36):PoseWeight(idle,10,11,11.7,12.7));
   double knead=free*(pinned?PoseWeight(idle,22,23.5,27,28.5):PoseWeight(idle,13,14,16,17));
   double peek=pinned?0:free*PoseWeight(idle,17.3,18.2,19.45,20.6);
   double bug=Visitor,track=FollowBug;
   double drop=Falling,pads=drop;
   double rest=Ease(k.rest)*(1-air);
   double local=t-(second?.32:0);
   double stretch=game==Game.Nap?PoseWeight(local,Yard.Wake+.45,15.7,16.4,17.5):0;
   double watch=k.attention,crouch=k.skip;
   // The partner raises a shorter, delayed blocking paw so that the two
   // silhouettes actually meet at the top of the batting arc.
   double swat=pinned?0:Math.Max(k.bat,.84*k.duck);
   double duck=.68*k.duck,nuzzle=k.lean;
   if(k.Reacting)stretch=watch=crouch=swat=duck=nuzzle=0;
   double land=pinned?0:Math.Sin(k.land*Math.PI/Kitten.Landing)*(1+k.impact*.38);
   double rub=wash*(.5+.5*Math.Cos(5*(idle-3.25)));
   double press=knead*Math.Sin(idle*4.2);
   double hello=wave*Math.Sin(idle*4);
   double shy=peek*PoseWeight(idle,18.5,18.85,19.05,19.35);
   crouch+=knead*.38+peek*.45;
   watch+=bug;
   double bob=Math.Sin(2*Tau*k.step)*k.pace*(1-air);
   double breath=Math.Sin(time*1.85);
   int body=R(39+5*rest+3*crouch+land*3+bob+breath*.55-air-3*stretch);
   int head=R(26+rest*13+5*crouch+land*4+bob*.85+breath*.8-air*2-swat*2
     +stretch*10+duck*5-watch*1.5+2*nuzzle);
   double side=Math.Abs(k.facing);
   double profile=side*Fit(.38+k.pace*.62+air*.6+swat+watch*.5-.5*rest-(happy||mad?.5:0),0,1);
   int cx=R(38+6*side+5*profile+swat+Math.Sin(Tau*k.step)*k.pace*.65+stretch*4+4*nuzzle-duck*5);
   body+=R(2*wind-reach);head+=R(3*wind-2*reach);cx+=R(3*reach-4*wind);
   body+=R(2*drop);
   head+=R(2*wash+2*rub+2*peek-2*yawn+drop);
   head=Math.Max(21,head);
   cx+=R(-8*drop-3*wave+rub*2+track*5-2*peek);
   if(sipOn){
    body+=R(2*dip);
    head+=R(11*dip);
    cx+=R(4*dip+Math.Sin(sipElapsed*8.4)*.6*slurp);
   }
   double point=k.point*(1-air)*(1-rest);
   double near=wave+wash+knead+peek+pads+point,far=knead+peek+pads;
   double nx=65+4*hello,ny=27-4*hello;
   double fx=29,fy=51;
   if(wash>0){nx=cx+11-5*rub;ny=head+10-9*rub;}
   if(knead>0){nx=48;ny=50+press*3;fx=34;fy=50-press*3;}
   if(peek>0){nx=cx+8;ny=head+2+shy*7;fx=cx-8;fy=head+2;}
   if(pads>0){nx=60;fx=15;ny=fy=37;}
   if(point>0){
    double blend=point/near;
    nx+=(k.pointX-nx)*blend;ny+=(k.pointY-ny)*blend;
   }
   Tail(time,body+2,rest,air,mad);
   Leg(22,body+2,false,false,air,rest,0);
   if(far==0)Leg(42,body+2,true,false,air,rest,0);
   if(pads>0){
    Leg(42,body+2,true,false,air,rest,0,far,fx,fy);
    Leg(42,body+2,true,true,air,rest,0,near,nx,ny);
   }
   Body(body,R(11-2*rest-crouch-land));
   Leg(22,body+2,false,true,air,rest,0);
   if(near==0&&swat<.45&&k.swipe==0)Leg(42,body+2,true,true,air,rest,swat+.38*stretch);
   Collar(cx-3,Math.Min(46,head+12),Math.Sin(Tau*k.step-.8)*k.pace*2-air*2);
   if(knead>0){
    Leg(42,body+2,true,false,air,rest,0,far,fx,fy);
    Leg(42,body+2,true,true,air,rest,0,near,nx,ny);
   }
   int faceX=cx+R(3*profile*(1-pads));
   Face(cx,head,time,rest>.5||stretch>.55||yawn>.45||rub>.55||land>1||dip>.35||slurp>.45,
     happy||wave>.65||knead>.7,mad,profile*(1-pads),Math.Max(yawn,.6*drop),R(track*2+point));
   if(sipOn&&sipElapsed<3.7)SipBowl(55,47,sipElapsed,slurp);
   if(sipOn)SipTongue(faceX,head,sipElapsed,dip,slurp);
   if(wash+peek+wave+point>0)Leg(42,body+2,true,true,air,rest,0,near,nx,ny);
   if(peek>0)Leg(42,body+2,true,false,air,rest,0,far,fx,fy);
   if(wave>.6){Spark(70,14+R(hello*3),Shine);}
   if(k.hang>.4&&k.hang<1.05&&game==Game.Climb){
    Spark(10,14,Shine);Spark(66,9,Ivory);
   }
   if(drop>.15){
    for(int i=0;i<4;i++){
     int x=i<2?3+i*4:72-(i-2)*4;
     int y=43-R(((time*2.6+i*.38)%1)*34);
     Bar(x,y,1,2+R(drop*6),Ivory);Dot(x,y-2,Peach);
    }
   }
   if(k.impact>0&&k.land>0){
    double u=1-k.land/Kitten.Landing;
    for(int i=-1;i<=1;i+=2){
     int x=36+i*R(17+16*Ease(u)),y=53-R(7*Math.Sin(u*Math.PI));
     int r=R(3*k.impact*Math.Sin(u*Math.PI));
     if(r>0){Oval(x,y,r+1,r,Milk);Oval(x+i*3,y+1,r,r,Ivory);Dot(x+i*4,y-4,Ivory);}
    }
   }
   if(swat>=.45)Leg(42,body+2,true,true,air,rest,swat+.38*stretch);
   if(k.swipe>0)Swipe(body,beat,wind,reach,lift);
   if(rest>.5&&k.swipe==0){
    for(int i=0;i<2;i++){
     int paw=37+i*10;
     Oval(paw,53,5,3,Outline);Oval(paw,53,4,2,Cream);
     Bar(paw-2,54,1,2,Milk);Bar(paw+1,54,1,2,Milk);
    }
   }
   if(mad){
    for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2){
     Bar(21+i*3,12+j*2,2,3,0xFF514B);Bar(21+i*2,13+j*3,3,2,0xFF514B);
    }
   }else if(happy){
    Heart(23,12+R(Math.Sin(time*2.9)*2));Spark(16,18,Shine);
   }else if(rest>.6){
    int y=15-R((time%3)*2);
    Bar(20,y,5,1,Outline);Bar(20,y+4,5,1,Outline);
    for(int j=1;j<4;j++)Dot(24-j,y+j,Outline);
   }else if(k.bat>.85&&game==Game.Spar){Spark(68,37,Sun);}
  }
  protected override void OnRender(DrawingContext d){
   if(pet==null)return;
   Paint();
   d.PushTransform(new ScaleTransform(ActualWidth/W,ActualHeight/H));
   double tilt=Clinging;
   if(tilt>0){
    // Keep the planted toes at the window edge throughout the wall walk.
    double scale=1-.19*tilt-.23*Math.Sin(Math.PI*tilt);
    d.PushTransform(new TranslateTransform(16*pet.wall*tilt,0));
    d.PushTransform(new RotateTransform(-90*pet.wall*tilt,W/2,H/2));
    d.PushTransform(new ScaleTransform(scale,scale,W/2,H/2));
   }
   if(pet.facing<0)d.PushTransform(new ScaleTransform(-1,1,W/2,H/2));
   d.DrawImage(bitmap,new Rect(0,0,W,H));
   if(pet.facing<0)d.Pop();
   if(tilt>0){d.Pop();d.Pop();d.Pop();}
   d.Pop();
  }
 }
}
}
