using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Media;
using System.Threading.Tasks;
using Microsoft.Win32;
namespace Miso {
public partial class Cat {
 readonly List<Message> history=new List<Message>(),shown=new List<Message>();
 string session=Guid.NewGuid().ToString(),draft="",linkState="";
 bool busy=false;
 string retryQuestion="";
 UIElement ChatPage(){
  var h=Pair(chatTitle=T(busy?"Thinking…":linkState!=""?linkState:Store.Key()==""?"Local replies":Agent.Label(a.useV4),14,Teal,true),Btn("New chat",NewChat,Light,Ink,30,13));
  var p=new DockPanel{Margin=new Thickness(15,0,15,14)};
  var top=Stack(h,Gap(7),T("Command Code gets this chat"+(a.sendPlan?", your schedule and preferences":"")+(Totals()!=""?", and today's Camp totals":"")+". App activity stays local.",12,Muted),Gap(9));
  DockPanel.SetDock(top,Dock.Top);p.Children.Add(top);
  var ask=Btn("Send",Send,Ink,White,39);ask.Width=67;ask.Margin=new Thickness(8,0,0,0);
  question=Input(draft,1600);question.TextWrapping=TextWrapping.Wrap;question.AcceptsReturn=true;question.MinLines=1;question.MaxLines=4;question.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  question.ToolTip="Enter sends • Shift + Enter adds a line";
  question.TextChanged+=delegate{draft=question.Text;};
  question.PreviewKeyDown+=delegate(object obj,KeyEventArgs ev){if(ev.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.None){ev.Handled=true;Send();}};
  var quick=Row(Btn("Quiz me",()=>SendText("Quiz me on today’s work. One question."),Blush,Ink,31,13),Btn("Next step",()=>SendText("What’s my next step?"),Light,Ink,31,13),Btn("I’m stuck",()=>SendText("I’m stuck. One hint, please."),Mint,Ink,31,13));
  UIElement retry=null;
  if(retryQuestion!=""&&!busy){
   string pending=retryQuestion;
   var edit=Btn("Edit question",()=>{question.Text=pending;question.CaretIndex=pending.Length;question.Focus();},Light,Ink,31,13);
   var again=Btn("Retry online",()=>SendText(pending,true),Gold,Ink,31,13);
   edit.IsEnabled=again.IsEnabled=draft=="";
   question.TextChanged+=delegate{edit.IsEnabled=again.IsEnabled=question.Text=="";};
   retry=Row(edit,again);
  }
  var bottom=Stack(retry,Gap(8),quick,Gap(8),Pair(question,ask));DockPanel.SetDock(bottom,Dock.Bottom);p.Children.Add(bottom);
  messages=new StackPanel();chatScroll=Scroll(messages);p.Children.Add(chatScroll);
  var me=Pic(Frame(a.coat,4,0),90,71);messages.Children.Add(me);
  messages.Children.Add(T("Hey, I’m "+a.name+".",20,Ink,true,true));messages.Children.Add(Gap(5));
  string hi=e.Kind=="study"?"I’ve got a paw on your place in "+e.Headline+". Want one small question?":e.Kind=="break"?"This break belongs to you. I’ll keep an eye on the clock.":"A study question, a pep talk, or just company?";
  Add(new Message("assistant",hi));
  foreach(var m in shown)Add(m);
  if(busy)Add(new Message("system",a.name+" is thinking…"));
  chatScroll.ScrollToEnd();return p;
 }
 void Add(Message m){
  if(messages==null)return;bool mine=m.role=="user";
  var text=new TextBox{Text=m.content,FontSize=m.role=="system"?13:15,Background=Brushes.Transparent,Foreground=C(m.role=="system"?Muted:Ink),TextWrapping=TextWrapping.Wrap,IsReadOnly=true,BorderThickness=new Thickness(0),Padding=new Thickness(0),IsReadOnlyCaretVisible=false};
  var b=Box(text,mine?Mint:m.role=="system"?Paper:White,10,13,mine?Mint:m.role=="system"?Paper:Line);
  b.Margin=new Thickness(mine?42:0,6,mine?0:34,2);messages.Children.Add(b);
 }
 void NewChat(){if(busy){Tell("Let me finish this answer first.");return;}session=Guid.NewGuid().ToString();history.Clear();shown.Clear();draft="";linkState="";retryQuestion="";Open(1);}
 string Totals(){
  var frame=CampForest.Bus.Get<CampForest.View>(CampForest.Bus.Frame,11);
  return Engine.Numbers(frame==null?null:frame.totals);
 }
 bool hadTotals=false,hadPlan=false,lastV4=false;
 void Send(){if(question!=null)SendText(question.Text);}
 void CompleteChat(Message user,Answer result,string local,bool retry){
   // Replace just the local status and answer, keeping the original question.
   if(retry)shown.RemoveRange(shown.Count-2,2);
   bool ok=result.Error=="";
   retryQuestion=ok?"":user.content;
   linkState=ok?Agent.Label(a.useV4):"Offline helper";
   if(!ok)shown.Add(new Message("system",result.Error+" Here’s an offline reply."));
   var response=new Message("assistant",ok?result.Text:local);
   shown.Add(response);if(ok){history.Add(user);history.Add(response);}
   if(shown.Count>70)shown.RemoveRange(0,shown.Count-70);
   if(history.Count>16)history.RemoveRange(0,history.Count-16);
 }
 async void SendText(string value,bool retry=false){
   value=value.Trim();if(busy||value=="")return;
   if(Store.LooksPrivate(value)){Tell("Please keep keys out of chat. Use Settings instead.");return;}
   string totals=Totals();
   if(hadTotals!=(totals!="")||hadPlan!=a.sendPlan||lastV4!=a.useV4){
    history.Clear();session=Guid.NewGuid().ToString();
   }
   hadTotals=totals!="";hadPlan=a.sendPlan;lastV4=a.useV4;
   string system=(a.sendPlan?e.Context():"You are Miso, a concise, kind study companion. Never invent a schedule or claim to change the app.")+totals;
   var user=new Message("user",value);
   if(!retry){if(question!=null&&question.Text.Trim()==value)draft="";shown.Add(user);}
   var turn=history.Skip(Math.Max(0,history.Count-10)).Concat(new[]{user}).ToArray();
   string local=e.Local(value);busy=true;Open(1);
   var r=await Agent.Ask(session,system,turn,false,false,a.useV4);
   busy=false;
   CompleteChat(user,r,local,retry);
   Play(6);
   if(page==1&&panel!=null&&panel.IsVisible){Open(1);question.Focus();}
   else if(!exiting)Say("Your reply is ready. Tap me to read it.",null,1);
 }
 void OpenEmotes(){
  Open(6);
 }
 UIElement PetPage(){
  var name=Input(a.name,18);var save=Btn("Rename",()=>{if(name.Text.Trim().Length==0||Store.LooksPrivate(name.Text)){Tell("Choose a short name.");return;}a.name=name.Text.Trim();Update();},Ink,White,36,13);save.Margin=new Thickness(8,0,0,0);
  var skins=Row(Enumerable.Range(0,5).Select(j=>{
      var sample=Pic(Frame(j,0,1),60,47);var bt=Btn(Stack(sample,T(coats[j],12,Ink,true,true)),()=>{a.coat=j;Update();Play(4);},a.coat==j?Gold:Light,Ink,73);bt.Padding=new Thickness(0);return (UIElement)bt;
  }).ToArray());
  var sizes=Row(Enumerable.Range(0,3).Select(j=>(UIElement)Btn(new[]{"Tiny","Regular","Big cat"}[j],()=>{a.size=j;ResizeCat();Update();},a.size==j?Mint:Light)).ToArray());
  var walking=Check("Walk the screen edge",a.roam,on=>{a.roam=on;Save();CheckPlay();});
  var p=Padded(Pair(name,save),Gap(13),T("Choose a coat",15,Ink,true),Gap(7),skins,Gap(10),sizes,Gap(13),
    Row(Btn("Head pats",()=>Play(4),Blush),Btn("Yarn ball",()=>Play(5),Gold),Btn("Nap",()=>{Play(3);actionTo=Engine.Now()+12000;},Mint)),
    Gap(10),T("Desktop playground",15,Ink,true),Gap(6),
    Row(Btn("Chase yarn",()=>StartGame(Game.Chase,a.buddy),Gold),Btn("Play fight",()=>StartGame(Game.Meet,true),Blush)),
    walking,
    Check("Bring Pip along",a.buddy,on=>{
     a.buddy=on;
     if(on){a.roam=true;walking.IsChecked=true;}
     Save();CheckPlay();
     var reason=PlayBlock();if(on&&reason!=null)Tell(reason);
    }),
    Check("Pause play during focus",a.pausePlayOnFocus,on=>{a.pausePlayOnFocus=on;Save();CheckPlay();}),
    T("Pat either cat, double-tap for a huff or drag and drop. Click Miso’s name or timer to reopen the panel. Unread partner notes pause play.",12,Muted),
    Gap(9),Row(Btn("Send an emote",OpenEmotes,Ink,White,38,14),Btn("Morse notes",()=>Open(7),Mint,Teal,38,14)),
    Gap(12),T(a.done.Count+" chart sessions ticked  •  "+a.rounds+" personal rounds",13,Muted,true,true),Gap(12),
    Row(Btn("Move to phone",ExportPhone,Ink,White,38,14),Btn("Bring back",ImportPhone,Light,Ink,38,14)),
    Gap(6),T("Save a portable HTML copy with your cat, timer and ticks. Transfer it privately. Return with Pocket’s JSON export. No keys or messages travel.",12,Muted));
  p.Margin=new Thickness(16,14,16,15);
  return Stack(Room(),p);
 }
 void ExportPhone(){
   var dia=new SaveFileDialog{Filter="Mobile study cat|*.html",FileName="Miso-Pocket.html",DefaultExt=".html"};
   if(dia.ShowDialog(panel)!=true)return;
   try{File.WriteAllText(dia.FileName,Store.Phone(a),new UTF8Encoding(false));Tell("Pocket copy saved. Share that file only with your phone.");}
   catch{Tell("Could not write the copy. Try another folder.");}
 }
 void ImportPhone(){
   var dia=new OpenFileDialog{Filter="Miso Pocket progress|*.json"};
   if(dia.ShowDialog(panel)!=true)return;
   try{
    if(new FileInfo(dia.FileName).Length>2000000)throw new Exception();
    var text=File.ReadAllText(dia.FileName);
    var pick=MessageBox.Show(panel,"Merge completed blocks, name, coat and durations? Yes also resumes the phone timer. No keeps this computer’s timer.","Return from Pocket",MessageBoxButton.YesNoCancel);
    if(pick==MessageBoxResult.Cancel)return;e.Merge(text,pick==MessageBoxResult.Yes);Update();Tell("Welcome back. Completed blocks merged.");
   }catch{Tell("Select a valid Miso Pocket JSON export.");}
 }
 UIElement SettingsPage(){
  var tone=Row(Enumerable.Range(0,3).Select(j=>(UIElement)Btn(modes[j],()=>{a.tone=j;Update();},a.tone==j?Gold:Light)).ToArray());
  var extra=Input(a.extra,120);extra.ToolTip="Process names, separated by commas, such as steam, telegram";
  var work=Input(a.work.ToString(),3);var rest=Input(a.rest.ToString(),2);
  var prefs=Input(a.context,360);prefs.AcceptsReturn=true;prefs.TextWrapping=TextWrapping.Wrap;prefs.MinHeight=58;prefs.MaxHeight=120;
  var key=new PasswordBox{MaxLength=400,Padding=new Thickness(8),BorderBrush=C(Line),FontSize=14,Background=C(White)};
  var start=Check("Open at Windows sign-in",Startup.Enabled,x=>{if(!Startup.Set(x)){Open(3);Tell("Windows prevented changing Startup. See the guide.");}else {a.onboarded=true;Save();Tell(x?"Sign-in launch enabled.":"Sign-in launch removed.");}});
  Action write=()=>{int w=0,r=0;
    if(!int.TryParse(work.Text,out w)||w<1||w>180||!int.TryParse(rest.Text,out r)||r<1||r>90){Tell("Focus 1–180 min. Rest 1–90 min.");return;}
    if(Store.LooksPrivate(extra.Text+prefs.Text)){Tell("Please use the password field for keys.");return;}
    a.work=w;a.rest=r;a.extra=extra.Text;a.context=prefs.Text;Save();Tell("Preferences saved. Active timers are unchanged.");};
  var main=Padded(
    T("Attention",20,Ink,true),Gap(4),T("Only foreground process names. No screenshots, message text, tab titles, webcam or activity history.",13,Muted),
    Check("Watch during focus",a.monitor,x=>{a.monitor=x;watch.Clear();Save();Refresh();if(!x&&bubble!=null)bubble.Hide();}),
    Check("Include scheduled core and KEEP time",a.watchAuto,x=>{a.watchAuto=x;Save();}),
    Check("Also watch outside plan hours",a.casual,x=>{a.casual=x;Save();}),
    Row(Check("Discord",a.discord,x=>{a.discord=x;Save();}),Check("Microsoft Edge",a.edge,x=>{a.edge=x;Save();})),
    Gap(6),tone,Gap(6),T(new[]{"Discord 2 min · Edge 5 min · cooldown 18 min","Discord 75 sec · Edge 3 min · cooldown 12 min","Discord 40 sec · Edge 90 sec · cooldown 8 min"}[a.tone],13,Muted),
    Gap(9),Btn(a.snooze>e.time?"Resume watching":"Snooze for 30 minutes",()=>{a.snooze=a.snooze>e.time?0:e.time+1800000;watch.Clear();Update();},Mint),
    Gap(12),T("Extra apps · process names separated by commas",13,Ink,true),Gap(5),extra,Gap(12),
    T("Personal Pomodoro",18,Ink,true),Gap(7),Row(Stack(T("Focus minutes",13,Muted),Gap(4),work),Stack(T("Rest minutes",13,Muted),Gap(4),rest)),Gap(11),
    T("Optional study preferences  •  Shared with plan",13,Ink,true),Gap(5),prefs,Gap(8),Btn("Save apps, timer & preferences",write,Ink,White),Gap(15),
    T("Desktop",18,Ink,true),start,Check("Keep cat on top",a.onTop,x=>{a.onTop=x;mini.Topmost=x;Save();}),
    Check("Chime when a timer ends",!a.quiet,x=>{a.quiet=!x;Save();}),
    Gap(13),T("Command Code",18,Ink,true),Gap(3),
    Check("Use V4 Flash instead of V4.1 Flash",a.useV4,x=>{a.useV4=x;linkState="";Save();}),
    Check("Share study plan and preferences with chat",a.sendPlan,x=>{a.sendPlan=x;Save();}),
    T("For daily totals, open Minehealth, then My goals. Only chats you send can include them.",12,Muted),Gap(5),
    T((Store.Key()==""?"No key found.":File.Exists(Store.overridePath)?"Using a Windows-protected override.":"Using a Windows environment key.")+" Chat and connection tests use your Command Code account. Optional pep talks may also use credits.",13,Muted),
    Gap(7),Btn("Test model and send a tiny check",CheckAI,Mint),
    Check("AI pep talk on a nudge · once per focus slot",a.pep,x=>{a.pep=x;Save();}),
    T("Optional replacement key · protected for this Windows user",12,Muted),Gap(6),key,Gap(5),
    Row(Btn("Save key",()=>{try{if(key.Password.Trim()=="")throw new Exception();Store.SetKey(key.Password.Trim());key.Clear();Tell("Protected key saved.");}catch{Tell("Check the key or Windows storage.");}},Ink,White),
      Btn("Use environment",()=>{try{Store.SetKey("");key.Clear();Tell("Saved override removed.");}catch{Tell("Could not remove the override.");}})),Gap(12),
    Btn("Merge a Focusdesk backup",MergeDesk,Mint),Gap(8),
    T("Miso uses the December 25 chart in IST. Merge an exported Focusdesk JSON file to share completion ticks. Notes, scores and catch-up assignments stay in your backup.",12,Muted),Gap(12),
    Btn("Quit Miso",Quit,Blush),Gap(9));
  return main;
 }
 bool testing=false;
 async void CheckAI(){
  if(testing)return;testing=true;Tell("Checking Command Code…");
  var r=await Agent.Ask(Guid.NewGuid().ToString(),"",new Message[0],true,false,a.useV4);testing=false;
  Tell(r.Error!=""?r.Error:r.Text);
 }
}
}
