using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace Miso {
public partial class Cat {
 bool chatBreakWasLocked,chatBreakTestLocked;
 string chatBreakTestMessage="",chatBreakReply="",chatBreakMeowId="";
 int chatBreakMeowCoat;
 Window chatLockWindow;
 TextBlock chatLockNoticeText;
 long chatLockUntil;
 bool ChatLockActive{get{return ChatLocked||chatBreakTestLocked;}}
 string ChatLockText{
  get{
   string s=chatBreakTestMessage;
   if(String.IsNullOrWhiteSpace(s))s=ChatLockMessage;
   return String.IsNullOrWhiteSpace(s)?"Moonrise chat opens during breaks. Your draft is saved.":s;
  }
 }
 bool HasChatDraft{get{return !String.IsNullOrEmpty(partnerDraft)||!String.IsNullOrEmpty(pendingImage)||!String.IsNullOrEmpty(chatBreakReply);}}
 void ChatBreakBeat(){
  if(ChatLockActive){
   bool wasOpen=ChatVisible||minimized;
   if(wasOpen)CloseChatForBreak();
   if(!chatBreakWasLocked){
    chatBreakWasLocked=true;
    SilenceChatAlerts();
    if(wasOpen)ShowChatLockNotice();
   }else if(chatLockWindow!=null&&chatLockWindow.IsVisible&&Engine.Now()>chatLockUntil){
    HideChatLockNotice();
   }
   if(star!=null&&star.IsVisible)RefreshStar();
   if(meowMoon!=null&&meowMoon.IsVisible)SilenceChatAlerts();
   UpdatePost();
   UpdateChatControls();
   return;
  }
  if(chatBreakWasLocked){
   chatBreakWasLocked=false;
   HideChatLockNotice();
   RefreshStar();
   FlushChatBreakMeow();
   UpdatePost();
   UpdateChatControls();
   if(PartnerVisible)PollMail();
  }else if(chatLockWindow!=null&&chatLockWindow.IsVisible&&Engine.Now()>chatLockUntil){
   HideChatLockNotice();
  }
 }
 void CloseChatForBreak(){
  if(!ChatVisible&&!minimized)return;
  string draft=partnerDraft,image=pendingImage,reply=replyId;
  RememberHistory();
  SetTyping(false);
  minimized=notifyOpen=false;
  chatSession++;
  if(pickingImage&&chat!=null){
   var owner=new WindowInteropHelper(chat).Handle;
   var dialog=GetLastActivePopup(owner);
   if(dialog!=IntPtr.Zero&&dialog!=owner)PostMessage(dialog,0x10,IntPtr.Zero,IntPtr.Zero);
  }
  if(chat!=null)chat.Hide();
  ClearThread();
  partnerDraft=draft;pendingImage=image;replyId=reply;chatBreakReply=reply;
  if(question!=null&&draft!=""){
   question.Text=draft;
   partnerDraft=draft;showHistory=false;threadTag="";
  }
  if(chat!=null)chat.Content=null;
 }
 void ShowChatLockNotice(){
  if(exiting)return;
  string message=ChatLockText;
  if(HasChatDraft&&message.IndexOf("draft",StringComparison.OrdinalIgnoreCase)<0){
   char last=message.Length>0?message[message.Length-1]:'.';
   message+=(last=='.'||last=='!'||last=='?')?" Your draft is saved.":". Your draft is saved.";
  }
  if(chatLockWindow==null){
   chatLockWindow=Glass(277,120,true);
   chatLockWindow.SizeToContent=SizeToContent.Height;
   chatLockWindow.ShowActivated=false;
   chatLockWindow.Title="Miso • Moonrise";
   var title=T("Moonrise · break only",15,Ink,true);
   var dismiss=Btn("×",HideChatLockNotice,Paper,Muted,24,17);
   dismiss.Margin=new Thickness(5,0,0,0);dismiss.Width=27;
   chatLockNoticeText=T("",13,Ink);
   chatLockNoticeText.LineHeight=19;
   var box=Box(Stack(Pair(title,dismiss),Gap(7),chatLockNoticeText),Paper,12,15,Ink);
   box.Margin=new Thickness(8);box.BorderThickness=new Thickness(2);Shadow(box);
   chatLockWindow.Content=box;
   chatLockWindow.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs ev){
    if(!exiting){ev.Cancel=true;chatLockWindow.Hide();}
   };
  }
  chatLockNoticeText.Text=message;
  chatLockUntil=Engine.Now()+8000;
  chatLockWindow.Opacity=forestTest?0:1;
  chatLockWindow.Show();
  chatLockWindow.UpdateLayout();
  if(mini!=null&&mini.IsVisible){
   double x=mini.Left+mini.Width/2-chatLockWindow.Width/2;
   bool above=mini.Top-chatLockWindow.ActualHeight-6>=Bounds().Top;
   Place(chatLockWindow,x,above?mini.Top-chatLockWindow.ActualHeight+12:mini.Top+mini.Height-6);
  }else{
   var area=Bounds();
   Place(chatLockWindow,area.Left+(area.Width-chatLockWindow.Width)/2,area.Top+(area.Height-chatLockWindow.ActualHeight)/2);
  }
  if(panel!=null&&panel.IsVisible&&notice!=null)Tell(message);
 }
 void HideChatLockNotice(){
  if(chatLockWindow!=null&&chatLockWindow.IsVisible)chatLockWindow.Hide();
 }
 void QueueChatBreakMeow(string id,int coat){
  if(String.IsNullOrEmpty(id))return;
  chatBreakMeowId=id;chatBreakMeowCoat=coat;
 }
 void FlushChatBreakMeow(){
  if(ChatLockActive||chatBreakMeowId=="")return;
  string id=chatBreakMeowId;int coat=chatBreakMeowCoat;
  chatBreakMeowId="";chatBreakMeowCoat=0;
  if(id==a.meowSeen)return;
  a.meowSeen=id;if(!forestTest)Save();
  ReceiveMeow(id,coat);
 }
 void HandleChatMeow(string id,int coat,long time,bool paired){
  if(!paired||String.IsNullOrEmpty(id)||id==a.meowSeen)return;
  if(ChatLockActive){
   if(time>0&&Math.Abs(Engine.Now()-time)<300000)QueueChatBreakMeow(id,coat);
   return;
  }
  if(id==chatBreakMeowId){chatBreakMeowId="";chatBreakMeowCoat=0;}
  a.meowSeen=id;if(!forestTest)Save();
  if(time>0&&Math.Abs(Engine.Now()-time)<300000)ReceiveMeow(id,coat);
 }
 void RestoreChatBreakReply(){
  if(chatBreakReply=="")return;
  var line=chats.FirstOrDefault(m=>m.id==chatBreakReply);
  if(line!=null){SetReply(line);chatBreakReply="";}
 }
 static void CheckChatBreaks(){
  var c=new Cat(true);
  c.MakeMini(true);c.mini.Opacity=0;c.mini.Show();
  c.EnsureChat();c.chat.ShowActivated=false;c.chat.Opacity=0;c.chat.Show();
  c.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",chats=new[]{new ChatLine{id="1",text="hello",time=Engine.Now()}}});
  c.question.Text="Keep this draft";c.SetReply(c.chats[0]);
  string image="data:image/png;base64,"+Convert.ToBase64String(Store.Bytes("room"));
  c.pendingImage=image;c.UpdatePreview();
  Require(c.ChatVisible&&c.question.Text=="Keep this draft"&&c.replyId=="1"&&c.pendingImage==image,"break chat setup");
  c.chatBreakTestLocked=true;c.chatBreakTestMessage="Lecture in progress · Moonrise returns at 11:00";
  c.ChatBreakBeat();
  Require(!c.ChatVisible&&c.partnerDraft=="Keep this draft"&&c.pendingImage==image&&c.replyId=="1","break closes chat and keeps drafts");
  Require(c.chatLockWindow!=null&&c.chatLockWindow.IsVisible&&c.chatLockNoticeText.Text.Contains("11:00")&&c.chatLockNoticeText.Text.Contains("draft"),"clear break lock notice");
  Require(c.UpdateBlocked(),"preserved draft blocks update restart during lock");
  c.ShowChat();
  Require(!c.ChatVisible&&c.partnerDraft=="Keep this draft"&&c.chatLockWindow.IsVisible,"blocked open indicates break only");
  Require(!c.SendChatValue("nope","").GetAwaiter().GetResult(),"blocked chat send during lock");
  foreach(string op in new[]{"thread-send","reaction","typing","chime","emote","opened","dismiss"}){
   var refused=c.MailCall(op,"x","","fixture").GetAwaiter().GetResult();
   Require(!refused.accepted&&refused.error.Contains("11:00"),"blocked "+op+" during lock");
  }
  c.ApplyStarPeek(new Mailbox{paired=true,incomingId="2"},c.chatSession);
  Require(c.a.starLit&&c.a.starId=="2","preserve incoming star during lock");
  Require(c.star==null||!c.star.IsVisible,"star stays quiet during lock");
  c.HandleChatMeow("meow-break",2,Engine.Now(),true);
  Require(c.chatBreakMeowId=="meow-break"&&(c.meowMoon==null||!c.meowMoon.IsVisible),"meow stays quiet during lock");
  var pet=new Cat(true);
  pet.Page(6);
  pet.chatBreakTestLocked=true;pet.chatBreakTestMessage="Lecture until 11:00";
  pet.ChatBreakBeat();
  pet.SetMailbox(new Mailbox{room="fixture",paired=true,online=true});
  Require(!pet.post.IsEnabled&&!pet.meowBtn.IsEnabled&&pet.mailState.Text.Contains("11:00")&&pet.meowNote.Text.Contains("11:00"),"emotes show lock indication");
  pet.chatBreakTestLocked=false;pet.ChatBreakBeat();
  Require(pet.post.IsEnabled&&pet.meowBtn.IsEnabled&&pet.mailState.Text.Contains("Ready"),"emotes resume on break");
  pet.chatBreakTestLocked=true;pet.ChatBreakBeat();
  Require(pet.Page(1)!=null,"AI tutor stays available during lock");
  pet.ResetPartner();pet.exiting=true;
  c.chatBreakTestLocked=false;c.ChatBreakBeat();
  Require(c.chatLockWindow==null||!c.chatLockWindow.IsVisible,"lock notice clears on break");
  Require(c.star!=null&&c.star.IsVisible,"preserved star appears on break");
  Require(c.meowMoon!=null&&c.meowMoon.IsVisible,"deferred meow appears on break");
  c.meowTrack.Stop();c.meowMoon.Hide();
  c.ShowChat();
  Require(c.ChatVisible&&c.question.Text=="Keep this draft"&&c.pendingImage==image&&c.replyId=="1","break reopens with drafts");
  c.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",chats=new[]{new ChatLine{id="1",text="hello",time=Engine.Now()},new ChatLine{id="2",text="new",time=Engine.Now()}}});
  Require(c.question.Text=="Keep this draft"&&c.pendingImage==image&&c.replyBar.Visibility==Visibility.Visible&&c.sendButton.IsEnabled,"draft ready after break");
  c.chatBreakTestLocked=true;c.UpdateChatControls();
  Require(!c.sendButton.IsEnabled&&c.quickButtons.All(b=>!b.IsEnabled)&&!c.chatMeowBtn.IsEnabled,"chat controls lock immediately");
  Require(!c.SendChatValue("nope","").GetAwaiter().GetResult(),"send guard beats beat delay");
  c.ChatBreakBeat();
  Require(!c.ChatVisible&&c.partnerDraft=="Keep this draft"&&c.pendingImage==image,"break end again keeps draft");
  c.exiting=true;
  if(c.chat!=null)c.chat.Close();
  if(c.star!=null)c.star.Close();
  if(c.meowMoon!=null)c.meowMoon.Close();
  if(c.chatLockWindow!=null)c.chatLockWindow.Close();
  c.mini.Close();
 }
}
}
