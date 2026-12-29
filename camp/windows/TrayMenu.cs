using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Windows.Forms;

namespace Minehealth {
public sealed class TrayPopup : Form {
 const int BaseW=252,BaseH=174,HeaderH=76,ItemX=8,ItemW=BaseW-16,ItemH=38,OpenY=84,QuitY=128;
 static readonly Color Ink=Color.FromArgb(0x39,0x25,0x3C),Muted=Color.FromArgb(0x76,0x5A,0x66),
  Paper=Color.FromArgb(0xFF,0xF9,0xEE),Light=Color.FromArgb(0xF7,0xEA,0xDB),Blush=Color.FromArgb(0xFF,0xDB,0xCA),
  Mint=Color.FromArgb(0xB0,0xE4,0xCD),Line=Color.FromArgb(0xEA,0xD6,0xC4),Gold=Color.FromArgb(0xFF,0xCF,0x66),Edge=Color.FromArgb(0x55,0x39,0x51);
 readonly float s;
 readonly Action open,quit;
 int hover=-1;
 readonly float[] fade=new float[2];
 readonly Timer anim=new Timer{Interval=15};
 Bitmap cat;
 public TrayPopup(Action open,Action quit){
  this.open=open;this.quit=quit;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
  BackColor=Paper;DoubleBuffered=true;KeyPreview=true;
  using(var g=Graphics.FromHwnd(IntPtr.Zero))s=g.DpiX/96f;
  Width=(int)Math.Round(BaseW*s);Height=(int)Math.Round(BaseH*s);
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
  try{using(var st=Assembly.GetExecutingAssembly().GetManifestResourceStream("menucat"))if(st!=null)cat=new Bitmap(st);}catch{}
  anim.Tick+=delegate{StepHover();};
  Deactivate+=(o,e)=>Close();
  MouseMove+=delegate(object o,MouseEventArgs e){int h=HitTest(e.Location);if(h!=hover){hover=h;anim.Start();}};
  MouseLeave+=delegate{if(hover!=-1){hover=-1;anim.Start();}};
  MouseClick+=delegate(object o,MouseEventArgs e){
   if(e.Button!=MouseButtons.Left)return;
   int h=HitTest(e.Location);
   if(h<0)return;
   Close();
   if(h==0)open();else quit();
  };
  KeyDown+=delegate(object o,KeyEventArgs e){
   if(e.KeyCode==Keys.Escape){Close();e.Handled=true;}
   else if(e.KeyCode==Keys.Down||e.KeyCode==Keys.Up){hover=hover==0?1:0;anim.Start();e.Handled=true;}
   else if(e.KeyCode==Keys.Enter){int h=hover<0?0:hover;Close();if(h==0)open();else quit();e.Handled=true;}
  };
 }
 protected override CreateParams CreateParams{
  get{var cp=base.CreateParams;cp.ClassStyle|=0x20000;return cp;}
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);UpdateShape();}
 protected override void OnResize(EventArgs e){base.OnResize(e);UpdateShape();}
 void UpdateShape(){
  if(Width<=0||Height<=0)return;
  using(var p=Rounded(new RectangleF(0,0,Width,Height),13*s))Region=new Region(p);
 }
 protected override void OnPaint(PaintEventArgs e){
  DrawCard(e.Graphics,s,hover,fade);
 }
 void StepHover(){
  bool moving=false;
  for(int i=0;i<2;i++){
   float target=i==hover?1f:0f;
   if(Math.Abs(fade[i]-target)>0.005f){fade[i]+=Math.Sign(target-fade[i])*0.16f;if(Math.Abs(fade[i]-target)<=0.02f)fade[i]=target;moving=true;}
  }
  Invalidate();
  if(!moving)anim.Stop();
 }
 int HitTest(Point p){
  float x=p.X/s,y=p.Y/s;
  if(x<ItemX||x>ItemX+ItemW)return -1;
  if(y>=OpenY&&y<OpenY+ItemH)return 0;
  if(y>=QuitY&&y<QuitY+ItemH)return 1;
  return -1;
 }
 public void ShowNear(Point cursor){
  var wa=Screen.FromPoint(cursor).WorkingArea;
  int x=Math.Min(Math.Max(wa.Left+4,cursor.X-Width+14),wa.Right-Width-4);
  int y=Math.Min(Math.Max(wa.Top+4,cursor.Y-Height+12),wa.Bottom-Height-4);
  Location=new Point(x,y);
  Show();Activate();Focus();
 }
 public static Bitmap Preview(float scale,int hoverIndex){
  var bmp=new Bitmap((int)Math.Round(BaseW*scale),(int)Math.Round(BaseH*scale),PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(bmp)){
   var pop=new TrayPopup(delegate{},delegate{});
   var fade=new float[]{hoverIndex==0?1:0,hoverIndex==1?1:0};
   pop.DrawCard(g,scale,hoverIndex,fade);
   pop.Dispose();
  }
  return bmp;
 }
 public static GraphicsPath Rounded(RectangleF r,float radius){
  float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));
  var p=new GraphicsPath();
  p.AddArc(r.X,r.Y,d,d,180,90);
  p.AddArc(r.Right-d,r.Y,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
  p.AddArc(r.X,r.Bottom-d,d,d,90,90);
  p.CloseFigure();
  return p;
 }
 void DrawCard(Graphics g,float sc,int hov,float[] alpha){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.Clear(Paper);
  var full=new RectangleF(0.75f*sc,0.75f*sc,BaseW*sc-1.5f*sc,BaseH*sc-1.5f*sc);
  using(var path=Rounded(full,13*sc))using(var bg=new SolidBrush(Paper))g.FillPath(bg,path);
  var head=new RectangleF(1*sc,1*sc,BaseW*sc-2*sc,(HeaderH-1)*sc);
  using(var clip=Rounded(full,13*sc)){
   g.SetClip(clip);
   using(var lg=new LinearGradientBrush(head,Light,Blush,0f))g.FillRectangle(lg,head);
   g.ResetClip();
  }
  using(var line=new Pen(Line,1*sc))g.DrawLine(line,0,HeaderH*sc,BaseW*sc,HeaderH*sc);
  // soft pixel sparkles on the right of the header
  using(var spark=new SolidBrush(Color.FromArgb(190,0xE4,0xA8,0x50))){
   float[][] stars={new float[]{BaseW-40,18,2},new float[]{BaseW-27,30,1.5f},new float[]{BaseW-50,42,1.5f}};
   foreach(var st in stars){
    float x=st[0]*sc,y=st[1]*sc,w=st[2]*sc;
    g.FillRectangle(spark,x-w/2,y-w*1.6f,w,w*3.2f);
    g.FillRectangle(spark,x-w*1.6f,y-w/2,w*3.2f,w);
   }
  }
  if(cat!=null){
   var old=g.InterpolationMode;g.InterpolationMode=InterpolationMode.NearestNeighbor;
   var dst=new Rectangle((int)(18*sc),(int)(18*sc),(int)(48*sc),(int)(38*sc));
   g.DrawImage(cat,dst);
   g.InterpolationMode=old;
  }
  using(var title=new Font("Segoe UI",15.5f*sc,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var sub=new Font("Segoe UI",9.5f*sc,FontStyle.Regular,GraphicsUnit.Pixel))
  using(var ink=new SolidBrush(Ink))using(var muted=new SolidBrush(Muted)){
   g.DrawString("Minehealth",title,ink,70*sc,19*sc);
   g.DrawString("Base camp  ·  reminders running",sub,muted,70.5f*sc,42*sc);
  }
  DrawItem(g,sc,0,OpenY,hov==0?alpha[0]:alpha[0],"Open Minehealth",true);
  DrawItem(g,sc,1,QuitY,hov==1?alpha[1]:alpha[1],"Quit",false);
  using(var pen=new Pen(Edge,1.5f*sc))using(var border=Rounded(full,13*sc))g.DrawPath(pen,border);
 }
 void DrawItem(Graphics g,float sc,int index,int y,float a,string label,bool home){
  var r=new RectangleF((ItemX+3)*sc,y*sc,(ItemW-6)*sc,(ItemH-2)*sc);
  if(a>0.005f){
   using(var path=Rounded(r,8*sc))using(var fill=new SolidBrush(Color.FromArgb((int)(Math.Min(1f,a)*255),Mint)))g.FillPath(fill,path);
  }
  float cy=(y+ItemH/2f)*sc;
  float ix=22*sc;
  using(var pen=new Pen(Ink,1.7f*sc)){
   pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
   if(home){
    float w=16*sc,h=15*sc;
    g.DrawLines(pen,new[]{new PointF(ix,cy+1*sc),new PointF(ix+w/2,cy-h/2),new PointF(ix+w,cy+1*sc)});
    g.DrawLines(pen,new[]{new PointF(ix+3*sc,cy+5*sc),new PointF(ix+3*sc,cy+h/2+1*sc),new PointF(ix+w-3*sc,cy+h/2+1*sc),new PointF(ix+w-3*sc,cy+5*sc)});
   }else{
    float w=8*sc;
    g.DrawArc(pen,ix+2*sc,cy-7*sc,w*2-4*sc,w*2-4*sc,-55,290);
    g.DrawLine(pen,ix+w,cy-8*sc,ix+w,cy);
   }
  }
  using(var font=new Font("Segoe UI",13.5f*sc,home?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var brush=new SolidBrush(Ink))
  using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=StringAlignment.Near}){
   g.DrawString(label,font,brush,new RectangleF(46*sc,y*sc,ItemW*sc-50*sc,ItemH*sc),fmt);
  }
 }
 protected override void Dispose(bool disposing){
  if(disposing){anim.Dispose();if(cat!=null){cat.Dispose();cat=null;}}
  base.Dispose(disposing);
 }
}
}
