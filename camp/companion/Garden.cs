using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
namespace Miso {
public partial class Cat {
 static readonly string[] Seeds={"Emerald","Sakura","Honey","Frost"};
 static readonly string[][] Colors={
  new[]{"#114B4A","#227960","#51AF57","#A2DC60","#E6FFAE"},
  new[]{"#61395A","#AE477A","#EC77A2","#FFADC3","#FFE8DE"},
  new[]{"#813A3B","#C86428","#FA9C36","#FFCE61","#FFF1BC"},
  new[]{"#284264","#3476A2","#4CB9CE","#84E7ED","#E3FFFB"}
 };
 sealed class Garden:FrameworkElement{
  internal int species,stage,step,coat,mood;
  internal bool pocket,icon,still;
  static BitmapSource sunset;
  internal Garden(bool small=false,bool stamp=false){
   pocket=small;icon=stamp;ClipToBounds=true;SnapsToDevicePixels=true;
   RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
   RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
   if(sunset==null&&!small&&!stamp) sunset=Art("sunset");
  }
  DrawingContext dc;
  void P(double x,double y,double w,double h,string col){
    dc.DrawRectangle(C(col),null,new Rect(Math.Round(x),Math.Round(y),w,h));
  }
  void Dot(int x,int y,string col){
   P(x-1,y,3,1,col);P(x,y-1,1,3,col);
  }
  void Crown(int x,int y,double scale){
    var c=Colors[species];
    dc.PushTransform(new TranslateTransform(x,y));dc.PushTransform(new ScaleTransform(scale,scale));
    P(-15,-4,30,10,c[0]);P(-11,-8,22,17,c[0]);P(-7,-10,14,21,c[0]);
    P(-14,-4,27,7,c[1]);P(-11,-7,22,12,c[1]);P(-6,3,8,5,c[1]);P(7,4,4,3,c[1]);
    P(-12,-6,22,6,c[2]);P(-9,-9,16,8,c[2]);P(-9,-3,7,6,c[2]);P(1,-4,6,6,c[2]);
    P(-7,-11,10,4,c[3]);P(-10,-8,8,4,c[3]);P(-12,-5,4,3,c[3]);P(0,-8,6,3,c[3]);P(3,-4,2,2,c[3]);
    P(-7,-10,4,2,c[4]);P(-10,-7,3,2,c[4]);P(9,-2,2,2,c[2]);P(6,4,3,2,c[2]);
    dc.Pop();dc.Pop();
  }
  void Tree(double x,double y,double z){
   var c=Colors[species];
   dc.PushTransform(new TranslateTransform(x,y));
   dc.PushTransform(new ScaleTransform(z,z));
   if(stage==0){
    P(-1,-11,2,12,c[0]);P(-9,-14,6,5,c[1]);P(-6,-12,5,5,c[2]);
    P(1,-12,6,4,c[2]);P(4,-16,7,6,c[3]);P(6,-16,5,2,c[4]);P(-9,-14,5,2,c[3]);
   }else{
    double scale=.28+stage*.18;
    dc.PushTransform(new ScaleTransform(scale,scale));
    P(-4,-35,9,35,"#432938");P(-7,-6,14,6,"#432938");P(-10,-3,21,4,"#432938");
    P(-13,-27,5,8,"#432938");P(-9,-21,7,5,"#432938");P(4,-24,9,5,"#432938");P(10,-30,4,9,"#432938");
    P(-3,-32,6,30,"#A05743");P(-6,-4,11,3,"#A05743");P(-3,-16,2,12,"#E69455");P(-6,-4,4,2,"#E69455");
    int sway=still?0:(int)Math.Round(1.3*Math.Sin(step*.25));
    Crown(12+sway,-30,1.03);Crown(-14+sway,-28,.89);Crown(sway,-29,.95);Crown(sway-2,-42,1.09);
    if(stage>=4){
     Dot(-16+sway,-27,"#FFF4AD");Dot(3+sway,-41,"#FFFFFF");Dot(14+sway,-33,"#FFF6BF");
     P(-4,-25,3,3,"#FFC857");P(10,-28,2,3,"#FFECBB");P(-9,-35,2,2,"#FFFFFF");
    }
    dc.Pop();
   }
   dc.Pop();dc.Pop();
  }
  protected override void OnRender(DrawingContext ctx){
   base.OnRender(ctx);dc=ctx;if(ActualWidth<=0||ActualHeight<=0)return;
   dc.PushTransform(new ScaleTransform(ActualWidth/(pocket||icon?62:180),ActualHeight/(pocket||icon?62:86)));
   if(pocket||icon){
    if(!icon){
     P(5,52,52,5,"#27263D");P(11,56,40,5,"#40344C");
     P(4,51,54,4,"#80BF68");P(10,49,40,3,"#C7F083");
    }
    Tree(31,icon?58:52,icon?1:.89);
    if(stage==0){Dot(19,29,"#FFFFC0");Dot(39,23,"#FFFCCC");}
   }else{
    dc.DrawImage(sunset,new Rect(-47,0,258,86));
    P(0,0,180,86,"#66342559");P(0,68,180,18,"#4D101733");
    int t=still?0:step;
    for(int i=0;i<25;i++){
      int x=(i*79+13)%177,y=6+(i*23+54-t%54)%54;
      if((i+t)%16<5)Dot(x,y,"#FFFFCA");else P(x,y,1,1,"#FFD88B");
    }
    int bob=(int)Math.Round(Math.Sin(t*.18)*1.4);
    dc.PushTransform(new TranslateTransform(0,bob));
    P(32,60,116,5,"#27253D");P(39,64,101,5,"#27253D");P(46,68,83,5,"#29283E");
    P(55,72,60,5,"#31324A");P(69,76,35,4,"#31324A");P(83,79,10,4,"#27253D");
    P(38,61,102,4,"#765065");P(44,65,84,4,"#844B48");P(52,69,66,3,"#71415A");
    P(60,72,22,4,"#A96447");P(85,72,18,5,"#68485D");P(49,64,30,3,"#C37D50");P(110,66,12,3,"#AE664B");
    P(88,73,4,4,"#58C6BA");P(86,74,3,2,"#AAFFF1");P(107,69,3,3,"#9CE2DD");
    P(30,56,120,5,"#246151");P(37,57,12,7,"#318553");P(64,58,8,6,"#429658");P(122,57,7,7,"#318553");
    P(30,55,119,4,"#79BB58");P(39,52,101,5,"#91C854");P(53,50,76,3,"#BBD86D");
    P(40,53,13,2,"#D5EB8E");P(88,57,21,2,"#ACDF7A");P(128,54,10,2,"#E1F79F");
    foreach(int x in new[]{42,49,94,133,139}){P(x,50,1,5,"#447A44");Dot(x,49-x%3,x%2==0?"#FFED99":"#FFABC0");}
    P(55,54,29,2,"#437B46");P(101,55,23,2,"#427B4A");
    Tree(70,54,.91);
    dc.DrawImage(Frame(coat,mood,t%12),new Rect(90,20,46,37));
    for(int j=0;j<8;j++){
     int n=(t+7*j)%50;
     int x=50+(17*j)%39+(int)(4*Math.Sin((n+j)*.25));
     P(x,9+n,2+(j%2),1+(n%3==0?1:0),Colors[species][3]);
    }
    dc.Pop();
   }
   dc.Pop();dc=null;
  }
 }
}
}
