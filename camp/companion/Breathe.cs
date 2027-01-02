using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Forms=System.Windows.Forms;

namespace Miso {
public partial class Cat {
 public class BreatheSession {
  public string id="";
  public long start;
  public bool remote,shared;
 }
 BreatheWindow breathing;

 static bool IsBreathe(string text){
  return String.Equals((text??"").Trim(),"/breathe",StringComparison.OrdinalIgnoreCase);
 }
 async Task SendBreathe(string raw){
  if(reconnecting||!chatPaired||chatRoom==""||!ChatVisible||!String.IsNullOrEmpty(chatError))return;
  int session=chatSession;
  var editor=question;
  string room=chatRoom;
  chatSending=true;UpdateChatControls();
  try{
   var result=await MailCall("breathe","","",room);
   if(exiting||chatRoom!=""&&chatRoom!=room)return;
   bool current=session==chatSession&&ChatVisible;
   if(!result.accepted||result.breathe==null){
    if(current)ChatTell(String.IsNullOrEmpty(result.error)?"Couldn’t start a pause. Check Room.":result.error);
    return;
   }
   if(chatRoom==room&&editor==question&&editor.Text==raw)editor.Clear();
   OpenBreathe(room,result.breathe,current&&chat.IsActive);
  }finally{chatSending=false;UpdateChatControls();PollChat();}
 }
 // Peeks continue when Moonrise is hidden. A hidden chat clears chatRoom, so
 // use the handle in the response to distinguish that from leaving the room.
 void ApplyBreathe(Mailbox box){
  if(exiting||box.retrying||!String.IsNullOrEmpty(box.error))return;
  if(breathing!=null&&(!box.paired||box.room!=breathing.room))CloseBreathe();
  if(box.paired&&!String.IsNullOrEmpty(box.room))OpenBreathe(box.room,box.breathe,false);
 }
 void CloseBreathe(){if(breathing!=null)breathing.window.Close();}
 bool TakeBreathe(BreatheSession pulse,long now){
  if(pulse==null||String.IsNullOrWhiteSpace(pulse.id)||pulse.id.Length>256||
     pulse.start<=now-18000||pulse.start>now+3000)return false;
  // Keep only opaque fingerprints in local settings. Neither the room handle
  // nor a session ID goes to the scene or into a portable backup.
  string key=HistoryDigest("breathe/v1:"+pulse.id);
  var seen=a.breatheSeen??new string[0];
  if(seen.Contains(key))return false;
  a.breatheSeen=new[]{key}.Concat(seen).Take(16).ToArray();
  bool show=!pulse.remote||breathing==null&&now>=a.breatheQuietUntil;
  if(show)a.breatheQuietUntil=Math.Max(a.breatheQuietUntil,now+60000);
  if(!forestTest)Save();
  return show;
 }
 void OpenBreathe(string room,BreatheSession pulse,bool activate){
  if(exiting||!TakeBreathe(pulse,Engine.Now()))return;
  CloseBreathe();
  breathing=new BreatheWindow(this,room,pulse,activate&&!pulse.remote);
  breathing.Show();
 }

 sealed partial class BreatheWindow {
  readonly Cat cat;
  readonly BreatheSession pulse;
  public readonly string room;
  public readonly Window window;
  readonly DispatcherTimer timer=new DispatcherTimer();
  BreatheView view;
  Action<double> frame;
  bool ready,closed;
  public BreatheWindow(Cat owner,string handle,BreatheSession session,bool activate){
   cat=owner;room=handle;pulse=session;
   window=new Window{Title="A moment to breathe",Topmost=true,ShowInTaskbar=false,
    ShowActivated=activate&&!cat.forestTest,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
    Background=C("#101C33"),WindowStartupLocation=WindowStartupLocation.Manual};
   if(cat.forestTest)window.Opacity=0;
   var loading=Stack(T("Take a moment",22,Paper,true,true),Gap(20),Btn("Close   ·   Esc",window.Close,Mint,Ink));
   loading.VerticalAlignment=VerticalAlignment.Center;loading.Width=200;window.Content=loading;
   window.SourceInitialized+=delegate{Position();};
   window.SizeChanged+=delegate{if(view!=null)view.FitView();};
   window.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;window.Close();}};
   window.Closed+=delegate{
    closed=true;timer.Stop();
    if(cat.breathing==this)cat.breathing=null;
    ReleaseView();
   };
   timer.Tick+=delegate{
    if(frame!=null){
     double seconds=(Engine.Now()-pulse.start)/1000.0;
     if(seconds>=60)window.Close();else frame(Math.Max(0,seconds));
    }else Fallback();
   };
  }
  void Position(){
   var active=GetForegroundWindow();
   var screen=active==IntPtr.Zero?Forms.Screen.FromPoint(Forms.Cursor.Position):Forms.Screen.FromHandle(active);
   // Use physical monitor bounds, including the taskbar. Keep Moonpeek Stop reachable.
   var area=screen.Bounds;
   if(cat.moonBar!=null){
    area=screen.WorkingArea;
    int strip=(int)Math.Ceiling(64*PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice.M22);
    area.Y+=strip;area.Height=Math.Max(1,area.Height-strip);
   }
   PlaceReset(new WindowInteropHelper(window).Handle,IntPtr.Zero,area.Left,area.Top,area.Width,area.Height,0x14);
  }
  public async void Show(){
   window.Show();
   timer.Interval=TimeSpan.FromSeconds(9);timer.Start();
   try{
    RoomRuntime.Load();
    view=new BreatheView(this);
    await view.Open();
   }catch{Fallback();}
  }
  void ReleaseView(){
   if(view!=null){view.Close();view=null;}
  }
  public void Handle(string message){
   if(closed||frame!=null)return;
   if(message=="ready"){
    view.Reveal();ready=true;
    window.Content=null;
    timer.Stop();
   }else if(message=="close")window.Close();
   else if(message=="quiet")Quiet();
   else if(message=="failed")Fallback();
  }
  void Quiet(){
   cat.a.breatheQuietUntil=Engine.Now()+3600000;
   if(!cat.forestTest)cat.Save();
   window.Close();
  }
  void Fallback(){
   if(closed||frame!=null)return;
   ReleaseView();ready=false;
   var content=cat.MeditationScene(window.Close,out frame,6);
   if(pulse.remote){
    var quiet=Btn("Quiet for 1 hour",Quiet,"#254454",Paper,32,13);
    quiet.HorizontalAlignment=HorizontalAlignment.Right;quiet.VerticalAlignment=VerticalAlignment.Top;
    quiet.Margin=new Thickness(12);content.Children.Add(quiet);
   }
   window.Content=content;
   frame(Math.Max(0,(Engine.Now()-pulse.start)/1000.0));
   timer.Interval=TimeSpan.FromMilliseconds(40);timer.Start();
  }
  // Keep WebView2 types isolated until RoomRuntime registers its embedded SDK.
  sealed partial class BreatheView {
   const string origin="https://breathe.minehealth.invalid/",page=origin+"index.html";
   readonly BreatheWindow parent;
   CoreWebView2Controller controller;
   bool closed;
   public BreatheView(BreatheWindow owner){parent=owner;}
   public async Task Open(){
    var profile=parent.cat.forestTest?Path.GetFullPath("qa/breathe-"+Guid.NewGuid().ToString("N")):
     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","Breathe");
    var env=await CoreWebView2Environment.CreateAsync(null,profile,new CoreWebView2EnvironmentOptions{
     AdditionalBrowserArguments="--autoplay-policy=no-user-gesture-required"});
    if(closed)return;
    var host=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(parent.window).Handle);
    if(closed){host.Close();return;}
    controller=host;controller.IsVisible=false;
    FitView();
    var web=host.CoreWebView2;
    if(parent.cat.forestTest)web.IsMuted=true;
    web.Settings.AreDevToolsEnabled=false;web.Settings.AreHostObjectsAllowed=false;
    web.Settings.AreDefaultContextMenusEnabled=false;web.Settings.IsZoomControlEnabled=false;
    web.Settings.AreBrowserAcceleratorKeysEnabled=false;web.Settings.IsBuiltInErrorPageEnabled=false;
    web.NavigationStarting+=(s,e)=>e.Cancel=e.Uri!=page;
    web.NewWindowRequested+=(s,e)=>e.Handled=true;
    web.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
    web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
    web.WebResourceRequested+=(s,e)=>{
     bool module=e.Request.Uri==origin+"breatheScene.js";
     string sound=new[]{"rain","waves","forest"}.FirstOrDefault(name=>e.Request.Uri==origin+name+".ogg");
     bool ok=module||sound!=null||e.Request.Uri==page;
     var data=ok?new MemoryStream(Store.Bytes(sound??(module?"breatheScene":"breathe"))):null;
     e.Response=env.CreateWebResourceResponse(data,ok?200:404,ok?"OK":"Unavailable",
      "Content-Type: "+(module?"application/javascript":sound!=null?"audio/ogg":"text/html")+"; charset=utf-8\r\nCache-Control: no-store\r\n"+
      "Content-Security-Policy: default-src 'none'; connect-src 'self'; style-src 'unsafe-inline'; script-src 'self' 'unsafe-inline'; img-src data:; base-uri 'none'; frame-ancestors 'none'");
    };
    web.WebMessageReceived+=(s,e)=>{
     if(closed||e.Source!=page)return;
     try{
      string action=e.TryGetWebMessageAsString();
      if(action=="init"){
       var pulse=parent.pulse;
       web.PostWebMessageAsJson(Store.Json().Serialize(new{pulse.start,pulse.remote,pulse.shared}));
      }else Dispatch(action);
     }catch{Dispatch("failed");}
    };
    web.ProcessFailed+=delegate{Dispatch("failed");};
    web.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess)Dispatch("failed");};
    web.Navigate(page);
   }
   // Never dispose a WebView2 controller inside one of its own callbacks.
   void Dispatch(string action){
    parent.window.Dispatcher.BeginInvoke(new Action(delegate{
     if(closed)return;
     try{parent.Handle(action);}catch{parent.Fallback();}
    }));
   }
   public void FitView(){
    if(controller==null||closed)return;
    var window=parent.window;
    var scale=PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice;
    controller.Bounds=new System.Drawing.Rectangle(0,0,(int)Math.Round(window.ActualWidth*scale.M11),(int)Math.Round(window.ActualHeight*scale.M22));
   }
   public void Reveal(){
    controller.IsVisible=true;
    if(parent.window.IsActive)controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
   }
   public void Close(){
    closed=true;
    if(controller!=null){
     try{controller.Close();}catch(System.Runtime.InteropServices.COMException){}catch(InvalidOperationException){}
     controller=null;
    }
   }
  }
 }
}
}
