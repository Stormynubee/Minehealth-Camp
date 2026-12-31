using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Miso {
public class PcmQuestion {
 public string code,subject,chapter,topic,priority,session,note,retry,meta,prompt,answer,plot;
 public int marks,qPage,keyPage;
}
public class PcmStep { public int start,end; public string label; }
public class PcmGuide { public string title,body,check; }
public class PcmPaper { public string subject,paper,scheme,syllabus; }
public class PcmPack {
 public PcmQuestion[] bank;
 public PcmGuide[] starters,guide;
 public PcmPaper[] papers;
 static bool Official(string url){
  return Regex.IsMatch(url,@"\Ahttps://cbseacademic\.nic\.in/web_material/[\w./%-]+\.pdf\z");
 }
 public bool Valid(Day[] days){
  if(bank.Length!=300||papers.Length!=6||starters.Length!=3||guide.Length>12)return false;
  if(!papers.All(p=>p.subject!=null&&Official(p.paper)&&Official(p.scheme)&&Official(p.syllabus)))return false;
  if(!starters.Concat(guide).All(g=>g.title!=null&&g.body!=null)||starters.Any(g=>g.check==null))return false;
  var ids=bank.ToDictionary(q=>q.code);
  foreach(var q in bank){
   if(!Regex.IsMatch(q.code,@"\A[PCM]([1-9][0-9]?|100)\z")||q.marks<1||q.marks>5||q.qPage<1||q.keyPage<1||
    q.subject!=(q.code[0]=='P'?"Physics":q.code[0]=='C'?"Chemistry":"Maths")||
    new[]{q.prompt,q.answer,q.topic,q.chapter,q.meta,q.session}.Any(String.IsNullOrEmpty)||
    q.note==null||q.retry==null||(q.plot!=null&&(q.plot.Length>150000||!q.plot.StartsWith("iVBORw0KGgo"))))return false;
  }
  foreach(var b in days.SelectMany(d=>d.entries)){
   if(b.retryCodes==null||b.retryCodes.Any(c=>!bank.Any(q=>q.code==c))||!b.id.StartsWith("custom-lecture-pb-")||b.phase==null||b.steps.Length>16||b.credit<0||b.credit>b.end-b.start)return false;
   foreach(var code in b.questions)if(ids[code].priority!="Essential"||!ids.Remove(code))return false;
   foreach(var code in b.extras)if(ids[code].priority!="Optional"||!ids.Remove(code))return false;
   int at=b.start;
   foreach(var step in b.steps){
    if(step.start!=at||step.end<=at||step.label==null)return false;
    at=step.end;
   }
   if(b.steps.Length>0&&at!=b.end)return false;
  }
  return ids.Values.All(q=>q.priority=="Deferred");
 }
}
public partial class Cat {
 // Optional private fixture in the isolated --self-test directory.
 static void CheckPcm(){
  const string file="qa/lecture-plan.json";
  if(!File.Exists(file))return;
  var days=LecturePlan.Read(file);
  Require(days!=null&&days.Length==16&&days[0].pcm!=null,"PCM read");
  var original=Engine.Days;
  try{
   Engine.Days=days;
   var c=new Cat(true);
   foreach(var d in days){
    long midnight=DateTimeOffset.Parse(d.date+"T00:00:00+05:30").ToUnixTimeMilliseconds();
    foreach(var b in d.entries){
     c.e.Tick(midnight+b.start*60000L);
     Require(c.e.slot==b&&c.e.Left==(b.end-b.start)*60000L,"PCM boundary");
     if(b.phase=="Mock"||b.kind!="study")Require(c.e.ProtectedTime&&!c.e.OnDuty,"PCM quiet");
     if(b.steps.Length>0)Require(c.CurrentStep().StartsWith(b.steps[0].label),"PCM pacing");
     if(b.kind=="study")c.PcmBlock(b);
    }
    c.planIndex=Array.IndexOf(days,d);c.PlanPage();
   }
   c.PcmPage();
   foreach(var q in Pack.bank)c.QuestionPage(q);
   var bad=Pack.bank[0];string key=bad.answer;
   bad.answer="";Require(!Pack.Valid(days),"PCM missing answer");bad.answer=key;
   long firstMorning=DateTimeOffset.Parse(days[0].date+"T00:00:00+05:30").ToUnixTimeMilliseconds();
   c.e.Tick(firstMorning+(days[0].entries.First(b=>b.kind=="study").start+3)*60000L);
   Require(c.CurrentStep().Contains("diagnostic"),"PCM first step");
   c.FocusPage();
  }finally{Engine.Days=original;}
 }
 static PcmPack Pack{get{return Engine.Days[0].pcm;}}
 string pcmSearch="",pcmSubject="",pcmPriority="";
 PcmQuestion reading;
 TextBlock pacing;
 void LoadPack(){
  var dialog=new Microsoft.Win32.OpenFileDialog{Title="Choose the private PCM schedule",Filter="Camp schedule|*.json"};
  if(dialog.ShowDialog(panel)!=true)return;
  string temp=null;
  try{
   string path=CampForest.Bus.Location("lecture-plan.json");
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   temp=path+"."+Guid.NewGuid()+".tmp";
   File.Copy(dialog.FileName,temp);
   var days=LecturePlan.Read(temp);
   if(days==null||days[0].pcm==null){Tell("Invalid PCM schedule. The current plan is unchanged.");return;}
   if(!Confirm("Use this plan in Miso and Minehealth? It will sync to your paired devices when Minehealth reopens. The previous file is backed up and past ticks stay saved."))return;
   File.SetLastWriteTimeUtc(temp,DateTime.UtcNow);
   if(File.Exists(path))File.Replace(temp,path,path+"."+DateTime.UtcNow.Ticks+".bak");
   else File.Move(temp,path);
   Engine.UseLectures(days);
   planIndex=-1;reading=null;e.Tick(Engine.Now());Open(4);
   if(Linked)RequestCamp("pcm-load");
   Tell("PCM loaded. Reopen Minehealth if its schedule has not refreshed.");
  }catch{Tell("Could not load this schedule. Check the file and storage.");}
  finally{try{if(temp!=null)File.Delete(temp);}catch{}}
 }
 static Expander Fold(string title,UIElement content){
  return new Expander{Header=T(title,14,Teal,true),Content=content,Margin=new Thickness(0,5,0,5)};
 }
 static UIElement Guide(PcmGuide g){
  return Fold(g.title,Stack(T(g.body),String.IsNullOrEmpty(g.check)?null:Fold("Check after attempting",T(g.check))));
 }
 Button Resource(string title,string url){
  return Btn(title,()=>{try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch{Tell("Open the offline copy in CBSE-mocks.zip.");}},Mint,Ink,34,12);
 }
 UIElement PaperLinks(PcmPaper p,string phase){
  return Stack(T(p.subject,14,Ink,true),Gap(4),phase=="Mock"?Resource("Sample paper",p.paper):phase=="Mark"?(UIElement)Resource("Marking scheme",p.scheme):
    Row(Resource("Paper",p.paper),Resource("Scheme",p.scheme),Resource("Syllabus",p.syllabus)),Gap(6));
 }
 void ShowBank(PcmQuestion q=null){reading=q;Open(8);}
 Button QuestionLink(string code){
  var q=Pack.bank.First(x=>x.code==code);
  return Btn(T(q.code+" · "+q.topic+" · "+q.marks+(q.marks==1?" mark":" marks"),14,Ink,true),()=>ShowBank(q),Mint);
 }
 UIElement PcmBlock(Entry b){
  var p=Stack();
  if(b.steps.Length>0)p.Children.Add(Fold(b.credit+" active minutes · pacing",Stack(b.steps.Select(s=>T(Entry.Format(s.start)+"–"+Entry.Format(s.end)+"  "+s.label)).ToArray())));
  if(e.day!=null&&e.day.edited&&(b.questions.Contains("P61")||b.phase=="Split"))
   p.Children.Add(T("Follow the live pacing above. The guide retains its original times.",13,Muted));
  if(b.questions.Contains("P61"))p.Children.Add(Guide(Pack.starters[0]));
  if(b.phase=="Split")foreach(var g in Pack.starters.Skip(1))p.Children.Add(Guide(g));
  if(b.questions.Length>0)p.Children.Add(T("After NCERT and a model",13,Teal,true));
  foreach(var code in b.questions){p.Children.Add(Gap(4));p.Children.Add(QuestionLink(code));}
  if(b.extras.Length>0)p.Children.Add(Fold("Optional · replace repetition only",Stack(b.extras.Select(QuestionLink).ToArray())));
  if(b.phase=="Mock"||b.phase=="Mark")foreach(var paper in Pack.papers.Where(x=>x.subject.StartsWith(b.subject=="Maths"?"Mathematics":b.subject)))
   p.Children.Add(PaperLinks(paper,b.phase));
  return p;
 }
 string CurrentStep(){
  if(Pack==null||e.slot==null||a.mode!="plan")return "";
  double now=e.ist.TimeOfDay.TotalMinutes;
  var step=e.slot.steps.FirstOrDefault(s=>s.start<=now&&now<s.end);
  return step==null?"":step.label+" · until "+Entry.Format(step.end);
 }
 UIElement PcmPage(){
  if(reading!=null)return QuestionPage(reading);
  var search=Input(pcmSearch,100);
  var subjects=new ComboBox{ItemsSource=new[]{"All subjects","Physics","Chemistry","Maths"},SelectedItem=pcmSubject==""?"All subjects":pcmSubject};
  var priorities=new ComboBox{ItemsSource=new[]{"All priorities","Essential","Optional","Deferred"},SelectedItem=pcmPriority==""?"All priorities":pcmPriority};
  var results=Stack();
  Action update=()=>{
   results.Children.Clear();
   pcmSearch=search.Text;
   pcmSubject=subjects.SelectedIndex>0?(string)subjects.SelectedItem:"";
   pcmPriority=priorities.SelectedIndex>0?(string)priorities.SelectedItem:"";
   var term=pcmSearch.Trim();
   var rows=Pack.bank.Where(q=>(pcmSubject==""||pcmSubject==q.subject)&&(pcmPriority==""||pcmPriority==q.priority)&&
    (Regex.IsMatch(term,@"^[PCMpcm]\d+$")?String.Equals(term,q.code,StringComparison.OrdinalIgnoreCase):
    (q.code+" "+q.chapter+" "+q.topic+" "+q.prompt).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
   results.Children.Add(T(rows.Length+" questions",13,Muted));
   int offset=0;
   Action more=null;
   more=()=>{
    foreach(var q in rows.Skip(offset).Take(20)){
     results.Children.Add(Gap(7));results.Children.Add(QuestionLink(q.code));
     results.Children.Add(T(q.chapter+" · "+q.priority+" · "+q.session,12,Muted));
    }
    offset+=20;
    if(offset<rows.Length)results.Children.Add(Btn("More questions",()=>{results.Children.RemoveAt(results.Children.Count-1);more();}));
   };
   more();
  };
  search.TextChanged+=delegate{update();};subjects.SelectionChanged+=delegate{update();};priorities.SelectionChanged+=delegate{update();};update();
  return Padded(Pair(T("PCM 300",20,Ink,true),Btn("Day plan",()=>Open(4))),
   Fold("Study methods and diagnostics",Stack(Pack.starters.Concat(Pack.guide).Select(Guide).ToArray())),
   Fold("Official papers and schemes",Stack(Pack.papers.Select(p=>PaperLinks(p,"")).ToArray())),
   T("Search by ID, chapter, topic or question",13,Muted),search,Gap(6),Row(subjects,priorities),Gap(9),results);
 }
 UIElement QuestionPage(PcmQuestion q){
  var answer=Stack(T(q.answer));
  if(q.plot!=null){
   try{
    var image=new BitmapImage();
    using(var stream=new MemoryStream(Convert.FromBase64String(q.plot))){
     image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=680;image.StreamSource=stream;image.EndInit();image.Freeze();
    }
    answer.Children.Add(new Image{Source=image,MaxWidth=355});
   }catch{answer.Children.Add(T("See PCM-300.pdf page "+q.keyPage));}
  }
  answer.Children.Add(T(q.retry,13,Teal,true));
  return Padded(Row(Btn("Bank",()=>ShowBank()),Btn("Day plan",()=>Open(4))),Gap(12),
   T(q.code+" · "+q.topic,19,Ink,true),T(q.subject+" · "+q.chapter+" · "+q.marks+(q.marks==1?" mark":" marks")),
   T(q.priority+" · "+q.session,14,Teal,true),T(q.meta+" · PCM-300 pp. "+q.qPage+" / "+q.keyPage,12,Muted),
   Gap(9),T(q.note,14,Teal,true),Box(T(q.prompt,16)),Gap(8),
   T("Try on paper and rate confidence before checking.",13,Muted),
   Fold("Reveal worked solution",answer),Gap(9),
   Btn("Score and sync in Minehealth",()=>{if(!RequestCamp("pcm-"+q.code))Tell("Open Minehealth with the same plan to log this attempt.");},Mint));
 }
}
}
