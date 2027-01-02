using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Miso {
public partial class Cat {
 CallWindow call;
 readonly Queue<string> endedCalls=new Queue<string>();

 void StartCall(string mode){
  if(call!=null){call.Restore();return;}
  if(exiting||reconnecting||!chatPaired||String.IsNullOrEmpty(chatRoom)||!String.IsNullOrEmpty(chatError)){
   ChatTell("Connect to Room before calling.");return;
  }
  call=new CallWindow(this,chatRoom,mode);
  call.Open();
 }
 void ApplyCall(Mailbox box){
  if(exiting||box.retrying||!String.IsNullOrEmpty(box.error))return;
  if(call!=null&&(!box.paired||box.room!=call.room))call.Close();
  if(call!=null||!box.paired||!box.callRing||String.IsNullOrEmpty(box.room))return;
  call=new CallWindow(this,box.room,"incoming");
  call.Open();
 }

 // A native top-level window and timer survive chat dismissal and the handoff
 // between Camp and the embedded Room worker. Only signaling uses MailCall.
 sealed class CallWindow {
  readonly Cat cat;
  public readonly string room;
  readonly string mode;
  readonly Func<string,string,Task<Mailbox>> exchange;
  readonly DispatcherTimer poll=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
  public readonly Window window;
  public bool DeviceRequested {get;private set;}
  CallView view;
  bool ready,closing,closed,polling;
  string session="";
  public CallWindow(Cat owner,string handle,string start,Func<string,string,Task<Mailbox>> transport=null){
   cat=owner;room=handle;mode=start;
   exchange=transport??((op,value)=>cat.MailCall(op,value,"",room));
   window=new Window{Title="Moonrise · "+(mode=="incoming"?"Incoming call":mode=="video"?"Video call":"Voice call"),
    Width=840,Height=600,MinWidth=380,MinHeight=420,ResizeMode=ResizeMode.CanResize,
    Background=C("#141324"),WindowStartupLocation=WindowStartupLocation.CenterScreen,
    ShowActivated=mode!="incoming"&&!cat.forestTest,ShowInTaskbar=!cat.forestTest};
   if(cat.forestTest)window.Opacity=0;
   window.Content=T("Opening call…",18,White,true,true);
   window.SizeChanged+=delegate{if(view!=null)view.Fit();};
   window.StateChanged+=delegate{if(view!=null)view.Fit();};
   window.LocationChanged+=delegate{if(view!=null)view.Moved();};
   window.Closing+=(s,e)=>{
    if(closed||cat.exiting)return;
    e.Cancel=true;
    if(!closing)HangUp();
   };
   window.Closed+=delegate{Release();};
   poll.Tick+=delegate{Poll();};
  }
  public void Restore(){
   if(!window.IsVisible||closing)return;
   if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;
   window.Activate();
  }
  public async void Open(){
   try{
    // A peek can arrive after the caller has already hung up. Wait for
    // a current invitation before showing a window or loading any media UI.
    string[] first=null;
    if(mode=="incoming"){
     long until=Engine.Now()+5000;
     while(!closed&&Engine.Now()<until){
      var box=await exchange("call-poll","");
      if(closed)return;
      if(!box.retrying&&String.IsNullOrEmpty(box.error)){
       if(!box.paired||box.room!=room){Close();return;}
       if(box.callRing&&SelectRing(box.calls)){
        first=box.calls;break;
       }
      }
      await Task.Delay(150);
     }
     if(closed)return;
     if(first==null){Close();return;}
    }
    window.Show();
    RoomRuntime.Load();
    view=new CallView(this);
    var loading=view.Open();
    if(await Task.WhenAny(loading,Task.Delay(15000))!=loading)throw new TimeoutException();
    await loading;
    if(closed||closing)return;
    ready=true;
    window.Content=null;
    Receive(first);
    poll.Start();
    Poll();
   }catch{Fail();}
  }
  class Signal {public string type="",id="";}
  static Signal Parse(string json){
   try{return Store.Json().Deserialize<Signal>(json);}catch{return null;}
  }
  bool SelectRing(string[] packets){
   if(packets==null)return false;
   foreach(string json in packets){
    var p=Parse(json);Guid id;
    if(p==null||p.type!="ring"||!Guid.TryParseExact(p.id,"N",out id)||cat.endedCalls.Contains(p.id))continue;
    session=p.id;return true;
   }
   return false;
  }
  void Receive(string[] packets){
   if(packets==null)return;
   foreach(string json in packets){
    var p=Parse(json);
    if(p==null||String.IsNullOrEmpty(p.id)||cat.endedCalls.Contains(p.id))continue;
    view.Post("{\"cmd\":\"receive\",\"packet\":"+json+"}");
   }
  }
  async void Poll(){
   if(polling||closing||closed)return;
   polling=true;
   try{
    var box=await exchange("call-poll","");
    if(closed||closing||box.retrying)return;
    if(!String.IsNullOrEmpty(box.room)&&box.room!=room){Close();return;}
    if(!String.IsNullOrEmpty(box.error)){Error(box.error);return;}
    if(!box.paired){Close();return;}
    Receive(box.calls);
   }catch{Fail();}finally{polling=false;}
  }
  async void Send(object packet){
   if(closed||packet==null)return;
   try{
    string json=Store.Json().Serialize(packet);
    var p=Parse(json);
    if(p==null||String.IsNullOrEmpty(p.id))return;
    if(session==""&&p.type=="ring")session=p.id;
    var result=await exchange("call-send",json);
    if(closed||closing)return;
    if(!String.IsNullOrEmpty(result.room)&&result.room!=room){Close();return;}
    if(!result.accepted)Error(result.error);
   }catch{Fail();}
  }
  void Error(string error){
   view.Post(Store.Json().Serialize(new{cmd="receive",packet=new{type="error",error=String.IsNullOrEmpty(error)?"Call unavailable. Check Room.":error}}));
  }
  async void HangUp(){
   closing=true;poll.Stop();
   // Cancel the native close until dispose has posted its final bye. Never
   // wait indefinitely for a crashed renderer or close inside a COM callback.
   await Task.Yield();
   if(closed)return;
   try{
    if(ready){
     view.Post("{\"cmd\":\"dispose\"}");
     await Task.Delay(1200);
    }
   }catch{}
   Close();
  }
  void Fail(){
   if(closed)return;
   Close();
   if(!cat.exiting&&!cat.forestTest){
    if(cat.ChatVisible)cat.ChatTell("Couldn’t open the call. Check WebView2.");
    else cat.Say("Call unavailable. Check WebView2.");
   }
  }
  public void Close(){
   if(closed)return;
   Release();window.Close();
  }
  void Release(){
   if(closed)return;
   closed=true;poll.Stop();
   if(cat.call==this)cat.call=null;
   if(session!=""){
    cat.endedCalls.Enqueue(session);
    if(cat.endedCalls.Count>32)cat.endedCalls.Dequeue();
   }
   if(view!=null)view.Close();
  }

  // Resolve the embedded WebView2 assembly only after RoomRuntime.Load().
  sealed class CallView {
   const string origin="https://call.minehealth.invalid/",page=origin+"index.html";
   readonly CallWindow owner;
   CoreWebView2Controller controller;
   readonly TaskCompletionSource<bool> mounted=new TaskCompletionSource<bool>();
   class Message {public string cmd="",state="";public bool muted=false;public object packet=null;}
   public CallView(CallWindow parent){owner=parent;}
   public async Task Open(){
    var profile=owner.cat.forestTest?Path.Combine(Path.GetTempPath(),"miso-call-"+Guid.NewGuid().ToString("N")):
     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","Calls");
    var env=await CoreWebView2Environment.CreateAsync(null,profile,new CoreWebView2EnvironmentOptions{
     AdditionalBrowserArguments="--autoplay-policy=no-user-gesture-required"+(owner.cat.forestTest?" --use-fake-device-for-media-stream":"")});
    if(owner.closed)return;
    var host=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(owner.window).Handle);
    if(owner.closed){host.Close();return;}
    controller=host;Fit();
    var web=host.CoreWebView2;
    if(owner.cat.forestTest)web.IsMuted=true;
    web.Settings.AreDevToolsEnabled=false;web.Settings.AreHostObjectsAllowed=false;
    web.Settings.AreDefaultContextMenusEnabled=false;web.Settings.AreBrowserAcceleratorKeysEnabled=false;
    web.Settings.IsBuiltInErrorPageEnabled=false;
    bool navigated=false;
    web.NavigationStarting+=(s,e)=>{e.Cancel=navigated||e.Uri!=page;if(!e.Cancel)navigated=true;};
    web.NewWindowRequested+=(s,e)=>e.Handled=true;
    web.PermissionRequested+=(s,e)=>{
     owner.DeviceRequested=true;
     e.SavesInProfile=false;
     e.State=CoreWebView2PermissionState.Deny;
     if(owner.closed||owner.closing||owner.cat.forestTest||!owner.window.IsVisible||
        owner.window.WindowState==WindowState.Minimized||(e.Uri!=page&&e.Uri!=origin))return;
     if(e.PermissionKind!=CoreWebView2PermissionKind.Camera&&e.PermissionKind!=CoreWebView2PermissionKind.Microphone)return;
     // WebView2 displays its native device prompt. Never persist permission
     // across requests or turn a ring into a grant.
     e.State=CoreWebView2PermissionState.Default;
    };
    web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
    web.WebResourceRequested+=(s,e)=>{
     bool module=e.Request.Uri==origin+"call.js",ok=module||e.Request.Uri==page;
     var data=ok?new MemoryStream(Store.Bytes(module?"callModule":"callPage")):null;
     e.Response=env.CreateWebResourceResponse(data,ok?200:404,ok?"OK":"Unavailable",
      "Content-Type: "+(module?"application/javascript":"text/html")+"; charset=utf-8\r\nCache-Control: no-store\r\n"+
      "Content-Security-Policy: default-src 'none'; script-src 'self' 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:; media-src blob:; base-uri 'none'; frame-ancestors 'none'");
    };
    web.WebMessageReceived+=(s,e)=>{
     if(owner.closed||e.Source!=page)return;
     try{
      var msg=Store.Json().Deserialize<Message>(e.WebMessageAsJson);
      Dispatch(delegate{
       switch(msg.cmd){
        case "init":Post(Store.Json().Serialize(new{cmd="start",start=owner.mode}));break;
        case "label":owner.window.Title="Moonrise · "+msg.state+(msg.muted?" · Muted":"");break;
        case "ready":mounted.TrySetResult(true);break;
        case "send":owner.Send(msg.packet);break;
        case "disposed":case "close":owner.Close();break;
       }
      });
     }catch{Dispatch(owner.Fail);}
    };
    web.ProcessFailed+=delegate{Dispatch(owner.Fail);};
    web.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess)Dispatch(owner.Fail);};
    web.Navigate(page);
    await mounted.Task;
   }
   void Dispatch(Action action){
    owner.window.Dispatcher.BeginInvoke(new Action(delegate{
     if(owner.closed)return;
     try{action();}catch{owner.Fail();}
    }));
   }
   public void Post(string json){controller.CoreWebView2.PostWebMessageAsJson(json);}
   public void Moved(){if(controller!=null)controller.NotifyParentWindowPositionChanged();}
   [System.Runtime.InteropServices.DllImport("user32.dll")]
   static extern bool GetClientRect(IntPtr hwnd,out System.Drawing.Rectangle rect);
   public void Fit(){
    if(controller==null)return;
    var w=owner.window;
    controller.IsVisible=w.WindowState!=WindowState.Minimized;
    if(!controller.IsVisible)return;
    // GetClientRect starts at (0,0), excluding the native resize frame.
    System.Drawing.Rectangle bounds;
    if(GetClientRect(new WindowInteropHelper(w).Handle,out bounds))controller.Bounds=bounds;
   }
   public void Close(){
    mounted.TrySetCanceled();
    if(controller!=null){
     try{controller.Close();}catch(System.Runtime.InteropServices.COMException){}catch(InvalidOperationException){}
     controller=null;
    }
   }
  }
 }
}
}
