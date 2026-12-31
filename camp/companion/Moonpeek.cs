using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Miso {
public partial class Cat {
 Button moonButton;
 Window moonBar;
 Action stopMoon;
 bool bothSharing,asking;
 string moonSession="";
 void MoonControls(){
  if(moonButton==null)return;
  moonButton.Content="Moonpeek";
  moonButton.ToolTip=moonBar==null?"Start a mutual screen sharing session":bothSharing?
    "Take one picture of your partner’s shared screen and post it in Moonrise":"Waiting for both PCs to share";
  moonButton.IsEnabled=chatPaired&&chatOnline&&!reconnecting&&chatRoom!=""&&String.IsNullOrEmpty(chatError)&&!asking;
 }
 async void MoonClick(){
  if(!ChatVisible||!moonButton.IsEnabled||forestTest||exiting)return;
  if(moonBar==null){
   try{
    RoomRuntime.Load();
    var session=new MoonWindow(this,chatRoom);
    await session.Open();
   }catch{if(stopMoon!=null)stopMoon();ChatTell("Couldn’t open Moonpeek. Check WebView2.");}
   return;
  }
  if(!bothSharing){
   moonBar.Activate();
   ChatTell("Both PCs need to join Moonpeek before a shot can be taken.");
   return;
  }
  string key=moonSession;
  asking=true;MoonControls();
  try{
   var box=await MailCall("moon-ask",key,"",chatRoom);
   if(ChatVisible&&moonSession==key)ChatTell(box.accepted?"Requested a shot. It will appear here when shared.":box.error);
  }finally{asking=false;MoonControls();}
 }

 // This visible, isolated picker is separate from the background Room worker.
 // Only a local click inside it can create a browser display-sharing grant.
 sealed class MoonWindow {
  const string url="https://moonpeek.minehealth.invalid/session";
  readonly Cat cat;
  readonly string room,session=Guid.NewGuid().ToString("N");
  readonly Window bar;
  readonly DispatcherTimer ticker=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(750)};
  CoreWebView2Controller controller;
  bool ended,joined,polling,requested;
  long deadline;
  public MoonWindow(Cat owner,string handle){
   cat=owner;room=handle;
   bar=new Window{Title="Moonpeek · Screen sharing",Width=392,Height=336,Topmost=true,
    WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,
    Background=C("#202339"),Content=T("Opening Moonpeek…",14,White,true,true)};
   if(!cat.forestTest)bar.Owner=cat.chat;
   bar.Closed+=delegate{Close();};
   if(cat.forestTest){bar.Opacity=0;bar.ShowActivated=false;bar.ShowInTaskbar=false;}
   bar.StateChanged+=delegate{if(bar.WindowState!=WindowState.Normal)Close();};
   bar.IsVisibleChanged+=delegate{if(!bar.IsVisible)Close();};
   bar.SizeChanged+=delegate{Fit();};
   ticker.Tick+=delegate{Poll();};
  }
  bool Visible(){
   return !ended&&!cat.exiting&&cat.chatRoom==room&&cat.moonBar==bar&&bar.IsVisible&&bar.Topmost&&
    bar.WindowState==WindowState.Normal&&Engine.Now()<deadline&&
    (!joined||bar.Opacity==1&&SystemParameters.WorkArea.Contains(new Rect(bar.Left,bar.Top,bar.Width,bar.Height)));
  }
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flags);
  // A full-screen window or another virtual desktop can cover a topmost bar.
  // Check the indicator and Stop target before taking or submitting a picture.
  bool CanShare(){
   if(!Visible()||!joined||cat.forestTest)return false;
   var hwnd=new WindowInteropHelper(bar).Handle;
   foreach(double x in new[]{11.0,bar.Width-34}){
    var p=bar.PointToScreen(new Point(x,bar.Height/2));
    var hit=WindowFromPoint(new System.Drawing.Point((int)p.X,(int)p.Y));
    if(hit==IntPtr.Zero||GetAncestor(hit,2)!=hwnd)return false;
   }
   return true;
  }
  void Fit(){
   if(controller==null||ended)return;
   var dpi=PresentationSource.FromVisual(bar).CompositionTarget.TransformToDevice;
   controller.Bounds=new System.Drawing.Rectangle(0,0,(int)Math.Round(bar.ActualWidth*dpi.M11),(int)Math.Round(bar.ActualHeight*dpi.M22));
  }
  public async System.Threading.Tasks.Task Open(){
   cat.moonBar=bar;cat.stopMoon=Close;cat.moonSession=session;
   deadline=Engine.Now()+120000;
   bar.Show();cat.MoonControls();ticker.Start();
   var profile=cat.forestTest?Path.GetFullPath("qa/moon-"+session):
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","Moonpeek");
   var env=await CoreWebView2Environment.CreateAsync(null,profile);
   if(!Visible()){Close();return;}
   var host=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(bar).Handle);
   if(!Visible()){host.Close();Close();return;}
   controller=host;Fit();
   var web=host.CoreWebView2;
   web.Settings.AreDevToolsEnabled=false;web.Settings.AreHostObjectsAllowed=false;
   web.Settings.AreDefaultContextMenusEnabled=false;web.Settings.IsZoomControlEnabled=false;
   web.NavigationStarting+=(s,e)=>e.Cancel=e.Uri!=url;
   web.NewWindowRequested+=(s,e)=>e.Handled=true;
   web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   web.WebResourceRequested+=(s,e)=>{
    bool ok=e.Request.Uri==url;
    e.Response=env.CreateWebResourceResponse(ok?new MemoryStream(Store.Bytes("moonpeek")):null,ok?200:404,ok?"OK":"Unavailable",
     "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; media-src blob:; base-uri 'none'; frame-ancestors 'none'");
   };
   web.WebMessageReceived+=(s,e)=>{
    if(e.Source!=url||!Visible()){Close();return;}
    try{Handle(Store.Json().Deserialize<Reply>(e.WebMessageAsJson));}catch{Close();}
   };
   web.ProcessFailed+=delegate{Close();};
   controller.IsVisible=true;
   web.Navigate(url);
  }
  public async System.Threading.Tasks.Task CheckPicker(){
   if(!cat.forestTest)throw new InvalidOperationException();
   try{
    await Open();
    var web=controller.CoreWebView2;
    for(int i=0;i<100;i++){
     await System.Threading.Tasks.Task.Delay(50);
     if(await web.ExecuteScriptAsync("!!document.querySelector('#start')")!="true")continue;
     Require(await web.ExecuteScriptAsync("isSecureContext && typeof navigator.mediaDevices?.getDisplayMedia==='function' && !document.querySelector('#start').disabled && !!document.querySelector('#stop') && document.documentElement.scrollHeight<=innerHeight")=="true","Moonpeek picker availability and layout");
     await web.ExecuteScriptAsync("document.querySelector('#cancel').click()");
     for(int j=0;j<50&&!ended;j++)await System.Threading.Tasks.Task.Delay(40);
     Require(ended&&!joined&&cat.moonBar==null,"Moonpeek canceled without sharing");
     return;
    }
    throw new TimeoutException("Opening Moonpeek");
   }finally{Close();}
  }
  class Reply {public string kind="",image="";}
  void Show(string value){
   if(ended)return;
   try{controller.CoreWebView2.PostWebMessageAsString(value);}catch{Close();}
  }
  async void Handle(Reply msg){
   try{
    if(msg.kind=="stop"){Close();return;}
    if(msg.kind=="joined"&&!joined){
     if(cat.forestTest){Close();return;}
     joined=true;deadline=Engine.Now()+1800000;
     bar.Width=222;bar.Height=42;
     var work=SystemParameters.WorkArea;
     bar.Left=work.Left+(work.Width-bar.Width)/2;bar.Top=work.Top+10;
     Fit();Poll(true);
    }else if(msg.kind=="image"&&requested&&Visible()&&cat.bothSharing){
     if(!CanShare()){Close();return;}
     requested=false;
     var result=await cat.MailCall("moon-share",session,msg.image,room);
     if(Visible())Show(result.accepted?"sent":"failed");
    }
   }catch{Close();}
  }
  async void Poll(bool start=false){
   if(!Visible()){Close();return;}
   if(polling||!joined)return;
   polling=true;
   try{
    var reply=await cat.MailCall(start?"moon-start":"moon-tick",session,"",room);
    if(!Visible())return;
    if(!reply.accepted){
     Close();
     if(cat.ChatVisible)cat.ChatTell(String.IsNullOrEmpty(reply.error)?"Update Camp and Miso on both PCs.":reply.error);
     return;
    }
    if(reply.mutual&&!cat.bothSharing){cat.bothSharing=true;Show("mutual");cat.MoonControls();}
    if(reply.shot&&reply.mutual&&!requested){
     if(!CanShare()){Close();return;}
     requested=true;Show("shot");
    }
   }catch{Close();}
   finally{polling=false;}
  }
  public void Close(){
   if(ended)return;
   ended=true;ticker.Stop();
   cat.stopMoon=null;cat.moonBar=null;cat.bothSharing=false;cat.moonSession="";
   // WebView2 callbacks cannot safely tear down their own controller.
   if(controller!=null)bar.Dispatcher.BeginInvoke(new Action(delegate{
    try{controller.Close();}catch(System.Runtime.InteropServices.COMException){}
   }));
   if(bar.IsVisible)bar.Close();
   cat.MoonControls();
   if(joined&&!cat.exiting)Leave();
  }
  async void Leave(){await cat.MailCall("moon-stop",session,"",room);}
 }
}
}
