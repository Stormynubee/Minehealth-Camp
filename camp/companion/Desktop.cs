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
public static class Startup {
 public static string LastError="";
 public static string PathName {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Miso Study Cat.lnk");}}
 public static bool Enabled {get{return File.Exists(PathName);}}
 public static bool Set(bool yes){
  try{
   string exe=Assembly.GetExecutingAssembly().Location;
   if(!yes){
    if(Enabled)File.Delete(PathName);
    return !Enabled;
   }
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic lnk=shell.CreateShortcut(PathName);
   if(Enabled&&!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName((string)lnk.TargetPath),@"^Miso(?:-\d+\.\d+(?:\.\d+)?)?\.exe$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return false;
   lnk.TargetPath=exe;lnk.WorkingDirectory=Path.GetDirectoryName(exe);lnk.Arguments="--signin";
   lnk.Description="Miso study cat • visible desktop companion";lnk.IconLocation=exe+",0";lnk.Save();
   return Enabled;
  }catch(Exception ex){LastError=ex.GetType().Name+" 0x"+ex.HResult.ToString("X8");return false;}
 }
}
public partial class Cat {
 State a;Engine e;Watch watch=new Watch();
 Forms.NotifyIcon tray;System.Drawing.Icon icon;
 DispatcherTimer tick,anim;bool exiting,first;
 bool moving,clicked;Point press,initial;
 int counts=0;string pepped="";
 public Cat(bool qa){
   forestTest=qa;
   a=qa?new State():Store.Load();e=new Engine(a);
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
  double unit=new double[]{1.3,2,2.8}[a.size];mini.Width=76*unit;mini.Height=60*unit+26;
  if(badge!=null)badge.Width=badge.Height=unit*22;
  var b=Bounds();Place(mini,a.left<0?b.Right-mini.Width-24:a.left,a.top<0?b.Bottom-mini.Height-15:a.top);
  Animate();
 }
 void MakeMini(bool test=false){
  mini=Glass(150,144,a.onTop);mini.ShowActivated=false;mini.Cursor=Cursors.Hand;
  miniPet=Pic(Frame(a.coat,0,0));var d=new DockPanel();
  miniLabel=T(a.name,13,White,true,true);var pill=Box(miniLabel,Ink,0,11,Ink);pill.Padding=new Thickness(10,3,10,4);pill.HorizontalAlignment=HorizontalAlignment.Center;
  DockPanel.SetDock(pill,Dock.Bottom);d.Children.Add(pill);var space=new Grid();space.Children.Add(miniPet);
  lead=new Player{Visibility=Visibility.Collapsed};space.Children.Add(lead);d.Children.Add(space);
  var scenery=new Grid();scenery.Children.Add(d);
  badge=new Garden(true){Width=47,Height=47,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Cursor=Cursors.Hand,Visibility=Visibility.Collapsed};
  badge.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs ev){ev.Handled=true;Open(5);};
  scenery.Children.Add(badge);mini.Content=scenery;ResizeCat();
  mini.ToolTip="Click the name for your room • pat or double-tap the cat • drag to drop • right-click to play";
  BindDrag(mini,false,pill);
  mini.MouseRightButtonUp+=delegate{Menu();};
  mini.MouseEnter+=delegate{if(actionTo<e.time&&Pose()==1){action=7;actionTo=Engine.Now()+1200;}};
  if(!test)mini.Show();
 }
 void Menu(){
  var menu=new ContextMenu();
  Action<string,Action> item=(s,f)=>{var m=new MenuItem{Header=s};m.Click+=delegate{f();};menu.Items.Add(m);};
  item("Study room",()=>Open(0));item("Focus forest",()=>Open(5));item("Send an emote",OpenEmotes);item("Morse notes",()=>Open(7));item("Preview forest nudge",()=>Petal("demo"));item("Chat with "+a.name,()=>Open(1));item("Pet & phone",()=>Open(2));
  menu.Items.Add(new Separator());
  item("Watch butterfly",()=>StartGame(Game.Stalk,a.buddy));
  item("Throw yarn",()=>StartGame(Game.Chase,a.buddy));
  item(a.buddy?"Send Pip home":"Spawn a friend · Pip",()=>{
   if(a.buddy){a.buddy=false;Save();if(playing)BeginPlay(Game.Stroll);}
   else StartGame(Game.Meet,true);
  });
  item("Play fight",()=>StartGame(Game.Meet,true));
  item(a.roam?"Stay here":"Walk the screen edge",()=>{
   if(!a.roam){StartGame(Game.Stroll,a.buddy);return;}
   a.roam=false;a.left=mini.Left;a.top=mini.Top;StopPlay();Save();
  });
  menuOpen=true;menu.Closed+=delegate{menuOpen=false;};
  menu.Items.Add(new Separator());
  item(a.monitor?"Turn watching off":"Enable focus watch",()=>{a.monitor=!a.monitor;a.snooze=0;watch.Clear();Save();if(bubble!=null)bubble.Hide();Refresh();});
  item(a.snooze>e.time?"End snooze":"Snooze for 30 min",()=>{a.snooze=a.snooze>e.time?0:e.time+1800000;Save();Refresh();});
  item("Settings",()=>Open(3));item("Quit Miso",Quit);menu.IsOpen=true;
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
     panel.Deactivated+=delegate{ConcealNote();};
     panel.KeyDown+=delegate(object o,KeyEventArgs ev){if(ev.Key==Key.Escape)Hide();};
     panel.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs ev){if(!exiting){ev.Cancel=true;Hide();}};
   }
   if(!panel.IsVisible){
     double left=mini.Left>=panel.Width?mini.Left-panel.Width+18:mini.Left+mini.Width-18;
     Place(panel,left,mini.Top+mini.Height-panel.Height+8);
   }
   panel.Content=Page(n);panel.Show();panel.Activate();panel.UpdateLayout();Refresh();
   if(n==1){chatScroll.ScrollToEnd();question.Focus();}
   if(n==6||n==7)PollMail();
 }
 void Hide(){if(panel!=null){if(page==6||page==7){ResetPartner();panel.Content=null;}panel.Hide();}}
 bool Confirm(string t){return MessageBox.Show(panel,t,"Miso • Study cat",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 void Save(){if(!Store.Save(a))Tell("Can’t save preferences. Export a phone copy before quitting.");}
 void Update(){Save();Animate();if(panel!=null&&panel.IsVisible)Open(page);Refresh();}
 void LaunchDesk(){
   try{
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
   if(a.pep&&pepped!=target&&!busy&&Store.Key()!=""){
     pepped=target;
     var r=await Agent.Ask(Guid.NewGuid().ToString(),"You are a supportive study companion.",new[]{new Message("user","Give me one playful, kind, concrete return-to-focus prompt in at most 13 words.")},false,true,a.useV4);
     if(!exiting&&e.OnDuty&&bubble.IsVisible&&e.Scope==target&&r.Error==""&&r.Text.Length<=100&&Watch.Match(a,Watch.Foreground())==app)
       Say(app+" · "+r.Text,app);
   }
 }
 string campPlace="pc";
 bool hasLetter;
 string lastLetter="";
 void Inbox(string testFile=null){
   try{
    string f=testFile??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","duo-signal.txt");
    string[] lines=File.Exists(f)&&DateTime.UtcNow.Subtract(File.GetLastWriteTimeUtc(f)).TotalSeconds<35 ? File.ReadAllLines(f) : new string[0];
    string token=lines.Length>0?lines[0]:"";
    hasLetter=token.Length==32;
    if(hasLetter&&token!=lastLetter)Play(4);
    lastLetter=token;
    long until;
    e.partnerUntil=lines.Length>1&&long.TryParse(lines[1],out until)&&until<Engine.Now()+5500000?until:0;
   }catch{e.partnerUntil=0;hasLetter=false;}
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
 int idleBeats;
 void ApplyWhenIdle(){
   bool visible=panel!=null&&panel.IsVisible;
   if(exiting||forestTest||busy||menuOpen||clicked||mini.IsMouseOver||draft!=""||noteDraft!=""
      ||(visible&&(page!=0||panel.IsMouseOver||!panel.IsEnabled||Keyboard.FocusedElement is TextBox))
      ||(bubble!=null&&bubble.IsVisible)||Current().end>e.time||e.partnerUntil>e.time
      ||(playing&&(yard.game==Game.Chase||yard.game==Game.Catch||yard.Watching||yard.game==Game.Spar||yard.cat.huff+yard.pal.huff+yard.cat.pat+yard.pal.pat>0))){
    idleBeats=0;return;
   }
   int version=NativeUpdate.Pending;
   if(++idleBeats>=15&&version!=0&&Store.Save(a)&&NativeUpdate.Apply(version,!visible))Quit();
 }
#endif
 void Beat(){
   CampCheck();ReadForest();
   if(counts%2==0)PollMail();
  bool planting=a.mode=="focus";
  var prev=e.slot;string oldscope=e.Scope;
  bool end=e.Tick(Engine.Now());bool changed=prev!=e.slot;
  if(end||changed){
   if(bubble!=null)bubble.Hide();
   if(end)Save();
   if(panel!=null&&panel.IsVisible&&page==0)Open(0);
   if(end||a.mode=="plan"&&changed&&prev!=null&&(prev.kind=="study"||prev.kind=="break")&&e.slot!=null&&e.slot.kind!="exam"&&e.slot.kind!="away"){
    if(!a.quiet)System.Media.SystemSounds.Asterisk.Play();
    Say(end?e.note:e.Kind=="study"?"Next up · "+e.Headline:"Take a breather · "+e.Headline);
   }
   if(e.Scope!=oldscope)actionTo=0;
  }
  if(end&&planting&&a.mode=="break")Petal("grown");
  ForestBeat();
  Refresh();CheckPlay();counts++;
#if CAMP_UPDATES
  ApplyWhenIdle();
#endif
 }
 public void Start(bool signin){
   first=!a.onboarded;
   if(first){a.onboarded=true;}
   Save();MakeMini();MakeTray();CampCheck();ReadForest();Refresh();
   anim=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(210)};
   anim.Tick+=delegate{frame=(frame+1)%12;Animate();};anim.Start();
   tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};tick.Tick+=delegate{Beat();};tick.Start();
   if(!signin){Open(0);if(first)Tell(Startup.Enabled?"Click the name tag to tuck the room away.":"Sign-in launch is optional in Settings.");}
#if CAMP_UPDATES
   else if(NativeUpdate.Resuming)CheckPlay();
#endif
   else Say("Good to see you. I'm "+a.name+". "+(e.OnDuty?"I’ll watch for detours.":"I’ll be here when you study."));
 }
 void Quit(){
   exiting=true;StopPlay();if(!forestTest)CampForest.Bus.Clear(CampForest.Bus.Ready);Save();if(tick!=null)tick.Stop();if(anim!=null)anim.Stop();
   if(tray!=null){tray.Visible=false;tray.Dispose();}if(icon!=null)icon.Dispose();
   Application.Current.Shutdown();
 }
}
public static class Program{
 [STAThread] public static int Main(string[] args){
  if(args.Contains("--enable-startup")){bool ok=Startup.Set(true);Console.WriteLine(ok?"STARTUP_OK":"STARTUP_UNAVAILABLE "+Startup.LastError);return ok?0:4;}
  if(args.Contains("--no-startup"))return Startup.Set(false)?0:4;
  if(args.Contains("--self-test"))return Cat.Tests();
  bool single;
  using(var one=new Mutex(true,@"Local\Miso_Focus_Cat_v1",out single)){
   if(!single){if(!args.Contains("--signin")){try{using(var ev=EventWaitHandle.OpenExisting(@"Local\Miso_Show_v1"))ev.Set();}catch{}}return 0;}
   using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Miso_Show_v1")){
    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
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
