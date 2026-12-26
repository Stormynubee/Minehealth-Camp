package org.minehealth.camp;

import android.accessibilityservice.AccessibilityService;
import android.content.*;
import android.app.KeyguardManager;
import android.os.*;
import android.view.accessibility.*;
import android.widget.Toast;
import java.util.*;
import org.json.*;

/** The user switches this on in Android Settings. It never sends screen content to Camp. */
public final class ShortsGuard extends AccessibilityService {
 static volatile boolean running;
 static final String KEY="board_guard";
 static SharedPreferences settings(Context c){return c.getSharedPreferences(KEY,MODE_PRIVATE);}
 static boolean consent(Context c){return settings(c).getBoolean("consentV1",false);}
 static JSONObject state(Context c)throws Exception{
  SharedPreferences p=settings(c);
  return new JSONObject().put("running",running&&consent(c)).put("enabled",p.getBoolean("enabled",true))
   .put("social",p.getBoolean("social",false)).put("events",new JSONArray(p.getString("events","[]")))
   .put("pending",p.getString("pending","")).put("expires",p.getLong("expires",0));
 }
 static void configure(Context c,JSONObject cmd)throws Exception{
  SharedPreferences p=settings(c);
  SharedPreferences.Editor edit=p.edit();
  if(cmd.has("enabled"))edit.putBoolean("enabled",cmd.getBoolean("enabled"));
  if(cmd.has("social"))edit.putBoolean("social",cmd.getBoolean("social"));
  if(cmd.has("social")&&!cmd.optBoolean("social")||cmd.has("release")&&
     cmd.optString("release").equals(p.getString("pending",""))){
   edit.remove("pending").remove("expires").putLong("grace",System.currentTimeMillis()+15000);
  }
  JSONArray ack=cmd.optJSONArray("ack");
  if(ack!=null){
   Set<String> ids=new HashSet<>();
   for(int i=0;i<ack.length();i++)ids.add(ack.getString(i));
   JSONArray old=new JSONArray(p.getString("events","[]")),remain=new JSONArray();
   for(int i=0;i<old.length();i++)if(!ids.contains(old.getJSONObject(i).getString("id")))remain.put(old.get(i));
   edit.putString("events",remain.toString());
  }
  edit.apply();
 }
 final Handler h=new Handler(Looper.getMainLooper());
 final Runnable check=()->{try{inspect();}catch(RuntimeException ignored){previous=0;}};
 boolean monitor;
 long lastBack=-4000,lastJump=-4000,previous,spent,healTime;
 int limit=ShortsRules.threshold(Math.random());
 final Runnable pulse=new Runnable(){public void run(){
  if(!running||!monitor)return;
  try{inspect();}catch(RuntimeException ignored){}
  if(monitor)h.postDelayed(this,1200);
 }};
 @Override protected void onServiceConnected(){
  if(!consent(this)){
   Toast.makeText(this,"Open Minehealth > Boards > Guard to review access first.",Toast.LENGTH_LONG).show();
   disableSelf();return;
  }
  running=true;monitor=true;h.removeCallbacks(pulse);h.post(pulse);Camp.signal("guard-refresh","");}
 @Override public void onDestroy(){running=false;h.removeCallbacksAndMessages(null);Camp.signal("guard-refresh","");super.onDestroy();}
 @Override public void onInterrupt(){previous=0;}
 @Override public void onAccessibilityEvent(AccessibilityEvent e){
  if(!consent(this)||e==null||e.getPackageName()==null)return;
  String p=e.getPackageName().toString();
  if(ShortsRules.YT.equals(p)||ShortsRules.browser(p)||ShortsRules.social(p)){
   if(!monitor){monitor=true;h.postDelayed(pulse,1200);}
   h.removeCallbacks(check);h.postDelayed(check,75);
  }
 }
 boolean isShort(AccessibilityNodeInfo root,boolean browser){
  ArrayDeque<AccessibilityNodeInfo> queue=new ArrayDeque<>();
  queue.add(root);
  int count=0;
  try{
   while(!queue.isEmpty()&&++count<=340){
    AccessibilityNodeInfo n=queue.remove();
    try{
     if(!n.isVisibleToUser())continue;
     String id=n.getViewIdResourceName();
     if(browser){
      if(ShortsRules.urlBar(id)&&!n.isFocused()&&ShortsRules.address(n.getText()))return true;
     }else if(ShortsRules.player(id,n.isSelected())||ShortsRules.selectedTab(n.isSelected(),n.getContentDescription()))return true;
     int size=n.getChildCount();
     for(int i=0;i<size&&queue.size()<340;i++){AccessibilityNodeInfo child=n.getChild(i);if(child!=null)queue.add(child);}
    }finally{if(n!=root)n.recycle();}
   }
  }finally{for(AccessibilityNodeInfo n:queue)if(n!=root)n.recycle();}
  return false;
 }
 void record(String kind,boolean gate){
  try{
   SharedPreferences p=settings(this);
   long now=System.currentTimeMillis();String id=UUID.randomUUID().toString();
   JSONArray events=new JSONArray(p.getString("events","[]"));
   if(events.length()>=200)events.remove(0);
   events.put(new JSONObject().put("id",id).put("at",now).put("kind",kind));
   SharedPreferences.Editor e=p.edit().putString("events",events.toString());
   if(gate)e.putString("pending",id).putLong("expires",now+ShortsRules.EXPIRY);
   if(kind.equals("shorts"))e.putLong("lastShort",now);
   e.apply();Camp.signal("guard-refresh","");
  }catch(Exception ignored){}
 }
 void interruptFeed(long now){
  if(now-lastJump<1800)return;
  lastJump=now;
  performGlobalAction(GLOBAL_ACTION_HOME);
  try{startActivity(new Intent(this,Camp.class).setAction("boards").addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_SINGLE_TOP));}
  catch(Exception ignored){Toast.makeText(this,"Open Minehealth for one question.",Toast.LENGTH_SHORT).show();}
 }
 void inspect(){
  if(!consent(this)){monitor=false;previous=spent=healTime=0;disableSelf();return;}
  long t=SystemClock.elapsedRealtime(),wall=System.currentTimeMillis(),delta=t-previous;previous=0;
  if(!getSystemService(PowerManager.class).isInteractive()||getSystemService(KeyguardManager.class).isKeyguardLocked()){monitor=false;return;}
  SharedPreferences p=settings(this);
  boolean block=p.getBoolean("enabled",true),toll=p.getBoolean("social",false);
  if(!toll){spent=healTime=0;}
  if(!block&&!toll){monitor=false;return;}
  AccessibilityNodeInfo r=getRootInActiveWindow();if(r==null)return;
  try{
   String pkg=String.valueOf(r.getPackageName());
   if(!(toll&&ShortsRules.social(pkg))&&!(block&&(ShortsRules.YT.equals(pkg)||ShortsRules.browser(pkg)))){monitor=false;return;}
   if(toll&&ShortsRules.social(pkg)){
    if(p.getLong("grace",0)>wall)return;
    if(p.getLong("expires",0)>wall&&!p.getString("pending","").isEmpty()){interruptFeed(t);return;}
    previous=t;
    if(delta>0&&delta<4500){spent+=delta;healTime+=delta;}
    if(healTime>=ShortsRules.HEAL){healTime-=ShortsRules.HEAL;record("heal",false);}
    if(spent>=limit){spent=0;previous=0;limit=ShortsRules.threshold(Math.random());record("toll",true);interruptFeed(t);}
    return;
   }
   if(!block||t-lastBack<850||(!ShortsRules.YT.equals(pkg)&&!ShortsRules.browser(pkg)))return;
   if(!isShort(r,ShortsRules.browser(pkg)))return;
   boolean repeat=t-lastBack<3500;lastBack=t;
   if(repeat||!performGlobalAction(GLOBAL_ACTION_BACK))performGlobalAction(GLOBAL_ACTION_HOME);
   if(wall-p.getLong("lastShort",0)>120000)record("shorts",false);
   if(!repeat)Toast.makeText(this,"Shorts closed. Your question is ready.",Toast.LENGTH_SHORT).show();
  }finally{r.recycle();}
 }
}

