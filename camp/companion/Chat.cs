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
 public string id="",text="",image="";
 public long time;
 public bool mine,pending;
}
public partial class Cat {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a,uint b,bool attach);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 List<ChatLine> chats=new List<ChatLine>();
 string chatRoom="",partnerDraft="",pendingImage="",chatListKey="",chatError="",lastChatSeen="";
 bool chatPaired,chatOnline,chatQuiet,chatFetching,chatSending;
 int chatPending;
 Window chat;
 Image chatHeaderCat,previewThumb,lightboxImage;
 TextBlock chatTitle,chatStatus,chatHint,chatNotice;
 Ellipse chatDot;
 ScrollViewer chatScroll;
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
  int x=(i%EmojiCols)*EmojiCell,y=(i/EmojiCols)*EmojiCell;
  if(y+EmojiCell>emojiAtlas.PixelHeight||x+EmojiCell>emojiAtlas.PixelWidth)return null;
  var crop=new CroppedBitmap(emojiAtlas,new Int32Rect(x,y,EmojiCell,EmojiCell));crop.Freeze();
  emojiSprites[emoji]=crop;return crop;
 }
 static UIElement EmojiGlyph(string emoji,double size){
  var src=EmojiSprite(emoji);
  if(src!=null){
   var img=new Image{Source=src,Width=size,Height=size,Stretch=Stretch.Uniform,SnapsToDevicePixels=true,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
   return img;
  }
  var tb=T(emoji,size*.86,Ink,false,true);tb.FontFamily=new FontFamily("Segoe UI Symbol");tb.HorizontalAlignment=HorizontalAlignment.Center;tb.VerticalAlignment=VerticalAlignment.Center;
  return tb;
 }
 static bool TryEmojiAt(string text,int index,out string found){
  found=null;LoadEmoji();
  if(emojiMap==null||emojiMap.Count==0)return false;
  int max=Math.Min(emojiMaxKey,text.Length-index);
  for(int len=max;len>=1;len--){
   string s=text.Substring(index,len);
   if(emojiMap.ContainsKey(s)&&EmojiSprite(s)!=null){found=s;return true;}
  }
  return false;
 }
 static void AddEmojiRuns(TextBlock tb,string text,double size){
  tb.Inlines.Clear();
  var plain=new StringBuilder();
  Action flush=delegate{if(plain.Length==0)return;tb.Inlines.Add(new Run(plain.ToString()));plain.Length=0;};
  int i=0;
  while(i<text.Length){
   string found;
   if(TryEmojiAt(text,i,out found)){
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
 static readonly string[] emojiNames={"All","Faces","Cats","Hearts","Night","Study","Snacks","Nature","Symbols"};
 static readonly string[][] emojiGroups={
  new[]{"Faces","😭","🥺","🫠","🥲","😌","😔","😴","😪","🥹","🫢","🤭","🫣","😳","😶","🌚","🌝","🙃","😵‍💫","😮‍💨","😤","😢","😓","🥱","🤗","🫂","😋","😗","😙","😚","💀","👻"},
  new[]{"Cats","🐱","😺","😸","😹","😻","😼","😽","🙀","😿","😾","🐈","🐈‍⬛","🐾","🦋","🐝","🐌","🐢","🐦","🦉","🐇","🦊","🐼","🐧","🕊️","🐟","🧶","🪶"},
  new[]{"Hearts","❤️","🩷","🧡","💛","💚","🩵","💙","💜","🖤","🤍","🤎","💔","❣️","💕","💞","💓","💗","💖","💘","💫","✨","⭐","🌟"},
  new[]{"Night","🌙","🌛","🌕","🌖","🌗","🌘","🌑","☁️","🌧️","⛈️","🌈","☀️","❄️","🌊","🫧","💤","🕯️","🌌","🪐","🌠","🌃"},
  new[]{"Study","📚","📖","📝","✏️","🖊️","📎","📌","🗂️","💻","🖥️","🎧","🎵","🎶","🪄","🕰️","⏳","🪞","🛏️","🪟","🧸","🎀","🪴"},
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
   <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#EAF4EE'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Background' Value='#D5EADF'/></Trigger>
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
  return new Window{Width=w,Height=h,Title="Miso • Partner chat",AllowsTransparency=true,WindowStyle=WindowStyle.None,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=top,FontFamily=new FontFamily("Segoe UI"),UseLayoutRounding=true,SnapsToDevicePixels=true,WindowStartupLocation=WindowStartupLocation.Manual};
 }
 bool ChatVisible{get{return chat!=null&&chat.IsVisible;}}
 void EnsureChat(){
  if(chat!=null)return;
  var wa=SystemParameters.WorkArea;
  double w=Math.Min(844,wa.Width-10), h=Math.Min(882,wa.Height-10);
  chat=GlassChat(w,h,true);
  chat.Left=wa.Left+(wa.Width-w)/2;chat.Top=wa.Top+(wa.Height-h)/2;
  var scroll=ChatScrollBar();if(scroll!=null)chat.Resources.Add(typeof(ScrollBar),scroll);
  chat.Content=BuildChatRoot();
  chat.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs ev){if(!exiting){ev.Cancel=true;HideChat();}};
  chat.PreviewKeyDown+=delegate(object o,KeyEventArgs ev){
   if(ev.Key!=Key.Escape)return;
   if(lightbox!=null&&lightbox.Visibility==Visibility.Visible){HideLightbox();ev.Handled=true;}
   else if(emojiSheet!=null&&emojiSheet.Visibility==Visibility.Visible){HideEmojiSheet();ev.Handled=true;}
   else{HideChat();ev.Handled=true;}
  };
 }
 void FocusChatWindow(){
  try{
   if(chat==null)return;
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
  HideLightbox();HideEmojiSheet();
  UpdateChatChrome();RebuildChat(true);
  chat.Show();chat.Topmost=true;
  FocusChatWindow();
  if(Application.Current!=null)Application.Current.Dispatcher.BeginInvoke(new Action(FocusChatWindow),DispatcherPriority.Input);
  PollChat();
 }
 void HideChat(){
  HideLightbox();HideEmojiSheet();
  if(chat!=null)chat.Hide();
 }
 void ShowLightbox(ImageSource img){
  if(lightbox==null)return;
  lightboxImage.Source=img;lightbox.Visibility=Visibility.Visible;lightbox.Opacity=0;
  if(SystemParameters.ClientAreaAnimation)lightbox.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
  else lightbox.Opacity=1;
 }
 void HideLightbox(){if(lightbox!=null){lightbox.Visibility=Visibility.Collapsed;if(lightboxImage!=null)lightboxImage.Source=null;}}
 UIElement BuildChatRoot(){
  messages=new StackPanel{Margin=new Thickness(6,4,12,10)};
  chatScroll=Scroll(messages);chatScroll.Margin=new Thickness(12,4,4,2);
  var header=new Border{Height=86,CornerRadius=new CornerRadius(22,22,0,0),ClipToBounds=true,Background=new ImageBrush(Art("sunset")){Stretch=Stretch.UniformToFill}};
  var shade=new Border{Background=new LinearGradientBrush(Color.FromArgb(246,57,37,60),Color.FromArgb(44,57,37,60),new Point(0,.5),new Point(1,.5))};
  header.Child=shade;
  var headGrid=new Grid{Margin=new Thickness(16,9,12,9)};
  headGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  headGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
  headGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  chatHeaderCat=Pic(Frame(a.coat,4,0),68,54);chatHeaderCat.Margin=new Thickness(0,0,12,0);chatHeaderCat.VerticalAlignment=VerticalAlignment.Center;
  Grid.SetColumn(chatHeaderCat,0);headGrid.Children.Add(chatHeaderCat);
  chatTitle=T(a.name,21,White,true);
  var tag=T("PRIVATE",9,"#FFEABF",true);var tagBox=Box(tag,"#26FFF9EE",0,8,"#26FFF9EE");tagBox.Padding=new Thickness(7,3,7,3);tagBox.Margin=new Thickness(9,2,0,0);tagBox.VerticalAlignment=VerticalAlignment.Center;
  var nameRow=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  nameRow.Children.Add(chatTitle);nameRow.Children.Add(tagBox);
  chatDot=new Ellipse{Width=7,Height=7,Fill=C(Gold),Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
  chatStatus=T("Connecting…",12,"#FFEABF");
  var statusRow=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  statusRow.Children.Add(chatDot);statusRow.Children.Add(chatStatus);
  var titleStack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  titleStack.Children.Add(nameRow);titleStack.Children.Add(Gap(2));titleStack.Children.Add(statusRow);
  Grid.SetColumn(titleStack,1);headGrid.Children.Add(titleStack);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  var hideBtn=Btn("—",HideChat,Paper,Ink,32,16);hideBtn.Width=36;hideBtn.ToolTip="Hide chat";
  actions.Children.Add(hideBtn);
  Grid.SetColumn(actions,2);headGrid.Children.Add(actions);
  shade.Child=headGrid;
  header.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs ev){
   if(ev.ChangedButton==MouseButton.Left&&ev.ButtonState==MouseButtonState.Pressed&&!InsideControl(ev.OriginalSource)){
    try{if(chat!=null)chat.DragMove();}catch{}
   }
  };
  var body=new Grid{ClipToBounds=true};
  body.Children.Add(chatScroll);
  emojiSheet=BuildEmojiSheet();
  body.Children.Add(emojiSheet);
  lightbox=BuildLightbox();
  body.Children.Add(lightbox);
  var composer=new StackPanel{Margin=new Thickness(14,8,14,14)};
  chatNotice=T("",12,Red,true,true);chatNotice.Visibility=Visibility.Collapsed;composer.Children.Add(chatNotice);
  quickRow=new StackPanel{Margin=new Thickness(0,4,0,8)};
  chatMeowBtn=Btn("Send meow",ChatSendMeow,Gold,Ink,32,12);
  var heart=Btn(EmojiGlyph("❤️",20),()=>SendReaction("❤️"),Blush,Ink,32,12);
  var moon=Btn(EmojiGlyph("🌙",20),()=>SendReaction("🌙"),Light,Ink,32,12);
  var paw=Btn(EmojiGlyph("🐾",20),()=>SendReaction("🐾"),Mint,Ink,32,12);
  System.Windows.Automation.AutomationProperties.SetName(heart,"Send ❤️");
  System.Windows.Automation.AutomationProperties.SetName(moon,"Send 🌙");
  System.Windows.Automation.AutomationProperties.SetName(paw,"Send 🐾");
  quickButtons.Add(chatMeowBtn);quickButtons.Add(heart);quickButtons.Add(moon);quickButtons.Add(paw);
  quickRow.Children.Add(Row(chatMeowBtn,heart,moon,paw));
  composer.Children.Add(quickRow);
  previewHost=new Border{Visibility=Visibility.Collapsed,Margin=new Thickness(0,0,0,7),CornerRadius=new CornerRadius(12),Background=C(Light),BorderBrush=C(Line),BorderThickness=new Thickness(1),Padding=new Thickness(7)};
  var prevGrid=new Grid();
  prevGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  prevGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
  prevGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  previewThumb=new Image{Width=46,Height=46,Stretch=Stretch.UniformToFill,SnapsToDevicePixels=true};
  RenderOptions.SetBitmapScalingMode(previewThumb,BitmapScalingMode.HighQuality);
  var thumbBorder=new Border{Child=previewThumb,Width=46,Height=46,CornerRadius=new CornerRadius(8),ClipToBounds=true,BorderBrush=C(Line),BorderThickness=new Thickness(1),Background=C(White)};
  Grid.SetColumn(thumbBorder,0);prevGrid.Children.Add(thumbBorder);
  var prevText=T("Image attached",13,Ink,true);prevText.Margin=new Thickness(10,0,8,0);Grid.SetColumn(prevText,1);prevGrid.Children.Add(prevText);
  var drop=new Button{Content=ChatIcon("M4,4 L14,14 M14,4 L4,14",14,Muted,1.5),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=34,Height=34,ToolTip="Remove image",Cursor=Cursors.Hand};
  drop.Click+=delegate{pendingImage="";UpdatePreview();UpdateChatControls();};
  Grid.SetColumn(drop,2);prevGrid.Children.Add(drop);
  previewHost.Child=prevGrid;composer.Children.Add(previewHost);
  inputBorder=new Border{Background=C(White),BorderBrush=C(Line),BorderThickness=new Thickness(1.4),CornerRadius=new CornerRadius(18),Padding=new Thickness(5)};
  var inputGrid=new Grid();
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
  inputGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  var attach=new Button{Content=ChatIcon("M2.5,3.5 H15.5 V14.5 H2.5 Z M2.5,11.5 L6.8,7.6 L10.5,10.6 L13.3,8.3 L15.5,10.3 M11.4,6.6 A1.1,1.1 0 1 1 11.41,6.6",19,Ink,1.5),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=38,Height=38,ToolTip="Send an image",Cursor=Cursors.Hand};
  System.Windows.Automation.AutomationProperties.SetName(attach,"Attach image");
  attach.Click+=delegate{AttachImage();};
  Grid.SetColumn(attach,0);inputGrid.Children.Add(attach);
  emojiButton=new Button{Content=ChatIcon("M9,1.2 A7.8,7.8 0 1 1 8.99,1.2 M5.9,7.2 v.5 M12.1,7.2 v.5 M5.7,10.8 Q9,14 12.3,10.8",19,Ink,1.5),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=38,Height=38,ToolTip="Emoji",Cursor=Cursors.Hand};
  System.Windows.Automation.AutomationProperties.SetName(emojiButton,"Emoji");
  emojiButton.Click+=delegate{ToggleEmojiSheet();};
  Grid.SetColumn(emojiButton,1);inputGrid.Children.Add(emojiButton);
  var textHost=new Grid{Margin=new Thickness(2,0,4,0)};
  chatHint=T("Message your partner…",14,Muted);chatHint.Margin=new Thickness(8,0,0,0);chatHint.VerticalAlignment=VerticalAlignment.Center;chatHint.IsHitTestVisible=false;
  question=new TextBox{Text=partnerDraft,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinLines=1,MaxLines=4,MaxHeight=98,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=C(Ink),FontSize=14.5,Padding=new Thickness(7,8,7,8),VerticalContentAlignment=VerticalAlignment.Center,CaretBrush=C(Ink)};
  question.ToolTip="Enter sends • Shift + Enter adds a line";
  System.Windows.Automation.AutomationProperties.SetName(question,"Message your partner");
  question.TextChanged+=delegate{partnerDraft=question.Text;if(chatHint!=null)chatHint.Visibility=question.Text.Length==0?Visibility.Visible:Visibility.Collapsed;UpdateChatControls();};
  question.GotFocus+=delegate{if(inputBorder!=null){inputBorder.BorderBrush=C(Ink);inputBorder.BorderThickness=new Thickness(1.6);}};
  question.LostFocus+=delegate{if(inputBorder!=null){inputBorder.BorderBrush=C(Line);inputBorder.BorderThickness=new Thickness(1.4);}};
  question.PreviewKeyDown+=delegate(object obj,KeyEventArgs ev){if(ev.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.None){ev.Handled=true;SendPartner();}};
  textHost.Children.Add(question);textHost.Children.Add(chatHint);
  Grid.SetColumn(textHost,2);inputGrid.Children.Add(textHost);
  var sendContent=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  var arrow=ChatIcon("M2,9 H14.5 M9.5,4 L14.5,9 L9.5,14",15,White,1.7);arrow.Margin=new Thickness(0,0,6,0);
  sendContent.Children.Add(arrow);sendContent.Children.Add(T("Send",13,White,true));
  sendButton=Btn(sendContent,SendPartner,Ink,White,38,13);sendButton.Width=78;sendButton.Margin=new Thickness(6,0,0,0);sendButton.ToolTip="Send (Enter)";
  System.Windows.Automation.AutomationProperties.SetName(sendButton,"Send");
  Grid.SetColumn(sendButton,3);inputGrid.Children.Add(sendButton);
  inputBorder.Child=inputGrid;composer.Children.Add(inputBorder);
  var root=new Grid();
  root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
  root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  Grid.SetRow(header,0);root.Children.Add(header);
  Grid.SetRow(body,1);root.Children.Add(body);
  Grid.SetRow(composer,2);root.Children.Add(composer);
  var card=Box(root,Paper,0,24,Ink);card.BorderThickness=new Thickness(2);card.Margin=new Thickness(10);Shadow(card);
  return card;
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
  var box=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(30,12,30,12)};
  var face=Pic(Frame(a.coat,4,frame),92,73);face.HorizontalAlignment=HorizontalAlignment.Center;
  box.Children.Add(face);box.Children.Add(Gap(5));
  box.Children.Add(T("A quiet room for two.",20,Ink,true,true));
  box.Children.Add(Gap(4));
  var line=T("Only you and your partner can read this chat.",13,Muted,false,true);line.MaxWidth=430;
  box.Children.Add(line);
  return box;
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
    var bmp=DecodeImage(m.image);
    var img=new Image{Source=bmp,MaxWidth=286,MaxHeight=286,Stretch=Stretch.Uniform,SnapsToDevicePixels=true,HorizontalAlignment=HorizontalAlignment.Left,Cursor=Cursors.Hand,ToolTip="Click to enlarge"};
    RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
    img.MouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs ev){ev.Handled=true;ShowLightbox(bmp);};
    var frame=new Border{Child=img,CornerRadius=new CornerRadius(10),ClipToBounds=true,BorderBrush=C(Line),BorderThickness=new Thickness(1),Background=C(White)};
    stack.Children.Add(frame);
   }catch{}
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
    var fb=T(m.text.Substring(i,step),30,Ink,false,true);fb.FontFamily=new FontFamily("Segoe UI Symbol");fb.Margin=new Thickness(1);
    wrap.Children.Add(fb);i+=step;
   }
   if(any)return wrap;
   var big=T(m.text,37,Ink);big.FontFamily=new FontFamily("Segoe UI Symbol");big.TextWrapping=TextWrapping.Wrap;big.Margin=new Thickness(2,1,2,1);
   return big;
  }
  if(caption){
   var text=T(m.text,14.5,Ink);text.TextWrapping=TextWrapping.Wrap;text.LineHeight=21;text.MaxWidth=500;
   text.Margin=new Thickness(0,stack.Children.Count>0?7:0,0,0);
   AddEmojiRuns(text,m.text,17.5);
   stack.Children.Add(text);
  }
  if(stack.Children.Count==0)stack.Children.Add(T(m.text,14,Ink));
  string bg=mine?Mint:White;
  var bubble=Box(stack,bg,11,16,mine?Mint:Line);
  bubble.CornerRadius=mine?new CornerRadius(16,16,4,16):new CornerRadius(16,16,16,4);
  bubble.MaxWidth=560;
  return bubble;
 }
 void AddChatBubble(ChatLine m){
  bool mine=m.mine;
  UIElement content=BubbleContent(m,mine);
  if(mine){
   var wrap=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(70,4,0,2)};
   var body=content as FrameworkElement;if(body!=null)body.HorizontalAlignment=HorizontalAlignment.Right;
   wrap.Children.Add(content);
   var meta=T(m.pending?"Sending…":StampTime(m.time),10,Muted,true,true);meta.HorizontalAlignment=HorizontalAlignment.Right;meta.Margin=new Thickness(0,3,4,0);
   wrap.Children.Add(meta);messages.Children.Add(wrap);
  }else{
   var row=new Grid{Margin=new Thickness(0,4,58,2)};
   row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
   row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
   var avatar=Pic(Frame((a.coat+2)%5,4,frame),32,25);avatar.VerticalAlignment=VerticalAlignment.Top;avatar.Margin=new Thickness(0,2,7,0);
   Grid.SetColumn(avatar,0);row.Children.Add(avatar);
   var col=new StackPanel{HorizontalAlignment=HorizontalAlignment.Left};
   var body=content as FrameworkElement;if(body!=null)body.HorizontalAlignment=HorizontalAlignment.Left;
   col.Children.Add(content);
   var meta=T(StampTime(m.time),10,Muted);meta.Margin=new Thickness(2,3,0,0);col.Children.Add(meta);
   Grid.SetColumn(col,1);row.Children.Add(col);messages.Children.Add(row);
  }
 }
 void RebuildChat(bool toEnd){
  if(messages==null)return;
  messages.Children.Clear();
  messages.Children.Add(ChatIntro());
  foreach(var m in chats)AddChatBubble(m);
  if(chats.Count==0){
   var empty=T("Say hello to your partner ✨",13,Muted,false,true);empty.HorizontalAlignment=HorizontalAlignment.Center;empty.Margin=new Thickness(0,10,0,0);messages.Children.Add(empty);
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
  bool ready=chatPaired&&chatRoom!=""&&String.IsNullOrEmpty(chatError);
  if(sendButton!=null)sendButton.IsEnabled=!chatSending&&ready&&(partnerDraft.Trim()!=""||pendingImage!="");
  foreach(var b in quickButtons)if(b!=null&&b!=chatMeowBtn)b.IsEnabled=!chatSending&&ready;
  if(previewHost!=null)previewHost.Visibility=pendingImage!=""?Visibility.Visible:Visibility.Collapsed;
  RefreshChatStatus();
 }
 void RefreshChatStatus(){
  if(chatStatus!=null){
   string state=!String.IsNullOrEmpty(chatError)?chatError:!chatPaired?"Pair once in Minehealth → Room":!chatOnline?(chatPending>0?"Offline · "+chatPending+" waiting":"Offline · reconnecting"):chatQuiet?"Connected · quiet focus":"Connected with your partner";
   chatStatus.Text=state;
   if(chatDot!=null)chatDot.Fill=C(chatPaired&&chatOnline&&String.IsNullOrEmpty(chatError)?Mint:Gold);
  }
  if(chatTitle!=null)chatTitle.Text=a.name;
  if(chatHeaderCat!=null)chatHeaderCat.Source=Frame(a.coat,Pose(),frame);
  if(chatNotice!=null&&e.time>chatNoticeTo&&chatNotice.Visibility==Visibility.Visible)chatNotice.Visibility=Visibility.Collapsed;
  UpdateChatMeow();
 }
 void UpdateChatChrome(){
  if(chat==null&&messages==null)return;
  UpdatePreview();UpdateChatControls();
 }
 void UpdatePreview(){
  if(previewHost==null)return;
  if(pendingImage==""){
   previewHost.Visibility=Visibility.Collapsed;if(previewThumb!=null)previewThumb.Source=null;return;
  }
  try{previewThumb.Source=DecodeImage(pendingImage);previewHost.Visibility=Visibility.Visible;}catch{pendingImage="";previewHost.Visibility=Visibility.Collapsed;}
 }
 void ChatTell(string s){
  if(chatNotice!=null){chatNotice.Text=s;chatNotice.Visibility=Visibility.Visible;chatNoticeTo=Engine.Now()+5200;}
  else Tell(s);
 }
 static BitmapImage DecodeImage(string dataUrl){
  string b64=dataUrl??"";int comma=b64.IndexOf(',');if(comma>=0)b64=b64.Substring(comma+1);
  var bytes=Convert.FromBase64String(b64);
  var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=new MemoryStream(bytes);img.EndInit();img.Freeze();
  return img;
 }
 void AttachImage(){
  var dia=new OpenFileDialog{Filter="Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*",Title="Send an image"};
  if(chat!=null&&dia.ShowDialog(chat)!=true)return;
  try{
   var info=new FileInfo(dia.FileName);
   if(!info.Exists||info.Length>25*1024*1024)throw new Exception();
   byte[] raw=File.ReadAllBytes(dia.FileName);
   var dec=BitmapDecoder.Create(new MemoryStream(raw),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   var frame=dec.Frames[0];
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
  if(forestTest||exiting||chatFetching)return;
  chatFetching=true;
  try{
   var box=await MailCall("chat-list","","","");
   if(exiting)return;
   ApplyChat(box);
  }catch{}finally{chatFetching=false;}
 }
 void ApplyChat(Mailbox box){
  chatError=box.error??"";
  chatPaired=box.paired;chatOnline=box.online;chatQuiet=box.quiet;chatPending=box.pending;
  if(!String.IsNullOrEmpty(box.room)&&box.room!=chatRoom){chatRoom=box.room;chatListKey="";}
  if(box.meowAt>a.meowAt){a.meowAt=box.meowAt;Save();}
  if(box.chats!=null){
   var list=box.chats.ToList();
   string key=String.Join("|",list.Select(m=>m.id+(m.pending?"*":"")));
   if(key!=chatListKey){chatListKey=key;chats=list;if(ChatVisible)RebuildChat(true);}
  }
  if(ChatVisible&&!String.IsNullOrEmpty(box.latest)&&box.latest!=lastChatSeen){
   lastChatSeen=box.latest;
   if(chat!=null&&chat.IsActive){var ignore=MailCall("seen",box.latest);}
  }
  if(ChatVisible)UpdateChatChrome();
 }
 async Task<bool> SendChatValue(string text,string image){
  if(chatSending)return false;
  if(!chatPaired||chatRoom==""||!String.IsNullOrEmpty(chatError)){
   ChatTell(!String.IsNullOrEmpty(chatError)?chatError:!chatPaired?"Pair once in Minehealth → Room.":"Waiting for the room. Try again in a moment.");return false;
  }
  text=(text??"").Trim();image=image??"";
  if(text==""&&image=="")return false;
  if(text.Length>2000){ChatTell("Keep messages under 2000 characters.");return false;}
  chatSending=true;UpdateChatControls();
  var result=await MailCall("chat",text,image,chatRoom);
  chatSending=false;
  if(result.accepted){
   var box=await MailCall("chat-list","","","");
   if(!exiting)ApplyChat(box);
   UpdateChatControls();
   return true;
  }
  ChatTell(result.error!=""?result.error:"Couldn’t send. Check your room and try again.");
  UpdateChatControls();return false;
 }
 async void SendPartner(){
  if(chatSending)return;
  string raw=question==null?partnerDraft:question.Text;string text=raw.Trim(),img=pendingImage;
  if(text==""&&img=="")return;
  if(await SendChatValue(text,img)){
   if(question!=null&&question.Text.Trim()==text)question.Clear();
   pendingImage="";UpdatePreview();
   if(question!=null&&ChatVisible)question.Focus();
  }
 }
 async void SendReaction(string emoji){await SendChatValue(emoji,"");}
 async void ChatSendMeow(){
  if(chatSending||MeowLeft()>0||!chatPaired||chatRoom==""||!String.IsNullOrEmpty(chatError))return;
  chatSending=true;UpdateChatControls();
  var result=await MailCall("emote","meow","",chatRoom);
  chatSending=false;
  if(result.meowAt>a.meowAt){a.meowAt=result.meowAt;Save();}
  if(result.accepted){
   long at=Math.Max(Engine.Now(),result.meowAt);a.meowAt=at;Save();
   Play(4);PlayMeowSound("sent-"+at);ChatTell("Meow sent to your partner.");
  }else ChatTell(result.error!=""?result.error:"Couldn’t send a meow.");
  UpdateChatControls();
 }
 void UpdateChatMeow(){
  if(chatMeowBtn==null)return;
  long left=MeowLeft();bool ready=left<=0;
  chatMeowBtn.IsEnabled=chatPaired&&chatRoom!=""&&!chatSending&&String.IsNullOrEmpty(chatError)&&ready;
  chatMeowBtn.Content=ready?"Send meow":"Meow "+Engine.Stamp(left);
 }
 // emoji board
 Border BuildEmojiSheet(){
  var sheet=new Border{Visibility=Visibility.Collapsed,Margin=new Thickness(14,10,14,10),CornerRadius=new CornerRadius(20),Background=C(White),BorderBrush=C(Line),BorderThickness=new Thickness(1.4),Cursor=Cursors.Arrow};
  Shadow(sheet);
  var dock=new DockPanel{Margin=new Thickness(16,12,16,12)};
  var head=new DockPanel{};
  var title=T("Emoji",16,Ink,true);
  var close=Btn("×",HideEmojiSheet,Light,Ink,28,15);close.Width=32;close.ToolTip="Close emoji";
  DockPanel.SetDock(close,Dock.Right);head.Children.Add(close);head.Children.Add(title);
  DockPanel.SetDock(head,Dock.Top);dock.Children.Add(head);
  emojiChips=new WrapPanel{Margin=new Thickness(0,9,0,8)};
  DockPanel.SetDock(emojiChips,Dock.Top);dock.Children.Add(emojiChips);
  emojiWrap=new WrapPanel{};
  var scroll=Scroll(emojiWrap);dock.Children.Add(scroll);
  sheet.Child=dock;
  DrawEmojiBoard();
  return sheet;
 }
 void DrawEmojiBoard(){
  if(emojiChips==null||emojiWrap==null)return;
  emojiChips.Children.Clear();
  foreach(var name in emojiNames){
   bool on=name==emojiCategory;
   var chip=Btn(name,()=>{emojiCategory=name;DrawEmojiBoard();},on?Ink:Light,on?White:Muted,27,11);
   chip.Margin=new Thickness(0,0,6,6);chip.MinWidth=0;chip.Padding=new Thickness(10,3,10,3);
   emojiChips.Children.Add(chip);
  }
  emojiWrap.Children.Clear();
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
   var tile=new Button{Content=EmojiGlyph(glyph,36),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Template=SoftHover,Width=54,Height=54,Cursor=Cursors.Hand,Focusable=false,Padding=new Thickness(0)};
   System.Windows.Automation.AutomationProperties.SetName(tile,glyph);
   tile.Click+=delegate{InsertEmoji(glyph);};
   emojiWrap.Children.Add(tile);
  }
 }
 void InsertEmoji(string emoji){
  if(question==null)return;
  int at=question.SelectionLength>0?question.SelectionStart:question.CaretIndex;
  string text=question.Text;
  question.Text=text.Insert(at,emoji);
  question.CaretIndex=at+emoji.Length;
  question.Focus();
 }
 void ToggleEmojiSheet(){if(emojiSheet!=null&&emojiSheet.Visibility==Visibility.Visible)HideEmojiSheet();else ShowEmojiSheet();}
 void ShowEmojiSheet(){
  if(emojiSheet==null)return;
  DrawEmojiBoard();
  emojiSheet.Visibility=Visibility.Visible;
  if(emojiButton!=null)emojiButton.Background=C(Mint);
  if(SystemParameters.ClientAreaAnimation){
   emojiSheet.Opacity=0;var tt=new TranslateTransform(0,18);emojiSheet.RenderTransform=tt;
   emojiSheet.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(210)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
   tt.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(18,0,TimeSpan.FromMilliseconds(240)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
  }else emojiSheet.Opacity=1;
 }
 void HideEmojiSheet(){
  if(emojiSheet!=null){emojiSheet.Visibility=Visibility.Collapsed;emojiSheet.BeginAnimation(UIElement.OpacityProperty,null);}
  if(emojiButton!=null)emojiButton.Background=Brushes.Transparent;
 }
 Border BuildLightbox(){
  var grid=new Grid{Visibility=Visibility.Collapsed,Background=new SolidColorBrush(Color.FromArgb(214,57,37,60)),Cursor=Cursors.Hand};
  lightboxImage=new Image{Stretch=Stretch.Uniform,SnapsToDevicePixels=true,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  RenderOptions.SetBitmapScalingMode(lightboxImage,BitmapScalingMode.HighQuality);
  var frame=new Border{Child=lightboxImage,Background=C(White),CornerRadius=new CornerRadius(16),Padding=new Thickness(7),BorderBrush=C(Line),BorderThickness=new Thickness(1),Margin=new Thickness(34),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  lightboxImage.MaxWidth=680;lightboxImage.MaxHeight=590;Shadow(frame);
  grid.Children.Add(frame);
  grid.MouseLeftButtonUp+=delegate{HideLightbox();};
  return new Border{Child=grid,Visibility=Visibility.Collapsed};
 }
}
}
