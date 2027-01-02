package org.minehealth.camp;
import android.app.*;
import android.content.*;
import android.net.Uri;
import android.os.*;
import android.media.*;
import java.util.*;
import org.json.*;

public class Bell extends BroadcastReceiver {
 static final String CHANNEL="camp-daily-v2";
 static final int FLAGS=PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE;
 static PendingIntent intent(Context c,String id,String command){
  return PendingIntent.getBroadcast(c,0,new Intent(c,Bell.class).setAction(command).setData(new Uri.Builder().scheme("camp").authority("alarm").appendPath(id).build()),FLAGS);
 }
 static boolean precise(Context c){return Build.VERSION.SDK_INT<31||c.getSystemService(AlarmManager.class).canScheduleExactAlarms();}
 static void schedule(Context c,PendingIntent pi,long when){
  AlarmManager am=c.getSystemService(AlarmManager.class);
  if(precise(c))try{am.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pi);return;}catch(SecurityException ignored){}
  am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pi);
 }
 static long next(String time,long now){
  Calendar cal=Calendar.getInstance(TimeZone.getTimeZone("Asia/Kolkata"));cal.setTimeInMillis(now);
  cal.set(Calendar.HOUR_OF_DAY,Integer.parseInt(time.substring(0,2)));cal.set(Calendar.MINUTE,Integer.parseInt(time.substring(3,5)));
  cal.set(Calendar.SECOND,0);cal.set(Calendar.MILLISECOND,0);
  if(cal.getTimeInMillis()<=now)cal.add(Calendar.DAY_OF_YEAR,1);
  return cal.getTimeInMillis();
 }
 static SharedPreferences prefs(Context c){return c.getSharedPreferences("camp-bells",0);}
 static synchronized void update(Context c,JSONArray list)throws Exception{
  JSONObject previous=new JSONObject(prefs(c).getString("alarms","{}")),result=new JSONObject();
  for(int i=0;i<list.length();i++){
   JSONObject r=list.getJSONObject(i);String id=r.getString("id"),time=r.getString("time");
   if(time.matches("([01][0-9]|2[0-3]):[0-5][0-9]"))result.put(id,time);
  }
  AlarmManager am=c.getSystemService(AlarmManager.class);
  for(Iterator<String> it=previous.keys();it.hasNext();){
   String id=it.next();if(!previous.getString(id).equals(result.optString(id))){
    am.cancel(intent(c,id,"daily"));am.cancel(intent(c,id,"ring"));c.getSystemService(NotificationManager.class).cancel(id,10);
   }}
  prefs(c).edit().putString("alarms",result.toString()).apply();restore(c);
 }
 static void restore(Context c)throws Exception{
  for(String a:new String[]{"focusDone","restDone"}){
   long t=prefs(c).getLong(a,0);if(t>System.currentTimeMillis())schedule(c,intent(c,"timer",a),t);
  }
  JSONObject o=new JSONObject(prefs(c).getString("alarms","{}"));
  for(Iterator<String> it=o.keys();it.hasNext();){String id=it.next();schedule(c,intent(c,id,"daily"),next(o.getString(id),System.currentTimeMillis()));}
 }
 static boolean validTimer(long now,long end){return end>now&&end<=now+181*60000L;}
 static void timer(Context c,long end,boolean rest){
  long now=System.currentTimeMillis();
  if(!validTimer(now,end))end=0;
  prefs(c).edit().putLong("focusDone",rest?0:end).putLong("restDone",end==0?0:rest?end:end+1200000).apply();
  for(String a:new String[]{"focusDone","restDone"}){
   PendingIntent p=intent(c,"timer",a);c.getSystemService(AlarmManager.class).cancel(p);
   long t=prefs(c).getLong(a,0);if(t>now)schedule(c,p,t);
  }
 }
 static void grove(Context c,String text,int id){
  NotificationManager nm=c.getSystemService(NotificationManager.class);if(!nm.areNotificationsEnabled())return;
  String channel="camp-trees-v1";
  nm.createNotificationChannel(new NotificationChannel(channel,"Focus and grove",NotificationManager.IMPORTANCE_HIGH));
  PendingIntent open=PendingIntent.getActivity(c,id,new Intent(c,Camp.class).setAction(id==325||id==326?"focus":"forest"),FLAGS);
  nm.notify(id,new Notification.Builder(c,channel).setContentTitle("Minehealth").setContentText(text).setContentIntent(open).setAutoCancel(true)
   .setTimeoutAfter(120000).setVisibility(Notification.VISIBILITY_PRIVATE).setSmallIcon(android.R.drawable.ic_menu_recent_history).build());
 }
 static boolean waterReminder(String id){return id!=null&&id.matches("water-(count-)?[0-9]{1,2}");}
 static void alert(Context c,String id){
  boolean water=waterReminder(id);
  NotificationManager nm=c.getSystemService(NotificationManager.class);
  NotificationChannel ch=new NotificationChannel(CHANNEL,"Daily alarms",NotificationManager.IMPORTANCE_HIGH);
  ch.setSound(RingtoneManager.getDefaultUri(RingtoneManager.TYPE_ALARM),new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_ALARM).build());
  ch.enableVibration(true);ch.setLockscreenVisibility(Notification.VISIBILITY_PRIVATE);nm.createNotificationChannel(ch);
  PendingIntent open=PendingIntent.getActivity(c,1,new Intent(c,Camp.class).setAction("alarm"),FLAGS);
  Notification n=new Notification.Builder(c,CHANNEL).setSmallIcon(android.R.drawable.ic_lock_idle_alarm)
   .setContentTitle("Minehealth").setContentText(water?"Water break. Pause for a sip if you like.":"A reminder is due. Tap to see your list.").setContentIntent(open)
   .setVisibility(Notification.VISIBILITY_PRIVATE).setAutoCancel(true).setCategory(Notification.CATEGORY_ALARM)
   .setTimeoutAfter(90000).addAction(new Notification.Action.Builder(null,"Snooze 5 min",intent(c,id,"snooze")).build())
   .addAction(new Notification.Action.Builder(null,"Dismiss",intent(c,id,"dismiss")).build()).build();
  if(!water)n.flags|=Notification.FLAG_INSISTENT;
  nm.notify(id,10,n);
 }
 public void onReceive(Context c,Intent i){
  try{
   String action=i.getAction();if(i.getData()==null){restore(c);return;}
   String id=i.getData().getLastPathSegment();NotificationManager nm=c.getSystemService(NotificationManager.class);
   if("focusDone".equals(action)||"restDone".equals(action)){
    long when=prefs(c).getLong(action,0),late=System.currentTimeMillis()-when;
    if(when>0&&late>=0&&late<300000){
     prefs(c).edit().remove(action).apply();
     grove(c,"focusDone".equals(action)?"Your tree grew. Take a 20-minute break.":"Break finished. Ready for another round?",325);
    }
    return;
   }
   if("dismiss".equals(action)||"snooze".equals(action)){
    nm.cancel(id,10);if("snooze".equals(action))schedule(c,intent(c,id,"ring"),System.currentTimeMillis()+300000);return;}
   String time=new JSONObject(prefs(c).getString("alarms","{}")).optString(id);
   if(time.isEmpty()&&!"_test".equals(id))return;
   if("daily".equals(action))schedule(c,intent(c,id,"daily"),next(time,System.currentTimeMillis()));
   alert(c,id);
  }catch(Exception ignored){}
 }
}
