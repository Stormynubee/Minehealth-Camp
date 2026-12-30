using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using CampForest;

namespace Miso {
public partial class Cat {
 public class Mailbox {
  public string room="",error="",meowId="",incomingId,sentId;
  public bool paired,online,quiet,accepted,unchanged,typing,retrying;
  public string tag="";
  public int pending,meowCoat;
  public long meowAt,meowTime;
  public ChatLine[] chats;
 }
 static readonly string[] stamps={"play","read","nap","chat","boop","hug","zoom","crown","dance","peek","cheer","kiss","spin","water","sun","grow","meow"};
 static readonly string[] names={"Play","Read","Nap","Chat","Boop","Solid work","Zoomies","Royalty","Disco","Peekaboo","On fire","GG","Tornado","Sip sip","Rise up","High five","Meow"};
 static readonly int[] poses={5,1,3,6,4,4,5,0,6,2,4,4,5,0,6,4,4};
 static readonly string[] signs={"\u2666","\u270E","\u263E","\u2709","\u2605","\u2726","\u27A4","\u265B","\u266B","\u25C9","\u26A1","\u25C6","\u2736","\u2602","\u2600","\u2726","\u263E"};
 static readonly string[] captions={"Playtime?","Study buddies?","Tiny nap time","Psst, got a minute?","Boop! Got your nose.","Solid work today!","Catch me if you can!","All hail the study champ!","Dance break!","I see you!","You are on fire!","GG, next round?","Wheeeee!","Water break together?","Morning, team!","Paw five! We did it!","A gentle meow"};
 int choice,mailPage;
 string roomHandle="";
 bool fetching,posting,canPost,peeking;
 Button post,meowBtn;
 Button[] options;
 TextBlock mailState,stageName,stageCaption,stageIcon,meowNote;
 string mailStatus="Checking your room…";
 Image stampCat;
 void ResetPartner(){
  mailPage++;
  roomHandle="";canPost=false;fetching=false;mailStatus="Checking your room…";
  post=null;meowBtn=null;meowNote=null;options=null;stampCat=null;mailState=null;
  stageIcon=null;stageName=null;stageCaption=null;
 }
 bool PartnerVisible {get{return page==6&&panel!=null&&panel.IsVisible&&!exiting&&mailState!=null;}}
 void AnimateStamp(){
  if(stampCat!=null){
   stampCat.Source=Frame(a.coat,poses[choice],frame);
   double t=(frame+choice)*Math.PI/6;
   var transform=new TransformGroup();
   transform.Children.Add(new RotateTransform((choice==12?25:choice%3==0?8:3)*Math.Sin(t)));
   transform.Children.Add(new TranslateTransform((choice==6?10:2)*Math.Cos(t),-Math.Abs(Math.Sin(t))*(choice==2?1:6)));
   stampCat.RenderTransform=transform;
  }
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
  var meowCopy=Stack(T("MEOW",11,Gold,true),T("A gentle cat call",13,Ink,true),meowNote=T("Ready to send",12,Muted));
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
  bool locked=ChatLockActive;
  if(post!=null){post.IsEnabled=!locked&&canPost&&!posting;post.ToolTip=locked?ChatLockText:null;}
  UpdateMailState();
  UpdateMeowUi();
 }
 void UpdateMailState(){
  if(mailState==null)return;
  mailState.Text=ChatLockActive?ChatLockText:mailStatus;
 }
 long MeowLeft(){return Math.Max(0,a.meowAt+600000L-Engine.Now());}
 void UpdateMeowUi(){
  if(meowBtn==null)return;
  long left=MeowLeft();
  bool ready=left<=0;bool locked=ChatLockActive;
  meowBtn.IsEnabled=!locked&&canPost&&!posting&&ready;
  meowBtn.Content=locked?"Break only":ready?"Send meow":"Meow "+Engine.Stamp(left);
  meowBtn.ToolTip=locked?ChatLockText:null;
  if(meowNote!=null)meowNote.Text=locked?ChatLockText:ready?"A gentle meow · rests 10 minutes":"Resting · "+Engine.Stamp(left)+" left";
 }
 void QuickFeedback(string text){
  if(panel!=null&&panel.IsVisible)Tell(text);
  else Say(text);
 }
 async void QuickMeow(){
  if(ChatLockActive){QuickFeedback(ChatLockText);return;}
  if(posting)return;
  if(MeowLeft()>0){QuickFeedback("Meow rests for "+Engine.Stamp(MeowLeft()));return;}
  posting=true;UpdatePost();
  try{
   var box=await MailCall("status");
   if(ChatLockActive){QuickFeedback(ChatLockText);return;}
   if(!box.paired||String.IsNullOrEmpty(box.room)){QuickFeedback(box.error!=""?box.error:"Set up Room in Minehealth first.");return;}
   if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;Save();}
   if(MeowLeft()>0){QuickFeedback("Meow rests for "+Engine.Stamp(MeowLeft()));return;}
   if(ChatLockActive){QuickFeedback(ChatLockText);return;}
   var result=await MailCall("chime","","",box.room);
   if(result.meowAt>a.meowAt){a.meowAt=result.meowAt;Save();}
   if(ChatLockActive){QuickFeedback(ChatLockText);return;}
   if(result.accepted){Play(4);QuickFeedback(result.online?"Meow sent.":"Meow queued for reconnect.");}
   else QuickFeedback(result.error!=""?result.error:"Couldn’t send a meow.");
  }finally{posting=false;UpdatePost();UpdateChatMeow();}
 }
 async void SendMeow(){
  if(!PartnerVisible)return;
  if(ChatLockActive){QuickFeedback(ChatLockText);return;}
  if(posting||!canPost||MeowLeft()>0)return;
  int gen=mailPage;
  posting=true;UpdatePost();
  var result=await MailCall("emote","meow");
  posting=false;
  if(gen!=mailPage||!PartnerVisible||ChatLockActive){PollMail();return;}
  if(result.meowAt>a.meowAt){a.meowAt=result.meowAt;Save();}
  if(result.accepted){
   long at=Math.Max(Engine.Now(),result.meowAt);
   a.meowAt=at;Save();
   Play(4);PlayMeowSound("sent-"+at);
   Tell(result.online?"Meow sent.":"Meow queued for reconnect.");
  }else Tell(result.error!=""?result.error:"Check the room before sending.");
  UpdatePost();PollMail();
 }
 // The ID and its unread bit stay on this PC. The latest incoming message
 // ID, rather than a connection or room ID, determines the unread state.
 void SetStar(string id,bool lit){
  if(a.starId==id&&a.starLit==lit)return;
  a.starId=id;a.starLit=lit;
  RefreshStar();
  if(!forestTest)Save();
 }
 void ApplyStarPeek(Mailbox box,int session){
  // Ignore an in-flight result if Moonrise opened and closed during the call.
  if(session!=chatSession||ChatVisible||!String.IsNullOrEmpty(box.error))return;
  if(!box.paired){SetStar("",false);return;}
  // Older Camp versions omit this field. Keep any outstanding star.
  if(!String.IsNullOrEmpty(box.incomingId)&&box.incomingId!=a.starId)SetStar(box.incomingId,true);
 }
 async void PollPeek(){
  if(forestTest||exiting||peeking)return;
  int session=chatSession;
  peeking=true;
  try{
   var box=await MailCall("peek");
   if(exiting)return;
   ApplyStarPeek(box,session);
   if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;Save();UpdateMeowUi();}
   HandleChatMeow(box.meowId,box.meowCoat,box.meowTime,box.paired);
  }catch{}finally{peeking=false;}
 }
 UIElement PartnerPage(){
  var panelBody=new DockPanel{Margin=new Thickness(15,0,15,15)};
  var top=Stack(Pair(T("Emotes",18,Ink,true),Btn("Fold",Hide,Mint,Teal)),Gap(8),mailState=T("Checking your room…",13,Teal,true),Gap(8));
  DockPanel.SetDock(top,Dock.Top);panelBody.Children.Add(top);
  post=Btn("Send emote",PostEmote,Ink,White,40,14);
  var bottom=Stack(Gap(10),post);
  DockPanel.SetDock(bottom,Dock.Bottom);panelBody.Children.Add(bottom);
  panelBody.Children.Add(StampBook());
  UpdatePost();
  return panelBody;
 }
 readonly System.Threading.SemaphoreSlim channel=new System.Threading.SemaphoreSlim(1,1);
 static bool ChatReadOp(string op){return op=="peek"||op=="status"||op=="thread";}
 async Task<Mailbox> MailCall(string op,string value="",string image="",string roomOverride=null,string replyTo=""){
  if(ChatLockActive&&!ChatReadOp(op))return new Mailbox{accepted=false,error=ChatLockText};
  string room=roomOverride==null?roomHandle:roomOverride;
  string request=Store.Json().Serialize(new{op=op,room=room,value=value,image=image,coat=a.coat,replyTo=replyTo});
  await channel.WaitAsync();
  try{
   string reply=await RoomRequest(request);
   return Store.Json().Deserialize<Mailbox>(reply)??new Mailbox{error="Check your Minehealth version."};
  }catch{return new Mailbox{retrying=true,error="Reconnecting to Room…"};}
  finally{channel.Release();}
 }
 void SetMailbox(Mailbox box){
  if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;Save();}
  roomHandle=box.room;
  canPost=box.error==""&&box.paired&&roomHandle!="";
  mailStatus=box.error!=""?box.error:!box.paired?"Set up Room in Minehealth to send emotes.":
    box.quiet?"Emotes will appear after focus.":!box.online?"Offline · sends will wait for reconnect":
    box.pending>0?box.pending+" queued":"Ready to send.";
  UpdatePost();
 }
 async void PollMail(){
  if(forestTest||!PartnerVisible||fetching||posting)return;
  int gen=mailPage;fetching=true;
  try{
   var box=await MailCall("status");
   if(gen==mailPage&&PartnerVisible&&!posting)SetMailbox(box);
  }finally{if(gen==mailPage)fetching=false;}
 }
 async void PostEmote(){
  if(!PartnerVisible||post==null||!post.IsEnabled||posting)return;
  if(ChatLockActive){QuickFeedback(ChatLockText);return;}
  int gen=mailPage,index=choice;
  posting=true;UpdatePost();
  var result=await MailCall("emote",stamps[index]);
  posting=false;
  if(gen!=mailPage||!PartnerVisible||ChatLockActive){PollMail();return;}
  if(result.accepted){
   Play(poses[index]);
   Tell(names[index]+(result.online?" sent.":" queued for reconnect."));
  }else Tell(result.error!=""?result.error:"Check the room before sending.");
  PollMail();
 }
}
}
