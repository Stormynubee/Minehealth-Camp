using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Miso {
public class ChatLine {
 public class RequestBody { public string kind="",text=""; }
 public RequestBody request;
 public Cat.LinkPreview linkPreview;
 public string id="",text="",image="",replyTo="";
 public long time;
 public bool mine,pending,system;
 public string mineReaction="",otherReaction="";
}
public partial class Cat {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a,uint b,bool attach);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 List<ChatLine> chats=new List<ChatLine>();
 string threadTag="";
 readonly List<string> historyPages=new List<string>();
 string historyNext="",historySkip="",historyStatus="";
 bool loadingHistory,archiveError;
 const long HistoryStart=1798788937212L;
 string earlierProof="";
 bool Earlier{get{return earlierProof!="";}}
 static string HistoryDigest(string value){
  using(var sha=System.Security.Cryptography.SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();
 }
 static string EarlierProof(string value){
  if(value.Length<4||value.Length>6)return "";
  string pair=value.Replace("\ufe0e","").Replace("\ufe0f","");
  if(pair.Length!=4||!Char.IsSurrogatePair(pair,0)||!Char.IsSurrogatePair(pair,2))return "";
  string proof=HistoryDigest("moonrise-history/v1:"+pair);
  return HistoryDigest(proof)=="afc3e2127fbe61f633798094c8ace310236752220347324fde6b63bd80de61d0"?proof:"";
 }
 int historyGeneration;
 StackPanel historyBar;
 Button older,newer,liveButton;
 TextBlock historyLabel;
 long typingAt;
 bool otherTyping,reconnecting,showHistory;
 string[] loadedIds;
 string chatRoom="",partnerDraft="",pendingImage="",chatListKey="",chatError="";
 bool typingBlocked;
 PasswordBox historyShortcut;
 FrameworkElement pausedBar;
 bool chatPaired,chatOnline,chatFetching,chatSending;
 int chatPending,chatSession;
 bool pickingImage,notifyOpen;
 // Only the UI thread reads WPF window properties.
 volatile bool minimized,shortcutVisible;
 double zoom=1;
 FrameworkElement reactionBar;
 Button maximize;
 Canvas draftEmoji;
 TextBox search;
 Border searchRow,shortcutSheet,replyBar;
 TextBlock replyText;
 string replyId="";
 PasswordBox newShortcut,repeatShortcut;
 Button latestButton;
 string ChatPaper{get{return a.night?"#191C2A":"#FFF8EF";}}
 string ChatSurface{get{return a.night?"#292D40":"#FFFFFF";}}
 string ChatSubtle{get{return a.night?"#33384F":"#F4E9DB";}}
 string ChatEdge{get{return a.night?"#424760":"#E6D7CA";}}
 string ChatInk{get{return a.night?"#F7F1EE":"#362940";}}
 string ChatDim{get{return a.night?"#C0BAD1":"#705E70";}}
 string ChatAccent{get{return a.night?"#A7E4CB":"#235D55";}}
 string ChatMine{get{return a.night?"#24534F":"#C9EBDD";}}
 string ChatAction{get{return a.night?"#192A30":"#FFFFFF";}}
 Window chat;
 Image previewThumb,lightboxImage;
 TextBlock chatStatus,chatHint,chatNotice,partnerActivity;
 string myActivity="",theirActivity="";
 Window activityEditor;
 void CloseActivity(){
  if(activityEditor!=null)activityEditor.Close();
 }
 async void ShareActivity(Window editor,string room,int session,string label,int minutes,TextBlock feedback){
  if(editor!=activityEditor||session!=chatSession||room!=chatRoom||!chatPaired||reconnecting)return;
  editor.IsEnabled=false;
  string value=Store.Json().Serialize(new{label=label,minutes=minutes});
  var result=await MailCall("edit-activity",value,"",room);
  if(editor!=activityEditor||room!=chatRoom||session!=chatSession)return;
  editor.IsEnabled=true;
  if(!result.accepted){feedback.Text=String.IsNullOrEmpty(result.error)?"Check Room.":result.error;return;}
  editor.Close();
  ChatTell(!result.online?"Status change queued":label==""?"Status cleared":"Status shared");
  PollChat();
 }
 void ShowActivity(){
  if(!chatPaired||chatRoom==""||reconnecting||activityEditor!=null)return;
  string room=chatRoom;
  int session=chatSession;
  var editor=new Window{Title="Moonrise · My status",Owner=chat,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   Width=350,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height,
   ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=C(ChatPaper)};
  activityEditor=editor;
  editor.Closed+=delegate{if(activityEditor==editor)activityEditor=null;};
  var presets=new[]{"Studying","In a lecture","Solving questions","Taking a break","Busy","Free to chat","Away"};
  var field=Input(typingBlocked&&!presets.Contains(myActivity)?"":myActivity,60);
  field.Background=C(ChatSurface);field.Foreground=C(ChatInk);field.CaretBrush=C(ChatInk);field.BorderBrush=C(ChatEdge);
  field.IsReadOnly=typingBlocked;
  System.Windows.Automation.AutomationProperties.SetName(field,"Custom status");
  var choices=new WrapPanel();
  foreach(string preset in presets){
   var option=Btn(preset,delegate{field.Text=preset;},ChatSubtle,ChatInk,30,12);
   option.Margin=new Thickness(0,0,5,5);choices.Children.Add(option);
  }
  int minutes=120;
  var expiry=new WrapPanel();
  foreach(int duration in new[]{30,60,120,240,0}){
   string caption=duration==0?"Until cleared":duration==30?"30m":duration/60+"h";
   var option=Btn(caption,delegate{
    minutes=duration;
    foreach(Button choice in expiry.Children){
     bool selected=(int)choice.Tag==minutes;
     choice.Background=C(selected?ChatAccent:ChatSubtle);
     choice.Foreground=C(selected?ChatAction:ChatInk);
    }
   },duration==minutes?ChatAccent:ChatSubtle,duration==minutes?ChatAction:ChatInk,30,12);
   option.Tag=duration;option.Margin=new Thickness(0,0,4,4);
   option.Padding=new Thickness(8,4,8,4);
   expiry.Children.Add(option);
  }
  var feedback=T(typingBlocked?"Choose a preset while typing is paused.":"",12,ChatDim,false,true);
  var clear=Btn("Clear status",delegate{ShareActivity(editor,room,session,"",0,feedback);},ChatSubtle,ChatInk);
  var share=Btn("Share status",delegate{ShareActivity(editor,room,session,field.Text,minutes,feedback);},ChatAccent,ChatAction);
  share.IsDefault=true;share.IsEnabled=!String.IsNullOrWhiteSpace(field.Text);
  field.TextChanged+=delegate{share.IsEnabled=!String.IsNullOrWhiteSpace(field.Text);};
  editor.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape){e.Handled=true;editor.Close();}};
  var form=Stack(T("My status",20,ChatInk,true),Gap(5),T("Partner · "+(theirActivity==""?"No status":theirActivity),13,ChatDim,false,true),
   Gap(14),choices,Gap(6),T(typingBlocked?"Selected status":"Custom status",12,ChatInk,true),Gap(4),field,
   Gap(10),T("Clear after",12,ChatInk,true),Gap(4),expiry,Gap(6),feedback,Gap(10),Row(clear,share));
  form.Margin=new Thickness(18);editor.Content=Scroll(form);
  editor.ContentRendered+=delegate{if(!typingBlocked){field.Focus();field.SelectAll();}};
  editor.ShowDialog();
 }
 Ellipse chatDot;
 ScrollViewer chatScroll,emojiScroll;
 StackPanel messages,quickRow;
 TextBox question;
 Border previewHost,inputBorder,emojiSheet,lightbox;
 WrapPanel emojiWrap,emojiChips;
 Button sendButton,emojiButton,chatMeowBtn;
 List<Button> quickButtons=new List<Button>();
 string emojiCategory="All";
 long chatNoticeTo;
 const int EmojiCell=72,EmojiCols=12;
 static BitmapSource emojiAtlas;
 static Dictionary<string,int> emojiMap;
 static Dictionary<string,CroppedBitmap> emojiSprites;
 static int emojiMaxKey=1;
 static void LoadEmoji(){
  if(emojiMap!=null)return;
  emojiMap=new Dictionary<string,int>();emojiSprites=new Dictionary<string,CroppedBitmap>();
  try{
   emojiAtlas=Art("emoji");
   for(int j=0;j<catTokens.Length;j++){
    emojiMap[catTokens[j]]=-1-j;
    emojiMaxKey=Math.Max(emojiMaxKey,catTokens[j].Length);
   }
   foreach(string line in Store.Read("emojimap").Split('\n')){
    string[] p=line.TrimEnd('\r').Split('\t');
    int i;if(p.Length<2||!int.TryParse(p[1],out i))continue;
    emojiMap[p[0]]=i;if(p[0].Length>emojiMaxKey)emojiMaxKey=p[0].Length;
   }
  }catch{emojiAtlas=null;}
 }
 static BitmapSource EmojiSprite(string emoji){
  LoadEmoji();if(emojiAtlas==null||emojiMap==null)return null;
  var cached=emojiSprites.ContainsKey(emoji)?emojiSprites[emoji]:null;
  if(cached!=null)return cached;
  int i;if(!emojiMap.TryGetValue(emoji,out i))return null;
  if(i<0)return Frame((-1-i)%5,catPoses[-1-i],3);
  int x=(i%EmojiCols)*EmojiCell,y=(i/EmojiCols)*EmojiCell;
  if(y+EmojiCell>emojiAtlas.PixelHeight||x+EmojiCell>emojiAtlas.PixelWidth)return null;
  var crop=new CroppedBitmap(emojiAtlas,new Int32Rect(x,y,EmojiCell,EmojiCell));crop.Freeze();
  emojiSprites[emoji]=crop;return crop;
 }
 UIElement EmojiGlyph(string emoji,double size){
  var src=EmojiSprite(emoji);
  if(src!=null){
   var img=new Image{Source=src,Width=size,Height=size,Stretch=Stretch.Uniform,SnapsToDevicePixels=true,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
   return img;
  }
  var tb=T(emoji,size*.86,ChatInk,false,true);tb.FontFamily=new FontFamily("Segoe UI Symbol");tb.HorizontalAlignment=HorizontalAlignment.Center;tb.VerticalAlignment=VerticalAlignment.Center;
  return tb;
 }
 static bool TryEmojiAt(string text,int index,out string found){
  found=null;LoadEmoji();
  if(text[index]<0x2000||emojiMap==null||emojiMap.Count==0)return false;
  int max=Math.Min(emojiMaxKey,text.Length-index);
  for(int len=max;len>=1;len--){
   string s=text.Substring(index,len);
   if(emojiMap.ContainsKey(s)&&EmojiSprite(s)!=null){found=s;return true;}
  }
  return false;
 }
 void AddEmojiRuns(TextBlock tb,string text,double size,IList<ChatLink> links=null,bool literal=false){
  tb.Inlines.Clear();
  var plain=new StringBuilder();
  Action flush=delegate{if(plain.Length==0)return;tb.Inlines.Add(new Run(plain.ToString()));plain.Length=0;};
  int i=0,packs=0,nextLink=0;
  while(i<text.Length){
   if(links!=null&&nextLink<links.Count&&links[nextLink].start==i){
    var link=links[nextLink++];
    flush();tb.Inlines.Add(InlineChatLink(link));i+=link.label.Length;continue;
   }
   string found;
   if(!literal&&text[i]==':'&&packs<6&&PackAt(text,i,out found)){
    flush();
    double edge=size<17?size:text.Length==found.Length?92:37;
    var art=PackImage(found,edge,size>=17,false);
    tb.Inlines.Add(new InlineUIContainer(art){BaselineAlignment=BaselineAlignment.Center});
    i+=found.Length;packs++;continue;
   }
   if(!literal&&TryEmojiAt(text,i,out found)){
    flush();
    var img=EmojiSprite(found);
    var el=new Image{Source=img,Width=size,Height=size,Stretch=Stretch.Uniform,SnapsToDevicePixels=true,Margin=new Thickness(1,0,1,0)};
    RenderOptions.SetBitmapScalingMode(el,BitmapScalingMode.HighQuality);
    tb.Inlines.Add(new InlineUIContainer(el){BaselineAlignment=BaselineAlignment.Center});
    i+=found.Length;continue;
   }
   int step=(Char.IsHighSurrogate(text,i)&&i+1<text.Length&&Char.IsLowSurrogate(text,i+1))?2:1;
   plain.Append(text.Substring(i,step));i+=step;
  }
  flush();
 }
 static readonly string[] emojiNames={"All","Packs","Cats","GIFs","Vibes","Chat","Hands","Arcade","Animals","Faces","Hearts","Night","Study","Snacks","Nature","Symbols"};
 static readonly string[][] emojiGroups={
  new[]{"Vibes","💀","😭","🗿","🤡","💅","🫡","🫥","🫶","🫰","🫵","🥀","💯","🔥","🧢","🫦","🥶","😮‍💨","🤌","🤝","🙏","🧍","👁️","👄","👀","🧠","🗣️","🫨","🫩","🤨","🧐","🤓","🤯","🫤","🤫","🤠","🫟","🫠","🤷","🤦","🫴","🫳","🫸","🫷","💢","😈","🤖","👽","🛸","🫀","🪫","🫎"},
  new[]{"Chat","😀","😃","😄","😁","😆","😅","🤣","😂","🙂","😉","😊","😇","🥰","😍","🤩","😘","😏","😛","😜","🤪","😝","🤑","🤔","😐","😑","😒","😬","🤥","🤤","😷","🤒","🤕","🤢","🤮","🤧","🥵","😵","🤐","🥴","🥳","🥸","😎","😕","😟","🙁","😮","😯","😲","😦","😧","😨","😰","😥","😱","😖","😣","😞","😩","😫","😡","😠","🤬","👿","☠️","💩","🫪"},
  new[]{"Hands","👋","🖐️","✋","🖖","👌","🤏","✌️","🤞","🤟","🤘","🤙","👈","👉","👆","👇","☝️","👍","👎","✊","👊","🤛","🤜","👏","🙌","👐","🤲","✍️","💪","🫱","🫲","👂"},
  new[]{"Arcade","🎮","🕹️","👾","🎲","🎯","🏆","🎉","🎊","🪩","🎤","🎹","🥁","🎸","🎨","📸","📱","📀","🔊","🔇","🔔","💬","🗯️","💭","💥","💦","💨","⚡","🚀","🌍","💎","👑","🦾","⚔️","🛡️","🧨","🧲","👍","✅","❌","💜","🆗","🆘","🌀","🔮","🚨","📈","📉","🥇","🥈","🥉","🏁"},
  new[]{"Animals","🐯","🦁","🐶","🐕","🐩","🦝","🐺","🐻","🐨","🦦","🐭","🐹","🐰","🦔","🐀","🐸","🐣","🐥","🐤","🦆","🐷","🐮","🐵","🙈","🙉","🙊","🦄","🐙","🦈","🐬","🦇","🦖","🦕","🐉","🦜","🕊️","🦢","🐍","🐡","🐠","🐳","🦭","🦑","🦞","🦀","🦐","🪼","🦥","🦨","🦫","🐿️","🦘","🦙","🦌","🦛","🦧","🦍","🪿","🦤","🐲","🦎","🪲","🐞","🐛","🐜","🪱","🪳","🐽"},
  new[]{"Faces","😭","🥺","🫠","🥲","😌","😔","😴","😪","🥹","🫢","🤭","🫣","😳","😶","🌚","🌝","🙃","😵‍💫","😮‍💨","😤","😢","😓","🥱","🤗","🫂","😋","😗","😙","😚","💀","👻"},
  new[]{"Cats","🐱‍🌟","🐱‍💤","🐱‍🎵","🐱‍💗","🐱‍❓","🐱‍📚","🐱","😺","😸","😹","😻","😼","😽","🙀","😿","😾","🐈","🐈‍⬛","🐾","🦋","🐝","🐌","🐢","🐦","🦉","🐇","🦊","🐼","🐧","🕊️","🐟","🧶","🪶"},
  new[]{"Hearts","❤️","🩷","🧡","💛","💚","🩵","💙","💜","🖤","🤍","🤎","💔","❣️","💕","💞","💓","💗","💖","💘","💫","✨","⭐","🌟"},
  new[]{"Night","🌙","🌛","🌕","🌖","🌗","🌘","🌑","☁️","🌧️","⛈️","🌈","☀️","❄️","🌊","🫧","💤","🕯️","🌌","🪐","🌠","🌃"},
  new[]{"Study","📚","📖","📝","✏️","🖊️","📎","🧷","📌","🗂️","💻","🖥️","🎧","🎵","🎶","🪄","🕰️","⏳","🪞","🛏️","🪟","🧸","🎀","🪴"},
  new[]{"Snacks","☕","🍵","🧋","🍓","🍒","🍑","🍰","🍪","🥐","🫖","🍫","🍯","🥛","🍙","🍜","🍡","🧁","🍩"},
  new[]{"Nature","🌿","🍃","🌱","🌸","🌷","🌼","🪷","🍀","🌻","🪻","🌳","🍂","🍁","🌺","🌾"},
  new[]{"Symbols","♡","♪","★","☆","☾","☀","☁","✦","✧","❀","✿","❥","∞","✩","✮","✳"}
 };
 static readonly ControlTemplate SoftHover=(ControlTemplate)XamlReader.Parse(@"
 <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
  <Border x:Name='B' Background='{TemplateBinding Background}' CornerRadius='12' BorderThickness='0'>
   <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
  </Border>
  <ControlTemplate.Triggers>
   <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#4084B6A0'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Background' Value='#6094D5BA'/></Trigger>
   <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger>
  </ControlTemplate.Triggers>
 </ControlTemplate>");
 const string ScrollStyleXaml=@"
 <Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
  <Setter Property='Width' Value='11'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value>
   <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'><Grid Background='Transparent'>
    <Track x:Name='PART_Track' IsDirectionReversed='True' Focusable='False'>
     <Track.DecreaseRepeatButton><RepeatButton Command='{x:Static ScrollBar.PageUpCommand}' Focusable='False'><RepeatButton.Template><ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb><Thumb.Template><ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Thumb'><Border x:Name='T' Background='#D2C1C5' CornerRadius='4' Margin='3,2'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='T' Property='Background' Value='#B09AA3'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='T' Property='Background' Value='#8F7682'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='{x:Static ScrollBar.PageDownCommand}' Focusable='False'><RepeatButton.Template><ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
    </Track></Grid></ControlTemplate>
   </Setter.Value></Setter>
 </Style>";
 static readonly Style ChatScrollStyle=LoadChatScrollStyle();
 static Style LoadChatScrollStyle(){
  try{return (Style)XamlReader.Parse(ScrollStyleXaml);}catch{return null;}
 }
 static Style ChatScrollBar(){return ChatScrollStyle;}
 public static bool EmojiOnly(string s){
  if(String.IsNullOrWhiteSpace(s))return false;
  bool emoji=false;
  foreach(char c in s){
   if(c==' '||c=='\n'||c=='\r'||c=='\t'||c=='\uFE0F'||c=='\uFE0E'||c=='\u200D'||c=='\u20E3')continue;
   if(char.IsLetterOrDigit(c))return false;
   if(c<0x2000){
    if(c=='\''||c=='!'||c=='?'||c=='.'||c==','||c=='-')return false;
    continue;
   }
   emoji=true;
  }
  return emoji;
 }
 static System.Windows.Shapes.Path ChatIcon(string data,double size=18,string color=Muted,double stroke=1.55){
  return new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=C(color),StrokeThickness=stroke,
   StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
   Width=size,Height=size,Stretch=Stretch.Uniform};
 }
 static Window GlassChat(double w,double h,bool top){
  return new Window{Width=w,Height=h,Title="Moonrise",AllowsTransparency=true,WindowStyle=WindowStyle.None,Background=Brushes.Transparent,ResizeMode=ResizeMode.CanResize,ShowInTaskbar=false,Topmost=top,FontFamily=new FontFamily("Segoe UI"),UseLayoutRounding=true,SnapsToDevicePixels=true,WindowStartupLocation=WindowStartupLocation.Manual};
 }
 bool ChatVisible{get{return chat!=null&&chat.IsVisible;}}
 void MinimizeChat(){
  // Minimize to the pet instead of exposing a conversation thumbnail on the taskbar.
  CloseActivity();CloseRequest();SetTyping(false);minimized=true;chatSession++;chat.Hide();
  if(Earlier)LatestChat();
 }
 void MaximizeChat(){
  chat.WindowState=chat.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 }
 void ScaleChat(double value){
  zoom=Math.Round(Fit(value,.7,1.8),1);
  chatScroll.LayoutTransform=new ScaleTransform(zoom,zoom);
  question.FontSize=14.5*zoom;
  ChatTell("Zoom  "+Math.Round(zoom*100)+"%   ·   Ctrl+0 resets");
 }
 static void ResizeEdges(Grid frame,Window window){
  if(window==null)return;
  for(int n=1;n<=8;n++){
   int edge=n;
   bool left=n==1||n==4||n==7,right=n==2||n==5||n==8;
   bool top=n>=3&&n<=5,bottom=n>=6;
   var grip=new Border{Background=Brushes.Transparent,
    HorizontalAlignment=left?HorizontalAlignment.Left:right?HorizontalAlignment.Right:HorizontalAlignment.Stretch,
    VerticalAlignment=top?VerticalAlignment.Top:bottom?VerticalAlignment.Bottom:VerticalAlignment.Stretch,
    Width=left||right?(top||bottom?20:13):Double.NaN,Height=top||bottom?(left||right?20:13):Double.NaN,
    Cursor=n<3?Cursors.SizeWE:n==3||n==6?Cursors.SizeNS:n==4||n==8?Cursors.SizeNWSE:Cursors.SizeNESW};
   grip.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs ev){
    if(window.WindowState!=WindowState.Normal)return;
    ev.Handled=true;
    PostMessage(new WindowInteropHelper(window).Handle,0x112,(IntPtr)(0xF000+edge),IntPtr.Zero);
   };
   frame.Children.Add(grip);
  }
 }
 void EnsureChat(){
  if(chat!=null)return;
  var wa=SystemParameters.WorkArea;
  double w=Math.Min(658,wa.Width-10), h=Math.Min(786,wa.Height-10);
  chat=GlassChat(w,h,true);
  chat.IsVisibleChanged+=delegate{shortcutVisible=chat.IsVisible;};
  chat.MinWidth=Math.Min(w,438);chat.MinHeight=Math.Min(h,480);
  chat.MaxWidth=wa.Width;chat.MaxHeight=wa.Height;
  chat.Deactivated+=delegate{SetTyping(false);};
  chat.StateChanged+=delegate{
   if(maximize==null)return;
   bool full=chat.WindowState==WindowState.Maximized;
   maximize.Content=ChatIcon(full?"M6,5 V2 H16 V12 H13 M2,6 H12 V16 H2 Z":"M3,3 H15 V15 H3 Z",14,White);
   maximize.ToolTip=full?"Restore":"Maximize";
   System.Windows.Automation.AutomationProperties.SetName(maximize,(string)maximize.ToolTip);
  };
  chat.Left=wa.Left+(wa.Width-w)/2;chat.Top=wa.Top+(wa.Height-h)/2;
  var scroll=ChatScrollBar();if(scroll!=null)chat.Resources.Add(typeof(ScrollBar),scroll);
  chat.SourceInitialized+=delegate{
   var handle=new WindowInteropHelper(chat).Handle;
   SetWindowLong(handle,GWL_EXSTYLE,GetWindowLong(handle,GWL_EXSTYLE)|WS_EX_TOOLWINDOW);
  };
  chat.Content=BuildChatRoot();
  if(!forestTest)SystemEvents.SessionSwitch+=OnSessionSwitch;
  chat.AllowDrop=true;
  chat.PreviewDragOver+=delegate(object sender,DragEventArgs ev){
   ev.Effects=!typingBlocked&&ev.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;ev.Handled=true;
  };
  chat.Drop+=delegate(object sender,DragEventArgs ev){
   var files=ev.Data.GetData(DataFormats.FileDrop) as string[];
   if(files!=null&&files.Length==1)AttachFile(files[0]);
   else ChatTell("Drop one image at a time.");
   ev.Handled=true;
  };
  chat.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs ev){if(!exiting){ev.Cancel=true;HideChat();}};
  chat.PreviewKeyDown+=delegate(object o,KeyEventArgs ev){
   if(question.IsKeyboardFocused&&Keyboard.Modifiers==ModifierKeys.None&&(ev.Key!=Key.Enter||!IsBreathe(question.Text)&&RequestPrefill(question.Text)==null)&&packKey(ev.Key)){ev.Handled=true;return;}
   if(ev.Key==Key.Escape){ev.Handled=true;HideChat();return;}
   if(Keyboard.Modifiers==ModifierKeys.Control||Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)){
    if(ev.Key==Key.OemPlus||ev.Key==Key.Add){ev.Handled=true;ScaleChat(zoom+.1);return;}
    if(ev.Key==Key.OemMinus||ev.Key==Key.Subtract){ev.Handled=true;ScaleChat(zoom-.1);return;}
    if(ev.Key==Key.D0||ev.Key==Key.NumPad0){ev.Handled=true;ScaleChat(1);return;}
   }
   if(Keyboard.Modifiers!=ModifierKeys.Control)return;
   if(ev.Key==Key.F){ev.Handled=true;ToggleSearch();}
   if(ev.Key==Key.V&&question.IsKeyboardFocused){
    try{if(Clipboard.ContainsImage()){ev.Handled=true;AttachBitmap(Clipboard.GetImage());}}
    catch{ChatTell("Couldn’t paste that image.");}
   }
  };
 }
 void OnSessionSwitch(object sender,SessionSwitchEventArgs ev){
  if(ev.Reason==SessionSwitchReason.SessionLock||ev.Reason==SessionSwitchReason.RemoteDisconnect||ev.Reason==SessionSwitchReason.ConsoleDisconnect)
   chat.Dispatcher.BeginInvoke(new Action(HideChat));
 }
 void FocusChatWindow(){
  if(forestTest)return;
  try{
   if(!ChatVisible)return;
   var h=new WindowInteropHelper(chat).Handle;
   if(h==IntPtr.Zero)return;
   IntPtr fg=GetForegroundWindow();
   uint pid=0;uint fgThread=fg==IntPtr.Zero?0:GetWindowThreadProcessId(fg,out pid);
   uint me=GetCurrentThreadId();
   bool attached=false;
   if(fgThread!=0&&fgThread!=me)attached=AttachThreadInput(me,fgThread,true);
   try{
    SetForegroundWindow(h);chat.Activate();chat.Focus();
    if(question!=null){question.Focus();Keyboard.Focus(question);}
   }finally{if(attached)AttachThreadInput(me,fgThread,false);}
  }catch{}
 }
 void ShowChat(){
  if(exiting)return;
  EnsureChat();
  if(chat.IsVisible){FocusChatWindow();return;}
  if(chat.Content==null)chat.Content=BuildChatRoot();
  notifyOpen=true;
  if(!minimized){chatError="Loading…";RebuildChat(true);}
  minimized=false;
  chat.Show();chat.Topmost=true;
  SetStar(a.starId,false);
  FocusChatWindow();
  if(Application.Current!=null)Application.Current.Dispatcher.BeginInvoke(new Action(FocusChatWindow),DispatcherPriority.Input);
  PollChat();
 }
 [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr owner);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 void ClearThread(){
  if(stopMoon!=null)stopMoon();
  CloseActivity();CloseRequest();
  myActivity=theirActivity="";
  typingBlocked=false;
  if(historyShortcut!=null)historyShortcut.Clear();
  earlierProof="";ResetPages();historyStatus="";archiveError=false;
  loadedIds=null;showHistory=false;reconnecting=false;threadTag="";otherTyping=false;typingAt=0;
  chats.Clear();chatListKey="";chatRoom="";chatPaired=false;
  pendingImage=partnerDraft="";emojiCategory="All";SetReply(null);
  if(question!=null){question.Clear();question.IsUndoEnabled=false;question.IsUndoEnabled=true;}
  if(search!=null){search.Clear();search.IsUndoEnabled=false;search.IsUndoEnabled=true;searchRow.Visibility=Visibility.Collapsed;}
  reactionBar=null;
  if(draftEmoji!=null)draftEmoji.Children.Clear();
  if(messages!=null)messages.Children.Clear();
  rendered.Clear();
  if(chatNotice!=null){chatNotice.Text="";chatNotice.Visibility=Visibility.Collapsed;}
  CloseShortcut();HideLightbox();HideEmojiSheet();UpdatePreview();
 }
 static bool CookiePair(string text){
  return text.Contains("🍪")&&System.Text.RegularExpressions.Regex.Replace(text,@"[\s\u200b-\u200f\u2060\ufe0e\ufe0f\ufeff]","")=="🍪🍪";
 }
 void ResetPages(){
  historyGeneration++;loadingHistory=false;
  historyPages.Clear();historySkip=historyNext="";
 }
 void LatestChat(){
  if(Earlier){earlierProof="";showHistory=false;SetReply(null);}
  ResetPages();threadTag="";chatListKey="";
  chats.Clear();rendered.Clear();
  HideEmojiSheet();HideLightbox();
  if(searchRow.Visibility==Visibility.Visible)ToggleSearch();
  RebuildChat(true);PollChat();
 }
 void RevealHistory(string proof){
  if(!typingBlocked){question.Clear();SetTyping(false);SetReply(null);}
  var editor=question;
  editor.Dispatcher.BeginInvoke(new Action(delegate{
   if(editor==question&&editor.Text==""){editor.IsUndoEnabled=false;editor.IsUndoEnabled=true;}
  }));
  LatestChat();
  earlierProof=proof;showHistory=true;
  HistoryControls();question.Focus();
  if(Earlier&&chatRoom!="")BrowseHistory(true);
 }
 void HistoryControls(){
  if(historyBar==null)return;
  historyBar.Visibility=showHistory?Visibility.Visible:Visibility.Collapsed;
  bool browsing=historyPages.Count>0;
  older.IsEnabled=!loadingHistory&&(!browsing||historyNext!="");
  older.Content=browsing&&historyNext==""?"Oldest":"Older";
  newer.IsEnabled=!loadingHistory;
  newer.Visibility=browsing&&(!Earlier||historyPages.Count>1)?Visibility.Visible:Visibility.Collapsed;
  liveButton.Visibility=browsing||Earlier?Visibility.Visible:Visibility.Collapsed;
  historyLabel.Text=loadingHistory?"Loading…":historyStatus!=""?historyStatus:
   Earlier?"Earlier messages":browsing?"Saved messages · page "+historyPages.Count:"History unlocked · latest messages";
 }
 async void SyncHistory(){
  if(chatRoom==""||!showHistory)return;
  int session=chatSession;
  var box=await MailCall("history-sync","","",chatRoom);
  if(session==chatSession&&ChatVisible)ChatTell(box.accepted?"Checking linked devices…":
   String.IsNullOrEmpty(box.error)?"Update Camp to sync history.":box.error);
 }
 async void BrowseHistory(bool back){
  if(!showHistory||loadingHistory||chatRoom=="")return;
  if(!back&&historyPages.Count<=1){LatestChat();return;}
  if(!Earlier&&historyPages.Count==0)historySkip=Store.Json().Serialize(loadedIds??new string[0]);
  string cursor=back?historyNext:historyPages[historyPages.Count-2];
  int generation=++historyGeneration;
  loadingHistory=true;HistoryControls();HideEmojiSheet();HideLightbox();
  var box=await MailCall(Earlier?"earlier":"history",cursor,"",chatRoom,historySkip,earlierProof);
  if(generation!=historyGeneration)return;
  loadingHistory=false;HistoryControls();
  if(!ChatVisible||!showHistory)return;
  if(box.room!=chatRoom||box.chats==null){
   ChatTell(String.IsNullOrEmpty(box.error)?"Update Camp to browse history.":box.error);return;
  }
  // Also enforce the split during a handoff to an older Camp process.
  if(box.chats.Any(m=>(m.time<HistoryStart)!=Earlier)){
   ChatTell("Update Camp to browse history.");return;
  }
  if(box.chats.Length==0){ChatTell("No earlier messages saved here. Try Sync history.");return;}
  if(back)historyPages.Add(cursor);
  else historyPages.RemoveAt(historyPages.Count-1);
  historyNext=box.next??"";
  chats=box.chats.ToList();rendered.Clear();
  RebuildChat(true);
 }
 void RememberHistory(){
  if(loadedIds==null)return;
  a.hiddenChat=loadedIds;
  if(!forestTest)Save();
 }
 void HideChat(){
  if(!ChatVisible&&!minimized)return;
  RememberHistory();SetTyping(false);
  if(!forestTest&&chatRoom!="")DismissThread(chatRoom);
  minimized=notifyOpen=false;
  chatSession++;
  if(pickingImage){
   var owner=new WindowInteropHelper(chat).Handle;
   var dialog=GetLastActivePopup(owner);
   if(dialog!=IntPtr.Zero&&dialog!=owner)PostMessage(dialog,0x10,IntPtr.Zero,IntPtr.Zero);
  }
  chat.Hide();
  ClearThread();
  chat.Content=null;
 }
 void CloseShortcut(){
  if(shortcutSheet==null)return;
  shortcutSheet.Visibility=Visibility.Collapsed;
  newShortcut.Clear();repeatShortcut.Clear();
 }
 void ToggleShortcut(){
  if(shortcutSheet.Visibility==Visibility.Visible){CloseShortcut();question.Focus();return;}
  HideEmojiSheet();HideLightbox();
  if(searchRow.Visibility==Visibility.Visible)ToggleSearch();
  shortcutSheet.Visibility=Visibility.Visible;newShortcut.Focus();
 }
 PasswordBox CodeField(string name){
  var input=new PasswordBox{MaxLength=32,FontSize=16,Padding=new Thickness(10,7,10,7),Foreground=C(ChatInk),
   CaretBrush=C(ChatInk),BorderBrush=C(ChatEdge),Background=C(ChatSurface)};
  System.Windows.Automation.AutomationProperties.SetName(input,name);
  return input;
 }
 Border ShortcutPanel(){
  newShortcut=CodeField("New shortcut");repeatShortcut=CodeField("Repeat shortcut");
  var cancel=Btn("Cancel",ToggleShortcut,ChatSubtle,ChatInk);
  var apply=Btn("Save shortcut",delegate{
   string code=newShortcut.Password;
   if(!SecretMatcher.Valid(code)){ChatTell("Use 8–32 lowercase letters or digits.");return;}
   if(code!=repeatShortcut.Password){ChatTell("The two entries don’t match.");return;}
   string old=a.shortcut;
   try{
    a.shortcut=SecretMatcher.Protect(code);
    if(!forestTest&&!Store.Save(a))throw new IOException();
   }catch{a.shortcut=old;ChatTell("Couldn’t save the shortcut.");return;}
   if(secretHook!=null)secretHook.SetCode(code);
   ToggleShortcut();ChatTell("Shortcut changed on this PC.");
  },ChatAccent,ChatAction);
  var form=Stack(T("Opening shortcut",19,ChatInk,true),Gap(8),
   T("This replaces the default on this PC. Use 8–32 lowercase letters or digits. Choose something you don’t use as a password.",13,ChatDim),
   Gap(14),T("New shortcut",12,ChatInk,true),Gap(5),newShortcut,Gap(10),T("Repeat shortcut",12,ChatInk,true),Gap(5),repeatShortcut,
   Gap(16),Row(cancel,apply));
  form.MaxWidth=360;form.Margin=new Thickness(18);
  return new Border{Child=Scroll(form),Background=C(ChatPaper),Visibility=Visibility.Collapsed};
 }
 void ToggleSearch(){
  CloseShortcut();
  bool show=searchRow.Visibility!=Visibility.Visible;
  searchRow.Visibility=show?Visibility.Visible:Visibility.Collapsed;
  if(show){HideEmojiSheet();HideLightbox();search.Focus();}
  else{search.Clear();question.Focus();ScrollChatToEnd();}
 }
 void ToggleNight(){
  double offset=chatScroll.VerticalOffset;
  int caret=question.CaretIndex;
  bool board=emojiSheet.IsVisible;
  bool finding=searchRow.IsVisible;
  string query=search.Text;
  a.night=!a.night;if(!forestTest)Save();
  chat.Content=BuildChatRoot();
  if(finding){searchRow.Visibility=Visibility.Visible;search.Text=query;}
  RebuildChat(false);chatScroll.ScrollToVerticalOffset(offset);
  if(board)ShowEmojiSheet();
  question.CaretIndex=caret;question.Focus();
 }
 Button HeaderButton(string path,string label,Action action){
  var b=Btn(ChatIcon(path,16,White,1.7),action,"#B130253F",White,34);
  b.Width=35;b.Margin=new Thickness(5,0,0,0);b.ToolTip=label;
  System.Windows.Automation.AutomationProperties.SetName(b,label);return b;
 }
 void ShowLightbox(ImageSource img){
  if(lightbox==null)return;
  lightboxImage.BeginAnimation(Image.SourceProperty,null);lightboxImage.Source=img;lightbox.Visibility=Visibility.Visible;lightbox.Opacity=0;
  if(SystemParameters.ClientAreaAnimation)lightbox.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
  else lightbox.Opacity=1;
 }
 void HideLightbox(){if(lightbox!=null){lightbox.Visibility=Visibility.Collapsed;if(lightboxImage!=null){lightboxImage.BeginAnimation(Image.SourceProperty,null);lightboxImage.Source=null;}}}
 UIElement BuildChatRoot(){
  quickButtons.Clear();rendered.Clear();
  messages=new StackPanel{Margin=new Thickness(6,4,12,10)};
  chatScroll=Scroll(messages);chatScroll.LayoutTransform=new ScaleTransform(zoom,zoom);chatScroll.Margin=new Thickness(12,4,4,2);
  var header=new Border{Height=76,CornerRadius=new CornerRadius(18,18,0,0),ClipToBounds=true,Background=new ImageBrush(Art("sunset")){Stretch=Stretch.UniformToFill}};
  var shade=new Border{CornerRadius=header.CornerRadius,Background=new LinearGradientBrush(Color.FromArgb(246,57,37,60),Color.FromArgb(44,57,37,60),new Point(0,.5),new Point(1,.5))};
  header.Child=shade;
  var headGrid=new Grid{Margin=new Thickness(16,9,12,9)};
  headGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  headGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
  headGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  var mark=MoonIcon(2);mark.Margin=new Thickness(2,0,12,0);mark.VerticalAlignment=VerticalAlignment.Center;
  headGrid.Children.Add(mark);
  var nameRow=T("Moonrise",21,White,true);
  chatDot=new Ellipse{Width=7,Height=7,Fill=C(Gold),Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
  chatStatus=T("Connecting…",12,"#FFEABF");
  var statusRow=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  statusRow.Children.Add(chatDot);statusRow.Children.Add(chatStatus);
  var titleStack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  titleStack.Children.Add(nameRow);titleStack.Children.Add(Gap(2));titleStack.Children.Add(statusRow);
  partnerActivity=T("Set status  ▾",12,Mint,true);
  partnerActivity.TextWrapping=TextWrapping.NoWrap;partnerActivity.TextTrimming=TextTrimming.CharacterEllipsis;
  partnerActivity.Cursor=Cursors.Hand;
  partnerActivity.Focusable=true;
  partnerActivity.KeyDown+=delegate(object sender,KeyEventArgs ev){
   if(ev.Key==Key.Enter||ev.Key==Key.Space){ev.Handled=true;ShowActivity();}
  };
  partnerActivity.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs ev){ev.Handled=true;ShowActivity();};
  titleStack.Children.Add(partnerActivity);
  Grid.SetColumn(titleStack,1);headGrid.Children.Add(titleStack);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  actions.Children.Add(HeaderButton("M2,1 H6 L8,5 L6,7 Q7,10 11,12 L13,10 L17,12 V16 Q16,18 11,16 Q2,12 1,3 Z","Voice call",delegate{StartCall("audio");}));
  actions.Children.Add(HeaderButton("M1,4 H12 V14 H1 Z M12,8 L17,5 V13 L12,10","Video call",delegate{StartCall("video");}));
  actions.Children.Add(HeaderButton("M12,12 L17,17 M13,7.5 A5.5,5.5 0 1 1 2,7.5 A5.5,5.5 0 1 1 13,7.5","Search (Ctrl+F)",ToggleSearch));
  actions.Children.Add(HeaderButton("M8,10 A4.5,4.5 0 1 1 10,8 L17,1 M13,5 L16,8 M15,3 L18,6","Change opening shortcut",ToggleShortcut));
  actions.Children.Add(HeaderButton(a.night?"M13,9 A4,4 0 1 1 5,9 A4,4 0 1 1 13,9 M9,0 V2 M9,16 V18 M0,9 H2 M16,9 H18 M2,2 L4,4 M14,14 L16,16 M2,16 L4,14 M14,4 L16,2":"M15,12 A7,7 0 0 1 6,2 A7,7 0 1 0 15,12",a.night?"Light mode":"Dark mode",ToggleNight));
  actions.Children.Add(HeaderButton("M3,9 H15","Minimize to pet · use shortcut to restore",MinimizeChat));
  maximize=HeaderButton("M3,3 H15 V15 H3 Z","Maximize",MaximizeChat);actions.Children.Add(maximize);
  actions.Children.Add(HeaderButton("M3,3 L15,15 M3,15 L15,3","Close (Esc)",HideChat));
  Grid.SetColumn(actions,2);headGrid.Children.Add(actions);
  shade.Child=headGrid;
  header.SizeChanged+=delegate{
   bool small=header.ActualWidth<588;
   mark.Visibility=small?Visibility.Collapsed:Visibility.Visible;
   nameRow.FontSize=small?16:21;
   foreach(Button icon in actions.Children){
    icon.Width=small?30:35;icon.Padding=new Thickness(small?5:9,4,small?5:9,4);
    icon.Margin=new Thickness(small?2:5,0,0,0);
   }
  };
  header.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs ev){
   if(ev.ChangedButton==MouseButton.Left&&ev.ButtonState==MouseButtonState.Pressed&&!InsideControl(ev.OriginalSource)){
    try{if(ev.ClickCount==2)MaximizeChat();else if(chat!=null)chat.DragMove();}catch{}
   }
  };
  var body=new Grid{ClipToBounds=true};
  body.Children.Add(chatScroll);
  latestButton=Btn("↓   Latest",ScrollChatToEnd,ChatAccent,ChatAction,32,12);
  latestButton.HorizontalAlignment=HorizontalAlignment.Center;latestButton.VerticalAlignment=VerticalAlignment.Bottom;
  latestButton.Margin=new Thickness(0,0,0,8);latestButton.Visibility=Visibility.Collapsed;
  chatScroll.ScrollChanged+=delegate{latestButton.Visibility=chatScroll.ScrollableHeight-chatScroll.VerticalOffset>72?Visibility.Visible:Visibility.Collapsed;};
  body.Children.Add(latestButton);
  search=Input("",100);search.Background=C(ChatSurface);search.Foreground=C(ChatInk);search.BorderBrush=C(ChatEdge);search.CaretBrush=C(ChatInk);
  System.Windows.Automation.AutomationProperties.SetName(search,"Find in messages");
  search.TextChanged+=delegate{RebuildChat(false);chatScroll.ScrollToTop();};
  var done=Btn("Done",ToggleSearch,ChatSubtle,ChatInk);done.Margin=new Thickness(8,0,0,0);
  searchRow=Box(Pair(search,done),ChatPaper,12,0,ChatPaper);searchRow.Visibility=Visibility.Collapsed;
  emojiSheet=BuildEmojiSheet();
  body.Children.Add(emojiSheet);
  lightbox=BuildLightbox();
  body.Children.Add(lightbox);
  shortcutSheet=ShortcutPanel();body.Children.Add(shortcutSheet);
  var composer=new StackPanel{Margin=new Thickness(16,6,16,16)};
#if CAMP_UPDATES
  chatUpdate=Btn("Update ready",ReviewPetUpdate,ChatMine,ChatInk,30,12);
  chatUpdate.Visibility=Visibility.Collapsed;
  chatUpdate.Margin=new Thickness(0,0,0,6);
  composer.Children.Add(chatUpdate);
#endif
  chatNotice=T("",12,ChatAccent,true,true);chatNotice.Visibility=Visibility.Collapsed;composer.Children.Add(chatNotice);
  quickRow=new StackPanel{Margin=new Thickness(0,4,0,8)};
  var strip=new DockPanel();
  chatMeowBtn=Btn("Meow",ChatSendMeow,ChatSubtle,ChatInk,34,13);
  chatMeowBtn.ToolTip="Send a meow · once every 10 minutes";
  chatMeowBtn.MinWidth=94;strip.Children.Add(chatMeowBtn);
  moonButton=Btn("Moonpeek",MoonClick,ChatMine,ChatInk,34,13);
  moonButton.Margin=new Thickness(4,0,4,0);
  strip.Children.Add(moonButton);MoonControls();
  foreach(var kind in new[]{"hearts","flowers"}){
   var gift=GiftButton(kind);
   quickButtons.Add(gift);strip.Children.Add(gift);
  }
  var keys=T("Shift + Enter   ·   New line",11,ChatDim);
  keys.HorizontalAlignment=HorizontalAlignment.Right;keys.Margin=new Thickness(0,0,5,0);
  strip.SizeChanged+=delegate{keys.Visibility=strip.ActualWidth>565?Visibility.Visible:Visibility.Collapsed;};
  strip.Children.Add(keys);quickRow.Children.Add(strip);
  composer.Children.Add(quickRow);
  replyText=MenuLabel("",13,ChatInk,false);
  var dismiss=Btn("×",()=>SetReply(null),ChatSubtle,ChatDim,28,14);dismiss.ToolTip="Cancel reply";
  replyBar=Box(Pair(replyText,dismiss),ChatSubtle,6,10,ChatSubtle);
  replyBar.Margin=new Thickness(0,0,0,7);composer.Children.Add(replyBar);
  SetReply(chats.FirstOrDefault(m=>m.id==replyId));
  previewHost=new Border{Visibility=Visibility.Collapsed,Margin=new Thickness(0,0,0,7),CornerRadius=new CornerRadius(12),Background=C(ChatSubtle),BorderBrush=C(ChatEdge),BorderThickness=new Thickness(1),Padding=new Thickness(7)};
  var prevGrid=new Grid();
  prevGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  prevGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
  prevGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  previewThumb=new Image{Width=46,Height=46,Stretch=Stretch.UniformToFill,SnapsToDevicePixels=true};
  RenderOptions.SetBitmapScalingMode(previewThumb,BitmapScalingMode.HighQuality);
  var thumbBorder=new Border{Child=previewThumb,Width=46,Height=46,CornerRadius=new CornerRadius(8),ClipToBounds=true,BorderBrush=C(ChatEdge),BorderThickness=new Thickness(1),Background=C(ChatSurface)};
  Grid.SetColumn(thumbBorder,0);prevGrid.Children.Add(thumbBorder);
  var prevText=T("Image attached",13,ChatInk,true);prevText.Margin=new Thickness(10,0,8,0);Grid.SetColumn(prevText,1);prevGrid.Children.Add(prevText);
  var drop=new Button{Content=ChatIcon("M4,4 L14,14 M14,4 L4,14",14,ChatDim,1.5),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=34,Height=34,ToolTip="Remove image",Cursor=Cursors.Hand};
  drop.Click+=delegate{pendingImage="";UpdatePreview();UpdateChatControls();};
  Grid.SetColumn(drop,2);prevGrid.Children.Add(drop);
  previewHost.Child=prevGrid;composer.Children.Add(previewHost);
  inputBorder=new Border{Background=C(ChatSurface),BorderBrush=C(ChatEdge),BorderThickness=new Thickness(1.4),CornerRadius=new CornerRadius(18),Padding=new Thickness(5)};
  var inputGrid=new Grid();
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  var attach=new Button{Content=ChatIcon("M2.5,3.5 H15.5 V14.5 H2.5 Z M2.5,11.5 L6.8,7.6 L10.5,10.6 L13.3,8.3 L15.5,10.3 M11.4,6.6 A1.1,1.1 0 1 1 11.41,6.6",19,ChatInk,1.5),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=38,Height=38,ToolTip="Send an image",Cursor=Cursors.Hand};
  System.Windows.Automation.AutomationProperties.SetName(attach,"Attach image");
  attach.Click+=delegate{AttachImage();};
  Grid.SetColumn(attach,0);inputGrid.Children.Add(attach);
  emojiButton=new Button{Content=ChatIcon("M9,1.2 A7.8,7.8 0 1 1 8.99,1.2 M5.9,7.2 v.5 M12.1,7.2 v.5 M5.7,10.8 Q9,14 12.3,10.8",19,ChatInk,1.5),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=38,Height=38,ToolTip="Emoji",Cursor=Cursors.Hand};
  System.Windows.Automation.AutomationProperties.SetName(emojiButton,"Emoji");
  emojiButton.Click+=delegate{ToggleEmojiSheet();};
  Grid.SetColumn(emojiButton,1);inputGrid.Children.Add(emojiButton);
  var gif=Btn("GIF",delegate{
   if(emojiCategory=="GIFs"&&emojiSheet.Visibility==Visibility.Visible)HideEmojiSheet();
   else{emojiCategory="GIFs";ShowEmojiSheet();}
  },ChatSubtle,ChatAccent,28,11);
  gif.Width=36;gif.Padding=new Thickness(0);gif.ToolTip="Cat loops and GIF files";
  System.Windows.Automation.AutomationProperties.SetName(gif,"Choose GIF");
  Grid.SetColumn(gif,2);inputGrid.Children.Add(gif);
  var textHost=new Grid{Margin=new Thickness(2,0,4,0)};
  chatHint=T("Message · /req for requests",14,ChatDim);chatHint.Margin=new Thickness(8,0,0,0);chatHint.VerticalAlignment=VerticalAlignment.Center;chatHint.IsHitTestVisible=false;
  question=new TextBox{Text=partnerDraft,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinLines=1,MaxLines=4,MaxHeight=98,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=C(ChatInk),FontSize=14.5,Padding=new Thickness(7,8,7,8),VerticalContentAlignment=VerticalAlignment.Center,CaretBrush=C(ChatInk)};
  question.FontSize=14.5*zoom;question.MaxLength=2000;
  question.ToolTip="/breathe starts a shared pause • /request opens a request form • Enter sends • Shift + Enter adds a line • Type :PepeClap: or /PepeClap • Arrow keys select • Enter or Tab inserts";
  System.Windows.Automation.AutomationProperties.SetName(question,"Message");
  question.TextChanged+=delegate{
   string proof=EarlierProof(question.Text);
   if(proof!=""||CookiePair(question.Text)){RevealHistory(proof);return;}
   partnerDraft=question.Text;SetTyping(!String.IsNullOrWhiteSpace(partnerDraft));if(chatHint!=null)chatHint.Visibility=question.Text.Length==0?Visibility.Visible:Visibility.Collapsed;UpdateChatControls();};
  question.GotFocus+=delegate{if(inputBorder!=null){inputBorder.BorderBrush=C(ChatAccent);inputBorder.BorderThickness=new Thickness(1.6);}};
  question.LostFocus+=delegate{SetTyping(false);if(inputBorder!=null){inputBorder.BorderBrush=C(ChatEdge);inputBorder.BorderThickness=new Thickness(1.4);}};
  question.PreviewKeyDown+=delegate(object obj,KeyEventArgs ev){if(ev.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.None){ev.Handled=true;SendPartner();}};
  textHost.Children.Add(question);
  draftEmoji=new Canvas{IsHitTestVisible=false,ClipToBounds=true};
  textHost.Children.Add(draftEmoji);textHost.Children.Add(chatHint);
  var editor=question;
  bool pendingPaint=false;
  Action paint=delegate{
   if(pendingPaint||editor!=question)return;
   pendingPaint=true;
   editor.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(delegate{
    pendingPaint=false;
    if(editor==question)PaintDraftEmoji();
   }));
  };
  editor.TextChanged+=delegate{paint();};
  editor.SizeChanged+=delegate{paint();};
  editor.SelectionChanged+=delegate{paint();};
  editor.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler(delegate{paint();}));
  paint();
  Grid.SetColumn(textHost,3);inputGrid.Children.Add(textHost);
  var sendContent=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  var arrow=ChatIcon("M2,9 H14.5 M9.5,4 L14.5,9 L9.5,14",15,ChatAction,1.7);arrow.Margin=new Thickness(0,0,6,0);
  sendContent.Children.Add(arrow);sendContent.Children.Add(T("Send",13,ChatAction,true));
  sendButton=Btn(sendContent,SendPartner,ChatAccent,ChatAction,38,13);sendButton.Width=78;sendButton.Margin=new Thickness(6,0,0,0);sendButton.ToolTip="Send (Enter)";
  System.Windows.Automation.AutomationProperties.SetName(sendButton,"Send");
  Grid.SetColumn(sendButton,4);inputGrid.Children.Add(sendButton);
  AddPackSuggestions(body,question);
  inputBorder.Child=inputGrid;composer.Children.Add(inputBorder);
  // The local history shortcut stays available without editing the draft or
  // sending typing signals while the room admin has paused messages.
  historyShortcut=new PasswordBox{Width=86,MaxLength=16,Padding=new Thickness(6),Background=C(ChatSurface),Foreground=C(ChatInk),CaretBrush=C(ChatInk),ToolTip="History shortcut"};
  System.Windows.Automation.AutomationProperties.SetName(historyShortcut,"History shortcut");
  historyShortcut.PasswordChanged+=delegate{
   if(!typingBlocked)return;
   string value=historyShortcut.Password,proof=EarlierProof(value);
   if(proof==""&&!CookiePair(value))return;
   historyShortcut.Clear();RevealHistory(proof);
  };
  var pauseText=T("Room admin paused your messages.",13,ChatInk,true);
  pauseText.TextWrapping=TextWrapping.Wrap;
  pausedBar=Pair(Stack(pauseText,T("History shortcut →",12,ChatDim)),historyShortcut);
  pausedBar.Visibility=Visibility.Collapsed;
  composer.Children.Add(pausedBar);
  var root=new Grid();
  root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
  root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  older=Btn("Older",()=>BrowseHistory(true),ChatSubtle,ChatInk,30,12);
  newer=Btn("Newer",()=>BrowseHistory(false),ChatSubtle,ChatInk,30,12);
  liveButton=Btn("Latest",LatestChat,ChatSubtle,ChatInk,30,12);
  var syncHistory=Btn("Sync history",SyncHistory,ChatSubtle,ChatInk,30,12);
  syncHistory.ToolTip="Check linked devices for missing messages. Keep both apps open.";
  var historyButtons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
  foreach(var button in new[]{older,newer,liveButton,syncHistory}){
   button.Margin=new Thickness(3,4,3,2);historyButtons.Children.Add(button);
  }
  historyLabel=T("",12,ChatDim,false,true);
  historyBar=Stack(historyButtons,historyLabel);HistoryControls();
  var top=Stack(header,historyBar,searchRow);Grid.SetRow(top,0);root.Children.Add(top);
  Grid.SetRow(body,1);root.Children.Add(body);
  Grid.SetRow(composer,2);root.Children.Add(composer);
  var card=Box(root,ChatPaper,0,19,ChatEdge);card.BorderThickness=new Thickness(1);card.Margin=new Thickness(10);Shadow(card);
  var frame=new Grid();frame.Children.Add(card);ResizeEdges(frame,chat);
  return frame;
 }
 // Keep the native text editor for IME, selection, copy/paste, undo and the caret.
 // Paint the same color sprites as the transcript over their measured text cells.
 void PaintDraftEmoji(){
  draftEmoji.Children.Clear();
  if(!question.IsArrangeValid)question.UpdateLayout();
  if(!question.IsArrangeValid)return;
  string text=question.Text;
  for(int i=0;i<text.Length;i++){
   string found="";
   bool pack=text[i]==':'&&PackAt(text,i,out found);
   if(!pack&&!TryEmojiAt(text,i,out found))continue;
   int end=i+found.Length;
   Rect start=question.GetRectFromCharacterIndex(i),last=question.GetRectFromCharacterIndex(end-1,true);
   i=end-1;
   if(start.IsEmpty||last.IsEmpty||start.Y!=last.Y||start.Bottom<0||start.Y>question.ActualHeight)continue;
   double width=Math.Abs(last.X-start.X);
   if(width<2)continue;
   var cell=new Border{Width=width,Height=start.Height,Background=C(ChatSurface),
    Child=pack?(UIElement)PackImage(found,Math.Min(width,start.Height),false,false):EmojiGlyph(found,Math.Min(width,start.Height))};
   if(question.SelectionLength>0&&question.SelectionStart<end&&question.SelectionStart+question.SelectionLength>end-found.Length)
    cell.Background=C(ChatMine);
   Canvas.SetLeft(cell,Math.Min(start.X,last.X));Canvas.SetTop(cell,start.Y);
   draftEmoji.Children.Add(cell);
  }
 }
 bool InsideControl(object src){
  var d=src as DependencyObject;
  while(d!=null){
   if(d is Button||d is TextBox||d is ScrollViewer)return true;
   d=VisualTreeHelper.GetParent(d);
  }
  return false;
 }
 UIElement ChatIntro(){
  var face=Pic(Frame(a.coat,2,0),100,79);
  var intro=Stack(face,Gap(12),T("Nothing here yet",18,ChatInk,true,true),Gap(5),T("Write a message or drop a photo below.",13,ChatDim,false,true));
  intro.HorizontalAlignment=HorizontalAlignment.Center;intro.Margin=new Thickness(12,60,12,10);
  return intro;
 }
 static string StampTime(long ms){
  if(ms<=0)return "";
  try{return DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("HH:mm");}catch{return "";}
 }
 UIElement BubbleContent(ChatLine m,bool mine){
  bool emojiOnly=String.IsNullOrEmpty(m.image)&&EmojiOnly(m.text);
  var stack=new StackPanel();
  if(!String.IsNullOrEmpty(m.image)){
   try{
    var clip=m.image.StartsWith(GifPrefix)?new GifClip(m.image):null;
    var bmp=clip==null?(BitmapSource)DecodeImage(m.image):clip.poster;
    var img=new Image{Source=bmp,MaxWidth=286,MaxHeight=286,Stretch=Stretch.Uniform,SnapsToDevicePixels=true,HorizontalAlignment=HorizontalAlignment.Left,Cursor=Cursors.Hand,ToolTip="Click to enlarge"};
    RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
    if(clip!=null){
     clip.Bind(img);
     if(bmp.PixelWidth==76&&bmp.PixelHeight==60){img.Width=152;RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);}
    }
    img.MouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs ev){ev.Handled=true;ShowLightbox(bmp);if(clip!=null)clip.Show(lightboxImage);};
    var frame=new Border{Child=img,CornerRadius=new CornerRadius(10),ClipToBounds=true,BorderBrush=C(ChatEdge),BorderThickness=new Thickness(1),Background=C(ChatSurface)};
    stack.Children.Add(frame);
   }catch{stack.Children.Add(T("Image unavailable",13,ChatInk));}
  }
  bool caption=!String.IsNullOrWhiteSpace(m.text);
  if(emojiOnly){
   var wrap=new WrapPanel{MaxWidth=520,Margin=new Thickness(2,stack.Children.Count>0?8:1,2,1)};
   bool any=false;int i=0;
   while(i<m.text.Length){
    string found;
    if(TryEmojiAt(m.text,i,out found)){
     var img=EmojiSprite(found);
     var el=new Image{Source=img,Width=38,Height=38,Stretch=Stretch.Uniform,SnapsToDevicePixels=true,Margin=new Thickness(1,1,1,1)};
     RenderOptions.SetBitmapScalingMode(el,BitmapScalingMode.HighQuality);
     wrap.Children.Add(el);any=true;i+=found.Length;continue;
    }
    int step=(Char.IsHighSurrogate(m.text,i)&&i+1<m.text.Length&&Char.IsLowSurrogate(m.text,i+1))?2:1;
    var fb=T(m.text.Substring(i,step),30,ChatInk,false,true);fb.FontFamily=new FontFamily("Segoe UI Symbol");fb.Margin=new Thickness(1);
    wrap.Children.Add(fb);i+=step;
   }
   if(any)return wrap;
   var big=T(m.text,37,ChatInk);big.FontFamily=new FontFamily("Segoe UI Symbol");big.TextWrapping=TextWrapping.Wrap;big.Margin=new Thickness(2,1,2,1);
   return big;
  }
  if(caption){
   var links=ChatLinks(m.text).ToList();
   var text=T(m.text,14.5,ChatInk);text.TextWrapping=TextWrapping.Wrap;text.LineHeight=21;text.MaxWidth=500;
   text.Margin=new Thickness(0,stack.Children.Count>0?7:0,0,0);
   if(m.request==null||links.Count>0)AddEmojiRuns(text,m.text,17.5,links,m.request!=null);
   stack.Children.Add(text);
   if(links.Count>0)stack.Children.Add(ChatLinkCard(links[0],m.linkPreview));
  }
  if(stack.Children.Count==0)stack.Children.Add(T(m.text,14,ChatInk));
  string bg=mine?ChatMine:ChatSurface;
  var bubble=Box(stack,bg,11,16,mine?ChatMine:ChatEdge);
  bubble.CornerRadius=mine?new CornerRadius(16,16,4,16):new CornerRadius(16,16,16,4);
  bubble.MaxWidth=560;
  return bubble;
 }
 static string Snippet(ChatLine m){
  if(m==null)return "Earlier message";
  return String.IsNullOrWhiteSpace(m.text)?"Photo":m.text.Replace('\n',' ').Replace('\r',' ');
 }
 void SetReply(ChatLine m){
  replyId=m==null?"":m.id;
  if(replyBar==null)return;
  replyBar.Visibility=m==null?Visibility.Collapsed:Visibility.Visible;
  AddEmojiRuns(replyText,m==null?"":"↩   "+Snippet(m),15);
 }
 async void ReactTo(ChatLine m,string glyph){
  if(reconnecting||chatSending||!ChatVisible||chatRoom=="")return;
  int session=chatSession;
  chatSending=true;UpdateChatControls();
  try{
   var result=await MailCall("reaction",glyph,"",chatRoom,m.id);
   if(session==chatSession&&!result.accepted)ChatTell("Reaction unavailable. Check both app versions.");
  }finally{chatSending=false;UpdateChatControls();PollChat();}
 }
 void ShowReactions(StackPanel row,ChatLine m,HorizontalAlignment align){
  bool close=reactionBar!=null&&reactionBar.Parent==row;
  if(reactionBar!=null)((Panel)reactionBar.Parent).Children.Remove(reactionBar);
  reactionBar=null;
  if(close)return;
  var choices=new WrapPanel{MaxWidth=228};
  foreach(string glyph in new[]{"❤️","😹","😭","🙀","🐾","✨"}){
   var button=Btn(EmojiGlyph(glyph,21),delegate{ShowReactions(row,m,align);ReactTo(m,glyph);},
    m.mineReaction==glyph?ChatMine:ChatSubtle,ChatInk,34);
   button.Width=36;button.Padding=new Thickness(0);button.ToolTip=m.mineReaction==glyph?"Remove reaction":"React "+glyph;
   System.Windows.Automation.AutomationProperties.SetName(button,(string)button.ToolTip);
   choices.Children.Add(button);
  }
  reactionBar=Box(choices,ChatSubtle,4,15,ChatEdge);reactionBar.HorizontalAlignment=align;
  row.Children.Add(reactionBar);reactionBar.BringIntoView();
 }
 void AddChatBubble(ChatLine m){
  if(m.system){
   var note=T("☾   "+m.text+"   ·   "+StampTime(m.time),12,ChatDim,false,true);
   note.Margin=new Thickness(6,10,6,10);messages.Children.Add(note);return;
  }
  var align=m.mine?HorizontalAlignment.Right:HorizontalAlignment.Left;
  var body=(FrameworkElement)BubbleContent(m,m.mine);
  body.HorizontalAlignment=align;
  var meta=T(StampTime(m.time)+(m.mine?(m.pending?"   ·   Queued":"   ✓"):""),11,ChatDim);
  meta.HorizontalAlignment=align;meta.Margin=new Thickness(4,3,4,1);
  if(m.mine)meta.ToolTip=m.pending?"Waiting to sync":"Synced to room";
  var reply=Btn(ChatIcon("M7,2 L2,7 L7,12 M2,7 H9 Q16,7 16,15",14,ChatDim),delegate{SetReply(m);question.Focus();},ChatSubtle,ChatInk,28);
  reply.Width=30;reply.ToolTip="Reply";reply.Opacity=0;reply.Margin=new Thickness(6,0,6,0);
  reply.VerticalAlignment=VerticalAlignment.Center;
  System.Windows.Automation.AutomationProperties.SetName(reply,"Reply");
  var content=Stack();
  if(!String.IsNullOrEmpty(m.replyTo)){
   var quoted=MenuLabel("↩   "+Snippet(chats.FirstOrDefault(x=>x.id==m.replyTo)),12,ChatDim,false);
   AddEmojiRuns(quoted,quoted.Text,14);
   quoted.MaxWidth=230;quoted.Margin=new Thickness(5,2,5,4);quoted.HorizontalAlignment=align;
   content.Children.Add(quoted);
  }
  content.Children.Add(body);
  var reactions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=align};
  foreach(string glyph in new[]{m.mineReaction,m.otherReaction}){
   if(!String.IsNullOrEmpty(glyph)){
    var chip=Box(EmojiGlyph(glyph,17),ChatSubtle,4,11,ChatEdge);
    chip.ToolTip=glyph==m.mineReaction&&reactions.Children.Count==0?"You":"Other PC";
    chip.Margin=new Thickness(1,2,1,0);reactions.Children.Add(chip);
   }
  }
  var line=new DockPanel{HorizontalAlignment=align};
  var row=Stack(line,reactions,meta);
  var react=Btn(ChatIcon("M2,9 A7,7 0 1 1 16,9 A7,7 0 1 1 2,9 M6,7 v.6 M12,7 v.6 M6,11 Q9,15 12,11",15,ChatDim),
   delegate{ShowReactions(row,m,align);},ChatSubtle,ChatInk,28);
  react.Width=30;react.Padding=new Thickness(0);react.Opacity=0;react.ToolTip="React";
  System.Windows.Automation.AutomationProperties.SetName(react,"React");
  react.GotKeyboardFocus+=delegate{react.Opacity=1;};
  react.LostKeyboardFocus+=delegate{if(!line.IsMouseOver)react.Opacity=0;};
  if(historyPages.Count>0)react.Visibility=Visibility.Collapsed;
  DockPanel.SetDock(react,m.mine?Dock.Left:Dock.Right);line.Children.Add(react);
  line.MouseRightButtonUp+=delegate{if(historyPages.Count==0)ShowReactions(row,m,align);};
  DockPanel.SetDock(reply,m.mine?Dock.Left:Dock.Right);line.Children.Add(reply);line.Children.Add(content);
  line.MouseEnter+=delegate{react.Opacity=reply.Opacity=1;};
  line.MouseLeave+=delegate{if(!reply.IsKeyboardFocused)reply.Opacity=0;if(!react.IsKeyboardFocused)react.Opacity=0;};
  reply.GotKeyboardFocus+=delegate{reply.Opacity=1;};
  reply.LostKeyboardFocus+=delegate{if(!line.IsMouseOver)reply.Opacity=0;};

  row.Margin=m.mine?new Thickness(15,4,0,3):new Thickness(0,4,15,3);
  messages.Children.Add(row);
 }
 // Reuse layout, decoded photos and animations across appends and receipts.
 sealed class RenderedLine {
  internal ChatLine line;
  internal UIElement node;
  internal string quote;
  internal bool Matches(ChatLine m,string snippet){
   return quote==snippet&&line.pending==m.pending&&line.mine==m.mine&&line.system==m.system&&line.time==m.time&&
    line.mineReaction==m.mineReaction&&line.otherReaction==m.otherReaction&&line.text==m.text&&line.image==m.image;
  }
 }
 Dictionary<string,RenderedLine> rendered=new Dictionary<string,RenderedLine>();
 void RebuildChat(bool toEnd){
  if(messages==null)return;
  if(reactionBar!=null&&reactionBar.Parent is Panel)((Panel)reactionBar.Parent).Children.Remove(reactionBar);
  reactionBar=null;messages.Children.Clear();
  var previous=rendered;rendered=new Dictionary<string,RenderedLine>();
  string query=search.Text.Trim();
  DateTime last=DateTime.MinValue;
  foreach(var m in chats){
   if(query!=""&&m.text.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)<0)continue;
   DateTime day;
   try{day=DateTimeOffset.FromUnixTimeMilliseconds(m.time).LocalDateTime.Date;}catch{day=DateTime.Today;}
   if(day!=last){
    var label=T(day==DateTime.Today?"Today":day==DateTime.Today.AddDays(-1)?"Yesterday":day.ToString("ddd, d MMM yyyy"),12,ChatDim,true,true);
    label.Margin=new Thickness(0,12,0,10);messages.Children.Add(label);last=day;
   }
   string quote=String.IsNullOrEmpty(m.replyTo)?"":Snippet(chats.FirstOrDefault(x=>x.id==m.replyTo));
   RenderedLine row;
   if(previous.TryGetValue(m.id,out row)&&row.Matches(m,quote)){
    messages.Children.Add(row.node);previous.Remove(m.id);
   }else{
    AddChatBubble(m);
    row=new RenderedLine{line=m,node=messages.Children[messages.Children.Count-1],quote=quote};
   }
   rendered[m.id]=row;
  }
  if(messages.Children.Count==0){
   if(query!="")messages.Children.Add(T("No matches",14,ChatDim,false,true));
   else if(chatPaired)messages.Children.Add(ChatIntro());
   else messages.Children.Add(T(chatError!=""?chatError:"Set up Room in Minehealth to get started.",14,ChatDim,false,true));
  }
  UpdateChatChrome();
  if(toEnd)ScrollChatToEnd();
 }
 void ScrollChatToEnd(){
  if(chatScroll==null)return;
  try{chatScroll.UpdateLayout();chatScroll.ScrollToEnd();}catch{}
 }
 void UpdateChatControls(){
  if(question!=null&&chatHint!=null)chatHint.Visibility=question.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
  if(question!=null)question.IsReadOnly=typingBlocked;
  if(inputBorder!=null)inputBorder.Visibility=typingBlocked?Visibility.Collapsed:Visibility.Visible;
  if(pausedBar!=null)pausedBar.Visibility=typingBlocked?Visibility.Visible:Visibility.Collapsed;
  bool ready=!typingBlocked&&chatPaired&&chatRoom!=""&&String.IsNullOrEmpty(chatError);
  if(sendButton!=null)sendButton.IsEnabled=!chatSending&&ready&&(partnerDraft.Trim()!=""||pendingImage!="");
  foreach(var b in quickButtons)if(b!=null&&b!=chatMeowBtn)b.IsEnabled=!chatSending&&ready;
  if(previewHost!=null)previewHost.Visibility=pendingImage!=""?Visibility.Visible:Visibility.Collapsed;
  RefreshChatStatus();
 }
 async void DismissThread(string room){await MailCall("dismiss","","",room);}
 async void SetTyping(bool typing){
  if(typing&&typingBlocked)return;
  if(forestTest||reconnecting||chatRoom==""||!ChatVisible)return;
  long now=Engine.Now();
  if(typing?now-typingAt<1600:typingAt==0)return;
  typingAt=typing?now:0;
  await MailCall("typing",typing?"1":"0","",chatRoom);
 }
 void RefreshChatStatus(){
  HistoryControls();
  if(chatStatus!=null){
   chatStatus.Text=archiveError?"History paused · check storage":reconnecting?"Reconnecting…":chatError=="Loading…"?"Connecting…":chatError!=""?"Check Room":!chatPaired?"Setup needed":!chatOnline?"Offline":typingBlocked?(chatPending>0?"Paused · queued":"Paused"):otherTyping?"Typing…":chatPending>0?"Syncing…":"Up to date";
   partnerActivity.Text=theirActivity==""?(myActivity==""?"Set status  ▾":"Me · "+myActivity+"  ▾"):"Partner · "+theirActivity+"  ▾";
   partnerActivity.ToolTip="Partner · "+(theirActivity==""?"No status":theirActivity)+"\nMe · "+(myActivity==""?"No status":myActivity)+"\nClick to edit your status.";
   chatDot.Fill=C(chatPaired&&chatOnline&&chatError==""?Mint:Gold);
  }
  if(chatNotice!=null&&e.time>chatNoticeTo&&chatNotice.Visibility==Visibility.Visible)chatNotice.Visibility=Visibility.Collapsed;
  UpdateChatMeow();
 }
 void UpdateChatChrome(){
  if(chat==null&&messages==null)return;
  UpdatePreview();UpdateChatControls();
 }
 void UpdatePreview(){
  if(previewHost==null)return;
  previewThumb.BeginAnimation(Image.SourceProperty,null);
  if(pendingImage==""){
   previewHost.Visibility=Visibility.Collapsed;if(previewThumb!=null)previewThumb.Source=null;return;
  }
  try{
   if(pendingImage.StartsWith(GifPrefix))new GifClip(pendingImage).Show(previewThumb);
   else previewThumb.Source=DecodeImage(pendingImage);
   previewHost.Visibility=Visibility.Visible;
  }catch{pendingImage="";previewHost.Visibility=Visibility.Collapsed;}
 }
 void ChatTell(string s){
  if(chatNotice!=null){chatNotice.Text=s;chatNotice.Visibility=Visibility.Visible;chatNoticeTo=Engine.Now()+5200;}
 }
 static BitmapImage DecodeImage(string dataUrl){
  string b64=dataUrl??"";int comma=b64.IndexOf(',');if(comma>=0)b64=b64.Substring(comma+1);
  var bytes=Convert.FromBase64String(b64);
  using(var stream=new MemoryStream(bytes)){
   var frame=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnDemand).Frames[0];
   if((long)frame.PixelHeight*frame.PixelWidth>4000000)throw new InvalidDataException();
   stream.Position=0;
   var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
   img.StreamSource=stream;img.EndInit();img.Freeze();return img;
  }
 }
 void AttachImage(bool gifs=false){
  if(typingBlocked)return;
  var dia=new OpenFileDialog{Filter=gifs?"Animated GIF|*.gif":"Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*",Title=gifs?"Choose a GIF":"Send an image"};
  int session=chatSession;
  pickingImage=true;
  try{
   if(dia.ShowDialog(chat)==true&&ChatVisible&&session==chatSession)AttachFile(dia.FileName);
  }finally{pickingImage=false;}
 }
 void AttachFile(string path){
  if(typingBlocked)return;
  try{
   var info=new FileInfo(path);
   if(!info.Exists||info.Length>25*1024*1024)throw new IOException();
   if(String.Equals(info.Extension,".gif",StringComparison.OrdinalIgnoreCase)){
    if(info.Length>149982){ChatTell("GIF too large. Choose a loop under 146 KB.");return;}
    PickGif(GifPrefix+Convert.ToBase64String(File.ReadAllBytes(path)));return;
   }
   using(var file=File.OpenRead(path)){
    var dec=BitmapDecoder.Create(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnDemand);
    AttachBitmap(dec.Frames[0]);
   }
  }catch{ChatTell("Choose a PNG, JPG, BMP or GIF up to 25 MB.");}
 }
 void AttachBitmap(BitmapSource frame){
  if(typingBlocked)return;
  try{
   if((long)frame.PixelWidth*frame.PixelHeight>50000000)throw new IOException();
   string data=null;
   int maxDim=640,q=70;
   for(int attempt=0;attempt<4;attempt++){
    double scale=Math.Min(1.0,(double)maxDim/Math.Max(frame.PixelWidth,frame.PixelHeight));
    int w=Math.Max(1,(int)Math.Round(frame.PixelWidth*scale)),h=Math.Max(1,(int)Math.Round(frame.PixelHeight*scale));
    var vis=new DrawingVisual();
    using(var dc=vis.RenderOpen()){
     dc.DrawRectangle(Brushes.White,null,new Rect(0,0,w,h));
     dc.DrawImage(frame,new Rect(0,0,w,h));
    }
    var rtb=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);rtb.Render(vis);rtb.Freeze();
    var enc=new JpegBitmapEncoder{QualityLevel=q};enc.Frames.Add(BitmapFrame.Create(rtb));
    using(var ms=new MemoryStream()){enc.Save(ms);data="data:image/jpeg;base64,"+Convert.ToBase64String(ms.ToArray());}
    if(data.Length<=150000)break;
    maxDim=(int)(maxDim*0.8);q=Math.Max(45,q-8);
   }
   if(String.IsNullOrEmpty(data)||data.Length>170000)throw new Exception();
   pendingImage=data;UpdatePreview();UpdateChatControls();
  }catch{ChatTell("Couldn’t attach that image. Choose a PNG, JPG, BMP or GIF.");}
 }
 async void PollChat(){
  if(forestTest||exiting||!ChatVisible||chatFetching||chatSending)return;
  int session=chatSession;
  chatFetching=true;
  try{
   var box=await MailCall("thread",threadTag,"",chatRoom);
   if(session==chatSession&&ChatVisible&&!exiting){
    ApplyChat(box);
    if(!reconnecting&&notifyOpen&&chatRoom!=""){
     notifyOpen=false;
     var notice=await MailCall("opened","","",chatRoom);
     if(session==chatSession&&ChatVisible&&!notice.accepted)ChatTell("Opening notice unavailable. Check the room and app version.");
    }
   }
  }finally{chatFetching=false;}
 }
 void ApplyTypingBlock(bool blocked){
  if(typingBlocked==blocked)return;
  typingBlocked=blocked;
  CloseActivity();CloseRequest();
  if(blocked){if(packKey!=null)packKey(Key.Escape);SetTyping(false);HideEmojiSheet();}
  else if(historyShortcut!=null)historyShortcut.Clear();
  UpdateChatControls();
 }
 void ApplyChat(Mailbox box){
  if(box.retrying){
   if(reconnecting)return;
   // During a process handoff, keep the draft, disable sends
   // and let the next read confirm the room before enabling them again.
   CloseActivity();CloseRequest();
   reconnecting=true;otherTyping=chatOnline=false;
   threadTag="";chatError="Reconnecting to Room…";
   if(chatRoom=="")RebuildChat(false);else UpdateChatControls();
   return;
  }
  ApplyBreathe(box);ApplyGift(box);ApplyCall(box);
  reconnecting=false;archiveError=box.archiveError;historyStatus=box.historyStatus??"";
  if(box.unchanged&&threadTag=="")return; // A reveal request invalidated the read in flight.
  if(box.unchanged&&box.room==chatRoom&&box.tag==threadTag&&threadTag!=""&&String.IsNullOrEmpty(box.error)){
   myActivity=box.myActivity??"";theirActivity=box.partnerActivity??"";
   ApplyTypingBlock(box.typingBlocked);
   otherTyping=box.typing;chatOnline=box.online;chatPending=box.pending;
   if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;if(!forestTest)Save();}
   RefreshChatStatus();return;
  }
  if(box.paired&&box.chats==null&&String.IsNullOrEmpty(box.error))box.error="Update Minehealth to continue.";
  string room=box.paired&&String.IsNullOrEmpty(box.error)?box.room:"";
  bool firstRoom=chatRoom==""&&room!="";
  bool changed=room!=chatRoom||chatError!=box.error||chatPaired!=box.paired;
  if(chatRoom!=""&&room!=chatRoom){chatSession++;ClearThread();}
  myActivity=room==""?"":box.myActivity??"";theirActivity=room==""?"":box.partnerActivity??"";
  ApplyTypingBlock(room!=""&&box.typingBlocked);
  threadTag=room==""?"":box.tag;otherTyping=box.typing;
  chatError=box.error??"";
  chatPaired=box.paired;chatOnline=box.online;chatPending=box.pending;chatRoom=room;
  if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;if(!forestTest)Save();}
  var list=String.IsNullOrEmpty(room)?new List<ChatLine>():box.chats.ToList();
  if(room!=""){
   if(Earlier||historyPages.Count>0){
    if(firstRoom&&Earlier)BrowseHistory(true);
    UpdateChatControls();return;
   }
   list.RemoveAll(m=>m.time<HistoryStart);
   loadedIds=list.Select(m=>m.id).ToArray();
   if(!showHistory&&a.hiddenChat!=null)list.RemoveAll(m=>a.hiddenChat.Contains(m.id));
  }
  string key=String.Join("|",list.Select(m=>m.id+(m.pending?"*":"")+m.mineReaction+"/"+m.otherReaction));
  if(changed||key!=chatListKey){
   bool follow=changed||chatScroll==null||chatScroll.ScrollableHeight-chatScroll.VerticalOffset<48;
   chatListKey=key;chats=list;RebuildChat(follow);
  }else UpdateChatControls();
  if(ChatVisible&&room!=""&&!String.IsNullOrEmpty(box.incomingId))SetStar(box.incomingId,false);
 }
 async Task<bool> SendChatValue(string text,string image,string op="thread-send",TextBlock feedback=null){
  bool request=op=="request";
  if(typingBlocked||reconnecting||chatSending||chatRoom==""||!ChatVisible)return false;
  text=(text??"").Trim();image=image??"";
  if(text==""&&image=="")return false;
  if(!request&&text.Length>2000){ChatTell("Keep messages under 2000 characters.");return false;}
  int session=chatSession;
  string room=chatRoom;
  chatSending=true;UpdateChatControls();
  try{
   string reply=request?"":replyId;
   var firstLink=request?null:ChatLinks(text).FirstOrDefault();
   string body=firstLink==null?"":await ChatLinkMarkup(firstLink);
   var result=await MailCall(op,text,request?"":image,room,reply,link:body==""?null:new{label=firstLink.label,body=body});
   if(result.accepted&&!String.IsNullOrEmpty(result.sentId)){
    if(session==chatSession&&ChatVisible)loadedIds=(loadedIds??new string[0]).Union(new[]{result.sentId}).ToArray();
    else {a.hiddenChat=(a.hiddenChat??new string[0]).Union(new[]{result.sentId}).ToArray();if(!forestTest)Save();}
   }
   if(session!=chatSession||!ChatVisible)return false;
   if(!result.accepted){
    string error=String.IsNullOrEmpty(result.error)?"Couldn’t send. Check your room.":result.error;
    if(feedback!=null)feedback.Text=error;else ChatTell(error);
    return false;
   }
   if(searchRow.Visibility==Visibility.Visible)ToggleSearch();
   if(Earlier||historyPages.Count>0||loadingHistory)LatestChat();
   if(!request&&replyId==reply)SetReply(null);
   HideEmojiSheet();ScrollChatToEnd();
   return true;
  }finally{chatSending=false;UpdateChatControls();PollChat();}
 }
 async void SendPartner(){
  if(typingBlocked)return;
  if(chatSending||CookiePair(question.Text)||EarlierProof(question.Text)!="")return;
  string raw=question.Text,img=pendingImage;
  SetTyping(false);
  if(IsBreathe(raw)){await SendBreathe(raw);return;}
  string prefill=RequestPrefill(raw);
  if(prefill!=null){ShowRequest(raw,prefill);return;}
  if(await SendChatValue(ExpandChatText(raw),img)){
   if(question.Text==raw)question.Clear();
   if(pendingImage==img)pendingImage="";
   UpdatePreview();UpdateChatControls();
   if(ChatVisible)question.Focus();
  }
 }
 async void ChatSendMeow(){
  if(reconnecting||chatSending||MeowLeft()>0||chatRoom==""||!ChatVisible)return;
  int session=chatSession;
  chatSending=true;UpdateChatControls();
  try{
   var result=await MailCall("chime","","",chatRoom);
   if(result.meowAt>a.meowAt){a.meowAt=result.meowAt;Save();}
   if(session!=chatSession||!ChatVisible)return;
   ChatTell(result.accepted?(result.online?"Meow sent.":"Meow queued."):"Couldn’t send a meow.");
  }finally{chatSending=false;UpdateChatControls();}
 }
 void UpdateChatMeow(){
  MoonControls();
  if(chatMeowBtn==null)return;
  long left=MeowLeft();bool ready=left<=0;
  chatMeowBtn.IsEnabled=chatPaired&&chatRoom!=""&&!chatSending&&String.IsNullOrEmpty(chatError)&&ready;
  chatMeowBtn.Content=ready?"Meow":"Meow "+Engine.Stamp(left);
 }
 // emoji board
 Border BuildEmojiSheet(){
  var sheet=new Border{Visibility=Visibility.Collapsed,Margin=new Thickness(14,10,14,10),CornerRadius=new CornerRadius(20),Background=C(ChatSurface),BorderBrush=C(ChatEdge),BorderThickness=new Thickness(1.4),Cursor=Cursors.Arrow};
  Shadow(sheet);
  var dock=new DockPanel{Margin=new Thickness(16,12,16,12)};
  var head=new DockPanel{};
  var title=T("Emoji & GIFs",16,ChatInk,true);
  var close=Btn("×",HideEmojiSheet,ChatSubtle,ChatInk,28,15);close.Width=32;close.ToolTip="Close emoji";
  DockPanel.SetDock(close,Dock.Right);head.Children.Add(close);head.Children.Add(title);
  DockPanel.SetDock(head,Dock.Top);dock.Children.Add(head);
  emojiChips=new WrapPanel{Margin=new Thickness(0,9,0,8)};
  DockPanel.SetDock(emojiChips,Dock.Top);dock.Children.Add(emojiChips);
  emojiWrap=new WrapPanel{};
  emojiScroll=Scroll(emojiWrap);dock.Children.Add(emojiScroll);
  sheet.Child=dock;
  return sheet;
 }
 void DrawEmojiBoard(){
  if(emojiChips==null||emojiWrap==null)return;
  emojiChips.Children.Clear();
  foreach(var name in emojiNames){
   bool on=name==emojiCategory;
   var chip=Btn(name,()=>{emojiCategory=name;DrawEmojiBoard();},on?ChatInk:ChatSubtle,on?ChatSurface:ChatDim,27,11);
   chip.Margin=new Thickness(0,0,6,6);chip.MinWidth=0;chip.Padding=new Thickness(10,3,10,3);
   emojiChips.Children.Add(chip);
  }
  emojiWrap.Children.Clear();
  if(emojiCategory=="Packs"){DrawPackBoard();return;}
  if(emojiCategory=="GIFs"){DrawGifBoard();return;}
  IEnumerable<string> list;
  if(emojiCategory=="All"){
   var seen=new HashSet<string>();
   list=emojiGroups.SelectMany(g=>g.Skip(1)).Where(e=>seen.Add(e));
  }else{
   var g=emojiGroups.FirstOrDefault(x=>x[0]==emojiCategory);
   list=g==null?Enumerable.Empty<string>():g.Skip(1);
  }
  foreach(var emo in list){
   string glyph=emo;
   var tile=new Button{Content=EmojiGlyph(glyph,36),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=54,Height=54,Cursor=Cursors.Hand,Focusable=true,Padding=new Thickness(0)};
   string alias=aliases.FirstOrDefault(pair=>pair.Value==glyph).Key;
   tile.ToolTip=alias??glyph;
   System.Windows.Automation.AutomationProperties.SetName(tile,alias??glyph);
   tile.Click+=delegate{InsertEmoji(glyph);};
   emojiWrap.Children.Add(tile);
  }
 }
 void InsertEmoji(string emoji){
  if(typingBlocked)return;
  if(question==null)return;
  int at=question.SelectionLength>0?question.SelectionStart:question.CaretIndex;
  string left=question.Text.Substring(0,at),right=question.Text.Substring(at+question.SelectionLength);
  if(EndsInPackName(left))emoji=" "+emoji;
  if(StartsInPackName(right))emoji+=" ";
  if(question.Text.Length-question.SelectionLength+emoji.Length>question.MaxLength){ChatTell("Message is too long for this emote.");return;}
  question.SelectedText=emoji;
  question.CaretIndex=Math.Min(question.Text.Length,at+emoji.Length);
  question.Focus();
 }
 void ToggleEmojiSheet(){
  if(emojiCategory=="GIFs"){emojiCategory="All";ShowEmojiSheet();return;}
  if(emojiSheet!=null&&emojiSheet.Visibility==Visibility.Visible)HideEmojiSheet();else ShowEmojiSheet();
 }
 void ShowEmojiSheet(){
  if(typingBlocked)return;
  CloseShortcut();HideLightbox();
  if(emojiSheet==null)return;
  DrawEmojiBoard();
  emojiSheet.Visibility=Visibility.Visible;
  if(emojiButton!=null)emojiButton.Background=C(ChatMine);
  if(SystemParameters.ClientAreaAnimation){
   emojiSheet.Opacity=0;var tt=new TranslateTransform(0,18);emojiSheet.RenderTransform=tt;
   emojiSheet.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(210)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
   tt.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(18,0,TimeSpan.FromMilliseconds(240)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
  }else emojiSheet.Opacity=1;
 }
 void HideEmojiSheet(){
  if(emojiSheet!=null){emojiSheet.Visibility=Visibility.Collapsed;emojiSheet.BeginAnimation(UIElement.OpacityProperty,null);}
  if(emojiButton!=null)emojiButton.Background=Brushes.Transparent;
  if(emojiWrap!=null)emojiWrap.Children.Clear();
 }
 Border BuildLightbox(){
  var grid=new Grid{Background=new SolidColorBrush(Color.FromArgb(214,57,37,60)),Cursor=Cursors.Hand};
  lightboxImage=new Image{Stretch=Stretch.Uniform,SnapsToDevicePixels=true,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  RenderOptions.SetBitmapScalingMode(lightboxImage,BitmapScalingMode.HighQuality);
  var frame=new Border{Child=lightboxImage,Background=C(ChatSurface),CornerRadius=new CornerRadius(16),Padding=new Thickness(7),BorderBrush=C(ChatEdge),BorderThickness=new Thickness(1),Margin=new Thickness(34),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  lightboxImage.MaxWidth=680;lightboxImage.MaxHeight=590;Shadow(frame);
  grid.Children.Add(frame);
  grid.MouseLeftButtonUp+=delegate{HideLightbox();};
  return new Border{Child=grid,Visibility=Visibility.Collapsed};
 }
}
}
