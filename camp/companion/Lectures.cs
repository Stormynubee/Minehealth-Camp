using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Miso {
static class LecturePlan {
 // A private local override. Never bundle a personal calendar with an update.
 internal static Day[] Read(string file){
  try{
   if(!File.Exists(file)||new FileInfo(file).Length>512000)return null;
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
     if(!b.id.StartsWith("custom-lecture-",StringComparison.Ordinal)||!ids.Add(b.id)||
       b.start<end||b.end>1440||b.end<=b.start||b.name==null||b.shortName==null||b.task==null||
       b.subject==null||b.@ref==null||!new[]{"study","break","exam"}.Contains(b.kind))return null;
     end=b.end;
    }
   }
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
 internal static string Hold(Day day,double minute,bool focus){
  if(day==null||day.entries.Length==0||!day.entries[0].id.StartsWith("custom-lecture-"))return "";
  var rows=day.entries;
  int stop=rows.Last().end;
  if(minute<rows[0].start||minute>=stop)return "";
  if(focus)return "Moonrise opens after focus, during your next break.";
  int examEnd=rows.Where(x=>x.kind=="exam").Select(x=>x.end).DefaultIfEmpty(0).Max();
  if(minute>=examEnd&&rows.Any(x=>x.kind=="break"&&x.start<=minute&&minute<x.end))return "";
  var next=rows.FirstOrDefault(x=>x.kind=="break"&&x.start>=examEnd&&x.start>minute);
  return "Chat opens at "+Entry.Format(next==null?stop:next.start)+" IST.";
 }
}
public partial class Cat {
 bool Learning{get{return e.slot!=null&&e.slot.phase=="learn"&&e.slot.kind=="study"&&e.slot.id.StartsWith("custom-lecture-");}}
 string ChatLockMessage{get{
  if(!Engine.PrivatePlan)return "";
  var now=Engine.Now();
  var ist=Engine.India(now);
  var today=Engine.Days.FirstOrDefault(x=>x.date==ist.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
  var v=Current();
  return LecturePlan.Hold(today,ist.TimeOfDay.TotalMinutes,v.phase=="focus"&&v.end>now);
 }}
 bool ChatLocked{get{return ChatLockMessage!="";}}
 string LessonCue(){
  double minutes=e.ist.TimeOfDay.TotalMinutes-e.slot.start;
  return minutes<50?"Open the lecture. Pause and draw one idea in your notebook.":
   minutes<80?"Follow one worked example. Pause before each new line.":
   minutes<110?"If you followed the example, cover it and try one yourself. Otherwise finish that example.":
   "Correct one line and note where to start next time. Keep your break.";
 }
 static void CheckLectures(){
  string bundled=Store.Json().Serialize(Store.Json().DeserializeObject(Store.Read("plan")));
  Require(Store.Read("desk").Contains(bundled)&&Store.Read("phone").Contains(bundled),"embedded plan matches templates");
  var d=new Day{date="2031-02-12",note="",brief="",entries=new[]{
   new Entry{id="custom-lecture-one",kind="study",start=480,end=600,name="Lesson",shortName="",subject="",task="",@ref=""},
   new Entry{id="custom-lecture-two",kind="break",start=600,end=620,name="Rest",shortName="",subject="",task="",@ref=""}}};
  string path=Path.GetTempFileName();
  try{
   File.WriteAllText(path,Store.Json().Serialize(new[]{d}));
   Require(LecturePlan.Read(path).Length==1&&LecturePlan.Hold(d,599.99,false).Contains("10:00")&&
    LecturePlan.Hold(d,600,false)==""&&LecturePlan.Hold(d,600,true)!=""&&LecturePlan.Hold(d,620,false)=="","lecture boundaries");
   d.entries[1].start=590;
   File.WriteAllText(path,Store.Json().Serialize(new[]{d}));
   Require(LecturePlan.Read(path)==null,"overlapping plan rejected");
  }finally{File.Delete(path);}
 }
}
}
