using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using CampForest;

namespace Miso {
public partial class Cat {
 // The picker and inbox share only the Together transport. The coach's
 // transcript and the portable profile never receive partner messages.
 public class Letter {
  public string id="",code="",emote="";
  public int coat;
  public bool mine,pending;
 }
 public class Mailbox {
  public string room="",error="",plain="",latest="",meowId="";
  public bool paired,online,quiet,accepted;
  public int pending,meowCoat;
  public long meowAt,meowTime;
  public Letter[] notes;
  public ChatLine[] chats;
 }
 static readonly string[] stamps={"play","read","nap","chat","boop","hug","zoom","crown","dance","peek","cheer","kiss","spin","water","sun","grow","meow"};
 static readonly string[] names={"Play","Read","Nap","Chat","Boop","Solid work","Zoomies","Royalty","Disco","Peekaboo","On fire","GG","Tornado","Sip sip","Rise up","High five","Meow"};
 static readonly int[] poses={5,1,3,6,4,4,5,0,6,2,4,4,5,0,6,4,4};
 static readonly string[] signs={"\u2666","\u270E","\u263E","\u2709","\u2605","\u2726","\u27A4","\u265B","\u266B","\u25C9","\u26A1","\u25C6","\u2736","\u2602","\u2600","\u2726","\u263E"};
 static readonly string[] captions={"Playtime?","Study buddies?","Tiny nap time","Psst, got a minute?","Boop! Got your nose.","Solid work today!","Catch me if you can!","All hail the study champ!","Dance break!","I see you!","You are on fire!","GG, next round?","Wheeeee!","Water break together?","Morning, team!","Paw five! We did it!","A gentle meow"};
 int choice,mailPage;
 string roomHandle="",listKey="",unread="",openedId="",draftRoom="",noteDraft="";
 bool fetching,posting,canPost,peeking;
 long maskAt;
 Button post,meowBtn;
 Button[] options;
 TextBlock mailState,stageName,stageCaption,stageIcon,openedNote,openedHint,meowNote;
 string openedCode="";
 Image stampCat;
 ScrollViewer threadScroll;
 StackPanel thread;
 TextBox compose;
 void ConcealNote(){
  if(openedNote!=null){openedNote.Text=openedCode;openedHint.Text="Decode";}
  openedId="";openedNote=null;openedHint=null;openedCode="";
 }
 void ResetPartner(){
  mailPage++;ConcealNote();
  roomHandle="";listKey="";unread="";canPost=false;fetching=false;
  post=null;meowBtn=null;meowNote=null;options=null;stampCat=null;mailState=null;thread=null;threadScroll=null;compose=null;
  stageIcon=null;stageName=null;stageCaption=null;
 }
 bool PartnerVisible {get{return (page==6||page==7)&&panel!=null&&panel.IsVisible&&!exiting&&mailState!=null;}}
 void AnimateStamp(){
  if(stampCat!=null){
   stampCat.Source=Frame(a.coat,poses[choice],frame);
   double t=(frame+choice)*Math.PI/6;
   var transform=new TransformGroup();
   transform.Children.Add(new RotateTransform((choice==12?25:choice%3==0?8:3)*Math.Sin(t)));
   transform.Children.Add(new TranslateTransform((choice==6?10:2)*Math.Cos(t),-Math.Abs(Math.Sin(t))*(choice==2?1:6)));
   stampCat.RenderTransform=transform;
  }
  if(openedNote!=null&&Engine.Now()>=maskAt)ConcealNote();
 }
 static TextBlock Mark(int i,double size){
  var icon=T(signs[i],size,i%3==0?Teal:i%3==1?Red:"#926016",true,true);
  icon.FontFamily=new FontFamily("Segoe UI Symbol");
  return icon;
 }
 void Pick(int index){
  choice=index;
  for(int j=0;j<options.Length;j++){
   options[j].Background=C(j==choice?Gold:Light);
   options[j].BorderBrush=C(j==choice?Ink:Light);
  }
  stageIcon.Text=signs[choice];stageName.Text=names[choice];stageCaption.Text=captions[choice];
  AnimateStamp();
 }
 UIElement StampBook(){
  var book=new StackPanel();
  stampCat=Pic(Frame(a.coat,poses[choice],0),96,76);
  stampCat.RenderTransformOrigin=new Point(.5,.7);
  stageIcon=Mark(choice,21);stageIcon.Foreground=C(Gold);
  var sky=new Grid{Height=88,Width=112};
  sky.Children.Add(stampCat);
  stageIcon.HorizontalAlignment=HorizontalAlignment.Right;stageIcon.VerticalAlignment=VerticalAlignment.Top;
  sky.Children.Add(stageIcon);
  var copy=Stack(T("PRIVATE PREVIEW",11,Gold,true),Gap(3),stageName=T("",20,White,true),Gap(2),stageCaption=T("",13,Paper));
  copy.VerticalAlignment=VerticalAlignment.Center;copy.Margin=new Thickness(14,0,0,0);
  var stage=new DockPanel();stage.Children.Add(sky);stage.Children.Add(copy);
  book.Children.Add(Box(stage,Ink,8,13,Ink));
  var meowArt=MoonIcon(2);meowArt.Margin=new Thickness(0,0,10,0);meowArt.VerticalAlignment=VerticalAlignment.Center;
  var meowCopy=Stack(T("MEOW",11,Gold,true),T("A gentle meow for your partner",13,Ink,true),meowNote=T("Ready to send",12,Muted));
  var meowLeft=new DockPanel();meowLeft.Children.Add(meowArt);meowLeft.Children.Add(meowCopy);
  meowBtn=Btn("Send meow",SendMeow,Gold,Ink,34,12);meowBtn.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(meowBtn,Dock.Right);
  var meowRow=new DockPanel();meowRow.Children.Add(meowBtn);meowRow.Children.Add(meowLeft);
  var meowCard=Box(meowRow,Light,9,14,Line);meowCard.Margin=new Thickness(0,9,0,0);
  book.Children.Add(meowCard);
  options=new Button[16];
  for(int row=0;row<4;row++){
   var line=new UIElement[4];
   for(int col=0;col<4;col++){
    int i=4*row+col;
    var art=new Grid{Width=65,Height=43};
    art.Children.Add(Pic(Frame(a.coat,poses[i],i%12),53,42));
    var accent=Mark(i,15);
    accent.VerticalAlignment=VerticalAlignment.Top;accent.HorizontalAlignment=HorizontalAlignment.Right;
    art.Children.Add(accent);
    var key=Btn(Stack(art,T(names[i],12,Ink,true,true)),()=>{Pick(i);Play(poses[i]);},Light,Ink,69);
    key.ToolTip=captions[i];key.Padding=new Thickness(1);key.BorderThickness=new Thickness(1.5);
    System.Windows.Automation.AutomationProperties.SetName(key,names[i]);
    line[col]=options[i]=key;
   }
   book.Children.Add(Gap(7));book.Children.Add(Row(line));
  }
  Pick(choice);
  return Scroll(book);
 }
 void UpdatePost(){
  if(post!=null)post.IsEnabled=canPost&&!posting&&(page==6||compose!=null&&!String.IsNullOrWhiteSpace(compose.Text));
  UpdateMeowUi();
 }
 long MeowLeft(){return Math.Max(0,a.meowAt+600000L-Engine.Now());}
 void UpdateMeowUi(){
  if(meowBtn==null)return;
  long left=MeowLeft();
  bool ready=left<=0;
  meowBtn.IsEnabled=canPost&&!posting&&ready;
  meowBtn.Content=ready?"Send meow":"Meow "+Engine.Stamp(left);
  if(meowNote!=null)meowNote.Text=ready?"A gentle meow · rests 10 minutes":"Resting · "+Engine.Stamp(left)+" left";
 }
 async void SendMeow(){
  if(!PartnerVisible||posting||!canPost||MeowLeft()>0)return;
  int gen=mailPage;
  posting=true;UpdatePost();
  var result=await MailCall("emote","meow");
  posting=false;
  if(gen!=mailPage||!PartnerVisible){PollMail();return;}
  if(result.meowAt>a.meowAt){a.meowAt=result.meowAt;Save();}
  if(result.accepted){
   long at=Math.Max(Engine.Now(),result.meowAt);
   a.meowAt=at;Save();
   Play(4);PlayMeowSound("sent-"+at);
   Tell(result.online?"Meow sent to your partner.":"Meow queued for reconnect.");
  }else Tell(result.error!=""?result.error:"Check the room before sending.");
  UpdatePost();PollMail();
 }
 async void PollPeek(){
  if(forestTest||exiting||peeking)return;
  peeking=true;
  try{
   var box=await MailCall("peek");
   if(exiting)return;
   if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;Save();UpdateMeowUi();}
   if(box.paired&&!String.IsNullOrEmpty(box.meowId)&&box.meowId!=a.meowSeen){
    a.meowSeen=box.meowId;Save();
    if(box.meowTime>0&&Math.Abs(Engine.Now()-box.meowTime)<300000)ReceiveMeow(box.meowId,box.meowCoat);
   }
  }catch{}finally{peeking=false;}
 }
 UIElement PartnerPage(){
  bool notes=page==7;
  var panelBody=new DockPanel{Margin=new Thickness(15,0,15,15)};
  var top=Stack(Row(Btn("Emotes",OpenEmotes,notes?Light:Ink,notes?Muted:White),
    Btn("Morse notes",()=>Open(7),notes?Ink:Light,notes?White:Muted),
    Btn("Fold",Hide,Mint,Teal)),Gap(8),mailState=T("Checking your room…",13,Teal,true),Gap(8));
  DockPanel.SetDock(top,Dock.Top);panelBody.Children.Add(top);
  post=Btn(notes?"Send":"Send to teammate",PostLetter,Ink,White,40,14);
  UIElement bottom=null;
  if(notes){
   compose=Input("",240);
   compose.ToolTip="Write normally. Enter sends a Morse note.";
   System.Windows.Automation.AutomationProperties.SetName(compose,"Team note");
   compose.TextChanged+=delegate{noteDraft=compose.Text;draftRoom=roomHandle;UpdatePost();};
   compose.PreviewKeyDown+=delegate(object obj,KeyEventArgs ev){if(ev.Key==Key.Enter){ev.Handled=true;PostLetter();}};
   compose.IsEnabled=false;
   post.Width=68;post.Margin=new Thickness(7,0,0,0);
   bottom=Stack(Gap(8),T("Write normally. Tap a note to read it for 15 seconds.",12,Muted),Gap(6),Pair(compose,post));
  }
  else bottom=Stack(Gap(10),post);
  DockPanel.SetDock(bottom,Dock.Bottom);panelBody.Children.Add(bottom);
  if(notes){
   thread=new StackPanel();threadScroll=Scroll(thread);
   threadScroll.ScrollChanged+=delegate{if(!forestTest)ReadReceipt();};
   panelBody.Children.Add(threadScroll);
  }else panelBody.Children.Add(StampBook());
  UpdatePost();
  return panelBody;
 }
 UIElement LetterView(Letter m){
  int i=Array.IndexOf(stamps,m.emote);
  var hint=T(i<0?"Decode":"Replay",11,Muted,true);
  var title=Pair(T((m.mine?"You":"Teammate")+(m.pending?" · queued":""),12,Teal,true),hint);
  string code=m.code.Length<=180?m.code:m.code.Substring(0,177)+"…";
  var text=T(code,15,Ink,true);
  UIElement display=text;
  if(i>=0){
   int coat=Store.Bound(m.coat,0,4);
   UIElement pet=stamps[i]=="meow"?(UIElement)MoonIcon(2):(UIElement)Pic(Frame(coat,poses[i],2),66,52);
   display=Pair(Stack(T(names[i],16,Ink,true),T(captions[i],13,Muted)),pet);
  }
  var btn=Btn(Stack(title,Gap(5),display),()=>{
   if(i>=0){if(stamps[i]=="meow"){PlayMeowSound(m.id);ShowMeowMoon();}Play(poses[i]);return;}
   Reveal(m.id,code,text,hint);
  },m.mine?Mint:White);
  btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;btn.Padding=new Thickness(12,10,12,10);
  btn.BorderBrush=C(Line);btn.BorderThickness=new Thickness(1);
  btn.Margin=new Thickness(m.mine?36:0,3,m.mine?0:36,4);
  return btn;
 }
 void ShowLetters(Mailbox box){
  string key=String.Join("|",box.notes.Select(m=>m.id+(m.pending?"*":"")));
  unread=box.latest??"";
  if(key==listKey&&thread.Children.Count>0)return;
  bool bottom=threadScroll.ScrollableHeight-threadScroll.VerticalOffset<12;
  listKey=key;ConcealNote();thread.Children.Clear();
  foreach(var m in box.notes)thread.Children.Add(LetterView(m));
  if(box.notes.Length==0)thread.Children.Add(Stack(Gap(44),Pic(Frame(a.coat,6,2),114,90),Gap(8),T(".... ..",25,Teal,true,true),T("That’s HI. Leave your first note.",14,Muted,false,true)));
  if(bottom)threadScroll.ScrollToEnd();
 }
 readonly System.Threading.SemaphoreSlim channel=new System.Threading.SemaphoreSlim(1,1);
 async Task<Mailbox> MailCall(string op,string value="",string image="",string roomOverride=null){
  string room=roomOverride==null?roomHandle:roomOverride;
  string request=Store.Json().Serialize(new{op=op,room=room,value=value,image=image,coat=a.coat});
  await channel.WaitAsync();
  try{
   string reply=await Task.Run(()=>PartnerPipe.Call(PartnerPipe.Name,request));
   return Store.Json().Deserialize<Mailbox>(reply)??new Mailbox{error="Check your Minehealth version."};
  }catch{return new Mailbox{error="Open Minehealth and enter camp. It can stay in the tray."};}
  finally{channel.Release();}
 }
 void SetMailbox(Mailbox box){
  if(roomHandle!=box.room){ConcealNote();listKey="";}
  if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;Save();}
  roomHandle=box.room;
  canPost=box.error==""&&box.paired&&roomHandle!=""&&!(page==7&&box.quiet);
  mailState.Text=box.error!=""?box.error:!box.paired?"Pair once in Minehealth → Room. You can preview emotes here.":
    box.quiet?(page==7?"Notes are folded during shared focus.":"Your teammate will see this after shared focus."):
    !box.online?"Offline · sends will wait for reconnect":box.pending>0?"Connected · "+box.pending+" queued":
    page==7?"Team only · last 60 notes and emotes":"Connected · only your teammate will see what you send.";
  if(page==7){
   compose.IsEnabled=canPost&&!posting;
   if(draftRoom!=roomHandle&&roomHandle!=""){noteDraft="";draftRoom=roomHandle;}
   string draft=canPost?noteDraft:"";
   if(compose.Text!=draft){compose.Text=draft;compose.CaretIndex=draft.Length;}
   if(!canPost||box.notes==null){
    ConcealNote();listKey="";unread="";thread.Children.Clear();
   }else ShowLetters(box);
  }
  UpdatePost();
 }
 async void PollMail(){
  if(forestTest||!PartnerVisible||fetching||posting)return;
  int gen=mailPage;fetching=true;
  try{
   var box=await MailCall(page==7&&roomHandle!=""?"notes":"status");
   if(gen!=mailPage||!PartnerVisible)return;
   if(page==7&&roomHandle==""&&box.paired&&box.room!=""){
    roomHandle=box.room;box=await MailCall("notes");
    if(gen!=mailPage||!PartnerVisible)return;
   }
   if(!posting){
    SetMailbox(box);
    if(page==7&&canPost){threadScroll.UpdateLayout();ReadReceipt();}
   }
  }finally{if(gen==mailPage)fetching=false;}
 }
 async void PostLetter(){
  if(!PartnerVisible||post==null||!post.IsEnabled||posting)return;
  int gen=mailPage,index=choice;
  bool note=page==7;
  string value=note?compose.Text.Trim():stamps[index];
  if(note&&Store.LooksPrivate(value)){Tell("Keep keys out of notes.");return;}
  string room=roomHandle;
  posting=true;UpdatePost();
  if(note)compose.IsEnabled=false;
  var result=await MailCall(note?"write":"emote",value);
  posting=false;
  if(note&&result.accepted&&draftRoom==room&&value==noteDraft.Trim())noteDraft="";
  if(gen!=mailPage||!PartnerVisible){PollMail();return;}
  if(result.accepted){
   Play(note?4:poses[index]);
   if(note){compose.Clear();compose.IsEnabled=true;compose.Focus();threadScroll.ScrollToEnd();}
   Tell((note?"Morse note":names[index])+(result.online?" added to Together.":" queued for reconnect."));
  }else Tell(result.error!=""?result.error:"Check the room before sending.");
  PollMail();
 }
 async void Reveal(string id,string code,TextBlock text,TextBlock hint){
  bool closing=openedId==id;
  ConcealNote();
  if(closing||!PartnerVisible)return;
  openedId=id;
  int gen=mailPage;
  var result=await MailCall("reveal",id);
  if(gen!=mailPage||!PartnerVisible||openedId!=id||!panel.IsActive)return;
  if(result.plain==""||result.room!=roomHandle||result.quiet){ConcealNote();PollMail();return;}
  openedNote=text;openedHint=hint;openedCode=code;
  text.Text=result.plain;hint.Text="Hide";maskAt=Engine.Now()+15000;
 }
 async void ReadReceipt(){
  if(unread==""||!PartnerVisible||!panel.IsActive||threadScroll==null||threadScroll.ViewportHeight<=0||
     threadScroll.ScrollableHeight-threadScroll.VerticalOffset>8)return;
  string id=unread;unread="";
  await MailCall("seen",id);
 }
}
}
