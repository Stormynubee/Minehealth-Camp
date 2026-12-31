package org.minehealth.camp;
import android.app.*;
import android.app.usage.*;
import android.content.*;
import android.os.*;
import java.util.*;

public final class Grove extends Service {
 static final String CHANNEL="focus-guard-1";
 static final int PIN=333;
 static boolean allowed(Context c){
  return c.getSystemService(AppOpsManager.class).checkOpNoThrow(AppOpsManager.OPSTR_GET_USAGE_STATS,android.os.Process.myUid(),c.getPackageName())==AppOpsManager.MODE_ALLOWED;
 }
 private static final Set<String> APPS=new HashSet<>(Arrays.asList("com.google.android.youtube","com.instagram.android","com.discord","com.google.android.apps.youtube.kids","com.reddit.frontpage","com.zhiliaoapp.musically","com.snapchat.android","com.roblox.client"));
 private static final Set<String> BROWSERS=new HashSet<>(Arrays.asList("com.android.chrome","org.mozilla.firefox","com.brave.browser","com.opera.browser","com.microsoft.emmx","com.sec.android.app.sbrowser","com.duckduckgo.mobile.android"));
 static boolean tracked(String pkg,boolean browsers,Set<String> extra){
  if(pkg==null||pkg.equals("org.minehealth.camp"))return false;
  return APPS.contains(pkg)||(browsers&&BROWSERS.contains(pkg))||extra.contains(pkg);
 }
 final Handler timer=new Handler(Looper.getMainLooper());
 long start,since,cool,until,previous,poll;
 boolean flagged,browsers;
 Set<String> extra=Collections.emptySet();
 String session="";
 boolean joint;
 public IBinder onBind(Intent i){return null;}
 public int onStartCommand(Intent i,int flags,int id){
  if(i==null||"stop".equals(i.getAction())){stopSelf();return START_NOT_STICKY;}
  NotificationManager nm=getSystemService(NotificationManager.class);
  nm.createNotificationChannel(new NotificationChannel(CHANNEL,"Focus reminder running",NotificationManager.IMPORTANCE_LOW));
  PendingIntent open=PendingIntent.getActivity(this,321,new Intent(this,Camp.class).setAction(i.getBooleanExtra("joint",false)?"forest":"focus"),Bell.FLAGS);
  PendingIntent stop=PendingIntent.getService(this,322,new Intent(this,Grove.class).setAction("stop"),Bell.FLAGS);
  startForeground(PIN,new Notification.Builder(this,CHANNEL).setContentTitle("Minehealth · Focus reminders")
    .setContentText("Checking selected apps on this phone").setSmallIcon(android.R.drawable.ic_menu_recent_history)
    .setOngoing(true).setContentIntent(open).addAction(new Notification.Action.Builder(null,"Stop",stop).build()).build());
  start=previous=System.currentTimeMillis();
  joint=i.getBooleanExtra("joint",false);session=i.getStringExtra("session");until=i.getLongExtra("until",0);
  browsers=i.getBooleanExtra("browsers",false);
  String packages=i.getStringExtra("extra");
  extra=packages==null?Collections.emptySet():new HashSet<>(Arrays.asList(packages.split(",")));
  flagged=false;since=0;
  timer.removeCallbacks(tick);timer.post(tick);return START_NOT_STICKY;
 }
 final Runnable tick=new Runnable(){public void run(){
  try{
   long now=System.currentTimeMillis();
   if(until<=now||until>start+91*60000||!allowed(Grove.this)||!getSystemService(NotificationManager.class).areNotificationsEnabled()){stopSelf();return;}
   boolean live=getSystemService(PowerManager.class).isInteractive()&&!getSystemService(KeyguardManager.class).isKeyguardLocked();
   if(!live||now-previous>12000){flagged=false;since=0;}
   else{
    UsageEvents stream=getSystemService(UsageStatsManager.class).queryEvents(previous,now);
    UsageEvents.Event ev=new UsageEvents.Event();
    while(stream!=null&&stream.hasNextEvent()){
     stream.getNextEvent(ev);
     if(ev.getEventType()==UsageEvents.Event.MOVE_TO_FOREGROUND){
      flagged=tracked(ev.getPackageName(),browsers,extra);
      if(!flagged)since=0;
     }else if(ev.getEventType()==UsageEvents.Event.MOVE_TO_BACKGROUND&&tracked(ev.getPackageName(),browsers,extra)){flagged=false;since=0;}
    }
    if(flagged&&since==0)since=now;
    if(flagged&&now-since>=30000&&now>=cool){
     cool=now+300000;
     Bell.grove(Grove.this,"Your sapling is waiting. Ready to return?",joint?323:326);
     Camp.signal("drift",session);
    }
   }
   if(now-poll>=6000){poll=now;Camp.signal("guard-poll",session);}
   previous=now;timer.postDelayed(this,2000);
  }catch(Exception ignored){stopSelf();}
 }};
 public void onDestroy(){timer.removeCallbacks(tick);stopForeground(true);Camp.signal("guard-stopped",session);super.onDestroy();}
}
