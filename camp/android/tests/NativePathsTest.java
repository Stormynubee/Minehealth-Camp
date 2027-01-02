package org.minehealth.camp;

import java.io.OutputStream;
import java.util.*;

// Run on the host JVM with the app classes and Android SDK android.jar on the classpath.
public final class NativePathsTest {
 static void check(boolean value){if(!value)throw new AssertionError();}
 static final class Sink extends OutputStream {
  final String body;
  int position;
  boolean flushed;
  Sink(String body){this.body=body;}
  public void write(int b){throw new AssertionError("Expected bulk writes");}
  public void write(byte[] bytes,int offset,int length){
   check(length<=16384);
   for(int i=0;i<length;i++)check(bytes[offset+i]==body.charAt(position++));
  }
  public void flush(){flushed=true;}
  public void close(){throw new AssertionError("Response socket closed");}
 }
 public static void main(String[] args)throws Exception{
  check(Bell.validTimer(0,120*60000L)&&Bell.validTimer(0,180*60000L));
  check(!Bell.validTimer(0,190*60000L)&&!Bell.validTimer(100,99));
  check(Bell.waterReminder("water-8")&&Bell.waterReminder("water-count-12"));
  check(!Bell.waterReminder("medical")&&!Bell.waterReminder("water-other"));
  for(int length:new int[]{5,16383,16384,16385,12582912}){
   StringBuilder body=new StringBuilder(length).append("MH2.");
   while(body.length()<length)body.append("Aa9+/=.".charAt(body.length()%7));
   Sink sink=new Sink(body.toString());
   Camp.writePairBody(sink,sink.body);
   check(sink.flushed&&sink.position==length);
  }
  Set<String> extra=new HashSet<>(Arrays.asList("org.minehealth.camp","com.example","com.android.chrome"));
  check(!Grove.tracked(null,true,extra));
  check(!Grove.tracked("org.minehealth.camp",true,extra));
  check(Grove.tracked("com.discord",false,extra));
  check(Grove.tracked("com.example",false,extra));
  check(!Grove.tracked("com.example.other",true,extra));
  check(Grove.tracked("com.android.chrome",false,extra));
  check(!Grove.tracked("org.mozilla.firefox",false,extra));
  check(Grove.tracked("org.mozilla.firefox",true,extra));
  System.out.println("Pair body and focus package checks passed");
 }
}
