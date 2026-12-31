using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Miso {
static class LecturePlan {
 // A private local override. Never bundle a personal calendar with an update.
 internal static Day[] Read(string file,bool edited=false){
  try{
   if(!File.Exists(file)||new FileInfo(file).Length>1048576)return null;
   var days=Store.Json().Deserialize<Day[]>(File.ReadAllText(file));
   if(days==null||days.Length==0||days.Length>90)return null;
   var ids=new HashSet<string>();
   DateTime previous=DateTime.MinValue;
   foreach(var day in days){
    DateTime date;
    if(!DateTime.TryParseExact(day.date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)||
       date<=previous||day.entries.Length<1||day.entries.Length>48||day.note==null||day.brief==null)return null;
    previous=date;
    int end=0;
    foreach(var b in day.entries){
     if(!(b.id.StartsWith("custom-lecture-")||edited&&(b.id.StartsWith("custom-")||b.id.StartsWith("example-")))||!ids.Add(b.id)||
       b.start<end||b.end>1440||b.end<=b.start||b.name==null||b.shortName==null||b.task==null||
       b.subject==null||b.@ref==null||!new[]{"study","break","exam"}.Contains(b.kind))return null;
     end=b.end;
    }
   }
   if(days[0].pcm!=null){
    if(!days[0].pcm.Valid(days))return null;
   }else if(ids.Any(id=>id.StartsWith("custom-lecture-pb-")))return null;
   return days;
  }catch{return null;}
 }
 internal static string Embed(string file){
  string source=Store.Read(file);
  if(!Engine.PrivatePlan)return source;
  var json=Store.Json();
  return source.Replace(json.Serialize(json.DeserializeObject(Store.Read("plan"))),
   json.Serialize(Engine.Days).Replace("<",@"\u003c").Replace(">",@"\u003e").Replace("&",@"\u0026"));
 }
}
public partial class Cat {
 bool Learning{get{return e.slot!=null&&(e.slot.phase=="learn"||Pack!=null&&!e.ProtectedTime)&&e.slot.kind=="study"&&e.slot.id.StartsWith("custom-lecture-");}}
 string LessonCue(){
  if(Pack!=null)return CurrentStep();
  double minutes=(e.ist.TimeOfDay.TotalMinutes-e.slot.start)*120/(e.slot.end-e.slot.start);
  return minutes<50?"Open the lecture. Pause and draw one idea in your notebook.":
   minutes<80?"Follow one worked example. Pause before each new line.":
   minutes<110?"If you followed the example, cover it and try one yourself. Otherwise finish that example.":
   "Correct one line and note where to start next time. Keep your break.";
 }
 static void CheckTimetableCopy(){
  var original=CampForest.Bus.Home;
  string temp=Path.Combine(Path.GetTempPath(),"miso-timetable-"+Guid.NewGuid().ToString("N"));
  var baseline=Engine.Days;
  try{
   CampForest.Bus.Home=temp;
   var block=new Entry{id="custom-lecture-test",name="Practice",shortName="Practice",subject="",task="",@ref="",start=500,end=600,kind="study"};
   var schedule=new[]{new Day{date="2031-02-12",brief="",note="",entries=new[]{block}}};
   string text=Store.Json().Serialize(schedule);
   CampForest.Bus.MirrorPlan("0",text);
   Require(Engine.LoadLectures()&&Engine.Days[0].entries[0].start==500,"live calendar");
   Require(!Engine.LoadLectures(),"same calendar ignored");
   CampForest.Bus.MirrorPlan("0","[]");
   Require(!Engine.LoadLectures()&&Engine.Days[0].entries[0].start==500,"invalid copy preserves schedule");
   block.start=540;
   File.WriteAllText(CampForest.Bus.Location("lecture-plan.json"),Store.Json().Serialize(schedule));
   Require(Engine.LoadLectures()&&Engine.Days[0].entries[0].start==540,"new private source wins");
   bool stale=false;
   try{CampForest.Bus.MirrorPlan("0",text);}catch(IOException){stale=true;}
   Require(stale,"stale edit rejected");
   File.Delete(CampForest.Bus.Location("lecture-plan.json"));
   CampForest.Bus.MirrorPlan("0","");
   Require(Engine.LoadLectures()&&!Engine.PrivatePlan&&Engine.Days.Length==baseline.Length,"restore bundled calendar");
  }finally{
   CampForest.Bus.Home=original;
   if(Directory.Exists(temp))Directory.Delete(temp,true);
  }
 }
 static void CheckLectures(){
  CheckPcm();
  CheckTimetableCopy();
  string bundled=Store.Json().Serialize(Store.Json().DeserializeObject(Store.Read("plan")));
  Require(Store.Read("desk").Contains(bundled)&&Store.Read("phone").Contains(bundled),"embedded plan matches templates");
  var d=new Day{date="2031-02-12",note="",brief="",entries=new[]{
   new Entry{id="custom-lecture-one",kind="study",start=480,end=600,name="Lesson",shortName="",subject="",task="",@ref=""},
   new Entry{id="custom-lecture-two",kind="break",start=600,end=620,name="Rest",shortName="",subject="",task="",@ref=""}}};
  string path=Path.GetTempFileName();
  try{
   File.WriteAllText(path,Store.Json().Serialize(new[]{d}));
   Require(LecturePlan.Read(path).Length==1,"lecture plan accepted");
   d.entries[1].start=590;
   File.WriteAllText(path,Store.Json().Serialize(new[]{d}));
   Require(LecturePlan.Read(path)==null,"overlapping plan rejected");
  }finally{File.Delete(path);}
 }
}
}
