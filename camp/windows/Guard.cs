using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace Minehealth {
sealed class LeafPopup:Form{
 readonly System.Windows.Forms.Timer frames=new System.Windows.Forms.Timer{Interval=40};
 readonly Stopwatch watch=Stopwatch.StartNew();readonly string head,body;
 readonly Bitmap sprite;readonly bool motion;
 public LeafPopup(string title,string message,bool animate,Action open){
 head=title;body=message;motion=animate;
 FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
 ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;Width=356;Height=110;
 var b=Screen.PrimaryScreen.WorkingArea;Location=new Point(b.Right-Width-20,b.Bottom-Height-20);
 sprite=new Bitmap(Path.Combine(Boot.Dir,"web","cat0.png"));
 BackColor=Color.FromArgb(20,26,45);Cursor=Cursors.Hand;
 Click+=(s,e)=>{Close();open();};
 frames.Tick+=(s,e)=>{if(watch.ElapsedMilliseconds>=6800){Close();return;}Invalidate();};
 FormClosed+=(s,e)=>{frames.Dispose();sprite.Dispose();};frames.Start();
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000;return p;}}
 protected override void OnPaint(PaintEventArgs ev){
 var g=ev.Graphics;double t=motion?watch.Elapsed.TotalSeconds:0;
 using(var border=new Pen(Color.FromArgb(147,220,178),3))g.DrawRectangle(border,1,1,Width-3,Height-3);
 for(int i=0;i<14;i++){int x=10+(i*31)%96,y=100-(int)((t*28+i*17)%92);g.FillRectangle(i%2==0?Brushes.LightGreen:Brushes.LightPink,x,y,3,3);}
 g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
 g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
 int w=sprite.Width/12,h=sprite.Height/9;
 g.DrawImage(sprite,new Rectangle(7,16-(int)(Math.Sin(t*5)*5),99,78),new Rectangle(((int)(t*9)%12)*w,4*h,w,h),GraphicsUnit.Pixel);
 using(var f=new Font("Segoe UI",12,FontStyle.Bold))g.DrawString(head,f,Brushes.Honeydew,115,20);
 using(var f=new Font("Segoe UI",10))g.DrawString(body,f,Brushes.LightSteelBlue,new RectangleF(116,49,225,55));
 }
}
}
