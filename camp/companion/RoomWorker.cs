using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using CampForest;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace Miso {
// The embedded room-only page uses the same origin, profile, queue and encryption
// as Camp. There is no second copy of the room secret or personal database.
internal static class RoomRuntime {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr LoadLibrary(string path);
 static bool loaded;
 internal static void Load(){
  if(loaded)return;
  string dir=Store.FileOf("room-"+Assembly.GetExecutingAssembly().ManifestModule.ModuleVersionId.ToString("N"));
  Directory.CreateDirectory(dir);
  string loader=Path.Combine(dir,"WebView2Loader.dll");
  File.WriteAllBytes(loader,Store.Bytes("loader"));
  if(LoadLibrary(loader)==IntPtr.Zero)throw new IOException();
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>new AssemblyName(e.Name).Name=="Microsoft.Web.WebView2.Core"?Assembly.Load(Store.Bytes("core")):null;
  loaded=true;
 }
}

internal sealed class RoomWorker:IDisposable {
 const string origin="https://camp.minehealth.invalid/";
 CoreWebView2Controller controller;
 TaskCompletionSource<string> ready=new TaskCompletionSource<string>(),response;
 string ticket;
 bool disposed;
 internal bool Failed;
 internal async Task Start(IntPtr parent,string profile,bool fixture=false){
  try{
   var env=await CoreWebView2Environment.CreateAsync(null,profile);
   if(disposed)return;
   var host=await env.CreateCoreWebView2ControllerAsync(parent);
   if(disposed){host.Close();return;}
   controller=host;host.IsVisible=false;
   var web=host.CoreWebView2;
   web.Settings.AreDevToolsEnabled=false;
   web.Settings.AreHostObjectsAllowed=false;
   web.NavigationStarting+=(s,e)=>e.Cancel=e.Uri!=origin+"room.html";
   web.NewWindowRequested+=(s,e)=>e.Handled=true;
   web.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
   web.AddWebResourceRequestedFilter(origin+"*",CoreWebView2WebResourceContext.All);
   web.WebResourceRequested+=(s,e)=>{
    bool script=e.Request.Uri==origin+"roomWorker.js";
    string html="<!doctype html><meta charset=utf-8><script src='/roomWorker.js'></script>";
    var content=script?Store.Bytes("worker"):System.Text.Encoding.UTF8.GetBytes(html);
    e.Response=env.CreateWebResourceResponse(new MemoryStream(content),200,"OK","Content-Type: "+
     (script?"application/javascript":"text/html")+"; charset=utf-8\r\nCache-Control: no-store\r\nContent-Security-Policy: default-src 'none'; script-src 'self'; connect-src https: wss://*.supabase.co; base-uri 'none'");
   };
   web.ProcessFailed+=(s,e)=>Failed=true;
   web.WebMessageReceived+=(s,e)=>{
    if(e.Source!=origin+"room.html")return;
    var msg=Store.Json().Deserialize<Reply>(e.WebMessageAsJson);
    if(msg.cmd=="room-ready")ready.TrySetResult(msg.error);
    if(msg.cmd=="pet-reply"&&msg.ticket==ticket&&response!=null)response.TrySetResult(msg.reply);
   };
   if(fixture)await web.AddScriptToExecuteOnDocumentCreatedAsync(
    "indexedDB.open('minehealth.camp',1).onupgradeneeded=e=>e.target.result.createObjectStore('records');"+
    "localStorage.setItem('camp.together.1',JSON.stringify({rev:0,paired:true,side:'host',queue:[],seen:[],data:{messages:[],tasks:[]}}))");
   if(!disposed)web.Navigate(origin+"room.html");
  }catch{Failed=true;ready.TrySetResult("Room engine unavailable. Check WebView2.");}
 }
 class Reply {public string cmd="",ticket="",reply="",error="";}
 internal void Poll(){
  if(disposed||!ready.Task.IsCompleted||ready.Task.Result!="")return;
  try{controller.CoreWebView2.PostWebMessageAsJson("{\"type\":\"duo-poll\"}");}catch{Failed=true;}
 }
 internal async Task<string> Call(string request){
  if(await Task.WhenAny(ready.Task,Task.Delay(7000))!=ready.Task){Failed=true;throw new TimeoutException();}
  if(disposed)throw new IOException();
  if(ready.Task.Result!="")return Store.Json().Serialize(new{error=ready.Task.Result});
  var wait=response=new TaskCompletionSource<string>();
  ticket=Guid.NewGuid().ToString("N");
  controller.CoreWebView2.PostWebMessageAsJson(Store.Json().Serialize(new{type="pet-mail",ticket=ticket,request=request}));
  if(await Task.WhenAny(wait.Task,Task.Delay(5000))!=wait.Task){Failed=true;throw new TimeoutException();}
  return await wait.Task;
 }
 public void Dispose(){
  disposed=true;
  ready.TrySetResult("Reconnecting…");
  if(response!=null)response.TrySetResult("{\"retrying\":true,\"error\":\"Reconnecting…\"}");
  if(controller!=null)controller.Close();
 }
}

public partial class Cat {
 RoomWorker worker;
 Mutex roomLease;
 static bool CampRunning(){
  Mutex camp;
  if(!Mutex.TryOpenExisting(@"Local\MinehealthCamp2",out camp))return false;
  camp.Dispose();return true;
 }
 void StopWorker(){
  try{if(worker!=null)worker.Dispose();}
  catch(COMException){}
  finally{
   worker=null;
   if(roomLease!=null){roomLease.ReleaseMutex();roomLease.Dispose();roomLease=null;}
  }
 }
 void RoomBeat(){
  if(worker==null)return;
  if(worker.Failed||CampRunning())StopWorker();
  else if(counts%5==0)worker.Poll();
 }
 async Task<string> RoomRequest(string request){
  // Opening the handles is safe to retry. A timeout after writing is ambiguous,
  // so leave retries of actual sends to the user.
  for(int attempt=0;;attempt++){
   try{return await RouteMail(request);}
   catch(WaitHandleCannotBeOpenedException){if(attempt>=3)throw;}
   catch(FileNotFoundException){if(attempt>=3)throw;}
   await Task.Delay(150*(attempt+1));
   if(exiting)throw new OperationCanceledException();
  }
 }
 async Task<string> RouteMail(string request){
  if(forestTest&&worker!=null)return await worker.Call(request);
  if(worker!=null&&(worker.Failed||CampRunning()))StopWorker();
  if(worker==null&&!CampRunning()){
   var lease=new Mutex(false,@"Local\MinehealthRoomOwner");
   bool owns;
   try{owns=lease.WaitOne(0);}catch(AbandonedMutexException){owns=true;}
   if(!owns)lease.Dispose();
   else{
    roomLease=lease;
    if(CampRunning())StopWorker();
    else{
     try{
      RoomRuntime.Load();
      worker=new RoomWorker();
      string profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinehealthCamp","profile");
      await worker.Start(new WindowInteropHelper(mini).Handle,profile);
     }catch{StopWorker();throw;}
    }
   }
  }
  if(worker!=null)return await worker.Call(request);
  return await Task.Run(()=>PartnerPipe.Call(PartnerPipe.Name,request));
 }
}
}
