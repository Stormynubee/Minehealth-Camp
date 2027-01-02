using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Linq;
using Forms=System.Windows.Forms;
namespace Miso {
internal static class Startup {
 internal static readonly CampForest.SignIn Pet=new CampForest.SignIn(true);
 internal static bool Set(bool yes){return Pet.Set(yes,Assembly.GetExecutingAssembly().Location);}
#if CAMP_UPDATES
 internal static readonly CampForest.SignIn Camp=new CampForest.SignIn(false);
 internal static string CampPath(){
  string installed=NativeUpdate.InstalledDesktop(false);
  if(installed!=null)return installed;
  // A freshly extracted ZIP may not have downloaded an update yet.
  return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Minehealth-Boss-Trail.exe");
 }
#endif
}
public partial class Cat {
 State a;Engine e;Watch watch=new Watch();
 Forms.NotifyIcon tray;System.Drawing.Icon icon;
 DispatcherTimer tick,anim;bool exiting,first;SecretHook secretHook;
 bool moving,clicked;Point press,initial;
 int counts=0;string pepped="";
 public Cat(bool qa){
   forestTest=qa;
   a=qa?new State():Store.Load();e=new Engine(a);
   if(!qa&&Engine.PrivatePlan&&Pack==null&&Engine.Days[0].entries[0].id.StartsWith("custom-lecture-")&&a.lectureVersion!=Engine.Days[0].entries[0].id){
    a.lectureVersion=Engine.Days[0].entries[0].id;
    a.work=a.forestMinutes=120;a.rest=20;
    // A paused round from an earlier day must not hide the new calendar.
    if(a.paused>0&&a.end<Engine.Now()&&Engine.India(a.end).Date<Engine.India(Engine.Now()).Date)e.Reset();
   }
   e.Tick(qa?new DateTimeOffset(2026,12,25,11,56,0,TimeSpan.FromHours(5.5)).ToUnixTimeMilliseconds():Engine.Now());
 }
 Rect Bounds(){
  return SystemParameters.WorkArea;
 }
 static double Fit(double d,double min,double max){return Math.Max(min,Math.Min(d,max));}
 void Place(Window w,double l,double t){
  Rect ar=Bounds();w.Left=Fit(l,ar.Left,ar.Right-w.Width);w.Top=Fit(t,ar.Top,ar.Bottom-w.Height);
 }
 void ResizeCat(){
  if(mini==null)return;
  double unit=PetScale(a.size);mini.Width=76*unit;mini.Height=60*unit+26;
  if(badge!=null)badge.Width=badge.Height=unit*22;
  var b=Bounds();Place(mini,a.left<0?b.Right-mini.Width-24:a.left,a.top<0?b.Bottom-mini.Height-15:a.top);
  Animate();
 }
 Border misoUpdate,pipUpdate;
 Border UpdateMark(){
  var arrow=new System.Windows.Shapes.Path{Data=Geometry.Parse("M8,1 H12 V4 H15 V7 H18 V10 H12 V15 H8 V10 H2 V7 H5 V4 H8 Z M2,17 H18 V19 H2 Z"),Fill=C(Ink),Width=20,Height=20};
  var button=Btn(arrow,delegate{
#if CAMP_UPDATES
    ReviewPetUpdate();
#endif
  },"#82F5D1",Ink,26);
  button.Padding=new Thickness(3);
  System.Windows.Automation.AutomationProperties.SetName(button,"Review Miso update");
  var mark=Box(button,"#82F5D1",0,8,Ink);
  mark.BorderThickness=new Thickness(2);mark.ToolTip="Review Miso update";
  mark.HorizontalAlignment=HorizontalAlignment.Right;mark.VerticalAlignment=VerticalAlignment.Top;
  mark.Margin=new Thickness(0,5,5,0);mark.Visibility=Visibility.Collapsed;
  System.Windows.Automation.AutomationProperties.SetName(mark,"Miso update available");
  return mark;
 }
 void MarkUpdate(bool available){
  var state=available?Visibility.Visible:Visibility.Collapsed;
  if(misoUpdate!=null)misoUpdate.Visibility=state;
  if(pipUpdate!=null)pipUpdate.Visibility=state;
  if(bunnyUpdate!=null)bunnyUpdate.Visibility=state;
 }
 void MakeMini(bool test=false){
  mini=Glass(150,144,a.onTop);mini.ShowActivated=false;mini.Cursor=Cursors.Hand;
  miniPet=Pic(Frame(a.coat,0,0));var d=new DockPanel();
  miniLabel=T(a.name,13,White,true,true);miniLabel.TextWrapping=TextWrapping.NoWrap;
  var pill=Box(new Viewbox{Child=miniLabel,StretchDirection=StretchDirection.DownOnly},Ink,0,11,Ink);
  pill.Height=26;pill.Padding=new Thickness(7,3,7,4);pill.HorizontalAlignment=HorizontalAlignment.Center;
  DockPanel.SetDock(pill,Dock.Bottom);d.Children.Add(pill);var space=new Grid();space.Children.Add(miniPet);
  lead=new Player{Visibility=Visibility.Collapsed};space.Children.Add(lead);d.Children.Add(space);
  var scenery=new Grid();scenery.Children.Add(d);
  badge=new Garden(true){Width=47,Height=47,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Cursor=Cursors.Hand,Visibility=Visibility.Collapsed};
  badge.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs ev){ev.Handled=true;Open(5);};
  scenery.Children.Add(badge);scenery.Children.Add(misoUpdate=UpdateMark());mini.Content=scenery;ResizeCat();
  mini.ToolTip="Click the name for your room • pat, double-tap for a huff or triple-tap for a paw swipe • drag to drop • right-click to play";
  BindDrag(mini,Pet.Miso,pill);
  mini.MouseRightButtonUp+=delegate{Menu();};
  mini.MouseEnter+=delegate{if(actionTo<e.time&&Pose()==1){action=7;actionTo=Engine.Now()+1200;}};
  TrackStar(mini);
  if(!test)mini.Show();
 }
 void MakeTray(){
  using(var m=new MemoryStream(Store.Bytes("icon")))icon=new System.Drawing.Icon(m);
  tray=new Forms.NotifyIcon{Text="Miso · Study cat",Icon=icon,Visible=true};
  tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs ev){if(ev.Button==Forms.MouseButtons.Left)Open(0);else Menu();};
 }
 void Open(int n){
   if(exiting)return;if(playing)StopPlay();if(bubble!=null)bubble.Hide();
   if(panel==null){
     double h=Math.Min(708,Bounds().Height-6);
     panel=Glass(Math.Min(432,Bounds().Width),h,true);
     panel.ShowInTaskbar=true;panel.Title="Miso • Focus room";
     panel.KeyDown+=delegate(object o,KeyEventArgs ev){if(ev.Key==Key.Escape)Hide();};
     panel.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs ev){if(!exiting){ev.Cancel=true;Hide();}};
   }
   if(!panel.IsVisible){
     double left=mini.Left>=panel.Width?mini.Left-panel.Width+18:mini.Left+mini.Width-18;
     Place(panel,left,mini.Top+mini.Height-panel.Height+8);
   }
   panel.Content=Page(n);panel.Show();panel.Activate();panel.UpdateLayout();Refresh();
   if(n==1){aiScroll.ScrollToEnd();aiQuestion.Focus();}
   if(n==6)PollMail();
 }
 void Hide(){if(panel!=null){if(page==6){ResetPartner();panel.Content=null;}panel.Hide();}}
 bool Confirm(string t){return MessageBox.Show(panel,t,"Miso • Study cat",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 void Save(){if(!Store.Save(a))Tell("Can’t save preferences. Export a phone copy before quitting.");}
 void Update(){Save();Animate();if(panel!=null&&panel.IsVisible)Open(page);Refresh();}
 void LaunchDesk(){
   try{
     if(Engine.PrivatePlan){
      string path=Store.FileOf("Focusdesk-Lectures.html");
      File.WriteAllText(path,LecturePlan.Embed("desk"));
      Process.Start(new ProcessStartInfo(path){UseShellExecute=true});return;
     }
     string local=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"Focusdesk-Camp.html");
     if(!File.Exists(local)){local=Store.FileOf("Focusdesk-Camp.html");Directory.CreateDirectory(Store.Folder);if(!File.Exists(local))File.WriteAllBytes(local,Store.Bytes("desk"));}
     Process.Start(new ProcessStartInfo(local){UseShellExecute=true});
   }catch{Tell("Open the included Focusdesk file in your browser.");}
 }
 void Say(string s,string app=null,int target=0){
   if(exiting||mini==null||campPlace!="pc")return;
   if(bubble==null){bubble=Glass(277,145,true);bubble.SizeToContent=SizeToContent.Height;bubble.ShowActivated=false;}
   string scope=e.Scope;
   var txt=T(s,14,Ink,true);var dismiss=Btn("×",()=>bubble.Hide(),Paper,Muted,24,17);dismiss.Margin=new Thickness(5,0,0,0);dismiss.Width=27;
   UIElement buttons=app==null?(UIElement)Btn(target==1?"Open chat":"Open room",()=>Open(target),Mint,Ink,30,13):Row(
    Btn("Studying",()=>{if(scope==e.Scope){watch.Allow(e,app);Save();}bubble.Hide();Play(4);},Mint,Ink,32,13),
    Btn("5 min",()=>{a.snooze=e.time+300000;watch.Clear();Save();bubble.Hide();},Light,Ink,32,13),
    Btn("Focus",()=>Open(0),Ink,White,32,13));
   var box=Box(Stack(Pair(txt,dismiss),Gap(8),buttons),Paper,12,16,Ink);box.Margin=new Thickness(8);box.BorderThickness=new Thickness(2);Shadow(box);
   bubble.Content=box;balloonTo=Engine.Now()+(app==null?14000:24000);
   Place(bubble,mini.Left+mini.Width/2-139,mini.Top-140);bubble.Show();bubble.UpdateLayout();
   double y=mini.Top>bubble.ActualHeight?mini.Top-bubble.ActualHeight+12:mini.Top+mini.Height-6;
   Place(bubble,mini.Left+mini.Width/2-139,y);
 }
 async void Nudge(string app){
   string target=e.Scope;string hint=(a.tone==2?"Ready to switch back from ":"Study stop or a little detour on ")+app+"? "+(a.tone==2?"Try one line now.":"One tiny step together?");
   action=2;actionTo=e.time+18500;Say(hint,app);
   if(a.pep&&pepped!=target&&!aiBusy&&Store.Key()!=""){
     pepped=target;
     var r=await Agent.Ask(Guid.NewGuid().ToString(),"You are a supportive study companion.",new[]{new Message("user","Give me one playful, kind, concrete return-to-focus prompt in at most 13 words.")},false,true,a.useV4);
     if(!exiting&&e.OnDuty&&bubble.IsVisible&&e.Scope==target&&r.Error==""&&r.Text.Length<=100&&Watch.Match(a,Watch.Foreground())==app)
       Say(app+" · "+r.Text,app);
   }
 }
 string campPlace="pc";
 void Inbox(string testFile=null){
   try{
    string f=testFile??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","duo-signal.txt");
    string[] lines=File.Exists(f)&&DateTime.UtcNow.Subtract(File.GetLastWriteTimeUtc(f)).TotalSeconds<35 ? File.ReadAllLines(f) : new string[0];
    long until;
    e.partnerUntil=lines.Length>1&&long.TryParse(lines[1],out until)&&until<Engine.Now()+5500000?until:0;
   }catch{e.partnerUntil=0;}
 }
 void CampCheck(){
   Inbox();
   try{
    string f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","miso-place.txt");
    string place=File.Exists(f)?File.ReadAllText(f).Trim():"pc";
    if(place==campPlace || !(place=="pc"||place=="travel"||place=="phone"))return;
    campPlace=place;
    tray.Text=place=="pc"?"Miso - Study cat":place=="travel"?"Miso is travelling":"Miso is on Android";
    if(place=="pc"){mini.Show();Play(4);}
    else{mini.Hide();if(bubble!=null)bubble.Hide();}
   }catch(IOException){}catch(UnauthorizedAccessException){}
 }
#if CAMP_UPDATES
 int idleBeats,reviewVersion,deferredVersion;
 long laterUntil;
 Button chatUpdate,restartMiso;
 Window updateWindow;
 TextBlock updateDetail,updateLatest;
 static string PetVersion(int version){
   return version>=30700&&version<30800?"3.7."+(version-30700):"Build "+version;
 }
 void ReviewPetUpdate(){
   if(exiting||NativeUpdate.Available==0)return;
   if(updateWindow!=null){updateWindow.Activate();return;}
   idleBeats=0;
   var area=Bounds();
   var w=Glass(Math.Min(area.Width,390),Math.Min(area.Height,320),true);
   updateWindow=w;
   w.Title="Miso • Update";
   if(forestTest)w.Opacity=0;
   var heading=Pair(Stack(T("MISO   /   DESKTOP",12,Teal,true),T("Update available",23,Ink,true)),Pic(Frame(a.coat,0,0),76,60));
   updateLatest=T("",19,Teal,true,true);
   var versions=Row(Box(Stack(T("Current",13,Muted,true,true),T(PetVersion(NativeUpdate.Current),19,Ink,true,true)),White,8),
     Box(Stack(T("Latest",13,Teal,true,true),updateLatest),"#BDFAE0",8,14,Mint));
   updateDetail=T("",14,Ink);updateDetail.MinHeight=46;
   restartMiso=Btn("OK, update",delegate{ApplyPetUpdate(true);},Teal,White,42);
   var later=Btn("Later",w.Close,Light,Ink,42);
   var actions=Row(later,restartMiso);
   var card=Box(Stack(heading,Gap(9),versions,Gap(6),updateDetail,Gap(7),actions,
    Gap(8),T("Later pauses automatic updates for 10 minutes.",12,Muted,false,true)),Paper,18,20,Ink);
   card.Margin=new Thickness(10);card.BorderThickness=new Thickness(2);Shadow(card);
   w.Content=Scroll(card);
   w.KeyDown+=delegate(object sender,KeyEventArgs ev){if(ev.Key==Key.Escape)w.Close();};
   w.Closed+=delegate{
     deferredVersion=reviewVersion;laterUntil=Engine.Now()+600000;idleBeats=0;
     updateWindow=null;
   };
   Place(w,area.Left+(area.Width-w.Width)/2,area.Top+(area.Height-w.Height)/2);
   ApplyPetUpdate(false);
   w.Show();w.Activate();later.Focus();
 }
 void ApplyPetUpdate(bool manual){
   int version=NativeUpdate.Pending,available=NativeUpdate.Available;
   bool blocked=UpdateBlocked();
   if(chatUpdate!=null){
    chatUpdate.Visibility=available>0?Visibility.Visible:Visibility.Collapsed;
    chatUpdate.Content=version==0?"↑   Downloading Miso update…":"↑   Review Miso update";
    chatUpdate.ToolTip="Check versions and choose when to restart.";
   }
   if(updateWindow!=null){
    idleBeats=0;
    bool confirmed=manual&&reviewVersion==version;
    if(available>0)reviewVersion=available;
    updateLatest.Text=PetVersion(reviewVersion);
    restartMiso.IsEnabled=version>0&&version==reviewVersion&&!blocked;
    updateDetail.Text=available==0?"Update unavailable. Miso will check again shortly.":
     version==0?"Downloading and verifying the update…":
     blocked?"Finish your session or draft and return to Focus before updating.":
     "Ready to restart Miso. Your settings will be saved and any open chat will close.";
    if(!confirmed||!restartMiso.IsEnabled)return;
   }else{
    // Autonomous motion and resting the cursor on a pet are not user input.
    if(manual||version==0||blocked||(version==deferredVersion&&Engine.Now()<laterUntil)||
       (ChatVisible&&chat.IsActive&&!reconnecting)){idleBeats=0;return;}
    if(++idleBeats<15)return;
   }
   if(forestTest)return;
   if(Store.Save(a)&&NativeUpdate.Apply(version,panel==null||!panel.IsVisible))Quit();
   else if(manual)updateDetail.Text="Miso couldn’t restart yet. Please try again.";
 }
#endif
 bool UpdateBlocked(){
   return exiting||dailyEditor!=null||changingSharing||moonBar!=null||breathing!=null||aiBusy||CoachBusy||posting||chatSending||menuOpen||clicked||pickingImage||
     aiDraft!=""||partnerDraft!=""||pendingImage!=""||replyId!=""||
     (shortcutSheet!=null&&shortcutSheet.IsVisible)||
     (panel!=null&&panel.IsVisible&&(page!=0||!panel.IsEnabled||Keyboard.FocusedElement is TextBox))||
     Current().end>e.time||e.partnerUntil>e.time;
 }
 void Beat(){
   RoomBeat();CampCheck();ReadForest();
   if(counts%2==0)PollMail();
   if(!forestTest&&(!ChatVisible||counts%3==0))PollPeek();
  bool planting=a.mode=="focus";
  var prev=e.slot;string oldscope=e.Scope;
  bool newPlan=!forestTest&&counts%3==0&&Engine.LoadLectures();
  bool end=e.Tick(Engine.Now());bool changed=prev!=e.slot;
  if(newPlan){
   reading=null;planIndex=-1;
   if(panel!=null&&panel.IsVisible&&(page==4||page==8))Open(4);
  }
  if(end||changed){
   if(bubble!=null)bubble.Hide();
   if(end)Save();
   if(panel!=null&&panel.IsVisible&&page==0)Open(0);
   if(end||!newPlan&&a.mode=="plan"&&changed&&!(e.ProtectedTime&&e.slot.phase!="Break"&&e.slot.phase!="Lunch")&&prev!=null&&(prev.kind=="study"||prev.kind=="break")&&e.slot!=null&&e.slot.kind!="exam"&&e.slot.kind!="away"){
    if(!a.quiet)System.Media.SystemSounds.Asterisk.Play();
    Say(end?e.note:e.Kind=="study"?"Next up · "+e.Headline:"Take a breather · "+e.Headline);
   }
   if(e.Scope!=oldscope)actionTo=0;
  }
  if(end&&planting&&a.mode=="break")Petal("grown");
  ForestBeat();WaterBeat();MorningBeat();
  Refresh();CheckPlay();counts++;
#if CAMP_UPDATES
   MarkUpdate(NativeUpdate.Available>0);ApplyPetUpdate(false);
#endif
 }
 public void Start(bool signin){
#if CAMP_UPDATES
   if(!forestTest)Startup.Pet.Refresh();
#endif
   first=!a.onboarded;
   if(first){a.onboarded=true;}
   Save();MakeMini();MakeTray();CampCheck();ReadForest();Refresh();
   if(!forestTest){secretHook=new SecretHook(System.Windows.Threading.Dispatcher.CurrentDispatcher,ShowChat,()=>shortcutVisible,HideChat,SecretMatcher.Load(a.shortcut));secretHook.Minimized=()=>minimized;secretHook.Start();}
   anim=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(210)};
   anim.Tick+=delegate{frame=(frame+1)%12;Animate();if(ChatVisible&&frame%2==0)PollChat();};anim.Start();
   tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};tick.Tick+=delegate{Beat();};tick.Start();
   if(!signin){Open(0);if(first)Tell(Startup.Pet.Enabled?"Click the name tag to tuck the room away.":"Sign-in launch is optional in Settings.");}
#if CAMP_UPDATES
   else if(NativeUpdate.Resuming)CheckPlay();
#endif
   else Say("Good to see you. I'm "+a.name+". "+(e.OnDuty?"I’ll watch for detours.":"I’ll be here when you study."));
 }
 void Quit(){
   exiting=true;CloseBreathe();if(stopMoon!=null)stopMoon();RememberHistory();StopWorker();if(secretHook!=null){secretHook.Dispose();secretHook=null;}
   if(chat!=null)chat.Close();if(meowMoon!=null)meowMoon.Close();if(star!=null)star.Close();
   StopPlay();if(!forestTest)CampForest.Bus.Clear(CampForest.Bus.Ready);Save();if(tick!=null)tick.Stop();if(anim!=null)anim.Stop();
   if(tray!=null){tray.Visible=false;tray.Dispose();}if(icon!=null)icon.Dispose();
   Application.Current.Shutdown();
 }
}
public static class Program{
 [STAThread] public static int Main(string[] args){
  if(args.Contains("--enable-startup")){bool ok=Startup.Set(true);Console.WriteLine(ok?"STARTUP_OK":"STARTUP_UNAVAILABLE "+Startup.Pet.LastError);return ok?0:4;}
  if(args.Contains("--no-startup"))return Startup.Set(false)?0:4;
  if(args.Contains("--self-test"))return Cat.Tests();
  bool single;
  using(var one=new Mutex(true,@"Local\Miso_Focus_Cat_v1",out single)){
   if(!single){if(!args.Contains("--signin")){try{using(var ev=EventWaitHandle.OpenExisting(@"Local\Miso_Show_v1"))ev.Set();}catch{}}return 0;}
   using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Miso_Show_v1")){
    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
    Engine.LoadLectures();
    var cat=new Cat(false);
    app.Startup+=delegate{cat.Start(args.Contains("--signin"));};
    var reg=ThreadPool.RegisterWaitForSingleObject(show,delegate{app.Dispatcher.BeginInvoke(new Action(cat.Activate));},null,-1,false);
    app.Run();reg.Unregister(null);
   }
  }
  return 0;
 }
}
public partial class Cat {public void Activate(){Open(0);}}
}
