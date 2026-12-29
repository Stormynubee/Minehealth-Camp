using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Miso {
public class SecretMatcher {
 public const string Code="sun90789";
 string buffer="";
 public bool Feed(char c){
  c=char.ToLowerInvariant(c);
  if((c<'a'||c>'z')&&(c<'0'||c>'9')){buffer="";return false;}
  buffer+=c;
  while(buffer.Length>0&&!Code.StartsWith(buffer,StringComparison.Ordinal))buffer=buffer.Substring(1);
  if(buffer==Code){buffer="";return true;}
  return false;
 }
 public void Reset(){buffer="";}
}

sealed class SecretHook : IDisposable {
 delegate IntPtr HookProc(int code,IntPtr wParam,IntPtr lParam);
 [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int id,HookProc proc,IntPtr module,uint thread);
 [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr wParam,IntPtr lParam);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [StructLayout(LayoutKind.Sequential)] struct Info{public uint vk,scan,flags,time;public IntPtr extra;}
 const int WH_KEYBOARD_LL=13,WM_KEYDOWN=0x100,WM_SYSKEYDOWN=0x104,VK_OEM_7=0xDE;
 readonly Dispatcher dispatcher;
 readonly Action open,close;
 readonly Func<bool> visible;
 readonly SecretMatcher matcher=new SecretMatcher();
 HookProc proc;
 IntPtr hook;
 bool disposed;
 public SecretHook(Dispatcher dispatcher,Action open,Func<bool> visible,Action close){
  this.dispatcher=dispatcher;this.open=open;this.visible=visible;this.close=close;
 }
 public bool Active {get{return hook!=IntPtr.Zero;}}
 public void Start(){
  if(disposed||hook!=IntPtr.Zero)return;
  proc=Callback;
  try{hook=SetWindowsHookEx(WH_KEYBOARD_LL,proc,GetModuleHandle(null),0);}catch{hook=IntPtr.Zero;}
 }
 static bool Modifier(int vk){
  return vk==0x10||vk==0x11||vk==0x12||vk==0x14||vk==0x5B||vk==0x5C||vk==0xA0||vk==0xA1||
   vk==0xA2||vk==0xA3||vk==0xA4||vk==0xA5||vk==0x09||vk==0x20;
 }
 static bool CommandHeld(){
  return GetAsyncKeyState(0x11)<0||GetAsyncKeyState(0x12)<0||GetAsyncKeyState(0x5B)<0||GetAsyncKeyState(0x5C)<0;
 }
 static bool Alnum(int vk,out char c){
  if(vk>=0x41&&vk<=0x5A){c=(char)('a'+vk-0x41);return true;}
  if(vk>=0x30&&vk<=0x39){c=(char)('0'+vk-0x30);return true;}
  c='\0';return false;
 }
 IntPtr Callback(int code,IntPtr wParam,IntPtr lParam){
  if(code>=0&&!disposed){
   try{
    int msg=wParam.ToInt32();
    if(msg==WM_KEYDOWN||msg==WM_SYSKEYDOWN){
     var info=(Info)Marshal.PtrToStructure(lParam,typeof(Info));
     int vk=(int)info.vk;
     bool down=visible();
     if(vk==VK_OEM_7&&down){
      dispatcher.BeginInvoke(close);
      return (IntPtr)1;
     }
     if(!Modifier(vk)){
      char c;
      if(Alnum(vk,out c)){
       if(!CommandHeld()&&matcher.Feed(c))dispatcher.BeginInvoke(open);
      }else matcher.Reset();
     }
    }
   }catch{}
  }
  return CallNextHookEx(hook,code,wParam,lParam);
 }
 public void Dispose(){
  disposed=true;
  if(hook!=IntPtr.Zero){
   try{UnhookWindowsHookEx(hook);}catch{}
   hook=IntPtr.Zero;
  }
  proc=null;
 }
}
}
