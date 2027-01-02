using System;
using CampForest;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
namespace Minehealth {
static class Boot {
 public static bool Test;
 public static string Home,Dir;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern IntPtr LoadLibrary(string filename);
 [STAThread]static int Main(string[] args){
 Test=args.Contains("--check");
 Home=Test?Path.Combine(Environment.CurrentDirectory,"check-"+Guid.NewGuid().ToString("N")):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp");
 Dir=Path.Combine(Home,"release-"+Assembly.GetExecutingAssembly().ManifestModule.ModuleVersionId.ToString("N"));
 bool first;
 using(var mutex=new Mutex(true,Test?"Local\\MinehealthCheck":"Local\\MinehealthCamp2",out first)){
 if(!first){try{using(var ev=EventWaitHandle.OpenExisting(@"Local\MinehealthOpen2"))ev.Set();}catch{}return 0;}
 try{
 Directory.CreateDirectory(Dir);
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("bundle"))
 using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
 foreach(var item in zip.Entries){
 string path=Path.GetFullPath(Path.Combine(Dir,item.FullName));
 if(!path.StartsWith(Dir+Path.DirectorySeparatorChar))throw new IOException();
 Directory.CreateDirectory(Path.GetDirectoryName(path));
 if(item.Name.Length>0)item.ExtractToFile(path,true);
 }}
 AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
 var a=new AssemblyName(e.Name);
 if(a.Name!="Microsoft.Web.WebView2.Core"&&a.Name!="Microsoft.Web.WebView2.WinForms")return null;
 return Assembly.LoadFrom(Path.Combine(Dir,a.Name+".dll"));};
 if(LoadLibrary(Path.Combine(Dir,"WebView2Loader.dll"))==IntPtr.Zero)throw new Exception("WebView2 loader unavailable.");
 SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 // Miso relinquishes the shared profile when it sees the Camp mutex.
 using(var owner=new Mutex(false,Test?null:@"Local\MinehealthRoomOwner")){
  try{if(!owner.WaitOne(15000))throw new IOException("Miso is still syncing. Restart Miso and try again.");}
  catch(AbandonedMutexException){}
  try{Run();return Environment.ExitCode;}finally{owner.ReleaseMutex();}
 }
 }catch(Exception e){Fail(e);return 1;}
 }}
 public static void Fail(Exception e){if(Test)File.WriteAllText("check-error.txt",e.ToString());else MessageBox.Show("Minehealth could not start. Check Microsoft Edge WebView2 Runtime and local storage.\n"+e.Message,"Minehealth");}
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run(){Application.Run(new Camp());}
}
class Camp:Form {
 WebView2 view=new WebView2();
 JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=24000000};
 NotifyIcon tray;TrayPopup trayMenu;
 bool exit;
 bool told;
 EventWaitHandle show,together;
 bool full;Rectangle previous;FormWindowState prior;
 string signal="",until="0";
 int ticks;
 ForestGuard guard=new ForestGuard();
 LeafPopup bloom;
 bool animate=true,joint=false;
 string petModel="",lastTestSession="";bool testWatch;long testEnd;
 // Marshal pipe requests onto the WebView thread. A late response is never
 // used for the next request, and signed-out views cannot access the room.
 string mailTicket;
 readonly Stopwatch roomStartup=Stopwatch.StartNew();
 TaskCompletionSource<string> mailReply;
 async Task<string> Mail(string request){
  const string unavailable="{\"error\":\"Unlock Minehealth and enter camp first.\"}";
  string ticket=Guid.NewGuid().ToString("N");
  var result=new TaskCompletionSource<string>();
  BeginInvoke(new Action(()=>{
   if(IsDisposed||result.Task.IsCompleted||petModel==""){
    result.TrySetResult(roomStartup.ElapsedMilliseconds<8000?"{\"retrying\":true,\"error\":\"Starting Room…\"}":unavailable);
    return;
   }
   mailTicket=ticket;mailReply=result;
   try{Emit(new{type="pet-mail",ticket=ticket,request=request});}
   catch{result.TrySetResult(unavailable);}
  }));
  await Task.WhenAny(result.Task,Task.Delay(3400)).ConfigureAwait(false);
  result.TrySetResult("{\"retrying\":true,\"error\":\"Room is reconnecting. Check delivery before resending.\"}");
  return await result.Task.ConfigureAwait(false);
 }
 void ForestTick(){
  if(Boot.Test)return;
  if(petModel!=""&&ticks%4==0)Bus.Send(Bus.Frame,petModel);
  var r=Bus.Get<Request>(Bus.Ask,7,true);
  if(r==null)return;
  if(r.cmd=="emotes"){Bring();Emit(new{type="emotes"});return;}
  if(r.cmd=="together"){Bring();Emit(new{type="together"});return;}
  if(r.cmd=="request-inbox"){Bring();Emit(new{type="route",text="#Camp/requests"});return;}
  if(r.cmd=="watch"||r.cmd=="share"){
   Bring();var question=r.cmd=="watch"?"Let Miso check selected apps and visible YouTube titles on this PC during this session?":"Notify your teammate if you get distracted this session? Only the distraction signal is shared.";
   if(MessageBox.Show(this,question,"Miso forest",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  }
  Emit(new{type="forest-command",action=r});
 }
 void Bloom(string header,string line){
 if(Boot.Test)return;
 if(bloom!=null&&!bloom.IsDisposed)bloom.Close();
 bloom=new LeafPopup(header,line,animate,()=>{Bring();if(header=="Water break")Emit(new{type="route",text="#Health"});else if(header=="Your tree is waiting"&&!joint)Emit(new{type="route",text="#Focus"});else Emit(new{type="together"});});
 bloom.Show();
 }
 // WebView2 can consume a function key before the page sees it. Handle it
 // locally, then resize outside the synchronous accelerator callback.
 bool f11Down;
 void ScreenKeyDown(object sender,KeyEventArgs e){
  if(e.Control&&!e.Alt){
   bool plus=e.KeyCode==Keys.Oemplus||e.KeyCode==Keys.Add;
   bool minus=e.KeyCode==Keys.OemMinus||e.KeyCode==Keys.Subtract;
   if(plus||minus||e.KeyCode==Keys.D0||e.KeyCode==Keys.NumPad0){
    e.Handled=true;
    BeginInvoke(new Action(()=>{
     if(IsDisposed||view.CoreWebView2==null)return;
     double next=plus?view.ZoomFactor+.1:minus?view.ZoomFactor-.1:1;
     view.ZoomFactor=Math.Max(.7,Math.Min(1.8,Math.Round(next,1)));
    }));
    return;
   }
  }
  if(e.KeyData!=Keys.F11)return;
  e.Handled=true;
  if(f11Down)return;
  f11Down=true;
  BeginInvoke(new Action(()=>{if(!IsDisposed&&Visible)SetFull(!full);}));
 }
 void ScreenKeyUp(object sender,KeyEventArgs e){
  if(e.KeyCode!=Keys.F11)return;
  f11Down=false;e.Handled=true;
 }
 void SetFull(bool on){
 if(on!=full){
 if(on){
 var screen=Screen.FromControl(this);
 prior=WindowState;previous=prior==FormWindowState.Normal?Bounds:RestoreBounds;
 WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;Bounds=screen.Bounds;
 }else{
 FormBorderStyle=FormBorderStyle.Sizable;Bounds=previous;WindowState=prior;
 }
 full=on;view.Focus();
 }
 Emit(new{type="fullscreen",on=full});
 }
 void Signal(){
 if(Boot.Test)return;
 try{
 string dest=Path.Combine(Boot.Home,"duo-signal.txt");
 File.WriteAllText(dest+".new",signal+"\n"+until);
 if(File.Exists(dest))File.Replace(dest+".new",dest,null);else File.Move(dest+".new",dest);
 }catch{}
 }
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=1000};
 class Alarm{public string time{get;set;}public string kind{get;set;}public string id{get;set;}}
 Alarm[] alarms=new Alarm[0]; string last="";
 Relay server;
 public Camp(){
 Text="Minehealth | Base camp";BackColor=Color.FromArgb(16,28,38);Size=new Size(1210,850);MinimumSize=new Size(430,560);StartPosition=FormStartPosition.CenterScreen;
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 view.Dock=DockStyle.Fill;Controls.Add(view);
 view.KeyDown+=ScreenKeyDown;view.KeyUp+=ScreenKeyUp;
 KeyDown+=ScreenKeyDown;KeyUp+=ScreenKeyUp;
 Deactivate+=(s,e)=>{f11Down=false;};
 if(!Boot.Test){
 tray=new NotifyIcon{Visible=true,Icon=Icon,Text="Minehealth"};
 tray.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right)ShowTrayMenu();};
 tray.DoubleClick+=(s,e)=>Bring();tray.BalloonTipClicked+=(s,e)=>Bring();
 show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MinehealthOpen2");
 together=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MinehealthTogether32");
 ThreadPool.RegisterWaitForSingleObject(together,(o,waited)=>{if(IsHandleCreated)BeginInvoke(new Action(()=>{Bring();Emit(new{type="together"});}));},null,-1,false);
 ThreadPool.RegisterWaitForSingleObject(show,(o,waited)=>{if(IsHandleCreated)BeginInvoke(new Action(Bring));},null,-1,false);
 }
 FormClosing+=(s,e)=>{if(!exit&&!Boot.Test&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();if(!told)tray.ShowBalloonTip(2000,"Minehealth","Reminders are running. Right-click the tray icon to quit.",ToolTipIcon.Info);told=true;}};
 FormClosed+=(s,e)=>{if(!Boot.Test)Bus.Clear(Bus.Frame);signal="";until="0";Signal();if(server!=null)server.Stop();timer.Stop();if(trayMenu!=null&&!trayMenu.IsDisposed)trayMenu.Close();if(tray!=null)tray.Dispose();};

 timer.Tick+=(s,e)=>{
 ForestTick();
 var drift=guard.Poll();
 if(drift!=""){bool delivered=Bus.Notify("local");Emit(new{type="drift",text=drift,delivered=delivered});if(!delivered)Bloom("Your tree is waiting","Take a breath and come back to your focus session.");}
 if(++ticks%5==0){
 PartnerPipe.Start(Mail);
 if(!Visible||WindowState==FormWindowState.Minimized)Emit(new{type="duo-poll"});
 if(ticks%15==0&&(signal!=""||until!="0"))Signal();
 }
 var t=DateTime.UtcNow.AddMinutes(330);string slot=t.ToString("yyyyMMddHHmm");if(last!=slot){last=slot;var due=alarms.Where(a=>a.time==t.ToString("HH:mm")).ToArray();
 if(due.Length>0)Alert(due.All(a=>a.kind=="water"));}};
 Shown+=Start;
 }
 void Bring(){Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();}
 void ShowTrayMenu(){
  if(trayMenu==null||trayMenu.IsDisposed)trayMenu=new TrayPopup(Bring,delegate{exit=true;Close();});
  trayMenu.ShowNear(System.Windows.Forms.Cursor.Position);
 }
 void Alert(bool water=false){
 if(water){
  Bloom("Water break","Pause for a sip if you like.");
  Emit(new{type="feedback",text="Water break - A sip if you like."});
  return;
 }
 Bring();System.Media.SystemSounds.Exclamation.Play();if(tray!=null)tray.ShowBalloonTip(5000,"Minehealth","A reminder is due. Open your alarms.",ToolTipIcon.Info);Emit(new{type="open"});Emit(new{type="feedback",text="Reminder due · open your daily list"});}
 async void Start(object s,EventArgs e){
 try{
#if CAMP_UPDATES
 if(!Boot.Test){
  if(NativeUpdate.InTray)Hide();
  new SignIn(false).Refresh();
  // A standalone copy can win Miso's single-instance lock at sign-in.
  // Repair its existing link from Camp even if that copy cannot update itself.
  var pet=new SignIn(true);
  if(pet.Enabled){
   string installed=NativeUpdate.InstalledDesktop(true);
   if(installed!=null)pet.Set(true,installed);
  }
 }
#endif
 var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Boot.Home,"profile"));
 await view.EnsureCoreWebView2Async(env);
 var w=view.CoreWebView2;
 w.Settings.AreBrowserAcceleratorKeysEnabled=false;w.Settings.AreDevToolsEnabled=false;w.Settings.AreDefaultContextMenusEnabled=false;w.Settings.AreHostObjectsAllowed=false;
 w.SetVirtualHostNameToFolderMapping("camp.minehealth.invalid",Path.Combine(Boot.Dir,"web"),CoreWebView2HostResourceAccessKind.Deny);
 w.NavigationStarting+=(o,a)=>{if(!Boot.Test){roomStartup.Restart();petModel="";Bus.Clear(Bus.Frame);}if(!a.Uri.StartsWith("https://camp.minehealth.invalid/index.html",StringComparison.Ordinal))a.Cancel=true;};
 w.NewWindowRequested+=(o,a)=>a.Handled=true;
 w.PermissionRequested+=(o,a)=>a.State=CoreWebView2PermissionState.Deny;
 w.WebMessageReceived+=Receive;
 w.Navigate("https://camp.minehealth.invalid/index.html");
 if(!Boot.Test){PartnerPipe.Start(Mail);timer.Start();}
 if(Boot.Test){await Task.Delay(3800);
 ScreenKeyDown(view,new KeyEventArgs(Keys.Control|Keys.Oemplus));await Task.Delay(120);
 if(Math.Abs(view.ZoomFactor-1.1)>.01)throw new Exception("Zoom in failed");
 ScreenKeyDown(view,new KeyEventArgs(Keys.Control|Keys.Subtract));await Task.Delay(120);
 if(Math.Abs(view.ZoomFactor-1)>.01)throw new Exception("Zoom out failed");
 if(Environment.GetCommandLineArgs().Contains("--check-full")){
  var f11=new KeyEventArgs(Keys.F11);
  ScreenKeyDown(view,f11);
  ScreenKeyDown(view,new KeyEventArgs(Keys.F11));
  await Task.Delay(450);
  if(!f11.Handled||!full||Bounds!=Screen.FromControl(this).Bounds)throw new Exception("F11 on welcome or repeat failed");
  ScreenKeyUp(view,new KeyEventArgs(Keys.F11));
  if(await w.ExecuteScriptAsync("document.querySelector('.expand')?.getAttribute('aria-label')")!="\"Exit full screen\"")throw new Exception("Welcome state failed");
 }
 await w.ExecuteScriptAsync("document.querySelector('.quickEntry')?.click()");await Task.Delay(800);
 if(Environment.GetCommandLineArgs().Contains("--check-full")){
  if(await w.ExecuteScriptAsync("document.querySelector('.expand')?.getAttribute('aria-label')")!="\"Exit full screen\"")throw new Exception("Sign-in state lost");
  ScreenKeyDown(view,new KeyEventArgs(Keys.F11));
  ScreenKeyUp(view,new KeyEventArgs(Keys.F11));
  await Task.Delay(450);
  if(full||FormBorderStyle!=FormBorderStyle.Sizable)throw new Exception("F11 did not exit");
 }
 if(Environment.GetCommandLineArgs().Contains("--check-battle")){
  await w.ExecuteScriptAsync("document.querySelector('.trailLink').click()");await Task.Delay(650);
  if(await w.ExecuteScriptAsync("document.querySelectorAll('.trailMap button').length")!="4")throw new Exception("Boss trail missing");
  await w.ExecuteScriptAsync("document.querySelector('.trailPrep button').click()");await Task.Delay(650);
  await w.ExecuteScriptAsync("document.querySelector('.duel .bChoices button').click()");await Task.Delay(650);
  if(await w.ExecuteScriptAsync("!!document.querySelector('.duelFinish')")!="true")throw new Exception("Battle response missing");
  Environment.ExitCode=0;Close();return;
 }
 if(Environment.GetCommandLineArgs().Contains("--check-forest")){
 await w.ExecuteScriptAsync("window.campEvent({type:'forest-command',action:{cmd:'start',minutes:45,tree:1,session:''}});location.hash='Focus'");
 await Task.Delay(600);
 if(await w.ExecuteScriptAsync("document.querySelector('.grove')?.getAttribute('aria-label').includes('Sakura')")!="true")throw new Exception("Seed handshake failed");
 string id=lastTestSession;
 if(String.IsNullOrEmpty(id))throw new Exception("Missing session");
 Emit(new{type="forest-command",action=new{cmd="watch",session=id}});
 await Task.Delay(350);
 if(!testWatch)throw new Exception("Local watch failed");
 Emit(new{type="forest-command",action=new{cmd="pause",session=id}});
 await Task.Delay(400);
 if(testEnd!=0)throw new Exception("Pause failed");
 Emit(new{type="forest-command",action=new{cmd="resume",session=id}});
 await Task.Delay(400);
 if(testEnd==0)throw new Exception("Resume failed");
 Emit(new{type="forest-command",action=new{cmd="reset",session=id}});
 await Task.Delay(400);
 if(!String.IsNullOrEmpty(lastTestSession))throw new Exception("Reset failed");
 Environment.ExitCode=0;Close();return;
 }
 if(Environment.GetCommandLineArgs().Contains("--check-full")){
 ForestGuard.Verify();var before=Bounds;
 await w.ExecuteScriptAsync("document.querySelector('.expand').click()");await Task.Delay(650);
 if(!full||Bounds!=Screen.FromControl(this).Bounds||FormBorderStyle!=FormBorderStyle.None)throw new Exception("Fullscreen size "+Bounds);
 await w.ExecuteScriptAsync("document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}))");await Task.Delay(500);
 if(full||Bounds!=before||FormBorderStyle!=FormBorderStyle.Sizable)throw new Exception("Window restore "+Bounds);
 WindowState=FormWindowState.Maximized;await Task.Delay(300);
 await w.ExecuteScriptAsync("document.dispatchEvent(new KeyboardEvent('keydown',{key:'F11'}))");await Task.Delay(500);
 if(!full||Bounds!=Screen.FromControl(this).Bounds)throw new Exception("F11 failed");
 await w.ExecuteScriptAsync("document.querySelector('.expand').click()");await Task.Delay(500);
 if(full||WindowState!=FormWindowState.Maximized)throw new Exception("Maximized restore");
 }
 
string text=await w.ExecuteScriptAsync("document.body.innerText");File.WriteAllText("check-ui.txt",text);if(Environment.GetCommandLineArgs().Contains("--check-boards")){
 await w.ExecuteScriptAsync("location.hash='Boards'");await Task.Delay(500);
 if(await w.ExecuteScriptAsync("!!document.querySelector('.bPrompt')&&getComputedStyle(document.querySelector('.bFace')).backgroundImage.includes('boss.png')")!="true")throw new Exception("Practice desk missing");
 await w.ExecuteScriptAsync("document.querySelector('.bChoices button')?.click()");await Task.Delay(500);
 if(await w.ExecuteScriptAsync("!!document.querySelector('.bKey')")!="true")throw new Exception("Practice response missing");
 await w.ExecuteScriptAsync("fetch('rain.ogg').then(r=>r.arrayBuffer()).then(a=>window.audioReady=a.byteLength>400000)");
 await Task.Delay(500);
 if(await w.ExecuteScriptAsync("window.audioReady")!="true")throw new Exception("Recording unavailable");
 Environment.ExitCode=0;
 }else Environment.ExitCode=(text.Contains("Quests")||text.Contains("BOARD PRACTICE")||text.Contains("Focus today"))?0:2;Close();}
 }catch(Exception err){Boot.Fail(err);Environment.ExitCode=1;exit=true;Close();}
 }
 void Emit(object obj){if(!IsDisposed&&view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(json.Serialize(obj));}
 bool generating;
 async void Draft(Dictionary<string,object> request){
  string id=Convert.ToString(request["id"]);
  if(generating){Emit(new{type="bank-draft",id,error="A draft is already running."});return;}
  generating=true;
  try{
   var result=await BoardDraft.Make(request);
   Emit(new{type="bank-draft",id,error=result.Error,text=result.Text});
  }catch{Emit(new{type="bank-draft",id,error="Check your chapter and Miso settings."});}
  finally{generating=false;}
 }
 void Receive(object sender,CoreWebView2WebMessageReceivedEventArgs args){
 if(!args.Source.StartsWith("https://camp.minehealth.invalid/"))return;
 try{
 var m=json.Deserialize<Dictionary<string,object>>(args.WebMessageAsJson);
 switch((string)m["cmd"]){
#if CAMP_UPDATES
 case "native-apply":
  if(!Boot.Test&&!exit&&!generating&&Enabled&&(mailReply==null||mailReply.Task.IsCompleted)&&NativeUpdate.Apply(Convert.ToInt32(m["target"]),!Visible||WindowState==FormWindowState.Minimized)){
   exit=true;
   BeginInvoke(new Action(Close));
  }else if(m.ContainsKey("explicit")&&object.Equals(m["explicit"],true))Emit(new{type="native-retry"});
  break;
#endif
 case "timetable-copy":
 if(!Boot.Test){
  var current=Bus.PlanSource();
  if(current!=Convert.ToString(m["source"])){Emit(new{type="timetable-stale"});break;}
  try{Bus.MirrorPlan(current,Convert.ToString(m["body"]));}
  catch{Emit(new{type="feedback",text="Saved in Camp. Miso could not refresh its timetable. Reopen Camp to retry."});}
 }
 break;
 case "lecture-plan":
 if(!Boot.Test){
  var planFile=new FileInfo(Path.Combine(Boot.Home,"lecture-plan.json"));
  if(planFile.Exists&&planFile.Length<=1048576){
   var days=json.DeserializeObject(File.ReadAllText(planFile.FullName));
   Emit(new{type="lecture-plan",days,version=planFile.LastWriteTimeUtc.Ticks.ToString()});
  }else if(!planFile.Exists)Emit(new{type="timetable-source",version="0"});
 }
 break;
 case "internet-code":
 try{
 if(Boot.Test)throw new IOException();
 var code=File.ReadAllText(Path.Combine(Boot.Home,"Internet-pairing-code.txt")).Trim();
 if(!System.Text.RegularExpressions.Regex.IsMatch(code,"^[a-f0-9]{32}$"))throw new IOException();
 Emit(new{type="internet-code",value=code});
 }catch{Emit(new{type="internet-code",value=""});}
 break;
 case "duo-key":
 try{
 if(Boot.Test)throw new IOException();
 var path=Path.Combine(Boot.Home,"camp-public-owner.dpapi");
 var raw=System.Security.Cryptography.ProtectedData.Unprotect(
 File.ReadAllBytes(path),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
 var owner=Encoding.UTF8.GetString(raw);
 if(!System.Text.RegularExpressions.Regex.IsMatch(owner,"^[a-f0-9]{32}$"))throw new IOException();
 Emit(new{type="duo-key",value=owner});
 }catch{Emit(new{type="duo-key",value=""});}
 break;
 case "pet-reply":
 if(mailReply!=null&&mailTicket==Convert.ToString(m["ticket"])){
  var result=mailReply;mailReply=null;mailTicket=null;
  result.TrySetResult(Convert.ToString(m["reply"]));
 }
 break;
 case "forest-frame":
 if(Boot.Test){
 var v=json.Deserialize<CampForest.View>(Convert.ToString(m["model"]));lastTestSession=v.session;testWatch=v.watch;testEnd=v.end;
 }else{
 petModel=Convert.ToString(m["model"]);
 if(petModel.Length<6000)Bus.Send(Bus.Frame,petModel);
 }
 break;
 case "guard":
 joint=Convert.ToBoolean(m["joint"]);animate=Convert.ToBoolean(m["motion"]);
 guard.Set(Convert.ToInt64(m["until"]),Convert.ToString(m["session"]),Convert.ToString(m["extra"]),Convert.ToBoolean(m["browsers"]));break;
 case "forest-react":if(!Boot.Test)Bus.Notify("reaction");break;
 case "leaf":
 if(!Boot.Test&&Bus.Notify(Convert.ToBoolean(m["cheer"])?"leaf":"drift"))break;
 if(Convert.ToBoolean(m["cheer"]))Bloom("A leaf from your teammate","You’ve got this. Keep growing together.");
 else Bloom("A little encouragement?","Your teammate lost focus. Click to send a leaf.");
 break;
 case "bank-generate":Draft(m);break;
 case "board-open":Bring();SetFull(true);break;
 case "fullscreen-state":Emit(new{type="fullscreen",on=full});break;
 case "fullscreen":SetFull(Convert.ToBoolean(m["on"]));break;
 case "duo-signal":
 var token=Convert.ToString(m["signal"]);
 signal=System.Text.RegularExpressions.Regex.IsMatch(token,"^[0-9a-f]{32}$")?token:"";
 long stamp;
 until=long.TryParse(Convert.ToString(m["until"]),out stamp)?stamp.ToString():"0";
 Signal();break;
 case "miso":
 if(!Boot.Test){
 string place=(string)m["place"];
 if(place=="phone"||place=="pc"||place=="travel"){
 string dest=Path.Combine(Boot.Home,"miso-place.txt");
 File.WriteAllText(dest+".new",place);
 if(File.Exists(dest))File.Replace(dest+".new",dest,null);else File.Move(dest+".new",dest);
 }}
 break;
 case "alarms":alarms=json.ConvertToType<Alarm[]>(m["list"]);if(!Boot.Test)timer.Start();break;
 case "chime":System.Media.SystemSounds.Asterisk.Play();break;
 case "test":Alert();break;
 case "backup":using(var save=new SaveFileDialog{FileName="Minehealth-"+DateTime.Now.ToString("yyyy-MM-dd")+".camp",Filter="Encrypted camp|*.camp"}){if(save.ShowDialog()==DialogResult.OK){File.WriteAllText(save.FileName,(string)m["body"]);Emit(new{type="feedback",text="Encrypted copy saved"});}}break;
 case "link":Uri u;if(Uri.TryCreate((string)m["url"],UriKind.Absolute,out u)&&(u.Scheme=="https"||u.Scheme=="http"))Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});break;
 case "stop":if(server!=null)server.Stop();server=null;break;
 case "host":
 string route=(string)m["route"],body=(string)m["body"];
 if(server!=null&&String.IsNullOrEmpty(server.IPs)){server.Stop();server=null;}
 if(server==null){server=new Relay(route,body,data=>BeginInvoke(new Action(()=>Emit(new{type="incoming",body=data}))));}
 else server.Body=body;
 Emit(new{type="host",ip=server.IPs});break;
 }
 }catch{Emit(new{type="feedback",text="Could not complete that request. Check network and file access."});}
 }
}
public class Relay{
 public volatile string Body;public string IPs;
 readonly string route;readonly Action<string> accept;
 List<TcpListener> sockets=new List<TcpListener>();
 public static bool Private(IPAddress ip){var b=ip.GetAddressBytes();return b.Length==4&&(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31);}
 public Relay(string path,string data,Action<string> incoming,bool test=false){
 Body=data;route=path;accept=incoming;
 var ips=test?new[]{IPAddress.Loopback}:System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(x=>x.Address).Where(Private).Distinct().ToArray();
 foreach(var ip in ips){try{var l=new TcpListener(ip,48763);l.Start(4);sockets.Add(l);Task.Run(()=>Serve(l,test));}catch(SocketException){}}
 IPs=String.Join(", ",sockets.Select(x=>((IPEndPoint)x.LocalEndpoint).Address.ToString()));
 }
 public void Stop(){foreach(var l in sockets)l.Stop();}
 async Task Serve(TcpListener listener,bool test){
 while(true){TcpClient c;try{c=await listener.AcceptTcpClientAsync();}catch{return;}
 using(c)try{
 c.ReceiveTimeout=6000;c.SendTimeout=6000;
 if(!test&&!Private(((IPEndPoint)c.Client.RemoteEndPoint).Address))continue;
 var str=c.GetStream();var header=new StringBuilder();
 int end=0;while(end!=0x0d0a0d0a&&header.Length<4096){int a=str.ReadByte();if(a<0)break;end=(end<<8)|a;header.Append((char)a);}
 var lines=header.ToString().Split('\n');if(lines[0].Trim()!="POST /pair/"+route+" HTTP/1.1")continue;
 string size=lines.First(t=>t.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase)).Split(':')[1];
 int n=int.Parse(size);if(n<40||n>12582912)continue;
 var payload=new byte[n];int pos=0;while(pos<n){int count=str.Read(payload,pos,n-pos);if(count==0)break;pos+=count;}
 if(pos!=n)continue;string value=Encoding.ASCII.GetString(payload);if(!value.StartsWith("MH2."))continue;
 accept(value);string output=Body;var head=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: "+output.Length+"\r\n\r\n");
 str.Write(head,0,head.Length);var bytes=Encoding.ASCII.GetBytes(output);str.Write(bytes,0,bytes.Length);
 }catch{}
 }}
}
}
