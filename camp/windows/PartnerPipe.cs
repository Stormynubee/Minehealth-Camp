using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CampForest {
// One Miso process per user. Requests are serialized in Miso. The mailbox
// lives only in the current logon session and never uses the forest files.
public static class PartnerPipe {
 static readonly SecurityIdentifier User=WindowsIdentity.GetCurrent().User;
 public static readonly string Name=@"Local\Minehealth.Miso.Mail.2."+User.Value;
 const int Split=256*1024,Limit=1100000;
 static void Write(MemoryMappedViewAccessor view,int start,int limit,string value){
  var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser);
  if(data.Length>limit||data.Length<1)throw new InvalidDataException();
  view.WriteArray(start+4,data,0,data.Length);
  view.Write(start,data.Length);
 }
 static string Take(MemoryMappedViewAccessor view,int start,int limit){
  int n=view.ReadInt32(start);
  if(n<1||n>limit)throw new InvalidDataException();
  var data=new byte[n];
  view.ReadArray(start+4,data,0,n);
  view.Write(start,0);
  view.WriteArray(start+4,new byte[n],0,n);
  return Encoding.UTF8.GetString(ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser));
 }
 public static Task Listen(string name,Func<string,Task<string>> handle,bool once){
  // Acquire synchronously for callers that issue their first request immediately.
  var area=MemoryMappedFile.CreateNew(name,Split+Limit+4);
  EventWaitHandle ready=null,ask=null;
  try{
   ready=new EventWaitHandle(false,EventResetMode.AutoReset,name+".reply");
   ask=new EventWaitHandle(false,EventResetMode.AutoReset,name+".ask");
   return Task.Run(async delegate{
    using(area)using(ask)using(ready)using(var view=area.CreateViewAccessor()){
     do{
      ask.WaitOne();
      try{
       string input=Take(view,0,Split-4);
       if(input.Length<=32)throw new InvalidDataException();
       var result=await handle(input.Substring(32)).ConfigureAwait(false);
       Write(view,Split,Limit,input.Substring(0,32)+result);
       ready.Set();
      }catch(Exception){if(once)throw;}
     }while(!once);
    }
   });
  }catch{
   if(ask!=null)ask.Dispose();
   if(ready!=null)ready.Dispose();
   area.Dispose();
   throw;
  }
 }
 // An in-flight call can hold the old mapping open after Camp exits. Never
 // take over an existing mailbox. Wait for its last handle to close and retry.
 public static async Task Serve(string name,Func<string,Task<string>> handle,bool once){
  int delay=150;
  for(;;){
   try{
    await Listen(name,handle,once).ConfigureAwait(false);
    if(once)return;
   }catch(IOException){}
   catch(UnauthorizedAccessException){}
   catch(WaitHandleCannotBeOpenedException){}
   await Task.Delay(delay).ConfigureAwait(false);
   delay=Math.Min(delay*2,3000);
  }
 }
 static Task serving;
 public static void Start(Func<string,Task<string>> handle){
  if(serving==null||serving.IsCompleted)serving=Serve(Name,handle,false);
 }
 public static string Call(string name,string request){
  using(var ask=EventWaitHandle.OpenExisting(name+".ask"))
  using(var ready=EventWaitHandle.OpenExisting(name+".reply"))
  using(var area=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.ReadWrite|MemoryMappedFileRights.ReadPermissions))
  using(var view=area.CreateViewAccessor()){
   if(!User.Equals(area.GetAccessControl().GetOwner(typeof(SecurityIdentifier))))throw new UnauthorizedAccessException();
   string ticket=Guid.NewGuid().ToString("N");
   ready.Reset();
   Write(view,0,Split-4,ticket+request);
   ask.Set();
   var clock=System.Diagnostics.Stopwatch.StartNew();
   while(clock.ElapsedMilliseconds<5000&&ready.WaitOne(Math.Max(1,5000-(int)clock.ElapsedMilliseconds))){
    string data=Take(view,Split,Limit);
    if(data.StartsWith(ticket,StringComparison.Ordinal))return data.Substring(32);
   }
   throw new TimeoutException();
  }
 }
}
}
