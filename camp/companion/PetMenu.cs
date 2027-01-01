using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace Miso {
public partial class Cat {
 // Keep native popup placement, dismissal and keyboard navigation. The wrap
 // panel fits three toys or two ordinary commands on one line.
 const int MenuWidth=288;
 static readonly ControlTemplate PetSheet=(ControlTemplate)XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
  <Border Background='#FFF9EE' BorderBrush='#553951' BorderThickness='1.5' CornerRadius='13' Padding='6'>
   <ScrollViewer HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Auto'>
    <StackPanel Width='288'>
     <ContentPresenter Content='{TemplateBinding Tag}'/>
     <ItemsPresenter/>
    </StackPanel>
   </ScrollViewer>
  </Border>
 </ControlTemplate>");
 static readonly ControlTemplate PetCommand=(ControlTemplate)XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
   xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'>
  <Border Background='Transparent'>
   <Border x:Name='Tile' Margin='1' CornerRadius='6'>
    <ContentPresenter ContentSource='Header' VerticalAlignment='Center'/>
   </Border>
  </Border>
  <ControlTemplate.Triggers>
   <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Tile' Property='Background' Value='#B0E4CD'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='Tile' Property='Background' Value='#94D5BA'/></Trigger>
  </ControlTemplate.Triggers>
 </ControlTemplate>");
 static readonly ControlTemplate Rule=(ControlTemplate)XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Separator'>
  <Border Height='1' Background='#EAD6C4' Margin='10,5'/>
 </ControlTemplate>");
 static TextBlock MenuLabel(string label,double size,string color,bool bold=false){
  var text=T(label,size,color,bold);
  text.TextWrapping=TextWrapping.NoWrap;text.TextTrimming=TextTrimming.CharacterEllipsis;
  return text;
 }
 static ImageSource sky;
 Border PetScene(Pet who){
  var session=Current();
  string state=session.phase!="idle"?
   (session.end==0?"Paused":session.phase=="rest"?"Rest":"Focus")+"  "+Engine.Stamp(TimeLeft(session,e.time)):
   campPlace!="pc"?"On your phone":!a.roam?"Staying here":(a.showPip||a.bunny)?"Roaming together":"Roaming";
  if(who==Pet.Mochi)state="Focus coach  ·  "+CoachState();
  var title=Stack(MenuLabel(who==Pet.Miso?a.name:who.ToString(),20,Paper,true),MenuLabel(state,12,"#FFEABF"));
  title.VerticalAlignment=VerticalAlignment.Center;title.Margin=new Thickness(14,0,0,2);
  FrameworkElement cat=who==Pet.Mochi?(FrameworkElement)MochiPortrait(76):
    Pic(Frame(who==Pet.Pip?(a.coat+2)%5:a.coat,4,0),76,60);
  cat.Margin=new Thickness(0,0,8,0);
  var shade=Box(Pair(title,cat),Ink,0,8,Ink);
  shade.Background=new LinearGradientBrush(C("#FA39253C").Color,C("#1539253C").Color,0);
  var scene=Box(shade,Ink,0,8,Ink);
  scene.Height=68;scene.Margin=new Thickness(0,0,0,4);
  scene.Background=new ImageBrush(sky??(sky=Art("sunset"))){Stretch=Stretch.UniformToFill};
  RenderOptions.SetBitmapScalingMode(scene,BitmapScalingMode.NearestNeighbor);
  return scene;
 }
 static void Command(ContextMenu menu,string label,UIElement face,int columns,double height,Action run){
  var item=new MenuItem{Header=face,Template=PetCommand,Width=MenuWidth/columns,Height=height,Cursor=Cursors.Hand};
  AutomationProperties.SetName(item,label);
  item.Click+=delegate{run();};
  menu.Items.Add(item);
 }
 static void ToyCommand(ContextMenu menu,string label,ImageSource art,Action run){
  var text=MenuLabel(label,13,Ink,true);text.HorizontalAlignment=HorizontalAlignment.Center;
  Command(menu,label,Stack(Pic(art,27,27),Gap(2),text),3,58,run);
 }
 static void Shortcut(ContextMenu menu,string label,string path,Action run,bool wide=false){
  var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=C(Muted),StrokeThickness=1.55,
   StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
   Width=18,Height=18,Margin=new Thickness(10,0,8,0)};
  var row=new DockPanel();row.Children.Add(icon);row.Children.Add(MenuLabel(label,13,Ink));
  Command(menu,label,row,wide?1:2,33,run);
 }
 static void Divide(ContextMenu menu){menu.Items.Add(new Separator{Template=Rule,Width=MenuWidth});}
 ContextMenu PetMenu(Pet who){
  var wrap=new FrameworkElementFactory(typeof(WrapPanel));
  wrap.SetValue(FrameworkElement.WidthProperty,(double)MenuWidth);
  var menu=new ContextMenu{Template=PetSheet,Tag=PetScene(who),Placement=PlacementMode.MousePoint,
   ItemsPanel=new ItemsPanelTemplate(wrap),MaxHeight=SystemParameters.WorkArea.Height-12,
   HasDropShadow=false,SnapsToDevicePixels=true};
  Shortcut(menu,"Features","M2,2 H7 V7 H2 Z M11,2 H16 V7 H11 Z M2,11 H7 V16 H2 Z M11,11 H16 V16 H11 Z",OpenFeatures);
  Shortcut(menu,"Today’s goals","M3,16 V2 L15,5 3,10",OpenDailyGoals);
  if(Linked&&camp.requestInbox)Shortcut(menu,"Request inbox","M2,4 H16 V14 H2 Z M2,9 H6 L7,11 H11 L12,9 H16",()=>RequestCamp("request-inbox"),true);
  Divide(menu);
  if(who==Pet.Mochi){
   Command(menu,PracticeLabel,Box(MenuLabel(PracticeLabel,15,Ink,true),Mint,9,8,Mint),1,46,()=>StudyOne(false));
   Shortcut(menu,"Breathe · 30s","M9,1 A8,8 0 1 0 9.1,1 M9,5 A4,4 0 1 0 9.1,5",()=>StartMeditation(null),true);
   var link=Box(Pair(MenuLabel("Focus coach settings",14,Ink,true),MenuLabel("Open  →",13,Teal,true)),Mint,9,8,Mint);
   Command(menu,"Focus coach settings",link,1,46,OpenCoach);
   Shortcut(menu,"Small goal","M4,17 V2 L15,4 4,9",()=>{if(coach.GoalEnd>0)OpenCoach();BeginSmallGoal();});
   Shortcut(menu,"Preview","M2,2 H16 V12 H9 L5,16 V12 H2 Z M6,7 H12",()=>AskCoach(new Visit("youtube","YouTube",Activity.Video,a.videoLimit),true));
   Divide(menu);
  }
  ToyCommand(menu,"Butterfly",Player.Wings()[3],()=>StartGame(Game.Stalk));
  ToyCommand(menu,"Throw yarn",Player.Yarn(),()=>StartGame(Game.Chase));
  ToyCommand(menu,"Play fight",Player.Paw(),()=>StartGame(Game.Meet));
  Shortcut(menu,a.showPip?"Send Pip home":"Invite Pip","M2,14 L2,4 6,7 Q9,6 12,7 L16,4 16,14 Q9,18 2,14 Z M6,11 v1 M12,11 v1",
    ()=>SetCompanion(Pet.Pip,!a.showPip,true));
  Shortcut(menu,a.bunny?"Hide Mochi":"Invite Mochi","M5,8 C-1,-1 6,-2 8,7 L10,7 C12,-2 19,-1 13,8 C21,18 -3,18 5,8 Z M7,11 v1 M11,11 v1",
    ()=>SetCompanion(Pet.Mochi,!a.bunny,true));
  Shortcut(menu,a.roam?"Stay here":"Start roaming","M9,16 Q-2,3 9,2 Q20,3 9,16 Z M7,7 A2,2 0 1 1 11,7 A2,2 0 1 1 7,7",()=>{
   SetRoaming(!a.roam);
  });
  Shortcut(menu,"Climb","M3,16 V2 M14,16 V2 M3,5 H14 M3,10 H14 M3,15 H14",()=>StartGame(Game.Climb));
  Divide(menu);
  Shortcut(menu,"AI study chat","M2,3 H16 V13 H8 L4,16 V13 H2 Z M6,8 h.2 M9,8 h.2 M12,8 h.2",()=>Open(1),true);
  Shortcut(menu,"Study room","M2,3 Q6,2 9,5 Q12,2 16,3 V14 Q12,13 9,16 Q6,13 2,14 Z M9,5 V15",()=>Open(0));
  Shortcut(menu,"Focus forest","M9,1 L4,8 H6 L2,13 H16 L12,8 H14 Z M9,13 V17",()=>Open(5));
  Shortcut(menu,"Send emote","M2,9 A7,7 0 1 1 16,9 A7,7 0 1 1 2,9 M6,7 v.6 M12,7 v.6 M6,11 Q9,15 12,11",OpenEmotes);
  Shortcut(menu,MeowLeft()>0?"Meow "+Engine.Stamp(MeowLeft()):"Send meow","M15,12 A7,7 0 0 1 6,2 A7,7 0 1 0 15,12",QuickMeow);
  Shortcut(menu,"Preview nudge","M9,15 Q1,10 3,6 Q5,2 9,6 Q13,2 15,6 Q17,10 9,15 Z",()=>Petal("demo"));
  Shortcut(menu,"Pet & phone","M4,2 H14 V16 H4 Z M8,13 h2",()=>Open(2));
  Divide(menu);
  if(who!=Pet.Mochi||a.coaching){
   Shortcut(menu,a.coaching?(a.monitor?"Pause coach":"Start coach"):a.monitor?"Stop watching":"Start watching","M1,9 Q9,-2 17,9 Q9,20 1,9 Z M6.5,9 A2.5,2.5 0 1 1 11.5,9 A2.5,2.5 0 1 1 6.5,9",()=>{
    a.monitor=!a.monitor;a.snooze=0;ResetCoach();Save();if(bubble!=null)bubble.Hide();RefreshCoachPage();
   });
   Shortcut(menu,a.snooze>e.time?"End snooze":"Snooze 30 min","M8,2 A7,7 0 1 0 16,11 Q6,13 8,2 Z",()=>{
    a.snooze=a.snooze>e.time?0:e.time+FocusCoach.Interval;ResetCoach();Save();RefreshCoachPage();
   });
  }
  Shortcut(menu,who==Pet.Mochi?"App settings":"Settings","M2,5 H5 M9,5 H16 M2,13 H9 M13,13 H16 M5,3 H9 V7 H5 Z M9,11 H13 V15 H9 Z",()=>Open(3));
  Shortcut(menu,"Quit Miso","M9,2 V9 M5,4 A6.5,6.5 0 1 0 13,4",Quit);
  return menu;
 }
 void Menu(){Menu(Pet.Miso);}
 void Menu(Pet who){
  if(menuOpen)return;
  var menu=PetMenu(who);
  menu.Closed+=delegate{menuOpen=false;};
  menuOpen=true;menu.IsOpen=true;
 }
}
}
