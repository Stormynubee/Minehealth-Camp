using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CampForest;

namespace Miso {
public partial class Cat {
 readonly Minehealth.ForestGuard localGuard=new Minehealth.ForestGuard();
 View camp;
 bool forestTest;
 Garden island,badge;
 TextBlock forestClock,stageText;
 int forestFrame;
 string lastPanel="",lastScope="",oldPhase="idle",oldSession="";
 long previewEnd,commandSent;
 bool Linked {get{return camp!=null;}}
 bool Following {get{return Linked&&(a.mode=="plan"||camp.joint);}}
 View Current(){
  if(Following)return camp;
  return new View{session=a.mode=="plan"?"":e.Scope,minutes=a.mode=="plan"?a.forestMinutes:(int)(e.Span/60000),
   tree=a.mode=="plan"?a.seed:a.growing,phase=a.mode=="plan"?"idle":a.mode=="break"?"rest":"focus",
   left=a.paused,end=a.paused==0?a.end:0,watch=a.mode=="focus"&&a.forestWatch==e.Scope};
 }
 static long TimeLeft(View v,long now){return v.end>0?Math.Max(0,v.end-now):Math.Max(0,v.left);}
 static int Stage(View v,long now){
  if(v.phase=="rest")return 4;
  if(v.phase!="focus")return 0;
  return Store.Bound((int)Math.Floor(4.3*(1.0-TimeLeft(v,now)/(Math.Max(1,v.minutes)*60000.0))),0,4);
 }
 void ResetGardenRefs(){island=null;forestClock=null;stageText=null;}
 string PanelKey(View v){
  return String.Join("|",Following,v.session,v.phase,v.end>0,v.tree,v.watch,v.share,v.total,a.grown,a.seed,a.forestMinutes,v.online,v.invited,v.paired);
 }
 static bool Valid(View v){
  return v!=null&&v.session!=null&&v.session.Length<=64&&v.tree>=0&&v.tree<4&&v.total>=0&&v.minutes>0&&v.minutes<=180&&v.recent!=null&&v.recent.Length<=12&&v.recent.All(n=>n>=0&&n<4)&&new[]{"idle","focus","rest"}.Contains(v.phase);
 }
 void ReadForest(){
  if(forestTest)return;
  if(counts%2==0){
   var incoming=Bus.Get<View>(Bus.Frame,11);
   camp=Valid(incoming)?incoming:null;
   if(Linked&&campPlace=="pc")Bus.Send(Bus.Ready,"here");else Bus.Clear(Bus.Ready);
  }
  string effect=Bus.Read(Bus.Effect,8,true);
  if(effect=="local"&&!ForestNudgesAllowed())return;
  if(effect=="reaction"||effect=="drift"||effect=="leaf"||effect=="local")Petal(effect);
 }
 bool RequestCamp(string command){
   if(!Linked)return false;
   long now=Engine.Now();
   if(now-commandSent<800||Bus.Read(Bus.Ask,7)!=""){Tell("Waiting for Minehealth...");return false;}
   bool sent=Bus.Send(Bus.Ask,Store.Json().Serialize(new Request{session=camp.session,cmd=command,minutes=a.forestMinutes,tree=a.seed}));
   if(sent){commandSent=now;Tell(command=="leaf"?"Leaf passed to Minehealth.":command=="watch"||command=="share"?"Confirm in Minehealth.":"Updating Minehealth...");}
   else Tell("Could not reach Minehealth. Check that it is running.");
   return sent;
 }
 void ForestRefresh(){
  View v=Current();
  int level=Stage(v,e.time),seed=v.phase=="idle"?a.seed:v.tree;
  bool demo=previewEnd>e.time;
  if(subtitle!=null&&v.watch&&v.phase=="focus"){
   bool paused=v.end<=e.time||(!Following&&a.snooze>e.time);
   subtitle.Text=(paused?"Forest checks paused":v.share?"Team alerts on":"Forest reminders on")+"  \u00b7  "+e.ist.ToString("HH:mm")+" IST";
  }
  if(forestClock!=null){
   forestClock.Text=Engine.Stamp(v.phase=="idle"?a.forestMinutes*60000L:TimeLeft(v,e.time));
   stageText.Text=v.phase=="idle"?"Ready to plant":v.phase=="rest"?"Tree grown  \u00b7  Rest":(v.end==0?"Paused  \u00b7  ":"")+new[]{"Sprout","Sapling","Growing","Blooming","Canopy"}[level]+"  "+(level+1)+"/5";
  }
  if(island!=null){
   island.stage=level;island.species=seed;island.coat=a.coat;
   island.mood=demo?4:v.phase=="rest"?3:v.phase=="focus"?1:0;
  }
  if(badge!=null){
    badge.Visibility=(demo||v.phase!="idle")&&a.showTree?Visibility.Visible:Visibility.Collapsed;
    badge.species=seed;badge.stage=demo?4:level;
    badge.ToolTip=Seeds[seed]+"  \u00b7  Open forest";
  }
  if(miniLabel!=null&&v.phase!="idle")
   miniLabel.Text=(v.end==0?"Paused ":v.phase=="rest"?"Rest ":v.joint?"Duo ":"Work ")+Engine.Stamp(TimeLeft(v,e.time));
 }
 void DrawForest(){
  forestFrame=(forestFrame+1)%30000;
  if(island!=null&&island.IsVisible){island.still=!a.forestMotion;island.step=forestFrame;island.InvalidateVisual();}
  if(badge!=null&&badge.IsVisible){badge.still=!a.forestMotion;badge.step=forestFrame;badge.InvalidateVisual();}
 }
 // Forest alerts are explicitly enabled per session. Camp already counts
 // a successful handoff as delivered, even when the coach is enabled.
 bool ForestNudgesAllowed(){
  var v=Current();
  return v.phase=="focus"&&v.watch&&v.end>e.time&&a.snooze<=e.time&&campPlace=="pc"&&
   breathing==null&&meditationWindow==null&&!e.ProtectedTime&&(!Linked||!camp.quietStudy);
 }
 void ForestBeat(){
   View v=Current();
   bool focus=v.phase=="focus"&&v.end>e.time;
   if(oldPhase=="focus"&&v.phase=="rest"&&v.session==oldSession&&Following)Petal("grown");
   oldPhase=v.phase;oldSession=v.session;
   if(lastScope!=e.Scope){lastScope=e.Scope;watch.Clear();}
   bool controlled=focus&&v.watch;
   if(!Following&&ForestNudgesAllowed()){
    localGuard.Set(v.end,v.session,a.extra??"",a.allBrowsers);
    if(localGuard.Poll()!="")Petal("local");
   }else localGuard.Set(0,"","",false);
   CoachBeat();
   if(!a.coaching&&!controlled&&e.OnDuty){
     string app=watch.Sample(e,Watch.Foreground());
     if(app!="")Nudge(app);
   }else watch.Clear();
   if(page==5&&panel!=null&&panel.IsVisible&&lastPanel!=PanelKey(v))Open(5);
 }
 void Plant(){
   if(Current().phase!="idle")return;
   if(Following){RequestCamp("start");return;}
   e.Begin("focus",a.forestMinutes);Play(4);Update();
 }
 void PauseForest(){
  var v=Current();
  if(v.joint||v.phase=="idle")return;
  if(Following)RequestCamp(v.end==0?"resume":"pause");
  else{e.Pause();Update();}
 }
 void StopForest(){
   var v=Current();
   if(v.joint||v.phase=="idle"||!Confirm(v.phase=="rest"?"Finish this rest? Your tree is saved.":"End this round? An unfinished tree won't count."))return;
   if(Following)RequestCamp("reset");
   else{e.Reset();Update();}
 }
 void GuardSwitch(bool on){
   if(Following){RequestCamp(on?"watch":"off");return;}
   if(a.mode!="focus")return;
   a.forestWatch=on?e.Scope:"";if(on)a.snooze=0;
   localGuard.Set(0,"","",false);Update();
 }
 void Petal(string kind){
  if(exiting||campPlace!="pc")return;
  previewEnd=Engine.Now()+5200;
  Play(kind=="local"?2:4);
  if(miniPet!=null&&a.forestMotion&&SystemParameters.ClientAreaAnimation){
   var leap=new DoubleAnimationUsingKeyFrames();
   double[] y={0,-13,0,-7,0};
   for(int i=0;i<y.Length;i++)leap.KeyFrames.Add(new EasingDoubleKeyFrame(y[i],KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i*155)),new QuadraticEase{EasingMode=EasingMode.EaseOut}));
   var move=new TranslateTransform();miniPet.RenderTransform=move;move.BeginAnimation(TranslateTransform.YProperty,leap);
  }
  ForestRefresh();
  if(mini==null||forestTest||kind=="reaction")return;
  if(bubble==null){bubble=Glass(277,145,true);bubble.SizeToContent=SizeToContent.Height;bubble.ShowActivated=false;}
  string session=camp==null?"":camp.session;
  bubble.Content=PetalCard(kind,session);balloonTo=Engine.Now()+16000;
  Place(bubble,mini.Left+mini.Width/2-139,mini.Top-146);bubble.Show();bubble.UpdateLayout();
  Place(bubble,mini.Left+mini.Width/2-139,mini.Top>bubble.ActualHeight?mini.Top-bubble.ActualHeight+11:mini.Top+mini.Height-5);
  if(a.forestMotion&&SystemParameters.ClientAreaAnimation)bubble.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(220)));
 }
 UIElement PetalCard(string kind,string session){
  string title=kind=="drift"?"Send a little support?":kind=="leaf"?"A leaf from your teammate":kind=="grown"?"Your tree grew!":kind=="demo"?"Practice nudge":"Your tree is waiting";
  string line=kind=="drift"?"Your teammate got distracted.":kind=="leaf"?"One small step. Keep growing together.":kind=="grown"?"Stretch, rest and enjoy the view.":kind=="demo"?"Only you see this preview.":"Ready to return? Start with one line.";
  var dismiss=Btn("OK",()=>bubble.Hide(),Light,Ink,30,12);
  Button main=kind=="drift"?Btn("Send a leaf",()=>{
    if(!Linked||!camp.joint||camp.session!=session||camp.phase!="focus"||camp.end<=Engine.Now()){bubble.Hide();return;}
    if(RequestCamp("leaf")){Play(4);bubble.Hide();}
  },Mint,Ink,32,13):Btn("Open forest",()=>Open(5),Mint,Ink,32,13);
  var sprout=new Garden(false,true){Width=38,Height=38,species=kind=="leaf"?1:0,stage=4,still=true};
  var box=Box(Stack(Pair(T(title,15,Ink,true),sprout),T(line,13,Muted),Gap(9),Row(main,dismiss)),Paper,12,16,Ink);
  box.Margin=new Thickness(8);box.BorderThickness=new Thickness(2);Shadow(box);
  return box;
 }
 UIElement ForestPage(){
  var v=Current();lastPanel=PanelKey(v);
  bool live=v.phase!="idle",joint=v.joint;
  var zone=Following?(joint?"TOGETHER": "MINEHEALTH"):"ON THIS PC";
  var title=Pair(T("Miso\u2019s forest",20,Ink,true),Label(zone,Mint,Teal));
  island=new Garden{Height=170,Cursor=Cursors.Hand,ToolTip="Preview Miso's nudge"};
  island.MouseLeftButtonUp+=delegate{Petal("demo");};
  var picture=Box(island,"#251E40",0,3,"#251E40");
  forestClock=T("",31,White,true);forestClock.FontFamily=new FontFamily("Consolas");
  stageText=T("",13,"#CBF4DF",true,true);
  var strip=Box(Pair(forestClock,stageText),"#251E40",0,0,"#251E40");strip.Padding=new Thickness(12,5,13,8);
  var p=Padded(title,Gap(8),picture,strip,Gap(10));
  Action<UIElement> add=x=>p.Children.Add(x);
  if(!live){
    add(Row(Enumerable.Range(0,4).Select(i=>(UIElement)Btn(Seeds[i],()=>{a.seed=i;Update();},i==a.seed?Colors[i][3]:Light,Ink,33,12)).ToArray()));
    add(Gap(7));
    add(Row(new[]{25,45,60,90,120}.Select(m=>(UIElement)Btn(m+" min",()=>{a.forestMinutes=m;Update();},m==a.forestMinutes?Ink:Light,m==a.forestMinutes?White:Ink,32,12)).ToArray()));
    add(Gap(9));add(Btn("Plant "+Seeds[a.seed]+"   \u00b7   "+a.forestMinutes+" min",Plant,Mint,Ink,39));
  }else if(joint){
    add(Row(Btn("Open Room",()=>RequestCamp("together"),Ink,White),Btn("Send a leaf",()=>{if(RequestCamp("leaf"))Play(4);},Mint)));
    if(v.phase=="rest")((Grid)p.Children[p.Children.Count-1]).Children[1].IsEnabled=false;
  }else add(Row(Btn(v.end==0?"Resume":"Pause",PauseForest,Ink,White),Btn(v.phase=="rest"?"Finish break":"End round",StopForest,Light)));
  add(Gap(8));
  if(v.phase=="focus"){
    if(v.end>0||v.watch){
      add(Btn(v.watch?"Stop forest reminders":"Enable forest reminders",()=>GuardSwitch(!v.watch),v.watch?Blush:Mint,Ink,34,13));
      if(v.watch&&joint){
       add(Gap(6));
       add(Btn(v.share?"Stop team alerts":"Notify my teammate this session",()=>RequestCamp(v.share?"private":"share"),v.share?Blush:Light,Ink,34,13));
      }
      add(Gap(5));add(T(v.watch&&v.share?"A distraction signal is shared. No titles or app names.":"Local checks after 30 seconds in a selected app. Five minutes between nudges.",12,Muted));
    }else add(T("Paused. Forest reminders resume with this round.",13,Muted));
    add(Gap(8));
  }
  if(Linked&&!joint){
   add(Btn(camp.invited?"Focus invite   \u00b7   Open Room":camp.paired?"Open Room":"Pair in Room",()=>RequestCamp("together"),Light,Teal,32,13));add(Gap(9));
  }
  add(Pair(T("Tree collection",15,Ink,true),T((a.grown+(Linked?camp.total:0))+" grown",13,Teal,true)));
  var recent=new List<int>();
  if(Linked)recent.AddRange(camp.recent);recent.AddRange(a.harvest);
  int offset=0;
  for(int i=0;i<2;i++){
    var row=new List<UIElement>();
    for(int j=0;j<6;j++,offset++){
     if(offset<recent.Count)row.Add(Box(new Garden(false,true){species=recent[offset],stage=4,still=true,Height=40,ToolTip=Seeds[recent[offset]]},Light,2,6,Line));
     else row.Add(Box(T("\u00b7",19,Muted,true,true),Light,1,6,Line));
    }
    add(Gap(5));var r=Row(row.ToArray());r.Height=45;add(r);
  }
  add(Gap(8));
  add(T(Linked?camp.total+" in Minehealth  \u00b7  "+a.grown+" on this PC":"Local trees stay in Miso. Open Minehealth 3.4 for synced timers and team alerts.",12,Muted));
  add(Gap(10));add(Row(Btn("Preview nudge",()=>Petal("demo"),Blush,Ink,34,13),Btn("Settings",()=>Open(3),Light,Ink,34,13)));
  add(Gap(7));add(Check("Show a tree by the floating cat",a.showTree,on=>{a.showTree=on;Save();Refresh();}));
  add(Check("Animate tree and nudge effects",a.forestMotion,on=>{a.forestMotion=on;Save();Refresh();}));
  if(!Following){
   add(Check("Count all common browsers in local forest rounds",a.allBrowsers,on=>{a.allBrowsers=on;Save();}));
  }
  add(T("YouTube is recognized by the active window title. Discord, Steam, Roblox and several social apps also count. Study videos can trigger a nudge.",12,Muted));
  add(Gap(6));add(T(Following?"Use Minehealth distraction settings for the app list. The original Focus watch is independent.":"Extra processes use Miso Settings. The original Focus watch is independent.",12,Muted));
  ForestRefresh();return p;
 }
}
}
