using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Threading;

namespace Miso {
public class SecretMatcher {
 public const string Code="sun90789";
 readonly string code;
 int matched;
 public SecretMatcher(string value=Code){code=value;}
 public static bool Valid(string value){
  return value!=null&&System.Text.RegularExpressions.Regex.IsMatch(value,@"\A[a-z0-9]{8,32}\z");
 }
 public static string Protect(string value){
  if(!Valid(value))throw new ArgumentException();
  return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser));
 }
 public static string Load(string saved){
  if(String.IsNullOrEmpty(saved))return Code;
  try{
   var value=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved),null,DataProtectionScope.CurrentUser));
   if(Valid(value))return value;
  }catch{}
  return ""; // A damaged custom setting must not reactivate the shared default.
 }
 // Keep only the length of a matching prefix. No typed characters are saved.
 public bool Feed(char c){
  if(code.Length==0)return false;
  while(matched>0&&code[matched]!=c){
   int n=matched-1;
   while(n>0&&String.CompareOrdinal(code,0,code,matched-n,n)!=0)n--;
   matched=n;
  }
  if(code[matched]==c)matched++;
  if(matched!=code.Length)return false;
  Reset();return true;
 }
 public void Reset(){matched=0;}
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
 SecretMatcher matcher;
 uint previous;
 bool opening;
 public Func<bool> Minimized=()=>false;
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 IntPtr foreground;
 public void SetCode(string value){matcher=new SecretMatcher(value);}
 HookProc proc;
 IntPtr hook;
 bool disposed;
 public SecretHook(Dispatcher dispatcher,Action open,Func<bool> visible,Action close,string value){
  SetCode(value);
  this.dispatcher=dispatcher;this.open=open;this.visible=visible;this.close=close;
 }
 public bool Active {get{return hook!=IntPtr.Zero;}}
 public void Start(){
  if(disposed||hook!=IntPtr.Zero)return;
  proc=Callback;
  try{hook=SetWindowsHookEx(WH_KEYBOARD_LL,proc,GetModuleHandle(null),0);}catch{hook=IntPtr.Zero;}
 }
 static bool CommandHeld(){
  return GetAsyncKeyState(0x11)<0||GetAsyncKeyState(0x12)<0||GetAsyncKeyState(0x5B)<0||GetAsyncKeyState(0x5C)<0;
 }
 static bool Alnum(int vk,out char c){
  if(vk>=0x41&&vk<=0x5A){c=(char)('a'+vk-0x41);return true;}
  if(vk>=0x30&&vk<=0x39){c=(char)('0'+vk-0x30);return true;}
  if(vk>=0x60&&vk<=0x69){c=(char)('0'+vk-0x60);return true;}
  c='\0';return false;
 }
 IntPtr Callback(int code,IntPtr wParam,IntPtr lParam){
  if(code>=0&&!disposed){
   try{
    int msg=wParam.ToInt32();
    if(msg==WM_KEYDOWN||msg==WM_SYSKEYDOWN){
     var info=(Info)Marshal.PtrToStructure(lParam,typeof(Info));
     if(HandleKey((int)info.vk,info.time,GetForegroundWindow(),CommandHeld()||GetAsyncKeyState(0x10)<0))
      return (IntPtr)1;
    }
   }catch{}
  }
  return CallNextHookEx(hook,code,wParam,lParam);
 }
 internal bool HandleKey(int vk,uint time,IntPtr current,bool modified){
  bool down=visible()||opening;
  if(vk==VK_OEM_7&&(down||Minimized())){
   matcher.Reset();opening=false;
   dispatcher.BeginInvoke(DispatcherPriority.Send,close);
   return true;
  }
  if(current!=foreground||unchecked(time-previous)>3000)matcher.Reset();
  previous=time;foreground=current;
  char c;
  if(down||modified||!Alnum(vk,out c))matcher.Reset();
  else if(matcher.Feed(c)){
   opening=true;
   dispatcher.BeginInvoke(new Action(delegate{if(opening&&!disposed){opening=false;open();}}));
  }
  return false;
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
