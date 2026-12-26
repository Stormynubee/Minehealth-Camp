using System;using System.Net;using System.Text;using System.IO;
class TestRelay{
public static int Main(){
 string got=null;string sample="MH2."+new String('a',300);
 var r=new Minehealth.Relay("0123456789ab",sample,value=>got=value,true);
 try{using(var client=new WebClient()){
 client.Proxy=null;string result=client.UploadString("http://127.0.0.1:48763/pair/0123456789ab","POST",sample+"b");
 if(result!=sample||got!=sample+"b")throw new Exception("relay mismatch");
 Console.WriteLine("PASS PC LAN exchange on loopback");return 0;
 }}finally{r.Stop();}
}}
