using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Miso {
public class DailyGoal {
 public string text="";
 public bool done;
}
public partial class Cat {
 Window dailyEditor,morningCard;
 bool changingSharing;
 static string GoalDay(DateTime ist){return ist.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
 static bool MorningDue(State state,long now){
  var ist=Engine.India(now);
  return state.morningGoals&&state.morningAsked!=GoalDay(ist)&&
   state.morningLater<=now&&state.snooze<=now;
 }
 void MorningBeat(){
  if(forestTest||exiting||counts%5!=0)return;
  if(a.privateGoalDay!=""&&a.privateGoalDay!=GoalDay(e.ist)){
   a.privateGoalDay="";a.privateGoals=new DailyGoal[0];Save();
  }
  bool busy=campPlace!="pc"||breathing!=null||dailyEditor!=null||e.ProtectedTime||
   (e.slot!=null&&!e.slot.id.StartsWith("example-")&&(e.Kind=="break"||e.Kind=="away"||e.Kind=="exam"))||
   Current().phase!="idle"||e.partnerUntil>e.time||a.paused>0||(Linked&&camp.quietStudy);
  if(morningCard!=null&&(busy||!MorningDue(a,e.time)||morningDay!=GoalDay(e.ist))){
   if(checkIn==morningCard)EndCard();
  }
  if(busy||!MorningDue(a,e.time)||CoachBusy||menuOpen||clicked||ChatActive||
    (bubble!=null&&bubble.IsVisible)||!Watch.RecentlyActive())return;
  ShowMorningCard();
 }
 string morningDay="";
 void AnswerMorning(bool later){
  a.morningAsked=later?"":morningDay;
  a.morningLater=later?e.time+900000:0;
  if(!forestTest)Save();
  EndCard();
 }
 void ShowMorningCard(){
  morningDay=GoalDay(e.ist);
  string greeting=e.ist.Hour<5?"TODAY’S GOALS":e.ist.Hour<12?"GOOD MORNING":e.ist.Hour<17?"GOOD AFTERNOON":"GOOD EVENING";
  ShowCard(greeting+"  ·  IST","What do you want to get done today?",
   "Start with one thing. You can add up to ten goals and tick them off as you go.",
   Row(Choice("Plan today",()=>{AnswerMorning(false);OpenDailyGoals();},Mint),
       Choice("In 15 min",()=>AnswerMorning(true),Light),
       Choice("Skip today",()=>AnswerMorning(false),Light)),false,()=>AnswerMorning(false));
  morningCard=checkIn;
  morningCard.Closed+=delegate{
   morningCard=null;
   // A timeout, session change or screen lock is not an answer.
   if(MorningDue(a,e.time)&&morningDay==GoalDay(e.ist))a.morningLater=e.time+900000;
  };
 }
 async Task<Mailbox> ReadDailyGoals(){
  var status=await MailCall("status");
  if(!status.paired||String.IsNullOrEmpty(status.room))return status;
  return await MailCall("daily-goals","","",status.room);
 }
 Task<Mailbox> WriteDailyGoals(Mailbox box,string day,DailyGoal[] items){
  string payload=Store.Json().Serialize(new{day=day,items=items,previous=box.myGoals});
  return MailCall("daily-goals",payload,"",box.room);
 }
 async void ChangeGoalSharing(bool enabled){
  if(changingSharing||dailyEditor!=null){
   Tell("Finish editing today’s goals first.");OpenFeatures();return;
  }
  a.shareMorningGoals=enabled;Save();
  if(enabled){Tell("Choose Save & share in Today’s goals to publish your list.");return;}
  changingSharing=true;
  try{
   string day=GoalDay(Engine.India(Engine.Now()));
   var box=await ReadDailyGoals();
   if(!box.paired&&String.IsNullOrEmpty(box.error)){Tell("Future pet goals stay on this PC.");return;}
   if(box.accepted&&box.goalsDay==day&&box.myGoals!=null){
    if(box.myGoals.Length==0){Tell("Future pet goals stay on this PC.");return;}
    if(a.privateGoalDay!=day){
     a.privateGoalDay=day;a.privateGoals=box.myGoals;
     if(!Store.Save(a)){Tell("Couldn’t save a local copy. Shared goals are still in Room.");return;}
    }
    var result=await WriteDailyGoals(box,day,new DailyGoal[0]);
    if(result.accepted){Tell(result.online?"Goals are private.":"Removal queued for Room sync.");return;}
   }
   Tell("Sharing off. Check Room to clear any previously shared goals.");
  }finally{changingSharing=false;}
 }
 async void OpenDailyGoals(){
  if(dailyEditor!=null){dailyEditor.Activate();return;}
  if(changingSharing){Tell("Finishing your sharing change…");return;}
  if(checkIn!=null&&checkIn==morningCard)EndCard();
  var now=Engine.India(Engine.Now());
  var window=new Window{Title="Miso · Today’s goals",Width=Math.Min(490,Bounds().Width),
   Height=Math.Min(710,Bounds().Height),MinWidth=Math.Min(350,Bounds().Width),
   WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=C(ChatPaper),Topmost=a.onTop};
  dailyEditor=window;
  window.Closed+=delegate{dailyEditor=null;if(!exiting&&page==10&&panel!=null&&panel.IsVisible)OpenFeatures();};
  window.Content=Box(T("Checking today’s goals…",15,ChatInk,true,true),ChatPaper);
  window.Show();
  var box=await ReadDailyGoals();
  if(dailyEditor!=window)return;
  window.Content=GoalForm(window,now,box);
  window.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
 }
 UIElement GoalForm(Window window,DateTime date,Mailbox box){
  string day=GoalDay(date);
  bool linked=box.accepted&&box.paired&&box.goalsDay==day&&box.myGoals!=null&&!String.IsNullOrEmpty(box.room);
  bool hasLocal=a.privateGoalDay==day&&a.privateGoals!=null;
  bool useShared=linked&&box.myGoals.Length>0&&(a.shareMorningGoals||!hasLocal);
  var initial=useShared?box.myGoals:hasLocal?a.privateGoals:new DailyGoal[0];
  var fields=new TextBox[10];
  var checks=new CheckBox[10];
  var progress=T("",13,ChatAccent,true);
  var list=new StackPanel();
  var share=new CheckBox{Content="Share today’s list with my partner",FontSize=14,
   Margin=new Thickness(0,5,0,5),IsChecked=linked&&a.shareMorningGoals&&(!hasLocal||useShared)};
  share.Foreground=C(ChatInk);share.IsEnabled=linked;
  var info=T("",12,ChatDim);
  var save=Btn("Save",delegate{},ChatAccent,ChatAction,39);
  Action update=delegate{
   int count=0,done=0;
   for(int i=0;i<10;i++){
    if(String.IsNullOrWhiteSpace(fields[i].Text))continue;
    count++;if(checks[i].IsChecked==true)done++;
   }
   progress.Text=done+" of "+count+" done";
   save.Content=share.IsChecked==true?"Save & share":"Save privately";
   info.Text=!linked?"Room unavailable · saves on this PC only.":share.IsChecked==true?
    "Your partner can see the list and your checkmarks in Room.":
    box.myGoals.Length>0?"Saving privately removes today’s list from Room.":"Only on this PC.";
  };
  for(int i=0;i<10;i++){
   int index=i;
   var item=i<initial.Length?initial[i]:null;
   var field=fields[i]=Input(item==null?"":item.text,100);
   field.Background=C(ChatSurface);field.BorderBrush=C(ChatEdge);field.Foreground=C(ChatInk);field.CaretBrush=C(ChatInk);
   var check=checks[i]=new CheckBox{IsChecked=item!=null&&item.done,Content=(i+1).ToString("00"),Width=49,
    VerticalAlignment=VerticalAlignment.Center,Foreground=C(ChatDim),VerticalContentAlignment=VerticalAlignment.Center};
   System.Windows.Automation.AutomationProperties.SetName(field,"Goal "+(i+1));
   System.Windows.Automation.AutomationProperties.SetName(check,"Complete goal "+(i+1));
   check.IsEnabled=!String.IsNullOrWhiteSpace(field.Text);
   field.TextChanged+=delegate{check.IsEnabled=!String.IsNullOrWhiteSpace(field.Text);if(!check.IsEnabled)check.IsChecked=false;update();};
   field.KeyDown+=delegate(object sender,KeyEventArgs ev){
    if(ev.Key==Key.Enter&&index<9){ev.Handled=true;fields[index+1].Focus();}
   };
   check.Click+=delegate{update();};
   var row=new DockPanel{Margin=new Thickness(0,0,0,5)};
   row.Children.Add(check);row.Children.Add(field);list.Children.Add(row);
  }
  share.Click+=delegate{update();};update();
  list.Children.Add(Gap(12));
  list.Children.Add(T("Partner’s goals",16,ChatInk,true));list.Children.Add(Gap(6));
  if(!linked||box.partnerGoals==null||box.partnerGoals.Length==0)
   list.Children.Add(T(linked?"No goals shared today.":"Connect to Room to see your partner’s goals.",13,ChatDim));
  else foreach(var goal in box.partnerGoals)
   list.Children.Add(T((goal.done?"✓  ":"○  ")+goal.text,14,goal.done?ChatAccent:ChatInk));
  var header=Stack(Pair(T("Today’s goals",21,ChatInk,true),progress),Gap(4),
    T(date.ToString("ddd, d MMM",CultureInfo.InvariantCulture)+"  ·  IST     /     Up to 10 goals",13,ChatDim),Gap(14));
  var cancel=Btn("Close",()=>window.Close(),ChatSubtle,ChatInk,39);
  var footer=Stack(Gap(8),share,info,Gap(10),Row(cancel,save));
  var root=new DockPanel{Margin=new Thickness(18)};
  DockPanel.SetDock(header,Dock.Top);DockPanel.SetDock(footer,Dock.Bottom);
  root.Children.Add(header);root.Children.Add(footer);root.Children.Add(Scroll(list));
  bool writing=false;
  window.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs ev){if(writing&&!exiting)ev.Cancel=true;};
  save.Click+=async delegate{
   if(writing)return;
   if(GoalDay(Engine.India(Engine.Now()))!=day){info.Text="A new day has started. Reopen Today’s goals.";return;}
   var items=fields.Select((field,i)=>new DailyGoal{text=field.Text.Trim(),done=checks[i].IsChecked==true})
    .Where(item=>item.text.Length>0).ToArray();
   bool publish=share.IsChecked==true;
   writing=true;root.IsEnabled=false;
   try{
    if(linked&&(publish||box.myGoals.Length>0)){
     var result=await WriteDailyGoals(box,day,publish?items:new DailyGoal[0]);
     if(!result.accepted){info.Text=String.IsNullOrEmpty(result.error)?"Room changed. Reopen goals.":result.error;return;}
    }
    if(linked)a.shareMorningGoals=publish;
    a.privateGoalDay=publish?"":day;a.privateGoals=publish?new DailyGoal[0]:items;
    a.morningAsked=day;a.morningLater=0;
    if(!Store.Save(a)){info.Text="Couldn’t save on this PC. Try again.";return;}
    writing=false;window.Close();CoachCheer();
   }finally{writing=false;root.IsEnabled=true;}
  };
  return root;
 }
 static void CheckDailyGoals(){
  var cat=new Cat(true);
  var state=cat.a;
  long start=new DateTimeOffset(2027,1,2,5,0,0,TimeSpan.FromMinutes(330)).ToUnixTimeMilliseconds();
  Require(state.shareMorningGoals&&MorningDue(state,start)&&MorningDue(state,start-1),"early launch");
  Require(MorningDue(state,start+9*3600000)&&MorningDue(state,start+18*3600000),"afternoon or evening launch");
  state.morningAsked="2027-01-02";
  Require(!MorningDue(state,start+3600000)&&MorningDue(state,start+86400000),"once per IST day");
  state.morningAsked="";state.morningLater=start+900000;
  Require(!MorningDue(state,start+899999)&&MorningDue(state,start+900000),"morning snooze");
  state.morningGoals=false;
  Require(!MorningDue(state,start+86400000),"disable morning prompt");
  var date=Engine.India(start);
  var box=new Mailbox{accepted=true,paired=true,room="fixture",goalsDay=GoalDay(date),
   myGoals=new[]{new DailyGoal{text="Finish ray optics",done=true},new DailyGoal{text="Check my diagrams"}},
   partnerGoals=new[]{new DailyGoal{text="Solve five questions"}}};
  var window=new Window();
  var form=cat.GoalForm(window,date,box);
  var controls=CoachControls(form).ToArray();
  var fields=controls.OfType<TextBox>().ToArray();
  Require(fields.Length==10&&fields[0].Text=="Finish ray optics"&&fields.All(f=>f.MaxLength==100),"ten editable goals");
  Require(controls.OfType<TextBlock>().Any(t=>t.Text.Contains("Solve five questions")),"partner goals read only");
  fields[0].Clear();
  Require(controls.OfType<TextBlock>().Any(t=>t.Text=="0 of 1 done"),"goal count follows edits");
  Draw(form,470,680,"daily-goals");
  state.morningGoals=true;state.morningLater=0;
  Draw(cat.Page(10),432,708,"pet-features");
  cat.MakeMini(true);
  cat.e.Tick(start);cat.ShowMorningCard();
  Require(MorningDue(state,start)&&cat.checkIn!=null,"showing is not acknowledgement");
  var snooze=CoachControls(cat.checkIn.Content as DependencyObject).OfType<Button>().Single(b=>Equals(b.Content,"In 15 min"));
  snooze.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(cat.checkIn==null&&!MorningDue(state,start)&&MorningDue(state,start+900000),"card snooze action");
  cat.e.Tick(start+900000);cat.ShowMorningCard();cat.EndCard();
  Require(!MorningDue(state,cat.e.time)&&MorningDue(state,cat.e.time+900000),"interrupted prompt retries");
  cat.e.Tick(start+9*3600000);cat.ShowMorningCard();
  Require(CoachControls(cat.checkIn.Content as DependencyObject).OfType<TextBlock>().Any(t=>t.Text.Contains("GOOD AFTERNOON")),"afternoon prompt");
  CoachControls(cat.checkIn.Content as DependencyObject).OfType<Button>().Single(b=>Equals(b.Content,"Skip today")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(!MorningDue(state,cat.e.time)&&MorningDue(state,start+86400000),"explicit skip only today");
  cat.mini.Close();
  window.Close();
 }
}
}
