using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Miso {
public partial class Cat {
 sealed partial class BreatheWindow {
  sealed partial class BreatheView {
   public Task<string> Script(string code){return controller.CoreWebView2.ExecuteScriptAsync(code);}
  }
  public void CheckLastBreath(){frame(59);}
  public async Task CheckScene(bool incoming){
   for(int i=0;i<200&&!ready&&frame==null&&!closed;i++)await Task.Delay(50);
   Require(ready&&!closed&&window.Owner==null&&!window.ShowActivated&&!window.IsActive,"independent offline breathing scene loaded");
   var hwnd=new System.Windows.Interop.WindowInteropHelper(window).Handle;
   var screen=System.Windows.Forms.Screen.FromHandle(hwnd).Bounds;
   var scale=PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice;
   Require(Math.Abs(window.ActualWidth*scale.M11-screen.Width)<2&&Math.Abs(window.ActualHeight*scale.M22-screen.Height)<2,"full display covered");
   string script="(()=>{const root=document.querySelector('#root').shadowRoot;"+
    "return !!root.querySelector('canvas').width && !!root.querySelector('button.close').offsetWidth"+
    " && !!root.querySelector('button.quiet').offsetWidth==="+(incoming?"true":"false")+"})()";
   Require(await view.Script(script)=="true","visible breathing controls");
   const string playing="!!document.querySelector('#root').shadowRoot.querySelector('.sound.on')";
   for(int n=0;n<100&&await view.Script(playing)!="true";n++)await Task.Delay(50);
   Require(await view.Script(playing)=="true","nature audio started without a click");
   await view.Script("Promise.all(['rain','waves','forest'].map(async n=>(await (await fetch(n+'.ogg')).arrayBuffer()).byteLength>100000)).then(r=>window.loadedSounds=r.every(Boolean))");
   for(int n=0;n<50&&await view.Script("window.loadedSounds")!="true";n++)await Task.Delay(40);
   Require(await view.Script("window.loadedSounds")=="true","offline nature recordings");
   await view.Script(incoming?"document.querySelector('#root').shadowRoot.querySelector('button.quiet').click()":
    "window.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}))");
   for(int i=0;i<50&&!closed;i++)await Task.Delay(40);
   Require(closed&&cat.breathing==null&&view==null&&!timer.IsEnabled,"breathing scene dismissed and released");
  }
 }

 static async Task CheckBreathe(RoomWorker worker,string room){
  Require(IsBreathe(" \t/BreATHe\r\n")&&!IsBreathe("please /breathe")&&!IsBreathe("/breathe now")&&
   !IsBreathe("/breathes")&&!IsBreathe("/ breathe")&&!IsBreathe("/breathe!"),"standalone breathe command");
  var c=new Cat(true){worker=worker};
  var partner=new Cat(true);
  try{
   c.EnsureChat();c.chat.Opacity=0;c.chat.ShowActivated=false;c.chat.Show();
   c.ApplyChat(new Mailbox{paired=true,room=room,chats=new[]{new ChatLine{id="draft",text="here",time=HistoryStart}}});
   c.AttachBitmap(Art("room"));string image=c.pendingImage;c.SetReply(c.chats[0]);
   c.question.Text="  /BREATHE";c.question.CaretIndex=c.question.Text.Length;
   Require(PackPrefix(c.question)==null&&!c.packKey(Key.Enter),"breathe bypasses pack suggestions");
   c.sendButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   for(int i=0;i<140&&c.chatSending;i++)await Task.Delay(50);
   Require(c.breathing!=null&&c.question.Text==""&&c.replyId=="draft"&&image!=""&&c.pendingImage==image,
    "breathe sends only the command and keeps attachments");
   var active=c.breathing;
   var peek=await c.MailCall("peek");
   Require(peek.breathe!=null&&!peek.breathe.remote,"sender sees the pause in peek");
   var thread=await c.MailCall("thread","","",room);
   Require(thread.chats!=null&&thread.chats.Length==0&&thread.breathe!=null&&thread.breathe.id==peek.breathe.id,
    "no chat entry for pause");
   var unchanged=await c.MailCall("thread",thread.tag,"",room);
   Require(unchanged.unchanged&&unchanged.breathe!=null&&unchanged.breathe.id==peek.breathe.id,
    "unchanged worker thread repeats the same pause");
   c.question.Text="next draft";c.ApplyBreathe(peek);
   Require(c.question.Text=="next draft"&&active==c.breathing,"peek replay preserves draft");
   c.HideChat();
   Require(!c.ChatVisible&&active.window.IsVisible&&c.UpdateBlocked(),"breathing survives chat dismissal");
   await active.CheckScene(false);
   c.ApplyBreathe(peek);
   Require(c.breathing==null,"dismissed session stays closed");
   var pause=new BreatheSession{id="incoming",start=Engine.Now(),remote=true,shared=true};
   var incoming=new Mailbox{room=room,paired=true,breathe=pause};
   partner.ApplyBreathe(incoming);
   Require(partner.chat==null&&partner.breathing!=null,"pet receives pause without opening chat");
   await partner.breathing.CheckScene(true);
   long now=Engine.Now();
   Require(partner.a.breatheQuietUntil>now+3590000&&partner.a.breatheQuietUntil<=now+3600000,"quiet incoming for an hour");
   var restored=Store.Json().Deserialize<State>(Store.Json().Serialize(partner.a));
   partner.a=restored;
   Require(!partner.TakeBreathe(new BreatheSession{id="again",remote=true,start=now},now),"quiet after reload");
   partner.a.breatheQuietUntil=0;
   Require(!partner.TakeBreathe(pause,now)&&!partner.TakeBreathe(new BreatheSession{id="late",remote=true,start=now-18001},now),
    "persisted duplicate and late invites ignored");
   c.ShowChat();c.ApplyChat(new Mailbox{room=room,paired=true,tag="tag",chats=new ChatLine[0]});
   c.a.breatheQuietUntil=0;
   c.ApplyChat(new Mailbox{room=room,paired=true,tag="tag",unchanged=true,breathe=pause});
   Require(c.breathing!=null,"unchanged thread receives a pause");
   c.breathing.Handle("failed");
   Require(c.breathing.window.Content is Grid,"native fallback on WebView failure");
   c.breathing.CheckLastBreath();
   c.ApplyBreathe(new Mailbox{paired=false});
   Require(c.breathing==null,"leaving room closes an initializing scene");
  }finally{
   c.exiting=true;c.CloseBreathe();partner.CloseBreathe();
   if(c.chat!=null)c.chat.Close();
  }
 }
}
}
