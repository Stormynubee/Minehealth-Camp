using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Media.Effects;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Miso {
public partial class Cat {
 const string Ink="#39253C",Muted="#765A66",Paper="#FFF9EE",Light="#F7EADB",Blush="#FFDBCA",Red="#BE4A4F",Gold="#FFCF66",Mint="#B0E4CD",Teal="#196555",White="#FFFFFF",Line="#EAD6C4";
 static Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
 static SolidColorBrush C(string s){
  if(!brushes.ContainsKey(s)){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(s);b.Freeze();brushes[s]=b;}return brushes[s];
 }
 static BitmapSource Art(string id){
   var x=new BitmapImage();x.BeginInit();x.CacheOption=BitmapCacheOption.OnLoad;x.StreamSource=new MemoryStream(Store.Bytes(id));x.EndInit();x.Freeze();return x;
 }
 static BitmapSource[] atlas=new BitmapSource[5];static BitmapSource[,,] frames=new BitmapSource[5,9,12];
 static BitmapSource Frame(int k,int mood,int f){
    if(atlas[k]==null)atlas[k]=Art("cat"+k);
    if(frames[k,mood,f]==null){var b=new CroppedBitmap(atlas[k],new Int32Rect(76*f,60*mood,76,60));b.Freeze();frames[k,mood,f]=b;}
    return frames[k,mood,f];
 }
 static Image Pic(ImageSource src,double w=Double.NaN,double h=Double.NaN){
  var p=new Image{Width=w,Height=h,Source=src,Stretch=Stretch.Fill,SnapsToDevicePixels=true};
  RenderOptions.SetBitmapScalingMode(p,BitmapScalingMode.NearestNeighbor);return p;
 }
 static TextBlock T(string text,double size=14,string col=Ink,bool bold=false,bool center=false){
  return new TextBlock{Text=text,FontSize=size,FontFamily=new FontFamily(bold?"Segoe UI Semibold":"Segoe UI"),Foreground=C(col),TextWrapping=TextWrapping.Wrap,TextAlignment=center?TextAlignment.Center:TextAlignment.Left,VerticalAlignment=VerticalAlignment.Center,LineStackingStrategy=LineStackingStrategy.MaxHeight};
 }
 static Border Box(UIElement child,string color=White,double padding=12,double radius=14,string stroke=Line){
   return new Border{Child=child,Background=C(color),CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding),BorderBrush=C(stroke),BorderThickness=new Thickness(stroke==color?0:1.2)};
 }
 static StackPanel Stack(params UIElement[] els){var p=new StackPanel();foreach(var el in els)if(el!=null)p.Children.Add(el);return p;}
 static Border Gap(double v){return new Border{Height=v};}
 static Grid Row(params UIElement[] items){
  Grid g=new Grid();int i=0;
  foreach(UIElement it in items){
   if(i!=0){g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(7)});i++;}
   g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
   Grid.SetColumn(it,i++);g.Children.Add(it);
  }
  return g;
 }
 static DockPanel Pair(UIElement left,UIElement right){
  var d=new DockPanel();DockPanel.SetDock(right,Dock.Right);d.Children.Add(right);d.Children.Add(left);return d;
 }
 static ControlTemplate Rounded=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'><Border x:Name='B' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10' Padding='{TemplateBinding Padding}'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Opacity' Value='.83'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Opacity' Value='.6'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='B' Property='Opacity' Value='.52'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 static Button Btn(object label,Action act,string bg=Light,string fg=Ink,double h=36,double size=14){
  var b=new Button{Content=label,MinHeight=h,Padding=new Thickness(9,4,9,4),Background=C(bg),Foreground=C(fg),BorderThickness=new Thickness(0),Template=Rounded,FontFamily=new FontFamily("Segoe UI Semibold"),FontSize=size,HorizontalContentAlignment=HorizontalAlignment.Center,Cursor=Cursors.Hand};
  b.RenderTransformOrigin=new Point(.5,.5);
   var bounce=new ScaleTransform();b.RenderTransform=bounce;
   b.Click+=delegate{
    if(SystemParameters.ClientAreaAnimation){
     var curve=new DoubleAnimationUsingKeyFrames();
     double[] scales={.945,1.025,1};
     for(int i=0;i<3;i++)curve.KeyFrames.Add(new EasingDoubleKeyFrame(scales[i],KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i*95)),new QuadraticEase{EasingMode=EasingMode.EaseOut}));
     curve.FillBehavior=FillBehavior.Stop;
     bounce.BeginAnimation(ScaleTransform.ScaleXProperty,curve);bounce.BeginAnimation(ScaleTransform.ScaleYProperty,curve);
    }
    act();
   };return b;
 }
 static CheckBox Check(string label,bool initial,Action<bool> change){
  var b=new CheckBox{FontSize=14,Foreground=C(Ink),IsChecked=initial,Margin=new Thickness(1,6,1,6),Cursor=Cursors.Hand,VerticalContentAlignment=VerticalAlignment.Center,Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,MaxWidth=308,Margin=new Thickness(5,0,0,0)}};
  b.Click+=delegate{change(b.IsChecked==true);};return b;
 }
 static TextBox Input(string s,int len=50){
  return new TextBox{Text=s,MaxLength=len,Padding=new Thickness(10,7,10,7),Background=C(White),BorderBrush=C(Line),Foreground=C(Ink),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center,MinHeight=36};
 }
 static Border Label(string s,string bg=Mint,string col=Teal){
  var b=Box(T(s,12,col,true,true),bg,0,8,bg);b.Padding=new Thickness(10,4,10,4);b.HorizontalAlignment=HorizontalAlignment.Left;return b;
 }
 static Window Glass(double w,double h,bool top){
  return new Window{Width=w,Height=h,Title="Miso • Study cat",AllowsTransparency=true,WindowStyle=WindowStyle.None,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=top,FontFamily=new FontFamily("Segoe UI"),UseLayoutRounding=true,SnapsToDevicePixels=true,WindowStartupLocation=WindowStartupLocation.Manual};
 }
 static ScrollViewer Scroll(UIElement el){return new ScrollViewer{Content=el,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly};}
 static void Shadow(Border b){b.Effect=new DropShadowEffect{BlurRadius=15,Opacity=.23,ShadowDepth=3,Color=Color.FromRgb(58,25,47)};}
 Image roomPet,miniPet;Window mini,panel,bubble;
 TextBlock clock,underClock,subtitle,miniLabel,notice,aiChatTitle;Border fill;
 ScrollViewer body,aiScroll;
 StackPanel aiMessages;
 TextBox aiQuestion;
 int page=0,frame,action=-1;long actionTo,balloonTo,noticeTo;
 string[] coats={"Calico","Ginger","Tuxedo","Cloud","Sakura"};
 string[] modes={"Gentle","Friendly","Firm"};
 UIElement Room(){
  Grid grid=new Grid{Height=145,ClipToBounds=true,Background=C(Blush),Cursor=Cursors.Hand};
  grid.Children.Add(Pic(Art("room")));
  roomPet=Pic(Frame(a.coat,Pose(),frame),146,115);roomPet.Margin=new Thickness(12,15,0,0);grid.Children.Add(roomPet);
  grid.MouseLeftButtonUp+=delegate{Play(4);};grid.ToolTip="Scratch behind the ears";
  return grid;
 }
 void Play(int how){action=how;actionTo=Engine.Now()+(how==5?6500:3400);Animate();}
 int Pose(){
  if(Engine.Now()<actionTo)return action;
  if(aiBusy)return 6;
  if(e.Kind=="break"||e.Kind=="rest"||e.Kind=="away"||a.paused>0)return 3;
  if(e.Kind=="focus"||e.Kind=="study"&&!a.done.Contains(e.slot.id))return 1;
  return 0;
 }
 void Animate(){
  DrawForest();AnimateStamp();var p=Pose();
  if(miniPet!=null){
   if(p==0&&mini!=null&&mini.IsMouseOver){var x=Mouse.GetPosition(miniPet).X; p=x<miniPet.ActualWidth*.45?7:8;}
   miniPet.Source=Frame(a.coat,p,frame);
   FitSprite(miniPet,PetScale(a.size),p==1?59:p==3&&frame==0?56:55);
  }
  if(roomPet!=null)roomPet.Source=Frame(a.coat,p,frame);
 }
 UIElement Page(int n){
  goalButton=coachSleep=null;coachStatus=goalStatus=null;ResetGardenRefs();ResetPartner();page=n;pacing=null;roomPet=null;clock=null;aiChatTitle=null;aiMessages=null;aiQuestion=null;
  var h=Btn("—",Hide,Light,Ink,30,16);h.Width=36;h.ToolTip="Back to desktop cat";
  var right=Btn("⋯",Menu,Light,Ink,30,17);right.Width=36;right.Margin=new Thickness(0,0,7,0);right.ToolTip="Quick actions";
  var left=Stack(T(n==7?"Mochi":a.name,19,Ink,true),subtitle=T("Your study cat",12,Muted));
  FrameworkElement avatar=n==7?(FrameworkElement)MochiPortrait(52):Pic(Frame(a.coat,0,0),52,41);avatar.Margin=new Thickness(0,0,4,0);
  var title=new DockPanel{Margin=new Thickness(12,8,14,9),Cursor=Cursors.SizeAll};
  DockPanel.SetDock(h,Dock.Right);DockPanel.SetDock(right,Dock.Right);title.Children.Add(h);title.Children.Add(right);title.Children.Add(avatar);title.Children.Add(left);
  title.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs evt){if(panel!=null&&evt.ButtonState==MouseButtonState.Pressed)panel.DragMove();};
  string[] tabs={"Focus","Forest","AI chat","My cat","Settings"};int[] pages={0,5,1,2,3};
  var nav=Row(Enumerable.Range(0,5).Select(j=>(UIElement)Btn(tabs[j],()=>Open(pages[j]),pages[j]==page?Ink:Paper,pages[j]==page?White:Muted,35,12)).ToArray());
  nav.Margin=new Thickness(13,0,13,10);
  var head=Stack(title,nav);
  notice=T("",13,Teal,true,true);notice.Visibility=Visibility.Collapsed;notice.Margin=new Thickness(12,0,12,8);head.Children.Add(notice);
  var content=n==0?FocusPage():n==1?ChatPage():n==2?PetPage():n==3?SettingsPage():n==5?ForestPage():n==6?PartnerPage():n==7?CoachPage():n==10?FeaturesPage():n==8&&Pack!=null?PcmPage():PlanPage();
  DockPanel dock=new DockPanel();DockPanel.SetDock(head,Dock.Top);dock.Children.Add(head);
  if(n==1||n==6)dock.Children.Add(content);
  else{body=Scroll(content);dock.Children.Add(body);}
  var border=Box(dock,Paper,0,20,Ink);border.BorderThickness=new Thickness(2);border.Margin=new Thickness(10);Shadow(border);
  Refresh();return border;
 }
 void Tell(string s){if(notice==null)return;notice.Text=s;notice.Visibility=Visibility.Visible;noticeTo=Engine.Now()+5300;}
 static StackPanel Padded(params UIElement[] items){var p=Stack(items);p.Margin=new Thickness(16,1,16,16);return p;}
 UIElement FocusPage(){
  var room=Room();
  var marker=Label(a.mode!="plan"?"POMODORO":e.slot==null?"OPEN TIME":e.slot.Label(),e.slot!=null&&e.slot.optional?Blush:Mint,Ink);
  string info=a.mode!="plan"?a.work+" / "+a.rest+" min":e.slot==null?"IST":e.slot.subject+"   "+e.slot.Range();
  var heading=Pair(marker,T(info,13,Muted,true));
  var title=T(e.Headline,20,Ink,true);
  clock=T("",46,Ink,true,true);clock.FontFamily=new FontFamily("Consolas");clock.Margin=new Thickness(0,0,0,-2);
  underClock=T("",12,Muted,true,true);
  fill=Box(null,"#29967E",0,4,"#29967E");fill.HorizontalAlignment=HorizontalAlignment.Left;
  var bar=Box(fill,"#F1E5D8",0,5,"#F1E5D8");bar.Height=7;
  var dial=Stack(heading,Gap(4),title,Gap(3),clock,underClock,Gap(10),bar);
  UIElement controls;
  if(a.mode!="plan"){
   controls=Row(Btn(a.paused>0?"Resume":"Pause",()=>{e.Pause();Update();},Ink,White,39),Btn("End timer",()=>{e.Reset();Update();},Light,Ink,39));
  }else if(e.Kind=="study"){
    bool done=a.done.Contains(e.slot.id);
    controls=Row(Btn(done?"Undo done":"Mark done",()=>{e.Toggle(e.slot);Play(4);Update();},done?Mint:Ink,done?Ink:White,39),Btn("Day plan",()=>Open(4),Light,Ink,39));
  }else controls=Row(Btn("Day plan",()=>Open(4),Ink,White,38),Btn("Talk to "+(a.name.Length>9?"cat":a.name),()=>Open(1)));
  var desc=T(Pack==null&&Learning&&a.mode=="plan"?LessonCue()+" "+e.Instruction:e.Instruction,14,Muted);desc.LineHeight=19;
  var main=Box(Stack(dial,Gap(12),controls,Gap(11),Pack==null?null:(pacing=T(CurrentStep(),14,Teal,true)),desc,
    Pack!=null&&e.Kind=="study"?PcmBlock(e.slot):null),White,14,15,Line);
  var buttons=Row(Btn("Focus "+a.work+"m",()=>Personal("focus"),Gold,Ink,36),Btn("Rest "+a.rest+"m",()=>Personal("break"),Light),Btn("Play",()=>Play(5),Blush));
  var contents=Padded(main,Gap(10),buttons,Gap(10),Pair(T("UP NEXT",12,Muted,true),T(e.Next(),13,Ink,true)),Gap(10),
   CoachLink(),Gap(8),Row(Btn("Open Focusdesk",LaunchDesk,Light,Ink,35,13),
    Btn("Boss trail",()=>{if(!RequestCamp("boss-trail"))Tell("Open Minehealth to start a battle.");},Gold,Ink,35,13)));
  if(Pack!=null)contents.Children.Add(Btn("PCM 300 · papers and guides",()=>ShowBank(),Mint));
  contents.Margin=new Thickness(14,10,14,9);
  return Stack(room,contents);
 }
 void Personal(string mode){
  if(a.mode!="plan"&&!Confirm("Replace the current personal timer?"))return;
  e.Begin(mode,mode=="focus"?a.work:a.rest);Update();Tell("Personal timer only. The chart stays unchanged.");
 }
 int planIndex=-1;
 UIElement PlanPage(){
  if(planIndex<0)planIndex=e.day==null?0:Array.IndexOf(Engine.Days,e.day);
  var d=Engine.Days[planIndex];
  var dates=Row(Btn("Previous",()=>{if(planIndex>0)planIndex--;Open(4);}),Btn(DateTime.ParseExact(d.date,"yyyy-MM-dd",null).ToString("dd MMM"),()=>{planIndex=-1;Open(4);},Mint),Btn("Next",()=>{if(planIndex<Engine.Days.Length-1)planIndex++;Open(4);}));
  var p=Padded(Pair(T("Focusdesk",21,Ink,true),Btn("Back",()=>{planIndex=-1;Open(0);},Blush)),Gap(11),dates,Gap(12),T(d.note,14,Muted),Gap(9));
  p.Children.Add(Btn("Edit timetable in Camp",()=>{if(!RequestCamp("edit-plan"))Tell("Open Minehealth to edit the timetable.");},Mint));
  p.Children.Add(Btn("Load private PCM schedule",LoadPack,Light));
  if(Pack!=null){
   p.Children.Add(Btn("PCM 300 · papers and guides",()=>ShowBank(),Mint));
   p.Children.Add(T(d.brief,15,Ink,true));p.Children.Add(Gap(8));
  }
  foreach(var b in d.entries){
    if(b.kind!="study"){p.Children.Add(T(b.Range()+"   "+b.name+(Pack==null?"":"\n"+b.task),13,Muted,true,true));p.Children.Add(Gap(9));continue;}
    var title=T(b.name,15,Ink,true);
    var sub=T(b.Range()+"   "+b.subject+"   "+b.Label(),12,Teal,true);
    var mark=Btn(a.done.Contains(b.id)?"✓":"○",()=>{double y=body.VerticalOffset;e.Toggle(b);Save();Open(4);body.ScrollToVerticalOffset(y);},a.done.Contains(b.id)?Mint:Light,Ink,35,18);
    mark.Width=40;mark.ToolTip="Toggle completion";
    p.Children.Add(Box(Stack(Pair(Stack(sub,title),mark),Gap(5),T(b.task,13,Muted),Pack==null?null:PcmBlock(b)),White,10,12,e.slot==b?Red:Line));p.Children.Add(Gap(9));
  }
  if(Pack==null)p.Children.Add(T("A + slot is optional. Recover one missed core at a time and tick the original block once.",13,Muted));
  p.Children.Add(Gap(10));p.Children.Add(Btn("Merge a Focusdesk backup",MergeDesk,Mint));
  return p;
 }
 void Refresh(){
   if(pacing!=null)pacing.Text=CurrentStep();
   if(clock!=null){
     clock.Text=Engine.Stamp(e.Left);
     underClock.Text=a.mode!="plan"?(a.paused>0?"PAUSED":e.Kind=="focus"?"PERSONAL FOCUS":"PERSONAL BREAK"):e.slot==null?"PERSONAL TIMER READY":"LIVE SCHEDULE    /    IST";
     if(fill.Parent is Border)fill.Width=Math.Max(0,Math.Min(1,1-(double)e.Left/e.Span))*((Border)fill.Parent).ActualWidth;
   }
   var mode=page==7?"Focus coach":Coaching?"Mochi · "+CoachState():!a.monitor?"Watch off":a.snooze>e.time?"Snoozed until "+Engine.India(a.snooze).ToString("HH:mm"):e.OnDuty?"Watching app names":"Watch resting";
   if(subtitle!=null)subtitle.Text=mode+"  ·  "+e.ist.ToString("HH:mm")+" IST";
   if(miniLabel!=null)miniLabel.Text=((Coaching?CoachSession()!="":e.OnDuty)?"●  ":"")+ (e.Kind=="free"?a.name:a.paused>0?"Paused":(e.Kind=="rest"||e.Kind=="break"?"Rest ":"Work ")+Engine.Stamp(e.Left));
   ForestRefresh();
   if(e.time>noticeTo&&notice!=null)notice.Visibility=Visibility.Collapsed;
   if(e.time>balloonTo&&bubble!=null)bubble.Hide();
   RefreshChatStatus();
 }
}
}
