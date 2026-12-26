using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
namespace Miso {
public partial class Cat {
 static Dictionary<string,object> Record(Dictionary<string,object> records,string id){
   if(!records.ContainsKey(id))records[id]=new Dictionary<string,object>();
   return (Dictionary<string,object>)records[id];
 }
 static string MergedBackup(string raw,State s,out List<string> ticks){
   var doc=Store.Json().Deserialize<Dictionary<string,object>>(raw);
   if(doc["schema"] as string!="focusdesk.dec25.1")throw new InvalidDataException();
   var rec=(Dictionary<string,object>)doc["records"];
   var slots=(Dictionary<string,object>)doc["slots"];
   ticks=new List<string>();
   foreach(var x in Engine.All){
    var r=Record(rec,x.id);
    if((r.ContainsKey("done")&&object.Equals(r["done"],true))||(s.done.Contains(x.id)&&!slots.ContainsKey(x.id)))ticks.Add(x.id);
   }
   foreach(var item in slots){
    var original=item.Value as string;
    if(original==null||!Engine.All.Any(x=>x.id==original&&!x.optional)||!Engine.All.Any(x=>x.id==item.Key&&x.optional))throw new InvalidDataException();
    if(ticks.Contains(item.Key)&&!ticks.Contains(original))ticks.Add(original);
    if(ticks.Contains(original)&&!ticks.Contains(item.Key))ticks.Add(item.Key);
   }
   foreach(string id in ticks)Record(rec,id)["done"]=true;
   doc["timer"]=null;
   return Store.Json().Serialize(doc);
 }
 void MergeDesk(){
   var dia=new OpenFileDialog{Title="Select a December 25 Focusdesk backup",Filter="Focusdesk progress|*.json"};
   if(dia.ShowDialog(panel)!=true)return;
   try{
    if(new FileInfo(dia.FileName).Length>2000000)throw new InvalidDataException();
    List<string> ticks;
    var result=MergedBackup(File.ReadAllText(dia.FileName),a,out ticks);
    if(!Confirm("Combine completion marks from both apps? This keeps all previous ticks and saves a new Focusdesk backup. Import the new file in Focusdesk Settings to finish."))return;
    var save=new SaveFileDialog{FileName="Focusdesk-Merged.json",Filter="Focusdesk progress|*.json"};
    if(save.ShowDialog(panel)!=true)return;
    if(string.Equals(save.FileName,dia.FileName,StringComparison.OrdinalIgnoreCase)){Tell("Choose a new filename to keep the original.");return;}
    File.WriteAllText(save.FileName,result);a.done=a.done.Union(ticks).ToList();Update();Tell("Ticks merged. Import your new backup in Focusdesk.");
   }catch{Tell("Choose a matching Focusdesk JSON export and a writable destination.");}
 }
}
}
