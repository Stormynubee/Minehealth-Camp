using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Miso {
public partial class Cat {
 const long WaterVisible=20000;
 long waterDeferredUntil,waterDeferredMark;
 const long WaterPeriod=30*60000L;
 const string WaterTitle="Water break";
 const string WaterText="Water is nearby if you’d like a sip.";
 string waterKey="";
 long waterNext=WaterPeriod,waterElapsed,waterSpan,waterEnd;
 bool waterOn,waterBlocked,waterSipPending;
 long waterLastCue=-1,waterLastDue,waterCueAt,waterBadgeAt,waterPendingUntil;
 Window waterCueWindow;
 TextBlock waterCueBody;
 Image waterBadge;
 bool waterTestMotionSet,waterTestMotion;
 bool WaterMotion(){
  if(waterTestMotionSet)return waterTestMotion;
  return SystemParameters.ClientAreaAnimation;
 }
 bool WaterCanAnimate(){
  if(exiting||yard==null||yard.cat==null)return false;
  if(!playing||PlayBlock()!=null)return false;
  if(!WaterMotion())return false;
  var k=yard.cat;
  if(k.Reacting)return false;
  if(yard.game==Game.Climb||yard.game==Game.Slide||yard.game==Game.Nap)return false;
  if(yard.game!=Game.Perch&&(k.y>0||k.vy>0||k.fall>0))return false;
  if(yard.game==Game.Perch&&k.rest>.55)return false;
  if(yard.game!=Game.Perch&&k.pace>.18)return false;
  return true;
 }
 bool WaterCanQueue(){
  if(exiting||yard==null||yard.cat==null)return false;
  if(!playing||PlayBlock()!=null||!WaterMotion())return false;
  if(yard.cat.Reacting)return false;
  if(yard.game==Game.Climb||yard.game==Game.Slide||yard.game==Game.Nap)return false;
  return true;
 }
 void StartWaterSip(){
  waterSipPending=false;
  yard.cat.sip=yard.cat.age;
  if(lead!=null)lead.InvalidateVisual();
  if(waterBadge!=null)waterBadge.Visibility=Visibility.Collapsed;
 }
 void WaterBeat(){
  if(exiting||e==null)return;
  long now=e.time;
  if(waterCueWindow!=null&&waterCueWindow.IsVisible&&now>=waterCueAt)waterCueWindow.Hide();
  if(waterBadge!=null&&waterBadge.Visibility==Visibility.Visible&&now>=waterBadgeAt)waterBadge.Visibility=Visibility.Collapsed;
  if(waterSipPending){
   if(now>waterPendingUntil||!playing||PlayBlock()!=null||!WaterMotion())waterSipPending=false;
   else if(WaterCanAnimate())StartWaterSip();
  }
  var view=Following?camp:null;
  bool focus=!Following&&a.mode=="focus";
  bool exam=e.ProtectedTime||e.slot!=null&&e.slot.kind=="exam";
  bool campQuiet=Linked&&camp.quietStudy;
  bool lecture=a.mode=="plan"&&(view==null||view.phase=="idle")&&e.slot!=null&&
    e.slot.kind=="study"&&e.slot.id!=null&&e.slot.id.StartsWith("custom-")&&!a.done.Contains(e.slot.id);
  bool paused=focus&&a.paused>0||view!=null&&view.phase=="focus"&&view.end<=0;
  if(!a.petWater||exam||campQuiet||campPlace!="pc"||paused){
   waterDeferredUntil=0;
   HideWaterCue();
  }else if(waterDeferredUntil>0){
   if(now>waterDeferredUntil)waterDeferredUntil=0;
   else if(!WaterBusy())WaterDue(waterDeferredMark);
  }
  if(paused)return;
  string key="";
  long elapsed=0,span=0,endAt=0;
  bool source=false,blocked=false;
  if(focus){
   key="focus:"+a.origin;span=e.Span;elapsed=Math.Max(0,e.Span-e.Left);
   if(elapsed>span)elapsed=span;
   endAt=now+Math.Max(0,e.Left);
   source=true;blocked=exam||campQuiet;
  }else if(lecture){
   key="slot:"+(e.day==null?"":e.day.date)+"|"+e.slot.id;
   double minutes=e.ist.TimeOfDay.TotalMinutes-e.slot.start;
   elapsed=Math.Max(0,(long)Math.Round(minutes*60000.0));
   span=(e.slot.end-e.slot.start)*60000L;
   if(elapsed>span)elapsed=span;
   endAt=now+Math.Max(0,span-elapsed);
   source=true;blocked=exam||campQuiet;
  }else if(view!=null&&view.phase=="focus"&&view.end>now){
   long minutes=Math.Max(1,view.minutes);
   span=minutes*60000L;
   long left=Math.Min(span,Math.Max(0,view.end-now));
   elapsed=span-left;
   endAt=view.end;
   key="camp:"+view.session+"|"+minutes;
   source=true;blocked=exam||campQuiet;
  }
  if(source){
   if(key!=waterKey||!waterOn||elapsed<waterElapsed-1000){
    if(key!=waterKey&&!exam&&!campQuiet&&WaterFinalDue(now)){
     waterNext+=WaterPeriod;
     WaterDue(waterSpan);
    }
    // Joining an existing block should not replay an old reminder.
    waterKey=key;waterElapsed=elapsed;waterOn=true;waterBlocked=false;
    waterNext=WaterPeriod*(1+Math.Max(0,elapsed-60000)/WaterPeriod);
    if(span>=20*60000L&&span<WaterPeriod)waterNext=span;
   }
   waterSpan=span;waterEnd=endAt;waterBlocked=blocked;
   if(blocked){
    while(waterNext<=elapsed)waterNext+=WaterPeriod;
    waterElapsed=elapsed;
    return;
   }
   if(elapsed>=waterNext){
    long due=waterNext;
    while(waterNext<=elapsed)waterNext+=WaterPeriod;
    waterElapsed=elapsed;
    WaterDue(due);
   }else waterElapsed=elapsed;
   return;
  }
  if(waterOn&&!waterBlocked&&!exam&&!campQuiet&&WaterFinalDue(now)){
   waterNext+=WaterPeriod;
   WaterDue(waterSpan);
  }
  waterKey="";waterNext=WaterPeriod;waterElapsed=0;waterSpan=0;waterEnd=0;waterOn=false;waterBlocked=false;
 }
 bool WaterFinalDue(long now){
  return waterOn&&waterEnd>0&&now>=waterEnd-1500&&now<=waterEnd+180000&&
   waterSpan>=20*60000L&&waterNext==waterSpan&&(waterLastCue<0||now-waterLastCue>=300000L);
 }
 bool WaterBusy(){
  return breathing!=null||meditationWindow!=null||checkIn!=null||dailyEditor!=null;
 }
 void WaterDue(long due){
  if(!a.petWater||campPlace!="pc")return;
  if(WaterBusy()){
   waterDeferredUntil=e.time+180000;waterDeferredMark=due;
   return;
  }
  waterDeferredUntil=0;
  if(waterLastCue>=0&&e.time>=waterLastCue&&e.time-waterLastCue<300000)return;
  waterLastCue=e.time;waterLastDue=due;
  ShowWaterCue();
  if(WaterCanAnimate())StartWaterSip();
  else{
   if(WaterCanQueue()){waterSipPending=true;waterPendingUntil=e.time+12000;}
   ShowWaterBadge();
  }
 }
 void ShowWaterCue(){
  if(exiting||campPlace!="pc")return;
  waterCueAt=e.time+WaterVisible;
  if(waterCueWindow==null){
   waterCueWindow=Glass(264,104,true);
   waterCueWindow.SizeToContent=SizeToContent.Height;
   waterCueWindow.ShowActivated=false;
   waterCueWindow.Title="Miso • Water";
   var icon=Pic(Player.WaterDrop(),20,20);
   icon.VerticalAlignment=VerticalAlignment.Top;
   icon.Margin=new Thickness(0,1,0,0);
   var dismiss=Btn("×",HideWaterCue,Paper,Muted,24,17);
   dismiss.Margin=new Thickness(5,0,0,0);dismiss.Width=27;
   dismiss.ToolTip="Dismiss";
   waterCueBody=T(WaterText,13,Ink);
   waterCueBody.LineHeight=18;
   var copy=Stack(T(WaterTitle,14,Ink,true),Gap(2),waterCueBody);
   copy.Margin=new Thickness(8,0,8,0);
   var row=new DockPanel();
   DockPanel.SetDock(icon,Dock.Left);row.Children.Add(icon);
   DockPanel.SetDock(dismiss,Dock.Right);row.Children.Add(dismiss);
   row.Children.Add(copy);
   var box=Box(row,Paper,11,14,Ink);box.Margin=new Thickness(8);box.BorderThickness=new Thickness(2);Shadow(box);
   waterCueWindow.Content=box;
   waterCueWindow.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs ev){
    if(!exiting){ev.Cancel=true;waterCueWindow.Hide();}
   };
  }
  waterCueWindow.Opacity=forestTest?0:1;
  waterCueWindow.Show();
  waterCueWindow.UpdateLayout();
  if(mini!=null&&mini.IsVisible){
   double x=mini.Left+mini.Width/2-waterCueWindow.Width/2;
   double y=mini.Top-waterCueWindow.ActualHeight+10;
   if(y<Bounds().Top)y=mini.Top+mini.Height-4;
   if(bubble!=null&&bubble.IsVisible&&bubble.Top<y+waterCueWindow.ActualHeight&&bubble.Top+4>y){
    double above=bubble.Top-waterCueWindow.ActualHeight-4;
    if(above>=Bounds().Top)y=above;
   }
   Place(waterCueWindow,x,y);
  }else{
   var area=Bounds();
   Place(waterCueWindow,area.Left+(area.Width-waterCueWindow.Width)/2,area.Top+area.Height/4);
  }
 }
 void HideWaterCue(){
  if(waterCueWindow!=null&&waterCueWindow.IsVisible)waterCueWindow.Hide();
 }
 void ShowWaterBadge(){
  if(exiting||mini==null||!mini.IsVisible)return;
  if(waterBadge==null){
   var grid=mini.Content as Grid;
   if(grid==null)return;
   waterBadge=new Image{Source=Player.WaterDrop(),Width=15,Height=15,HorizontalAlignment=HorizontalAlignment.Right,
    VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,10,30),IsHitTestVisible=false,
    ToolTip="A sip of water if you’d like"};
   RenderOptions.SetBitmapScalingMode(waterBadge,System.Windows.Media.BitmapScalingMode.NearestNeighbor);
   grid.Children.Add(waterBadge);
  }
  waterBadge.Visibility=Visibility.Visible;
  waterBadgeAt=e.time+WaterVisible;
 }
}
}
