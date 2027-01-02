using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms=System.Windows.Forms;

namespace Miso {
public partial class Cat {
 // The walking sprites plant a three-pixel-radius paw at row 53. Reserve
 // space above the head for the thought, never under the planted toes.
 const double ThoughtHeight=44,FootRows=57;
 static double PetHeight(double width){return ThoughtHeight+FootRows*width/76;}
 [StructLayout(LayoutKind.Sequential)]
 struct TrayRect {public int left,top,right,bottom;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern IntPtr FindWindow(string className,string title);
 [DllImport("user32.dll")]
 static extern bool GetWindowRect(IntPtr window,out TrayRect rect);

 static Rect WalkingArea(Rect work,double screenHeight,Int32Rect screen,TrayRect tray){
  // WPF works in DIPs. Shell_TrayWnd moves in physical pixels and the
  // work area alone does not report a temporarily revealed auto-hide bar.
  int edge=screen.Y+screen.Height;
  if(screen.Height<=0||screenHeight<=0||tray.right-tray.left<screen.Width*.75||
     tray.left>screen.X+screen.Width/4||tray.bottom<edge-2||tray.top<edge-screen.Height*.4)return work;
  double visible=Math.Max(0,edge-tray.top);
  // Leave the shell's narrow reveal strip available under the paws.
  double bottom=screenHeight*(1-visible/screen.Height);
  if(bottom<=work.Top)return work;
  // Respect other app bars and the fixed taskbar work area.
  return new Rect(work.Left,work.Top,work.Width,Math.Min(work.Bottom,bottom)-work.Top);
 }
 Rect ground;
 double nextFloorRead;
 void ReadFloor(){
  if(Seconds()<nextFloorRead)return;
  nextFloorRead=Seconds()+.025;
  Rect area=Bounds();
  if(!forestTest){
   var h=FindWindow("Shell_TrayWnd",null);
   TrayRect tray;
   if(h!=IntPtr.Zero&&GetWindowRect(h,out tray)){
    var s=Forms.Screen.PrimaryScreen.Bounds;
    area=WalkingArea(area,SystemParameters.PrimaryScreenHeight,new Int32Rect(s.Left,s.Top,s.Width,s.Height),tray);
   }
  }
  if(ground==area)return;
  ground=area;
  if(playing&&!clicked){
   // A menu or check-in pauses game time but the taskbar still moves.
   PaintPet(lead,yard.cat,mini,a.coat);
   if(yard.friend&&friendWindow!=null)PaintPet(friendArt,yard.pal,friendWindow,(a.coat+2)%5);
   if(yard.bunny!=null&&bunnyWindow!=null)PaintPet(bunnyArt,yard.bunny,bunnyWindow,0);
  }
  if(!playing&&mini!=null&&!clicked&&!double.IsNaN(mini.Left))
   Place(mini,mini.Left,a.roam||a.top<0?ground.Bottom-mini.Height:a.top);
 }
 // Clip the clear rows at the bottom without stretching or shrinking the art.
 static void FitSprite(FrameworkElement art,double unit,int rows){
  art.Margin=new Thickness(0,ThoughtHeight+(FootRows-rows)*unit,0,(rows-60)*unit);
 }
 Border Thought(){
  var cloud=new Grid{Width=112,Height=44};
  var outline=Geometry.Parse("M15 30 C1 30 0 13 13 12 C15 3 27 2 34 6 C39 -1 53 0 59 5 C67 0 79 2 83 7 C94 3 101 9 101 14 C114 17 109 32 97 31 Q87 37 79 32 Q68 37 59 33 Q50 37 41 33 Q30 37 24 31 Q18 33 15 30Z");
  cloud.Children.Add(new Path{Data=outline,Fill=C("#F2CCAA"),Stroke=C(Ink),StrokeThickness=1.6});
  cloud.Children.Add(new Path{Data=Geometry.Parse("M8 21 Q5 15 15 13 Q18 4 35 8 Q43 0 59 7 Q72 1 82 9 Q98 6 100 16 Q111 19 103 26 Q94 31 84 27 Q72 33 60 29 Q46 33 34 29 Q15 33 8 21Z"),Fill=C("#FFF6DE")});
  cloud.Children.Add(new Path{Data=Geometry.Parse("M16 16 Q18 9 26 10 M40 8 Q45 4 51 6"),Stroke=C("#FFFFFF"),StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
  foreach(var point in new[]{new Point(69,37),new Point(77,41)}){
   double d=point.Y==37?7:4;
   cloud.Children.Add(new Ellipse{Width=d,Height=d,Margin=new Thickness(point.X,point.Y-d/2,0,0),
    HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Stroke=C(Ink),StrokeThickness=1.3,Fill=C("#FFF6DE")});
  }
  miniLabel=T(a.name,14,Ink,true,true);miniLabel.TextWrapping=TextWrapping.NoWrap;
  cloud.Children.Add(new Viewbox{Child=miniLabel,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(12,8,12,14)});
  return new Border{Child=new Viewbox{Child=cloud,StretchDirection=StretchDirection.DownOnly,VerticalAlignment=VerticalAlignment.Bottom},
   Height=ThoughtHeight,MaxWidth=112,VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Center,ToolTip="Open focus room"};
 }
}
}
