using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Miso {
public partial class Cat {
 public class ScreenGift {
  public string kind,id;
  public long time;
 }
 // The buttons and both renderers use the same layered vector artwork.
 static readonly Dictionary<string,DrawingImage> giftArt=new Dictionary<string,DrawingImage>();
 static DrawingImage GiftArt(string name){
  if(giftArt.Count==0){
   var shapes=Store.Json().Deserialize<Dictionary<string,string[][]>>(Store.Read("skyArt"));
   foreach(var shape in shapes){
    var drawing=new DrawingGroup();
    using(var dc=drawing.Open()){
     dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,100,100));
     foreach(var layer in shape.Value)dc.DrawGeometry(C(layer[0]),null,Geometry.Parse(layer[1]));
    }
    var image=new DrawingImage(drawing);image.Freeze();
    giftArt.Add(shape.Key,image);
   }
  }
  return giftArt[name];
 }
 Button GiftButton(string kind){
  bool flowers=kind=="flowers";
  var row=new StackPanel{Orientation=Orientation.Horizontal};
  row.Children.Add(new Image{Source=GiftArt(flowers?"bloom":"heart"),Width=22,Height=22,Margin=new Thickness(0,0,5,0)});
  string title=flowers?"Flowers":"Hearts";
  string bg=flowers?(a.night?"#303E46":"#DAEEE5"):(a.night?"#492D43":"#FFE0E5");
  string fg=flowers?(a.night?"#C6F6DD":"#235647"):(a.night?"#FFD6E1":"#883556");
  row.Children.Add(new TextBlock{Text=title,FontSize=13,Foreground=C(fg),VerticalAlignment=VerticalAlignment.Center});
  var button=Btn(row,()=>SendGift(kind),bg,fg,34);
  button.Margin=new Thickness(0,0,4,0);
  button.ToolTip="Send "+kind+" across your partner’s screen";
  System.Windows.Automation.AutomationProperties.SetName(button,"Send "+kind);
  return button;
 }
 async void SendGift(string kind){
  if(typingBlocked||chatSending||reconnecting||chatRoom==""||!ChatVisible)return;
  string room=chatRoom;
  chatSending=true;UpdateChatControls();
  try{
   var result=await MailCall("shower",kind,"",room);
   if(ChatVisible&&room==chatRoom)ChatTell(result.accepted?(kind=="flowers"?"Flowers sent.":"Hearts sent."):
    String.IsNullOrEmpty(result.error)?"Check your Room connection.":result.error);
  }finally{chatSending=false;UpdateChatControls();}
 }
 Window giftWindow;
 void ApplyGift(Mailbox box){
  var g=box.shower;
  if(!box.paired||String.IsNullOrEmpty(box.room)){
   if(giftWindow!=null)giftWindow.Close();
   return;
  }
  if(g==null||String.IsNullOrEmpty(g.id)||g.kind!="hearts"&&g.kind!="flowers")return;
  long age=Engine.Now()-g.time;
  if(age< -3000||age>=14000)return;
  string key=HistoryDigest("gift/v1:"+g.id);
  if(key==a.lastGift)return;
  a.lastGift=key;
  if(!forestTest)Save();
  if(breathing!=null||exiting)return;
  if(giftWindow!=null)giftWindow.Close();
  var surface=new GiftSurface(g.kind=="flowers",!SystemParameters.ClientAreaAnimation);
  var sky=new Window{AllowsTransparency=true,Background=Brushes.Transparent,WindowStyle=WindowStyle.None,
   ShowActivated=false,Focusable=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
   Topmost=true,IsHitTestVisible=false,Content=surface,Opacity=forestTest?0:1};
  giftWindow=sky;
  var screen=Forms.Screen.FromHandle(GetForegroundWindow()).Bounds;
  sky.SourceInitialized+=delegate{
   var h=new WindowInteropHelper(sky).Handle;
   SetWindowLong(h,GWL_EXSTYLE,GetWindowLong(h,GWL_EXSTYLE)|WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE);
   PlaceReset(h,IntPtr.Zero,screen.Left,screen.Top,screen.Width,screen.Height,0x14);
  };
  var clock=Stopwatch.StartNew();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(surface.still?2200:25)};
  timer.Tick+=delegate{
   double t=clock.Elapsed.TotalSeconds;
   if(surface.still||t>=6||exiting||breathing!=null){sky.Close();return;}
   surface.time=t;surface.InvalidateVisual();
  };
  sky.Closed+=delegate{timer.Stop();if(giftWindow==sky)giftWindow=null;};
  sky.Show();timer.Start();
 }
 sealed class GiftSurface:FrameworkElement {
  sealed class Piece {
   public double x,y,delay,duration,phase,width,spin;
   public string shape;
   public DrawingImage image;
  }
  readonly bool flowers;
  public readonly bool still;
  public double time;
  Piece[] pieces;
  public GiftSurface(bool blooms,bool reduced){flowers=blooms;still=reduced;}
  void Populate(int count,double aspect){
   int cols=Math.Max(1,(int)Math.Round(Math.Sqrt(count*aspect))),rows=(count+cols-1)/cols;
   pieces=new Piece[count*2];
   var random=new Random();
   Func<double> r=random.NextDouble;
   for(int i=0;i<pieces.Length;i++){
    double x=(i*.618034+r()*.055)%1,y=(i*.414214+r()*.09)%1;
    bool small=i>=count;
    if(flowers&&!small){
     int row=i/cols;
     x=(i%cols+.25+(row%2)*.22+r()*.32)/cols;
     y=(row+.2+r()*.38)/rows;
    }
    string shape=small?(flowers&&i%3!=0?"petal":"star"):flowers?"bloom":"heart";
    pieces[i]=new Piece{x=x,y=y,shape=shape,image=GiftArt(shape),
     delay=flowers?.95*x+.68*(1-y)+r()*.55:r()*1.9,duration=2.7+r()*1.1,
     phase=r()*6.28,width=(.45+r()*.77)*(small?.36:1),spin=r()>.5?1:-1};
   }
  }
  protected override void OnRender(DrawingContext dc){
   double w=ActualWidth,h=ActualHeight;
   if(w<=0||h<=0)return;
   double size=Math.Min(105,Math.Max(51,Math.Min(w,h)*.117));
   if(pieces==null)Populate(still?9:Math.Min(84,Math.Max(38,(int)Math.Round(w*h/(size*size)*.45))),w/h);
   foreach(var p in pieces){
    double u=still?.4:(time-p.delay)/p.duration;
    if(u<=0||u>=1)continue;
    double wave=Math.Sin(u*6.28+p.phase),drift=Math.Sin(u*Math.PI);
    bool star=p.shape=="star",bloom=p.shape=="bloom";
    double alpha=Math.Min(1,Math.Min(u*7,(1-u)*4));
    double x=p.x*w,y=p.y*h,angle=0,scale=1,tilt=1;
    if(!still){
     x+=wave*size*(bloom?.26:.55)*drift;
     if(flowers){
      y+=size*(u*u*(bloom?1.35:3)-.45*drift);
      angle=p.spin*(u*(bloom?1.75:5)+wave*.21);
      scale=1-Math.Exp(-13*u)*Math.Cos(17*u);
      if(p.shape=="petal")tilt=.25+.75*Math.Abs(Math.Cos(u*9+p.phase));
     }else{
      y=h+size-u*(h+size*2);
      x+=(.5-p.x)*w*.62*Math.Pow(1-u,4);
      angle=.32*wave;
      scale=1+.11*Math.Sin(u*18+p.phase);
     }
     if(star)scale*=.68+.32*Math.Sin(u*19+p.phase);
    }
    double s=p.width*size*scale;
    var transform=Matrix.Identity;
    transform.Rotate(angle*180/Math.PI);transform.Translate(x,y);
    dc.PushTransform(new MatrixTransform(transform));
    dc.PushOpacity(alpha*(star?.84:.96));
    dc.DrawImage(p.image,new Rect(-s*tilt/2,-s/2,s*tilt,s));
    dc.Pop();dc.Pop();
   }
  }
 }
}
}
