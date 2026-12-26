using System;
using System.IO;
public class Wifi{
 public static void Main(){
 Minehealth.Relay relay=null;
 string line;
 while((line=Console.ReadLine())!=null){
  if(line=="quit")break;
  string[] args=line.Split(' ');
  if(relay==null)relay=new Minehealth.Relay(args[0],args[1],body=>Console.WriteLine(body),true);
  else relay.Body=args[1];
  Console.WriteLine("ready");
 }
 if(relay!=null)relay.Stop();
 }
}
