using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.IO;
using System.Net;
using System.Linq;
using System.Collections.Generic;
namespace Miso {
public partial class Cat {
 static void Require(bool condition,string hint){if(!condition)throw new Exception(hint);}
 static void Draw(UIElement view,int w,int h,string name){
  var size=new Size(w,h);view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
  var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);b.Render(view);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(b));
  using(var stream=File.Create("qa/"+name+".png"))encoder.Save(stream);
 }
 static void CheckSignIn(){
  string dir=Path.Combine(Path.GetTempPath(),"camp startup "+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try{
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   foreach(bool pet in new[]{true,false}){
    var entry=new CampForest.SignIn(pet,dir);
    entry.Refresh();
    Require(!entry.Enabled,"no automatic opt-in");
    string legacy=Path.Combine(dir,pet?"Miso.exe":"Minehealth-Boss-Trail.exe");
    string current=Path.Combine(dir,pet?"miso-30730.exe":"windows-30730.exe");
    File.WriteAllText(legacy,"fixture");File.WriteAllText(current,"fixture");
    Require(entry.Set(true,legacy),"first sign-in shortcut");
    File.Delete(legacy);
    Require(entry.Set(true,current)&&entry.Set(true,current),"migrate stale shortcut and repeat");
    dynamic saved=shell.CreateShortcut(entry.Link);
    Require((string)saved.TargetPath==current&&(string)saved.Arguments==(pet?"--signin":""),"correct target and launch mode");
    Require(entry.Set(false,null)&&!entry.Enabled,"disable sign-in");
    entry.Refresh();Require(!entry.Enabled,"respect disabled sign-in");
    saved.TargetPath=Path.Combine(dir,"Other.exe");saved.Save();
    Require(!entry.Set(true,current)&&!entry.Set(false,null)&&entry.Enabled,"leave unrelated shortcuts alone");
   }
  }finally{Directory.Delete(dir,true);}
 }
 static void CheckChatRecovery(){
  int calls=0;
  Func<int> drop=delegate{if(++calls==1)throw new WebException("dropped",WebExceptionStatus.ReceiveFailure);return calls;};
  Require(Agent.Attempt(true,drop)==2,"retry interrupted read");
  calls=0;
  try{Agent.Attempt(false,drop);throw new Exception("replayed chat");}
  catch(WebException ex){Require(calls==1&&Agent.Transport(ex.Status).Contains("dropped"),"interrupted completion");}
  calls=0;
  try{Agent.Attempt<int>(false,delegate{calls++;throw new WebException("offline",WebExceptionStatus.ConnectFailure);});}
  catch(WebException){Require(calls==2,"bounded connect retry");}
  calls=0;
  try{Agent.Attempt<int>(true,delegate{calls++;throw new WebException("denied",WebExceptionStatus.ProtocolError);});}
  catch(WebException){Require(calls==1,"do not retry rejected request");}

  var c=new Cat(true);
  var user=new Message("user","I’m stuck. One hint, please.");
  c.aiShown.Add(user);
  var offline=new Answer{Error=Agent.Transport(WebExceptionStatus.ConnectionClosed)};
  c.AiCompleteChat(user,offline,"Try the first step.",false);
  var chat=c.Page(1);Draw(chat,432,708,"offline");
  Require(c.aiRetryQuestion==user.content&&c.aiHistory.Count==0,"keep retry local");
  c.aiQuestion.Text="Keep this draft";
  c.AiCompleteChat(user,offline,"Still offline.",true);
  Require(c.aiShown.Count==3&&c.aiHistory.Count==0&&c.aiDraft=="Keep this draft","failed retry");
  c.AiCompleteChat(user,new Answer{Text="Hint"},"",true);
  Require(c.aiRetryQuestion==""&&c.aiShown.Count==2&&c.aiHistory.Count==2&&c.aiHistory.Last().content=="Hint"&&c.aiShown.First()==user,"recovered once");

  var matcher=new SecretMatcher();
  Require(!SecretMatcher.Code.Substring(0,7).Any(matcher.Feed),"secret partial");
  matcher.Reset();
  Require(!SecretMatcher.Code.Insert(4," ").Any(matcher.Feed),"secret gap");
  Require(!SecretMatcher.Code.Insert(4,"x").Any(matcher.Feed),"secret typo");
  Require(("xx"+SecretMatcher.Code).LastOrDefault(matcher.Feed)==SecretMatcher.Code.Last(),"secret code");
  string testCode="aaab1234";
  var custom=new SecretMatcher(SecretMatcher.Load(SecretMatcher.Protect(testCode)));
  Require(!SecretMatcher.Code.Any(custom.Feed)&&("a"+testCode).Any(custom.Feed),"custom shortcut");
  Require(SecretMatcher.Load("invalid")==""&&!SecretMatcher.Valid("a b")&&!SecretMatcher.Valid("1234567"),"fail closed");
  var dispatcher=System.Windows.Threading.Dispatcher.CurrentDispatcher;
  Action drain=()=>dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background,new Action(delegate{}));
  bool shown=false;
  using(var hook=new SecretHook(dispatcher,()=>shown=true,()=>shown,()=>shown=false,testCode)){
   uint time=0;
   Action<string,int> type=(keys,window)=>{
    foreach(char ch in keys)hook.HandleKey(Char.ToUpperInvariant(ch),++time,(IntPtr)window,false);
   };
   hook.EntryFocused=true;type(testCode,1);drain();
   Require(!shown,"quick access waits for explicit submit");
   hook.EntryFocused=false;
   System.Threading.Tasks.Task.Run(()=>type(testCode,1)).Wait();
   Require(!shown,"shortcut dispatch does not block input on UI");
   drain();Require(shown,"shortcut reaches UI after busy period");shown=false;
   type("aaab",1);type("1234",2);drain();Require(!shown,"switch resets shortcut");
   type("aaab",1);time+=4000;type("1234",1);drain();Require(!shown,"timeout resets shortcut");
   type(testCode,1);hook.HandleKey(0xDE,++time,(IntPtr)1,false);drain();Require(!shown,"close beats pending open");
   type(testCode,1);drain();Require(shown,"complete shortcut opens");
   Require(hook.HandleKey(0xDE,++time,(IntPtr)2,false),"global close consumed");
   drain();Require(!shown&&!hook.HandleKey(0xDE,++time,(IntPtr)2,false),"ordinary apostrophe restored");
  }
  Require(EmojiOnly("✨🌙")&&EmojiOnly("🐱🐾")&&!EmojiOnly("hi 😊")&&!EmojiOnly("hello")&&!EmojiOnly("   "),"emoji-only detection");
  foreach(var name in new[]{"meow1","meow2"}){
   var wav=Store.Bytes(name);
   Require(wav.Length>40000&&wav[0]=='R'&&wav[1]=='I'&&wav[8]=='W'&&wav[9]=='A',"meow sound");
  }
  Draw(MoonForTest(),66,54,"moon");
  var parsedChat=Store.Json().Deserialize<Mailbox>("{\"paired\":true,\"online\":true,\"room\":\"fixture\",\"latest\":\"x\",\"chats\":[{\"id\":\"x\",\"mine\":false,\"text\":\"Hi 🌙\",\"image\":\"\",\"time\":1234,\"pending\":false}]}");
  Require(parsedChat.chats!=null&&parsedChat.chats.Length==1&&parsedChat.chats[0].text=="Hi 🌙"&&!parsedChat.chats[0].mine,"chat json");
  var pchat=new Cat(true);
  const string linkText="Read (https://example.org/wiki/One_(two)), www.example.net! javascript:alert(1) https://me@example.org";
  var links=ChatLinks(linkText).ToArray();
  Require(links.Select(x=>x.label).SequenceEqual(new[]{"https://example.org/wiki/One_(two)","www.example.net"}),"clickable web links and punctuation");
  Require(ExpandChatText("https://example.org/:sob:/:mh_PepeClap:?q=1 :sob:")=="https://example.org/:sob:/:mh_PepeClap:?q=1 😭","link addresses keep their literal characters");
  var linkBubble=(StackPanel)((Border)pchat.BubbleContent(new ChatLine{text=linkText,linkPreview=new LinkPreview{title="Reading list"}},false)).Child;
  var inline=((TextBlock)linkBubble.Children[0]).Inlines.OfType<System.Windows.Documents.Hyperlink>().ToArray();
  Require(inline.Length==2&&(string)inline[0].ToolTip==links[0].uri.AbsoluteUri,"native link anchors");
  var linkCard=(Button)linkBubble.Children[1];
  Require(System.Windows.Automation.AutomationProperties.GetName(linkCard)=="Open website example.org"&&
   ((TextBlock)((StackPanel)linkCard.Content).Children[1]).Text=="Reading list","native website preview card");
  pchat.chatPaired=true;pchat.chatOnline=true;pchat.chatRoom="fixture";
  pchat.chats.Add(new ChatLine{id="a",mine=true,text="One more chapter? 📚",time=Engine.Now()-60000});
  pchat.chats.Add(new ChatLine{id="b",replyTo="a",mine=false,text="Yep, then a break 🌙",time=Engine.Now()-50000});
  pchat.chats.Add(new ChatLine{id="c",mine=false,text="🐱🐾🌙✨",time=Engine.Now()-40000});
  pchat.chats.Add(new ChatLine{id="d",mine=true,text="Found my study spot ✨",image="data:image/png;base64,"+Convert.ToBase64String(Store.Bytes("room")),time=Engine.Now()-30000});
  pchat.chats[1].mineReaction="✨";pchat.chats[1].otherReaction="🐾";
  pchat.chats.Add(new ChatLine{id="e",system=true,text="Moonrise opened on the other PC",time=Engine.Now()});
  pchat.partnerDraft="Hey 😭😭😭";
  var view=pchat.BuildChatRoot();pchat.RebuildChat(false);Draw(view,658,786,"chat");
  pchat.PaintDraftEmoji();
  Require(pchat.draftEmoji.Children.Count==3,"color emoji in composer");
  Draw(view,658,786,"chat");
  pchat.emojiCategory="Cats";pchat.DrawEmojiBoard();pchat.emojiSheet.Visibility=Visibility.Visible;Draw(view,658,786,"chat-emoji");
  Require(pchat.chats[3].image.StartsWith("data:image/png"),"image message");
  Require(ExpandAliases("hi :sob: :CATJAM: :unused:")=="hi 😭 🐱‍🎵 :unused:","emoji aliases");
  Require(emojiMap.Count>=426&&aliases.Values.All(glyph=>EmojiSprite(glyph)!=null),"color atlas and cats");
  CheckPacks(pchat,view);
  var loopData=LoopData(0);
  var clip=new GifClip(loopData);
  Require(clip.animation.KeyFrames.Count==12&&clip.poster.PixelWidth==76,"animated cat frames");
  pchat.emojiCategory="GIFs";pchat.DrawEmojiBoard();Draw(view,658,786,"chat-gifs");
  pchat.PickGif(loopData);
  Require(pchat.pendingImage==loopData&&pchat.previewThumb.Source!=null,"animated attachment preview");
  pchat.pendingImage="";pchat.UpdatePreview();
  pchat.chats.Add(new ChatLine{id="f",image=loopData,time=Engine.Now()});
  pchat.RebuildChat(false);
  var gifRow=pchat.rendered["f"].node;
  pchat.RebuildChat(false);
  Require(gifRow==pchat.rendered["f"].node,"reuse decoded media");
  pchat.chats.RemoveAt(pchat.chats.Count-1);
  pchat.RebuildChat(false);
  pchat.a.night=false;view=pchat.BuildChatRoot();pchat.RebuildChat(false);Draw(view,658,786,"chat-light");
  pchat.ToggleSearch();pchat.search.Text="CHAPTER";
  Require(pchat.messages.Children.Count==2,"search filters the thread");
  pchat.ToggleSearch();pchat.question.Text="draft";pchat.AttachBitmap(Art("room"));
  Require(pchat.pendingImage.StartsWith("data:image/jpeg")&&pchat.pendingImage.Length>4096,"photo encoding");
  Draw(view,440,580,"chat-compact");
  Require(pchat.moonButton.Content.ToString()=="Moonpeek"&&pchat.moonBar==null,"no automatic sharing");
  Require(pchat.moonButton.ActualWidth>70&&pchat.quickButtons.Count==2&&pchat.quickButtons.All(x=>x.ActualWidth>=78),"compact gift buttons");
  foreach(var kind in new[]{"hearts","flowers"}){
   var delivery=new Mailbox{paired=true,room="sample",shower=new ScreenGift{id=kind,time=Engine.Now(),kind=kind}};
   pchat.ApplyGift(delivery);
   var sky=pchat.giftWindow;
   Require(sky!=null&&!sky.IsActive&&!sky.IsHitTestVisible,"passive gift");
   int flags=WS_EX_TRANSPARENT|WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW;
   Require((GetWindowLong(new System.Windows.Interop.WindowInteropHelper(sky).Handle,GWL_EXSTYLE)&flags)==flags,"click through gift");
   var effect=new GiftSurface(kind=="flowers",false);
   effect.SetTime(2.35);
   Draw(effect,1280,720,"gift-"+kind);
   int count=VisualTreeHelper.GetChildrenCount(effect);
   Require(count==2*(int)Math.Round(1280*720/Math.Pow(720*.117,2)*.45),"preserve gift density");
   var first=(DrawingVisual)VisualTreeHelper.GetChild(effect,0);
   var transform=(MatrixTransform)first.Transform;
   Matrix start=transform.Matrix;
   effect.SetTime(2.45);
   Require(first.Opacity>0&&first.Transform==transform&&transform.Matrix!=start,"reused gift moves");
   effect.SetTime(6);
   for(int i=0;i<count;i++)Require(((DrawingVisual)VisualTreeHelper.GetChild(effect,i)).Opacity==0,"gift fades out");
   var still=new GiftSurface(kind=="flowers",true);
   still.Measure(new Size(1920,1080));still.Arrange(new Rect(0,0,1920,1080));
   Require(VisualTreeHelper.GetChildrenCount(still)==18,"reduced motion gift");
   sky.Close();pchat.ApplyGift(delivery);
   Require(pchat.giftWindow==null&&pchat.question.Text=="draft","no duplicate or draft change");
  }
  Require(Store.Read("moonpeek").Contains("Stop screen sharing"),"visible sharing control bundled");
  pchat.ShowLightbox(Art("room"));
  Require(((UIElement)pchat.lightbox.Child).Visibility==Visibility.Visible,"photo viewer");
  pchat.ApplyChat(new Mailbox{paired=true,room="other",chats=new ChatLine[0]});
  Require(pchat.chats.Count==0&&pchat.question.Text==""&&pchat.pendingImage==""&&pchat.lightboxImage.Source==null,"room changed");
  pchat.ApplyChat(new Mailbox{paired=true,room="legacy"});
  Require(!pchat.moonButton.IsEnabled&&!pchat.chatMeowBtn.IsEnabled&&pchat.chatRoom=="","old room client blocked");
  var gate=new Cat(true);
  gate.EnsureChat();gate.chat.ShowActivated=false;gate.chat.Opacity=0;gate.chat.Show();
  gate.ApplyChat(new Mailbox{paired=true,room="fixture",chats=new[]{new ChatLine{id="1",text="fixture",time=HistoryStart}}});
  gate.threadTag="unchanged";
  gate.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",tag="unchanged",unchanged=true,typing=true});
  Require(gate.chatStatus.Text=="Typing…"&&gate.chats.Count==1,"typing without reloading history");
  gate.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",tag="unchanged",unchanged=true});
  Require(gate.chatStatus.Text=="Up to date","typing stopped");
  gate.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",tag="unchanged",unchanged=true,partnerActivity="Studying",myActivity="Busy"});
  Require(gate.partnerActivity.Text.Contains("Studying")&&gate.partnerActivity.ToolTip.ToString().Contains("Busy"),"room statuses");
  gate.question.Text="draft";
  gate.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",tag="unchanged",unchanged=true,typingBlocked=true});
  gate.InsertEmoji("✨");
  Require(gate.question.IsReadOnly&&gate.pausedBar.IsVisible&&!gate.sendButton.IsEnabled&&gate.quickButtons.All(x=>!x.IsEnabled),"admin pauses composer and quick sends");
  Require(!gate.SendChatValue("test","").Result&&gate.question.Text=="draft","blocked send preserves draft");
  gate.historyShortcut.Password="🍪🍪";
  Require(gate.showHistory&&gate.historyShortcut.Password==""&&gate.question.Text=="draft","local history while paused");
  gate.showHistory=false;
  gate.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",chats=new[]{new ChatLine{id="1",text="fixture",time=HistoryStart}}});
  Require(!gate.question.IsReadOnly&&gate.sendButton.IsEnabled&&!gate.pausedBar.IsVisible,"allow typing restores composer");
  gate.ApplyChat(new Mailbox{retrying=true});
  Require(gate.UpdateBlocked()&&gate.chatStatus.Text=="Reconnecting…"&&gate.question.Text=="draft"&&!gate.sendButton.IsEnabled,"preserve drafts during handoff");
  gate.ApplyChat(new Mailbox{paired=true,online=true,room="fixture",chats=gate.chats.ToArray()});
  Require(gate.question.Text=="draft"&&gate.sendButton.IsEnabled,"resume the same room");
  gate.question.Clear();
  Require(!gate.UpdateBlocked(),"empty chat can update");
  gate.question.Text="draft";gate.SetReply(gate.chats[0]);gate.ToggleNight();
  Require(gate.question.Text=="draft"&&gate.replyId=="1"&&!gate.a.night,"theme keeps draft");
  gate.ShowReactions((StackPanel)gate.messages.Children[1],gate.chats[0],HorizontalAlignment.Left);
  Require(gate.reactionBar!=null,"reaction choices");
  gate.ShowReactions((StackPanel)gate.messages.Children[1],gate.chats[0],HorizontalAlignment.Left);
  Require(gate.reactionBar==null,"collapse reaction choices");
  gate.ScaleChat(1.3);
  Require(gate.question.FontSize>18&&gate.chat.ResizeMode==ResizeMode.CanResize,"zoom and resize");
  gate.MaximizeChat();Require(gate.chat.WindowState==WindowState.Maximized,"maximize");
  gate.MaximizeChat();gate.MinimizeChat();
  Require(gate.minimized&&!gate.ChatVisible&&gate.question.Text=="draft","minimize preserves draft");
  var access=new PasswordBox{Password="notmykey"};
  Require(!gate.shortcutVisible&&!gate.TryQuickAccess(access)&&access.Password==""&&!gate.ChatVisible,"quick access rejects and clears incorrect entry");
  access.Password=SecretMatcher.Code;
  Require(gate.TryQuickAccess(access)&&access.Password==""&&gate.ChatVisible&&gate.shortcutVisible&&gate.question.Text=="draft","quick access restores draft without global shortcut");
  gate.ToggleShortcut();gate.newShortcut.Password="testonly";
  gate.HideChat();
  Require(!gate.ChatVisible&&gate.chats.Count==0&&gate.question.Text==""&&!gate.question.CanUndo&&
   gate.newShortcut.Password==""&&gate.replyId==""&&gate.messages.Children.Count==0&&gate.chatRoom=="","dismiss clears private state");
  Require(gate.a.hiddenChat.Contains("1"),"exit remembers only message IDs");
  gate.ShowChat();
  var hidden=new Mailbox{room="fixture",paired=true,online=true,chats=new[]{new ChatLine{id="0",text="restricted",time=HistoryStart-1},
   new ChatLine{id="1",text="prior",time=HistoryStart},new ChatLine{id="2",text="new",time=HistoryStart+1}}};
  gate.ApplyChat(hidden);
  Require(gate.chats.Count==1&&gate.chats[0].text=="new","normal opening hides previous history");
  Require(CookiePair(" 🍪 🍪 ")&&CookiePair("🍪\ufe0f\u200b🍪\ufe0e")&&!CookiePair("🍪 text 🍪"),"cookie variants");
  gate.ToggleSearch();gate.search.Text="unmatched";
  gate.ShowEmojiSheet();gate.InsertEmoji("🍪");gate.InsertEmoji("🍪");
  Require(gate.emojiSheet.Visibility==Visibility.Collapsed&&gate.search.Text==""&&gate.historyBar.IsVisible,"picker reveals and clears filters");
  gate.ApplyChat(hidden);
  Require(gate.question.Text==""&&gate.chats.Count==2,"cookie pair reveals history without sending");
  Require(!gate.chats.Any(m=>m.id=="0")&&!gate.loadedIds.Contains("0"),"cookie never reveals earlier rows");
  Require(EarlierProof("🍪🍪")==""&&EarlierProof("🎈🎈")=="","reject other gestures");
  gate.historyPages.Add("");gate.chats=new List<ChatLine>{new ChatLine{id="old",text="saved"}};
  gate.ApplyChat(hidden);
  Require(gate.chats.Single().id=="old"&&gate.liveButton.IsVisible,"poll preserves the saved page");
  gate.LatestChat();gate.ApplyChat(hidden);
  Require(gate.chats.Count==2&&gate.historyPages.Count==0,"return from archive");
  gate.earlierProof="fixture";
  gate.SetReply(gate.chats.First());
  gate.MinimizeChat();
  Require(!gate.Earlier&&!gate.showHistory&&gate.chats.Count==0&&gate.replyId=="","minimize clears earlier view");
  gate.HideChat();
  Require(!gate.showHistory&&gate.chats.Count==0,"relock after exit");
  gate.a.shortcut=SecretMatcher.Protect(testCode);
  access.Password=SecretMatcher.Code;
  Require(!gate.TryQuickAccess(access)&&!gate.shortcutVisible,"custom shortcut disables default in quick access");
  access.Password=testCode;
  Require(gate.TryQuickAccess(access)&&gate.ChatVisible,"custom shortcut works in quick access");
  gate.HideChat();
  gate.a.shortcut="invalid";access.Password=SecretMatcher.Code;
  Require(!gate.TryQuickAccess(access)&&!gate.ChatVisible,"damaged setting fails closed");
  gate.exiting=true;gate.chat.Close();
 }
 static void CheckStar(){
  var first=new Cat(true);
  var peek=new Mailbox{paired=true,incomingId="fixture-1"};
  first.ApplyStarPeek(peek,0);
  Require(first.a.starLit&&!Store.Portable(first.a).Contains("fixture-1"),"star is local");
  var c=new Cat(true);
  c.a=Store.Json().Deserialize<State>(Store.Json().Serialize(first.a));
  c.e=new Engine(c.a);
  c.MakeMini(true);c.mini.Opacity=0;c.mini.Show();
  c.pipUpdate=c.UpdateMark();c.bunnyUpdate=c.UpdateMark();
  c.MarkUpdate(true);
  Require(new[]{c.misoUpdate,c.pipUpdate,c.bunnyUpdate}.All(mark=>mark.Visibility==Visibility.Visible&&mark.Child is Button),"pet update controls");
  Draw((UIElement)c.mini.Content,(int)c.mini.Width,(int)c.mini.Height,"update-mark");
#if CAMP_UPDATES
  NativeUpdate.Available=NativeUpdate.Current+1;
  ((Button)c.pipUpdate.Child).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(c.updateWindow.IsVisible&&!c.restartMiso.IsEnabled&&c.updateLatest.Text==PetVersion(NativeUpdate.Available),"wait for verified pet download");
  NativeUpdate.Pending=NativeUpdate.Available;
  c.aiDraft="writing";c.ApplyPetUpdate(false);
  Require(!c.restartMiso.IsEnabled,"protect a draft while reviewing");
  c.aiDraft="";c.ApplyPetUpdate(false);
  Require(c.restartMiso.IsEnabled,"ready to restart safely");
  Draw((UIElement)c.updateWindow.Content,390,320,"update-prompt");
  c.updateWindow.Close();
  Require(c.updateWindow==null&&c.deferredVersion==NativeUpdate.Pending&&c.laterUntil>Engine.Now(),"defer pet update");
  ((Button)c.bunnyUpdate.Child).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(c.updateWindow.IsVisible,"reopen from bunny");
  c.updateWindow.Close();
  NativeUpdate.Available=NativeUpdate.Pending=0;
#endif
  c.MarkUpdate(false);
  Require(new[]{c.misoUpdate,c.pipUpdate,c.bunnyUpdate}.All(mark=>mark.Visibility==Visibility.Collapsed),"update clears");
  Require(c.star.IsVisible&&!c.star.ShowActivated&&!c.star.ShowInTaskbar,"restore star on restart");
  var handle=new System.Windows.Interop.WindowInteropHelper(c.star).Handle;
  int mask=WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE;
  Require((GetWindowLong(handle,GWL_EXSTYLE)&mask)==mask,"star is click through");
  c.ApplyStarPeek(new Mailbox{error="offline"},0);
  c.ApplyStarPeek(new Mailbox{paired=true},0);
  c.Page(1);c.ResetPartner();
  Require(c.star.IsVisible,"offline, old client and AI preserve star");
  c.mini.Hide();Require(!c.star.IsVisible&&c.a.starLit,"no floating star while away");
  c.mini.Show();Require(c.star.IsVisible,"star returns with cat");
  c.EnsureChat();c.chat.ShowActivated=false;c.chat.Opacity=0;c.ShowChat();
  Require(!c.star.IsVisible&&!c.a.starLit,"opening clears star immediately");
  c.HideChat();c.ApplyStarPeek(peek,c.chatSession);
  Require(!c.star.IsVisible,"quick open and close stays read");
  peek.incomingId="fixture-2";
  c.ApplyStarPeek(peek,c.chatSession);Require(c.star.IsVisible,"next message lights star");
  c.ShowChat();
  c.ApplyChat(new Mailbox{paired=true,room="fixture",incomingId="fixture-3",chats=new[]{new ChatLine{id="fixture-3",text="hi"}}});
  c.HideChat();c.ApplyStarPeek(peek,c.chatSession-1);
  peek.incomingId="fixture-3";c.ApplyStarPeek(peek,c.chatSession);
  Require(!c.star.IsVisible&&c.a.starId==peek.incomingId,"visible chat and late polls stay read");
  c.ApplyStarPeek(new Mailbox{paired=false},c.chatSession);
  Require(c.a.starId==""&&!c.a.starLit,"forget disconnected room");
  c.exiting=true;c.chat.Close();c.star.Close();c.mini.Close();
  var scene=new Canvas{Background=C("#282642")};
  var icon=StarIcon(false);Canvas.SetLeft(icon,74);Canvas.SetTop(icon,10);scene.Children.Add(icon);
  var pip=new Player{Width=152,Height=120,pet=new Kitten(),coat=2,second=true};
  Canvas.SetLeft(pip,24);Canvas.SetTop(pip,44);scene.Children.Add(pip);
  Draw(scene,200,180,"pip-star");
 }
 sealed partial class Player {
  public static void CheckOvals(){
   var art=new Player();
   var expected=new uint[W*H];
   foreach(int x in new[]{-2,W/2,W-1})
    foreach(int y in new[]{0,H/2,H+1})
     for(int rx=0;rx<=19;rx++)for(int ry=1;ry<=19;ry++){
      Array.Clear(art.pixels,0,W*H);Array.Clear(expected,0,W*H);
      art.Oval(x,y,rx,ry,Peach);
      for(int i=-ry;i<=ry;i++){
       int w=(int)Math.Round(rx*Math.Sqrt(1-i*i/(double)(ry*ry+ry)));
       if(y+i<0||y+i>=H)continue;
       for(int j=Math.Max(0,x-w);j<=Math.Min(W-1,x+w);j++)expected[(y+i)*W+j]=0xFF000000|Peach;
      }
      for(int i=0;i<expected.Length;i++)Require(expected[i]==art.pixels[i],"oval pixels and clipping");
     }
  }
 }
 static void CheckStride(){
  Player.CheckOvals();
  // A planted paw offsets the same distance that the body travels.
  Require(Math.Abs(Player.Plant(.12)-Player.Plant(.38)-.26)<1e-8,"planted foot");
  Require(Math.Abs(Player.Plant(0)-Player.Plant(1))<1e-8,"continuous stride");
  foreach(int hz in new[]{20,30,45,60}){
   double dt=1.0/hz;
   foreach(double unit in new[]{.75,1.0,1.3,2,2.8}){
    var pair=new Yard{friend=true};
    pair.cat.x=210;pair.pal.x=210+76*unit*.96;
    pair.Start(Game.Stroll,1200);
    pair.Step(dt,1200,450,76*unit);
    Require(pair.cat.vx>0&&pair.cat.vx<30,"soft start");
    for(int i=1;i<hz;i++)pair.Step(dt,1200,450,76*unit);
    Require(pair.cat.vx==59&&pair.cat.x>260&&pair.cat.x<263,"stroll pace");
    double phase=(pair.cat.x-210)/(unit*Kitten.Stride);
    Require(Math.Abs(pair.cat.step-phase%1)<.00001,"size independent stride");
    double held=pair.cat.x,age=pair.pal.age;
    for(int i=0;i<hz;i++)pair.Step(dt,1200,450,76*unit,true);
    Require(held==pair.cat.x&&pair.cat.pace==0&&pair.pal.age>age,"idle on hover");
    for(int i=0;i<hz*9&&pair.game==Game.Stroll;i++)pair.Step(dt,1200,450,76*unit);
    Require(pair.game==Game.Stalk&&Math.Abs(pair.cat.x-530)<1,"brake at target");
    var k=new Kitten{x=100};
    bool front=false;
    for(int i=0;i<hz;i++){
     k.Move(dt,0,59,1200,450,unit);
     front|=Math.Abs(k.facing)<.25;
    }
    Require(front&&k.facing==-1,"turn through front view");
    k.y=50;k.vy=150;
    double old=k.step;
    k.Move(dt,0,59,1200,450,unit);
    Require(k.step==old,"pause stride in air");
    foreach(int direction in new[]{-1,1}){
     var edge=new Yard{friend=true};
     edge.cat.x=direction>0?520:380;
     edge.pal.x=edge.cat.x+direction*unit*76*.96;
     edge.Start(Game.Stroll,900);
     edge.goal=direction>0?900:0;
     for(int i=0;i<hz*9&&edge.game==Game.Stroll;i++){
      edge.Step(dt,900,450,unit*76);
      Require(direction*(edge.pal.x-edge.cat.x)>unit*70,"room for Pip at edge");
     }
     Require(edge.game==Game.Stalk,"leave edge");
    }
   }
  }
 }
 static void CheckTiming(){
  int bats=0;
  for(int i=0;i<=680;i++){
   double t=i*.01;
   Require(Player.Bat(t,false)*Player.Bat(t,true)==0,"wait for the answering paw");
   foreach(bool pip in new[]{false,true})
    if(Player.Bat(t,pip)>.5&&Player.Bat((i-1)*.01,pip)<=.5)bats++;
  }
  Require(bats==4,"two exchanges per pair");
  foreach(int hz in new[]{20,30,45,60})
   foreach(double size in new[]{57.0,76,98.8,152,212.8})
    foreach(int direction in new[]{-1,1})
    foreach(bool rabbit in new[]{false,true})
    foreach(bool duo in new[]{false,true}){
     double dt=1.0/hz;
     var yard=new Yard{friend=duo};
     yard.cat.x=direction>0?180:720;yard.pal.x=yard.cat.x+direction*size*.96;
     yard.cat.face=yard.pal.face=direction;yard.cat.facing=yard.pal.facing=direction;
     if(rabbit)yard.InviteBunny(900,480,size);
     var pets=new List<Kitten>{yard.cat};
     if(duo)pets.Add(yard.pal);
     if(rabbit)pets.Add(yard.bunny);
     yard.Start(Game.Stroll,900);
     var seen=new HashSet<Game>();
     var caught=new HashSet<Kitten>();var jumped=new HashSet<Kitten>();
     var partners=new HashSet<Kitten>();var climbed=new HashSet<Kitten>();
     double lastFlight=0;
     for(int i=0;i<240*hz;i++){
      Game previous=yard.game;
      double duration=yard.elapsed+dt;
      yard.Step(dt,900,480,size);
      seen.Add(yard.game);
      if(yard.game!=previous){
       if(previous==Game.Nap)Require(duration>=18,"full nap");
       if(previous==Game.Stalk)Require(duration>=Yard.Watch,"watch before leap");
       if(previous==Game.Spar)Require(duration>=6.8*(pets.Count-1),"all pairs have a turn");
       if(previous==Game.Chase)Require(duration<22,"collect and pass yarn");
       if(previous==Game.Catch)Require(duration>=3,"hold the yarn");
      }
      if(yard.Watching){
       Require(yard.Flight>=lastFlight&&yard.Flight-lastFlight<=dt+.00001,"continuous butterfly");
       lastFlight=yard.Flight;
      }else lastFlight=0;
      if(yard.Quiet)Require(yard.cat.rest==1&&(!duo||yard.pal.rest==1),"tucked paws");
      int jumping=0;
      foreach(var k in pets){
       Require(k.x>=0&&k.x<=900&&k.y>=0&&k.y<=480,"play bounds");
       Require(Math.Abs(k.vx)<=148,"no sprint");
       if(yard.game==Game.Leap&&k.vy>275)jumping++;
       if(yard.game==Game.Leap&&k.y>10)jumped.Add(k);
       if(k.grip>.99&&k.y>10&&!k.launched){
        Require(k.x==0||k.x==900,"only walk vertically against a wall");climbed.Add(k);
       }
       if(k.bat>.5){
        if(yard.game==Game.Spar){
         Require(pets.Any(other=>other!=k&&Math.Abs(other.x-k.x)<size*.76&&other.y==0&&k.face*(other.x-k.x)>0),"bat only toward a neighbour");
         partners.Add(k);
        }else{
         Require(k==yard.Receiver&&Math.Abs(yard.ball-k.x)<size*.43&&yard.ballHeight<2&&k.y==0,"yarn must touch the active pet");
         caught.Add(k);
        }
       }
       foreach(var other in pets)if(other!=k){
        double dx=other.x-k.x,dy=other.y-k.y;
        Require(dx*dx+dy*dy>size*size*.58*.58,"separate pets during "+yard.game);
       }
      }
      Require(jumping<=1,"staggered launch");
     }
     Require(caught.Count==pets.Count&&jumped.Count==pets.Count&&climbed.Count==pets.Count,"every pet joins every toy");
     Require(pets.Count==1||partners.Count==pets.Count,"every play partner participates");
     Require(seen.Count==(pets.Count>1?11:8),"full play cycle");
    }
 }
 static void CheckThrows(){
  var speed=new ThrowSpeed();speed.Begin(0,0,0);speed.Sample(125,93,.1);
  Require(speed.vx>0&&speed.vy<0&&speed.Release(.105)==1&&speed.Release(.29)==0,"flick or careful placement");
  foreach(int hz in new[]{20,60})foreach(int direction in new[]{-1,1}){
   var yard=new Yard();
   yard.cat.x=direction<0?5:895;yard.cat.y=477;
   yard.Start(Game.Slide,900);yard.cat.vx=direction*420;yard.cat.vy=280;
   yard.Step(1.0/hz,900,480,76);
   Require(yard.cat.vx*direction<0&&yard.cat.vy<0,"corner reflects both axes");
   for(int i=0;i<hz*6;i++){
    yard.Step(1.0/hz,900,480,76);
    Require(yard.cat.x>=0&&yard.cat.x<=900&&yard.cat.y>=0&&yard.cat.y<=480,"contained release");
   }
   Require(yard.game==Game.Nap&&yard.cat.y==0&&yard.cat.vx==0&&yard.cat.fall==0,"come to rest");
   yard.Toss(450,300,direction*450,320,900,480,76);
   for(int i=0;i<25*hz&&yard.game==Game.Chase;i++){
    yard.Step(1.0/hz,900,480,76);
    Require(yard.ball>=-21&&yard.ball<=921&&yard.ballHeight>=0&&yard.ballHeight<=Yard.ToyTop(76,480),"throw bounds");
   }
   Require(yard.game==Game.Catch,"free throw recovered");
   yard.Toss(-21,600,-260,300,900,480,76);
   yard.Step(1.0/hz,900,480,76);
   Require(yard.velocity>0&&yard.rise<0&&yard.ball==-21&&yard.ballHeight==Yard.ToyTop(76,480),"toy rebounds at actual window edges");
  }
  foreach(int direction in new[]{-1,1}){
   var wide=new Yard{friend=true};
   wide.cat.x=direction>0?150:1650;wide.pal.x=wide.cat.x+direction*95;
   wide.InviteBunny(1800,600,76);
   wide.Toss(900,0,direction*4,0,1800,600,76);
   for(int i=0;i<450&&wide.Receiver.bat<.5;i++)wide.Step(1.0/30,1800,600,76);
   Require(wide.Receiver==wide.bunny&&wide.bunny.bat>=.5,"the leading pet collects reachable yarn first");
  }
  // At this size there isn't room to park both companions on one side
  // of the ball. The middle pet needs to play it to both neighbours.
  var narrow=new Yard{friend=true};
  narrow.cat.x=30;narrow.pal.x=260;narrow.InviteBunny(540,380,212.8);
  narrow.Toss(270,0,0,0,540,380,212.8);
  var touched=new HashSet<Kitten>();
  for(int i=0;i<30*35&&narrow.game!=Game.Nap;i++){
   narrow.Step(1.0/30,540,380,212.8);
   if(narrow.Receiver.bat>.7)touched.Add(narrow.Receiver);
  }
  Require(touched.Count==3&&narrow.game==Game.Nap,"middle catch and return pass");
  narrow.cat.x=narrow.pal.x=narrow.bunny.x=0;narrow.Start(Game.Slide,540);
  for(int i=0;i<30*8;i++)narrow.Step(1.0/30,540,380,212.8);
  Require(narrow.game==Game.Nap&&narrow.pal.x-narrow.cat.x>150&&narrow.bunny.x-narrow.pal.x>150,"separate a crowded corner");
  var k=new Kitten();
  for(int i=0;i<50;i++)k.Pointer(.02,10,10,true);
  Require(k.point==0,"unreachable pointer");
  for(int i=0;i<35;i++)k.Pointer(.02,57,36,true);
  Require(k.point>.95&&Math.Abs(k.pointX-57)<1,"reachable pointer");
  for(int i=0;i<250;i++)k.Pointer(.02,57,36,true);
  Require(k.point==0,"no repetitive swatting");
 }
 static void CheckPetChoices(){
  string previous=Store.Folder;
  Store.Folder=Path.GetFullPath("qa/pets-"+Guid.NewGuid().ToString("N"));
  try{
   var fresh=Store.Load();
   Require(fresh.showPip&&fresh.bunny&&fresh.size==1,"default companions and regular size");
   Directory.CreateDirectory(Store.Folder);
   foreach(string legacy in new[]{"{\"size\":0}","{\"buddy\":false,\"size\":2}","{\"buddy\":true,\"size\":1}"}){
    File.WriteAllText(Store.FileOf("settings.json"),legacy);
    var a=Store.Load();
    Require(a.showPip&&a.bunny&&legacy.Contains("\"size\":"+a.size),"upgrade pets without resizing");
   }
   fresh.showPip=fresh.bunny=false;fresh.size=3;
   Require(Store.Save(fresh),"persist pet preferences");
   var saved=Store.Load();
   Require(!saved.showPip&&!saved.bunny&&saved.size==3,"keep opt-outs and Mini");
   saved.size=4;Require(Store.Save(saved)&&Store.Load().size==4,"keep Micro");
   Require(PetScale(4)==.75&&PetScale(3)==1&&PetScale(0)==1.3&&PetScale(1)==2&&PetScale(2)==2.8,"pet scales");
  }finally{
   string folder=Store.Folder;Store.Folder=previous;
   if(Directory.Exists(folder))Directory.Delete(folder,true);
  }
 }
 static void CheckPetReactions(){
  var gallery=new System.Windows.Controls.Primitives.UniformGrid{Columns=6,Rows=4,Background=C("#454354")};
  foreach(bool pip in new[]{false,true}){
   var yard=new Yard{friend=true};
   yard.cat.x=100;yard.pal.x=250;yard.Start(Game.Chase,800);
   var cat=pip?yard.pal:yard.cat;
   cat.TapAt(0);cat.TapAt(.25);cat.TapAt(1);
   Require(cat.pat>0&&cat.huff+cat.swipe==0,"tap streak expires");
   cat.TapAt(1.15);Require(cat.huff>0,"second tap huffs");
   cat.TapAt(1.32);
   Require(cat.swipe==Kitten.SwipeDuration&&cat.huff+cat.pat==0,"third tap swipes");
   Require(!(pip?yard.cat:yard.pal).Reacting,"independent taps");
   yard.Step(.05,800,440,152);
   cat.TapAt(1.4);
   Require(cat.swipe<Kitten.SwipeDuration&&yard.elapsed==0,"finish swipe before resuming game");
   for(int i=0;i<30;i++)yard.Step(.05,800,440,152);
   Require(!cat.Reacting&&yard.elapsed>0&&yard.game==Game.Chase,"return to yarn");
   foreach(double time in new[]{0,.21,.32,.45,.66,.96}){
    var model=new Kitten{age=1+time,swipe=Kitten.SwipeDuration-time,facing=pip?-1:1};
    gallery.Children.Add(new Player{pet=model,coat=pip?2:0,second=pip});
   }
  }
  var bunny=new Kitten();
  for(int i=0;i<3;i++)bunny.TapAt(i*.2,true);
  Require(bunny.pat>0&&bunny.huff+bunny.swipe==0,"happy bunny pats");
  for(int i=0;i<12;i++){
   var model=new Kitten{age=i*.47,step=(i%6)/6.0,pace=i<6?1:0,facing=i<6?1:-1};
   if(i==10)model.rest=1;
   if(i==11)model.pat=2;
   gallery.Children.Add(new Player{pet=model,rabbit=true});
  }
  Draw(gallery,1368,720,"pet-reactions");
 }
 static void CheckClimb(){
  var sheet=new System.Windows.Controls.Primitives.UniformGrid{Columns=6,Rows=4,Background=C("#49465B")};
  foreach(int hz in new[]{20,45,60}){
   var yard=new Yard{friend=true};
   yard.cat.x=180;yard.pal.x=350;yard.InviteBunny(900,700,152);
   yard.Start(Game.Climb,900);
   bool top=false,spread=false,landed=false,lag=false;
   for(int i=0;i<42*hz&&yard.game==Game.Climb;i++){
    yard.Step(1.0/hz,900,700,152);
    var k=yard.cat;
    Require(k.y>=0&&k.y<=700&&(k.grip==0||k.launched||k.x==0),"vertical climb");
    top|=k.y==700&&k.hang>1;lag|=k.y>0&&yard.pal.y==0&&!top;
    spread|=k.fall>.95;landed|=k.land>0&&k.impact>.9;
    if(hz==20&&i%23==0&&sheet.Children.Count<12){
     var pose=new Kitten{wall=k.wall,pace=k.pace,step=k.step,facing=k.facing,age=k.age,y=k.y,vy=k.vy,grip=k.grip,pull=k.pull,hang=k.hang,fall=k.fall,land=k.land,impact=k.impact};
     sheet.Children.Add(new Player{pet=pose,game=Game.Climb,coat=0});
    }
   }
   Require(top&&lag&&spread&&landed&&yard.game==Game.Tricks&&yard.pal.y==0,"climb, hang, fall and recover");
   yard.cat.x=180;yard.pal.x=350;yard.cat.y=220;yard.bunny.y=130;
   yard.cat.grip=yard.cat.fall=yard.cat.bat=yard.cat.pace=yard.bunny.pace=1;yard.cat.vy=-420;
   yard.Start(Game.Perch,900);
   Require(yard.cat.grip+yard.cat.fall+yard.cat.pace+yard.cat.bat+yard.bunny.Hop==0&&yard.cat.vy==0,"pin before first paint");
   yard.cat.TapAt(1);
   double bx=yard.bunny.x;
   for(int i=0;i<hz*80;i++){
    yard.Step(1.0/hz,900,700,152);
    Require(yard.cat.fall+yard.cat.grip+yard.cat.land+yard.cat.bat+yard.bunny.Hop==0,"no motion leaks into perch");
    Require(yard.cat.x==180&&yard.cat.y==220&&yard.pal.x==350&&yard.bunny.x==bx&&yard.bunny.y==130,"stay through pats and naps");
   }
   Require(yard.cat.age>80&&!yard.cat.Reacting,"pinned time advances");
  }
  foreach(double t in new[]{1.4,3.8,5,6.3,11.9,12.2,14.5,16,24,26,34,45})
   sheet.Children.Add(new Player{pet=new Kitten{age=t,rest=t>39?1:0},game=Game.Perch,t=t,coat=1+sheet.Children.Count%4});
  Draw(sheet,912,480,"climb");
  // Check the actual pixel buffer, including the frames between key poses.
  var scene=new Yard{friend=true};
  scene.Start(Game.Climb,800);
  var art=new Player{pet=scene.cat};
  for(int frame=0;frame<1500;frame++){
   if(frame==400)scene.Start(Game.Perch,800);
   scene.Step(1.0/30,800,700,152);
   art.game=scene.game;art.t=scene.elapsed;art.coat=frame%5;
   Require(art.VisiblePixels()>800,"empty cat frame "+frame);
  }
 }
 static void CheckFloor(){
  var screen=new Int32Rect(0,0,1920,1080);
  foreach(double scale in new[]{1,1.25,1.5,2}){
   var work=new Rect(0,0,1920/scale,1080/scale);
   foreach(int visible in new[]{2,12,38,60,38,12,2}){
    var tray=new TrayRect{top=1080-visible,right=1920,bottom=1140-visible};
    var area=WalkingArea(work,work.Height,screen,tray);
    Require(Math.Abs(area.Bottom*scale-tray.top)<.01,"auto-hide taskbar follows reveal and retract");
   }
   var fixedArea=new Rect(0,0,1920/scale,1020/scale);
   Require(WalkingArea(fixedArea,work.Height,screen,new TrayRect{top=1020,bottom=1080,right=1920})==fixedArea,"fixed taskbar counted once");
   Require(WalkingArea(fixedArea,work.Height,screen,new TrayRect())==fixedArea,"shell restart fallback");
   Require(WalkingArea(work,work.Height,screen,new TrayRect{right=64,bottom=1080})==work,"side taskbar");
  }
  var pet=new Cat(true);pet.MakeMini(true);
  foreach(int size in new[]{4,3,0,1,2}){
   pet.a.size=size;pet.ResizeCat();
   int w=(int)Math.Round(pet.mini.Width),h=(int)Math.Round(pet.mini.Height);
   pet.e.Begin("focus",25);pet.Refresh();
   Require(pet.miniLabel.Text.StartsWith("Work "),"work thought");
   pet.e.Begin("break",5);pet.Refresh();
   Require(pet.miniLabel.Text.StartsWith("Rest "),"rest thought");
   foreach(int who in new[]{0,1,2}){
    var art=new Player{pet=new Kitten(),rabbit=who==2,second=who==1,game=Game.Stroll,coat=who*2};
    FitSprite(art,PetScale(size),57);
    Grid frame=new Grid{ClipToBounds=true};
    frame.Children.Add(art);
    if(who==0){frame.Children.Add(pet.Thought());pet.miniLabel.Text="Rest 19:21";}
    Draw(frame,w,h,"floor-"+size+"-"+who);
    for(int phase=0;phase<(who==2?1:32);phase++){
     art.pet.step=phase/32.0;art.pet.pace=who==2?0:1;
     art.InvalidateVisual();frame.UpdateLayout();
     var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(frame);
     var bottom=new byte[w*2*4];bmp.CopyPixels(new Int32Rect(0,h-2,w,2),bottom,w*4,0);
     Require(bottom.Any(v=>v!=0),"planted toes at floor "+size+" "+who+" "+phase);
    }
   }
  }
  pet.mini.Close();
 }
 static void CheckPlayground(){
  CheckFloor();CheckThrows();CheckClimb();
  CheckPetChoices();
  CheckPetReactions();
  CheckTiming();
  CheckStride();
  var gallery=new System.Windows.Controls.Primitives.UniformGrid{Columns=5,Rows=5,Background=C("#454354")};
  for(int j=0;j<25;j++){
   var model=new Kitten{age=.35+j*.18,step=(j%5)/5.0,pace=j<10?1:0};
   var mode=j<10?Game.Stroll:j<15?Game.Nap:j<20?Game.Spar:Game.Leap;
   if(j>=20)model.y=40;else if(j>=10&&j<15)model.rest=1;
   if(j==23)model.Tap();
   if(j==24){model.Tap();model.Tap();}
   gallery.Children.Add(new Player{pet=model,t=j<15?2.5:j<20?.77+(j-15)*.09:.4,coat=j<5?2:j<10?4:j%5,game=mode});
  }
  Draw(gallery,1140,900,"gallery");
  var y=new Yard{friend=true};
  y.cat.x=30;y.pal.x=820;y.pal.y=400;
  y.Start(Game.Meet,900);
  for(int i=0;i<300&&y.game==Game.Meet;i++)y.Step(1.0/30,900,540,152);
  Require(y.game==Game.Spar,"meet from opposite edges");
  y.Start(Game.Chase,900);
  for(int i=0;i<300&&y.game==Game.Chase;i++)y.Step(1.0/30,900,540,152);
  Require(y.game==Game.Catch&&y.cat.y==0,"pin yarn without tumbling");
  y.cat.Tap();Require(y.cat.pat>0,"pat");y.cat.Tap();Require(y.cat.huff>0&&y.cat.pat==0,"double-tap");
  Draw(new Player{pet=y.cat,t=.5},228,180,"huff");
  for(int i=0;i<85;i++)y.Step(1.0/30,900,540,152);
  Require(y.cat.huff==0&&y.cat.y==0,"calm down");
  for(int i=0;i<5;i++)Draw(new Player{pet=y.cat,coat=i,game=Game.Spar,t=1.1},152,120,"spar"+i);
  var c=new Cat(true);
  c.a.showPip=false;
  var menu=c.PetMenu(Pet.Miso);
  var commands=menu.Items.OfType<MenuItem>().ToList();
  Require(commands.Count==20&&commands.All(m=>System.Windows.Automation.AutomationProperties.GetName(m)!=""),"pet menu commands");
  menu.Measure(new Size(800,600));
  Draw(menu,(int)Math.Ceiling(menu.DesiredSize.Width),(int)Math.Ceiling(menu.DesiredSize.Height),"pet-menu");
  Require(commands.All(m=>m.ActualWidth>0)&&commands.Last().TranslatePoint(new Point(),menu).Y>300,"pet menu layout");
  c.a.name=new string('W',18);c.a.showPip=true;
  var pip=c.PetMenu(Pet.Pip);pip.MaxHeight=290;
  pip.Measure(new Size(800,600));
  Draw(pip,(int)Math.Ceiling(pip.DesiredSize.Width),290,"pip-menu");
  foreach(var popup in new[]{menu,pip}){
   var labels=popup.Items.OfType<MenuItem>().Select(m=>System.Windows.Automation.AutomationProperties.GetName(m)).ToList();
   Require(labels.Contains("Send meow")&&labels.Contains("AI study chat")&&!labels.Any(x=>x.Contains("Morse")||x.Contains("note")||x.Contains("Moonrise")),"neutral pet menu");
  }
  c.a.name="Miso";c.a.showPip=false;
  c.MakeMini(true);c.a.roam=true;c.playing=true;c.mini.Top=c.Bounds().Top;c.Drop(c.mini,Pet.Miso);
  Require(c.yard.cat.y==c.Floor&&c.yard.game==Game.Slide,"drop");
  c.StopPlay();Require(!c.playing&&c.miniPet.Visibility==Visibility.Visible,"stop play");c.mini.ShowActivated=false;c.mini.Opacity=0;c.mini.Show();
  Action<string> choose=label=>commands.Single(m=>System.Windows.Automation.AutomationProperties.GetName(m)==label)
   .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  choose("Invite Pip");c.Advance();
  Require(c.playing&&c.friendWindow.IsVisible&&c.lead.Visibility==Visibility.Visible,"spawn Pip");
  Require(c.bunnyWindow.IsVisible&&c.bunnyArt.rabbit,"spawn Mochi");
  c.MarkUpdate(true);Require(c.bunnyUpdate.IsVisible&&c.pipUpdate.IsVisible,"update all pets");
  foreach(int rise in new[]{0,12,48,12,0}){
   c.ground=c.Bounds();c.ground.Height-=rise;c.nextFloorRead=Double.MaxValue;
   foreach(var k in new[]{c.yard.cat,c.yard.pal,c.yard.bunny}){k.Plant();k.y=0;}
   c.yard.Start(Game.Perch,c.Range);c.Advance();
   foreach(var w in new[]{c.mini,c.friendWindow,c.bunnyWindow})
    Require(Math.Abs(w.Top+w.Height-c.ground.Bottom)<1,"group follows taskbar with update badges");
  }
  c.nextFloorRead=0;c.MarkUpdate(false);
  c.bunnyWindow.Top=c.Bounds().Top;c.Drop(c.bunnyWindow,Pet.Mochi);
  Require(c.yard.bunny.y==c.Floor,"drop bunny");
  choose("Hide Mochi");c.Advance();Require(!c.bunnyWindow.IsVisible&&c.friendWindow.IsVisible,"hide only bunny");
  var invite=c.PetMenu(Pet.Pip).Items.OfType<MenuItem>().Single(m=>System.Windows.Automation.AutomationProperties.GetName(m)=="Invite Mochi");
  invite.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));c.Advance();
  Require(c.bunnyWindow.IsVisible&&c.a.bunny,"bring back bunny");
  var mochi=c.PetMenu(Pet.Mochi);mochi.Measure(new Size(800,600));
  Draw(mochi,(int)Math.Ceiling(mochi.DesiredSize.Width),(int)Math.Ceiling(mochi.DesiredSize.Height),"mochi-menu");
  var quick=mochi.Items.OfType<MenuItem>().ToDictionary(m=>System.Windows.Automation.AutomationProperties.GetName(m));
  Require(quick.ContainsKey("Focus coach settings")&&quick.ContainsKey("Small goal")&&quick.ContainsKey("Preview"),"Mochi coach actions");
  quick["Preview"].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  double before=c.yard.elapsed;c.Advance();
  Require(c.checkIn!=null&&c.previewCard&&c.checkIn.Title.Contains("Mochi")&&c.bunnyWindow.IsVisible&&c.playing&&c.yard.elapsed==before,"Mochi stays for check-in");
  Require(c.a.coaching&&!c.a.coachAI,"preview keeps local coach defaults");
  c.EndCard();
  c.SetStar("fixture",true);
  Require(c.star.IsVisible&&Math.Abs(c.star.Left+26-c.friendWindow.Left-c.friendWindow.Width/2)<2,"star follows Pip");
  c.friendWindow.Top=c.Bounds().Top;c.Drop(c.friendWindow,Pet.Pip);
  Require(Math.Abs(c.star.Top-c.Bounds().Top)<2,"star stays on screen");
  double centered=c.star.Left;
  c.ShowMeowMoon();
  Require(c.star.IsVisible&&Math.Abs(c.star.Left-centered)>40,"star moves aside for moon");
  c.meowTrack.Stop();c.meowMoon.Hide();
  Require(c.star.IsVisible&&Math.Abs(c.star.Left-centered)<2,"star outlasts moon");
  c.meowMoon.Close();
  Require(c.yard.pal.y==c.Floor,"drop Pip");
  choose("Throw yarn");c.Advance();Require(c.toy.IsVisible,"show yarn");
  choose("Butterfly");c.Advance();
  Require(c.toy.IsVisible&&c.toyArt.Source!=c.yarn,"butterfly replaces yarn");
  c.StopPlay();Require(c.star.IsVisible&&!c.bunnyWindow.IsVisible,"star survives play pause and bunny rests");
  foreach(int size in new[]{4,3,0,1,2,1}){
   c.a.size=size;c.ResizeCat();c.mini.UpdateLayout();c.CheckPlay();c.Advance();
   Require(Math.Abs(c.mini.Width-76*PetScale(size))<=1&&Math.Abs(c.friendWindow.Width-c.mini.Width)<=1&&Math.Abs(c.bunnyWindow.Width-c.mini.Width)<=1,"all pets scale together at size "+size);
   foreach(var pet in new[]{c.mini,c.friendWindow,c.bunnyWindow})
    Require(pet.Left>=c.Bounds().Left-1&&pet.Top>=c.Bounds().Top-1&&pet.Left+pet.Width<=c.Bounds().Right+1&&pet.Top+pet.Height<=c.Bounds().Bottom+1,"pet window within desktop");
   c.StopPlay();
  }
  c.SetStar("fixture",false);c.star.Close();
  c.e.Begin("focus",25);
  long deadline=c.a.end;
  c.panel=Glass(432,708,true);c.panel.Opacity=0;c.panel.ShowActivated=false;c.panel.Show();c.page=2;
  c.CheckPlay();c.Advance();
  Require(c.playing&&c.friendWindow.IsVisible&&c.yard.game==Game.Stroll,"walk with Pip while My cat and timer are open");
  var page=(StackPanel)c.PetPage();
  var settings=page.Children.OfType<StackPanel>().Single();
  var toggles=settings.Children.OfType<CheckBox>().ToArray();
  var pipToggle=toggles.Single(box=>((TextBlock)box.Content).Text.Contains("Pip"));
  var bunnyToggle=toggles.Single(box=>((TextBlock)box.Content).Text.Contains("Mochi"));
  page.Background=C(Paper);Draw(page,390,852,"pet-settings");
  c.panel.Content=page;
  c.panel.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>{}));
  choose("Hide Mochi");c.Advance();
  Require(bunnyToggle.IsChecked==false&&pipToggle.IsChecked==true,"right-click syncs My cat");
  bunnyToggle.IsChecked=true;bunnyToggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));c.Advance();
  Require(c.bunnyWindow.IsVisible&&c.a.bunny,"bring back Mochi by checkbox");
  pipToggle.IsChecked=false;pipToggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));c.Advance();
  Require(!c.friendWindow.IsVisible&&c.bunnyWindow.IsVisible,"send only Pip home");
  pipToggle.IsChecked=true;pipToggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));c.Advance();
  Require(c.friendWindow.IsVisible&&c.yard.game==Game.Meet,"spawn Pip on toggle");
  choose("Play fight");c.Advance();
  Require(!c.panel.IsVisible&&c.friendWindow.IsVisible&&c.yard.game==Game.Meet,"play fight during focus");
  c.StartGame(Game.Chase);c.Advance();
  Require(c.toy.IsVisible&&c.a.end==deadline&&c.a.paused==0,"play without changing timer");
  c.a.pausePlayOnFocus=true;c.Advance();
  Require(!c.playing&&!c.CanPlay(),"optional focus pause");
  c.e.Pause();c.CheckPlay();c.Advance();
  Require(c.playing&&c.friendWindow.IsVisible,"paused timer allows play");
  c.e.Pause();c.Advance();Require(!c.playing,"resume focus pauses play");
  c.panel.Close();c.panel=null;
  c.e.Reset();c.e.partnerUntil=c.e.time+60000;
  Require(!c.CanPlay(),"opt-in partner focus pause");
  c.a.pausePlayOnFocus=false;Require(c.CanPlay(),"partner timer permits play by default");
  c.e.Reset();c.campPlace="phone";Require(!c.CanPlay(),"phone travel");
  c.campPlace="pc";c.SetRoaming(false);c.CheckPlay();c.Advance();
  Require(c.playing&&c.yard.game==Game.Perch,"animate in place");
  c.PetAction(4);Require(c.yard.cat.pat>0,"panel pat reaches live sprite");
  c.StartGame(Game.Stalk);c.Advance();
  Require(!c.a.roam&&c.yard.game==Game.Perch,"butterfly respects anchors");
  for(int i=0;i<75;i++)c.yard.Step(.05,c.Range,c.Floor,c.mini.Width);
  Require(Yard.Butterfly(c.yard.cat.visitor)>0&&Yard.Butterfly(c.yard.pal.visitor)>0&&Yard.Butterfly(c.yard.bunny.visitor)>0,"a visitor at every perch");
  c.PetAction(3);c.yard.Step(.1,c.Range,c.Floor,c.mini.Width);
  Require(c.yard.cat.rest>0&&c.yard.bunny.rest>0&&c.yard.pal.rest>0,"pinned group nap");
  c.PetAction(5);Require(c.yard.elapsed==0&&!c.a.roam,"pinned tricks");
  c.SetCompanion(Pet.Pip,true);c.Advance();
  c.Place(c.friendWindow,c.Bounds().Left+40,c.Bounds().Top+70);
  c.Drop(c.friendWindow,Pet.Pip);c.StopPlay();c.BeginPlay(Game.Stroll);c.Advance();
  Require(!c.a.roam&&Math.Abs(c.friendWindow.Top-c.Bounds().Top-70)<1,"restore Pip’s perch");
  c.SetRoaming(true);Require(c.yard.game==Game.Stroll,"resume walking");
  c.bunnyWindow.Close();c.friendWindow.Close();c.toy.Close();c.mini.Close();
 }
 static async System.Threading.Tasks.Task CheckCallWindow(){
  var c=new Cat(true);
  string ring=Store.Json().Serialize(new{id=new string('a',32),from=new string('b',32),to="",type="ring",video=true});
  int reads=0,sends=0;string last="";
  var active=c.call=new CallWindow(c,"fixture","incoming",(op,value)=>{
   if(op=="call-send"){sends++;last=value;}else reads++;
   return System.Threading.Tasks.Task.FromResult(new Mailbox{paired=true,room="fixture",accepted=true,
    callRing=reads==2,calls=reads<=2?new[]{ring}:new string[0]});
  });
  try{
   c.EnsureChat();c.chat.Opacity=0;c.chat.ShowActivated=false;c.chat.Show();
   active.Open();
   for(int n=0;n<250&&(reads<4||!active.window.Title.Contains("Incoming video call"))&&c.call!=null;n++)await System.Threading.Tasks.Task.Delay(50);
   Require(reads>=4&&active.window.Title.Contains("Incoming video call")&&active.window.IsVisible&&!active.window.ShowActivated&&active.window.Owner==null,"incoming call waits for ring and mounts independently");
   c.HideChat();active.window.WindowState=WindowState.Minimized;
   int before=reads;
   for(int n=0;n<30&&reads<=before;n++)await System.Threading.Tasks.Task.Delay(50);
   Require(reads>before&&sends==0&&!active.DeviceRequested&&c.UpdateBlocked(),"minimized call still polls, never answers and blocks updates");
   c.ApplyCall(new Mailbox{retrying=true});
   Require(c.call==active,"room process handoff preserves call");
   active.window.WindowState=WindowState.Normal;active.window.Width=520;
   active.window.Close();
   for(int n=0;n<40&&c.call!=null;n++)await System.Threading.Tasks.Task.Delay(50);
   Require(c.call==null&&!c.UpdateBlocked()&&c.endedCalls.Contains(new string('a',32)),"native close releases call and remembers stale session");
   Require(sends==1&&last.Contains("\"decline\"")&&last.Contains(new string('a',32)),"native close sends one decline for this invitation");
   var stale=c.call=new CallWindow(c,"fixture","incoming",(op,value)=>System.Threading.Tasks.Task.FromResult(
    new Mailbox{paired=true,room="fixture",callRing=true,calls=new[]{ring}}));
   stale.Open();
   Require(!stale.window.IsVisible,"replayed invitation stays hidden");
   c.ApplyCall(new Mailbox{paired=true,room="new-room"});
   Require(c.call==null,"room change invalidates pending invitation");
   var denied=c.call=new CallWindow(c,"fixture","video",(op,value)=>{
    if(op=="call-send"&&value.Contains("\"ring\""))sends++;
    return System.Threading.Tasks.Task.FromResult(new Mailbox{paired=true,room="fixture",accepted=true});
   });
   denied.Open();
   for(int n=0;n<300&&c.call!=null&&!denied.window.Title.Contains("Call ended");n++)await System.Threading.Tasks.Task.Delay(50);
   Require(denied.DeviceRequested&&denied.window.Title.Contains("Call ended")&&sends==1,"denied devices end outgoing video before ringing");
  }finally{if(c.call!=null)c.call.Close();c.exiting=true;if(c.chat!=null)c.chat.Close();}
 }
 static async System.Threading.Tasks.Task CheckRoomRuntime(){
  await CheckCallWindow();
  var win=Glass(120,120,false);win.Opacity=0;win.Show();
  try{
   var tester=new Cat(true){chatRoom="fixture"};
   await new MoonWindow(tester,tester.chatRoom).CheckPicker();
   using(var worker=new RoomWorker()){
    string dir=Path.GetFullPath("qa/worker-"+Guid.NewGuid().ToString("N"));
    await worker.Start(new System.Windows.Interop.WindowInteropHelper(win).Handle,dir,true);
    var status=Store.Json().Deserialize<Mailbox>(await worker.Call("{\"op\":\"status\"}"));
    Require(status.paired&&!String.IsNullOrEmpty(status.room),"isolated WebView room: "+status.error);
    await CheckBreathe(worker,status.room);
    var request=Store.Json().Serialize(new{op="chime",coat=2,room=status.room});
    var result=Store.Json().Deserialize<Mailbox>(await worker.Call(request));
    Require(result.accepted&&result.meowAt>0,"standalone meow");
    Require(!Store.Json().Deserialize<Mailbox>(await worker.Call(request)).accepted,"standalone cooldown");
   }
  }finally{win.Close();}
 }
 static void TestRoomEngine(){
  RoomRuntime.Load();
  var dispatcher=System.Windows.Threading.Dispatcher.CurrentDispatcher;
  var frame=new System.Windows.Threading.DispatcherFrame();
  Exception error=null;
  dispatcher.BeginInvoke(new Action(async delegate{
   try{await CheckRoomRuntime();}catch(Exception ex){error=ex;}
   finally{frame.Continue=false;}
  }));
  System.Windows.Threading.Dispatcher.PushFrame(frame);
  if(error!=null)throw error;
 }
 public static int Tests(){
   try{
    CheckLectures();CheckDailyGoals();CheckWater();CheckSignIn();CheckPlayground();CheckCoach();CheckMeditation();CheckRequestComposer();CheckChatRecovery();CheckStar();TestRoomEngine();
    var cat=new Cat(true);var a=cat.a;var e=cat.e;
    int n=0;
    Require(Engine.Days.Length==22&&Engine.All.Length==128&&Engine.All.Count(b=>b.optional)==15,"source calendar");
    foreach(var d in Engine.Days)foreach(var b in d.entries){
      long t=DateTimeOffset.Parse(d.date+"T00:00:00+05:30").ToUnixTimeMilliseconds();
      e.Tick(t+b.start*60000L);Require(e.slot==b&&e.Left==(b.end-b.start)*60000L,b.id);
      e.Tick(t+b.end*60000L-1);Require(e.slot==b&&e.Left==1,"edge");
      e.Tick(t+b.end*60000L);Require(e.slot!=b,"advance");n++;
    }
    long start=DateTimeOffset.Parse("2026-12-25T11:56:15+05:30").ToUnixTimeMilliseconds();
    var w=cat.watch;a.monitor=true;e.Tick(start);Require(e.slot.keep&&e.OnDuty,"watch on");
    Require(w.Sample(e,"discord")=="","early");e.Tick(start+119000);Require(w.Sample(e,"discord")=="","grace");
    e.Tick(start+120000);Require(w.Sample(e,"discord")=="Discord","nudge");Require(w.Sample(e,"discord")=="","cooldown");
    w.Allow(e,"Discord");e.Tick(start+1800000);Require(w.Sample(e,"discord")=="","allow");
    e.Tick(start+5200000);Require(!e.OnDuty&&e.Kind=="break","break");
    e.Tick(start);e.Begin("focus",1);e.Tick(start+11000);e.Pause();var remain=e.Left;e.Tick(start+80000);
    Require(e.Left==remain&&!e.OnDuty,"pause");e.Pause();e.Tick(start+129001);Require(e.Kind=="break"&&a.rounds==1&&!e.OnDuty,"recovery");
    e.Reset();e.Tick(start);a.context="private sample";a.name="My cat";e.Toggle(e.slot);
    string pocket=Store.Phone(a);Require(!pocket.Contains("private sample")&&!pocket.Contains("$PROFILE$")&&pocket.Contains("My cat"),"private");
    var other=new Engine(new State());other.Tick(e.time);other.Merge(Store.Portable(a),true);Require(other.a.done.Count==1&&other.a.name=="My cat","phone");
    List<string> ticks;
    var merged=MergedBackup(Store.Json().Serialize(new {schema="focusdesk.dec25.1",slots=new Dictionary<string,object>{{Engine.All.First(x=>x.optional).id,e.slot.id}},records=new Dictionary<string,object>{{e.slot.id,new {note="keep this note",score="7/10",done=false}}}}),a,out ticks);
    Require(ticks.Count==2&&merged.Contains("keep this note")&&merged.Contains("7/10"),"Focusdesk transfer");
    File.WriteAllText("qa/merged.json",merged);
    e.Tick(DateTimeOffset.Parse("2026-12-28T13:45:00+05:30").ToUnixTimeMilliseconds());a.casual=true;Require(!e.OnDuty,"protected hours");
    e.Tick(DateTimeOffset.Parse("2026-12-30T23:15:00+05:30").ToUnixTimeMilliseconds());Require(e.OnDuty,"casual opt in");
    var ew=new Watch();ew.Sample(e,"msedge");e.Tick(e.time+299999);Require(ew.Sample(e,"msedge")=="","edge grace");e.Tick(e.time+1);Require(ew.Sample(e,"msedge")=="Edge","edge check");ew.Allow(e,"Edge");e.Tick(e.time+2000000);Require(ew.Sample(e,"msedge")=="","allow edge");
    a.monitor=false;Require(!e.OnDuty,"watch off");
    Require(Engine.Numbers(null)==""&&Engine.Numbers(new int[21])==""&&Engine.Numbers(new int[]{1,2})=="","no unexpected fields");
    var sample=Enumerable.Range(0,20).ToArray();var totals=Engine.Numbers(sample);
    Require(totals.Contains("water goal 1")&&totals.Contains("yoga nidra minutes 15")&&totals.Contains("lifetime XP 19")&&!totals.Contains("private sample"),"daily counts");
    sample[3]=-2;Require(Engine.Numbers(sample)=="","invalid count");
    Require(Agent.Label(true)!=Agent.Label(false)&&Agent.Friendly(401).Contains("Key")&&Agent.Friendly(429).Contains("limit"),"Command Code settings");
    var reply=Agent.Parse(Store.Json().Deserialize<Dictionary<string,object>>("{\"choices\":[{\"message\":{\"content\":\"Mew\"}}]}"));Require(reply.Text=="Mew","api reply");
    Require(!e.Context().Contains("COMMANDCODE_API_KEY"),"context");
    File.WriteAllText("qa/result.txt","Engine OK · "+n+" intervals, grace, cooldown, break, timer, mobile handoff, chat parsing.");
    Require(Agent.Transport(System.Net.WebExceptionStatus.NameResolutionFailure).Contains("DNS"),"DNS hint");
    Require(Agent.Transport(System.Net.WebExceptionStatus.TrustFailure).Contains("certificate"),"certificate hint");
    Require(System.Net.ServicePointManager.SecurityProtocol.HasFlag(System.Net.SecurityProtocolType.Tls12)&&
      (System.Net.ServicePointManager.SecurityProtocol&(System.Net.SecurityProtocolType.Ssl3|System.Net.SecurityProtocolType.Tls))==0,"secure transport");
    string pipeName=CampForest.PartnerPipe.Name+".check."+Guid.NewGuid().ToString("N");
    var imageRequest="data:image/jpeg;base64,"+new string('A',199960);
    var serverTest=CampForest.PartnerPipe.Listen(pipeName,s=>{
      Require(s==imageRequest,"large image request");return System.Threading.Tasks.Task.FromResult("HI "+new string('.',24000));
    },true);
    if(serverTest.IsFaulted)throw serverTest.Exception;
    string received=CampForest.PartnerPipe.Call(pipeName,imageRequest);
    serverTest.GetAwaiter().GetResult();Require(received=="HI "+new string('.',24000),"mail reply");
    // Simulate an old client still holding the mapping during a Camp restart.
    var stale=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(pipeName,4096);
    int handled=0;
    var recovered=CampForest.PartnerPipe.Serve(pipeName,s=>{
     handled++;return System.Threading.Tasks.Task.FromResult("resumed");
    },true);
    System.Threading.Thread.Sleep(225);
    Require(!recovered.IsCompleted,"wait for old mailbox");
    stale.Dispose();
    for(int i=0;i<40;i++){
     System.Threading.EventWaitHandle signal;
     if(System.Threading.EventWaitHandle.TryOpenExisting(pipeName+".ask",out signal)){signal.Dispose();break;}
     System.Threading.Thread.Sleep(75);
    }
    Require(CampForest.PartnerPipe.Call(pipeName,"read")=="resumed"&&recovered.Wait(3000)&&handled==1,"restart listener without replay");
    var pet=new Cat(true);
    var sheet=pet.Page(6);
    Require(!pet.post.IsEnabled&&pet.options.Length==16,"local preview");
    for(int i=0;i<16;i++){
     pet.Pick(i);Require(pet.stageName.Text==names[i]&&pet.stageCaption.Text==captions[i],"pick");
    }
    pet.Pick(5);
    var connected=new Mailbox{room="fixture",paired=true,online=true};
    pet.SetMailbox(connected);
    Require(pet.post.IsEnabled,"can send emote");
    Require(pet.meowBtn!=null&&pet.meowBtn.IsEnabled,"meow ready");
    pet.a.meowAt=Engine.Now();pet.UpdateMeowUi();
    Require(!pet.meowBtn.IsEnabled&&Convert.ToString(pet.meowBtn.Content).StartsWith("Meow "),"meow cooldown");
    pet.a.meowAt=0;pet.UpdateMeowUi();
    Draw(sheet,432,708,"emotes");
    Draw(sheet,382,545,"emotes-small");
    pet.SetMailbox(new Mailbox());
    Require(!pet.post.IsEnabled,"disconnected");
    pet.ResetPartner();Require(pet.roomHandle=="","folded");
    File.AppendAllText("qa/result.txt","\nPassed persistent star, full photo request, emotes, cooldown, shortcuts, distinct AI and room views, offline, focus and transport checks.");
    cat=new Cat(true);
    for(int i=0;i<5;i++){
      var v=cat.Page(i);Draw(v,432,708,"page"+i);cat.Refresh();Draw(v,432,708,"page"+i);
    }
    var layout=new Grid{Background=C("#F3DABD")};
    var ui=cat.Page(0);ui.SetValue(FrameworkElement.WidthProperty,432d);ui.SetValue(FrameworkElement.HeightProperty,708d);ui.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);ui.SetValue(FrameworkElement.MarginProperty,new Thickness(10,0,0,0));layout.Children.Add(ui);
    var text=Box(Stack(T("Study stop or a little detour on Discord?",17,Ink,true),Gap(11),Row(Btn("Studying",()=>{},Mint),Btn("5 min",()=>{}),Btn("Focus",()=>{},Ink,White))),Paper,14,16,Ink);text.BorderThickness=new Thickness(2);Shadow(text);
    var caption=T("Miso",36,Ink,true,true);
    var sw=Stack(caption,Gap(4),T("YOUR STUDY CAT",14,Muted,true,true),Gap(43),text,Gap(5),Pic(Frame(0,2,1),228,180),Label("●   84:00",Ink,White));((Border)sw.Children[7]).HorizontalAlignment=HorizontalAlignment.Center;
    sw.Width=272;sw.Margin=new Thickness(0,0,32,0);sw.HorizontalAlignment=HorizontalAlignment.Right;sw.VerticalAlignment=VerticalAlignment.Center;
    layout.Children.Add(sw);Draw(layout,760,726,"preview");cat.Refresh();Draw(layout,760,726,"preview");
    cat.MakeMini(true);
    var forest=new Cat(true);
    forest.a.seed=1;
    forest.e.Begin("focus",90);
    long began=forest.e.time;
    forest.e.Tick(began+78*60000L);
    forest.a.forestWatch=forest.e.Scope;
    Require(Stage(forest.Current(),forest.e.time)==3,"growth stage");
    var single=forest.Page(5);forest.Refresh();Draw(single,432,708,"solo");
    forest.e.Pause();long paused=forest.e.Left;
    forest.e.Tick(forest.e.time+60000);Require(forest.e.Left==paused,"paused growth");
    forest.e.Pause();forest.e.Tick(forest.a.end);
    Require(forest.a.grown==1&&forest.a.harvest.SequenceEqual(new[]{1})&&forest.a.mode=="break","harvest and break");
    forest.e.Tick(forest.a.end+1);Require(forest.a.grown==1&&forest.a.mode=="plan","single harvest");
    forest.e.Begin("focus",25);forest.e.Reset();Require(forest.a.grown==1,"no tree on cancel");
    for(int j=0;j<15;j++){
     forest.a.seed=j%4;forest.e.Begin("focus",25);forest.e.Tick(forest.a.end+1800000);
    }
    Require(forest.a.grown==16&&forest.a.harvest.Count==12,"collection");
    var idle=forest.Page(5);forest.Refresh();Draw(idle,432,708,"forest");
    forest.camp=new CampForest.View{session="fixture",joint=true,phase="focus",minutes=90,end=forest.e.time+120000,paired=true,online=true,tree=1,watch=true,share=true,recent=new[]{0,1,2,3},total=4};
    Require(forest.Following&&Stage(forest.Current(),forest.e.time)==4,"camp bridge");
    var duo=forest.Page(5);forest.Refresh();Draw(duo,432,708,"together");
    forest.MakeMini(true);forest.Refresh();
    Require(forest.badge.Visibility==Visibility.Visible,"floating tree");
    Draw((UIElement)forest.mini.Content,(int)forest.mini.Width,(int)forest.mini.Height,"mini-tree");
    forest.Petal("leaf");Require(forest.action==4&&forest.previewEnd>Engine.Now(),"leaf received");
    forest.Petal("local");Require(forest.action==2,"local nudge");
    forest.Petal("reaction");Require(forest.action==4,"foreground reaction");
    Draw(forest.PetalCard("drift","fixture"),277,150,"nudge");
    var shot=new Grid{Background=C("#251E40")};
    var full=(FrameworkElement)forest.Page(5);
    full.Width=432;full.Height=708;full.HorizontalAlignment=HorizontalAlignment.Left;full.Margin=new Thickness(16,0,0,0);
    shot.Children.Add(full);
    var small=(FrameworkElement)forest.mini.Content;forest.mini.Content=null;
    small.Width=forest.mini.Width;small.Height=forest.mini.Height;small.HorizontalAlignment=HorizontalAlignment.Center;
    var pop=forest.PetalCard("drift","fixture");
    var right=Stack(T("Miso",38,White,true,true),Gap(6),T("FOCUS FOREST",14,Mint,true,true),Gap(43),pop,small);
    right.Width=277;right.VerticalAlignment=VerticalAlignment.Center;right.HorizontalAlignment=HorizontalAlignment.Right;right.Margin=new Thickness(0,0,32,0);
    shot.Children.Add(right);forest.Refresh();Draw(shot,780,744,"forest-preview");
    forest.mini.Close();
    var streamDir=Path.GetFullPath("qa/forest");
    CampForest.Bus.Home=streamDir;
    Require(CampForest.Bus.Send(CampForest.Bus.Frame,Store.Json().Serialize(forest.camp)),"write view");
    Require(Valid(CampForest.Bus.Get<CampForest.View>(CampForest.Bus.Frame,10)),"read view");
    Require(CampForest.Bus.Send(CampForest.Bus.Ready,"here")&&CampForest.Bus.Notify("drift"),"route to pet");
    Require(CampForest.Bus.Read(CampForest.Bus.Effect,8,true)=="drift"&&CampForest.Bus.Read(CampForest.Bus.Effect,8,true)=="","one shot");
    File.SetLastWriteTimeUtc(CampForest.Bus.Location(CampForest.Bus.Ready),DateTime.UtcNow.AddSeconds(-10));
    Require(!CampForest.Bus.Notify("leaf"),"stale pet fallback");
    forest.RequestCamp("leaf");
    var leaf=CampForest.Bus.Get<CampForest.Request>(CampForest.Bus.Ask,7,true);
    Require(leaf!=null&&leaf.cmd=="leaf"&&leaf.session=="fixture","send leaf");
    File.AppendAllText("qa/result.txt","\nForest passed. Growth, pause, reset, harvest, standalone and linked, floating tree, local nudge, leaf reply, stale fallback.");
    string marker="qa/fixture-marker.txt";
    cat.e.Tick(Engine.Now());cat.a.monitor=false;
    File.WriteAllText(marker,new string('a',32)+"\n0");cat.Inbox(marker);cat.Refresh();
    Require(!cat.miniLabel.Text.StartsWith("\u2665")&&!cat.e.OnDuty,"no desktop note cue");
    File.WriteAllText(marker,"\n"+(Engine.Now()+60000));cat.Inbox(marker);
    Require(cat.e.OnDuty,"local joint focus");
    File.SetLastWriteTimeUtc(marker,DateTime.UtcNow.AddSeconds(-50));cat.Inbox(marker);
    Require(!cat.e.OnDuty,"stale signal stops reminders");
    File.AppendAllText("qa/result.txt","\nPassed neutral pet signal, local reminders and expiry.");
    using(var input=new MemoryStream(Store.Bytes("icon")))using(var ico=new System.Drawing.Icon(input)){Require(ico.Width>0,"tray icon");}
    cat.mini.Content=null;
    for(int k=0;k<5;k++)for(int p=0;p<9;p++)for(int f=0;f<12;f++)Require(Frame(k,p,f).PixelWidth==76,"sprite");
    cat.mini.Close();
    File.AppendAllText("qa/result.txt","\nFocus coach passed for 30-minute windows, study overrides, breaks, idle time, AI limits and goals. Rendered the coach and all six main pages. Built native pet window, checked tray icon and 540 frames. Playground passed for two cats, gravity, taps, chase and sparring. Checked solo, duo and trio timing, butterfly, yarn passes, wall walks, corner throws, pointer reach and spacing at 5 sizes and 4 frame rates, bunny animation and triple-tap swipes.");
    return 0;
   }catch(Exception ex){File.WriteAllText("qa/result.txt","Failure: "+ex.ToString());return 1;}
 }
}
}
