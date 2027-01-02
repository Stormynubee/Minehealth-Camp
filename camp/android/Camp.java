package org.minehealth.camp;
import android.app.*;
import android.view.*;
import android.content.*;
import android.os.*;
import android.net.Uri;
import android.provider.Settings;
import android.webkit.*;
import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import org.json.*;
public final class Camp extends Activity{
 private static final java.util.regex.Pattern ASSET_NAME=java.util.regex.Pattern.compile("[a-z0-9._-]+");
 static final String ORIGIN="https://camp.minehealth.invalid/";
 static java.lang.ref.WeakReference<Camp> current=new java.lang.ref.WeakReference<>(null);
 static void signal(String key,String session){Camp c=current.get();if(c!=null)c.event(key,session);}
 String route(String a){return "boards".equals(a)?"#Boards":"alarm".equals(a)?"#Alarms":"focus".equals(a)?"#Focus":"forest".equals(a)?"#Together":"daily".equals(a)?"#Camp":"";}
 // Keep a pending link in memory only, until the unlocked Sync screen asks for it.
 String pendingPair;
 boolean capturePair(Intent intent){
  if(!Intent.ACTION_VIEW.equals(intent.getAction()))return false;
  String raw=intent.getDataString();
  intent.setData(null);
  if(raw==null)return false;
  String https="https://minehealth-pair.nearbyaccordion128.chatgpt.site/#pair=";
  String app="minehealthcamp://pair/";
  String key=raw.startsWith(https)?raw.substring(https.length()):raw.startsWith(app)?raw.substring(app.length()):"";
  if(!key.matches("[a-f0-9]{32}"))return false;
  pendingPair=key;
  return true;
 }
 static final String CAMERA=android.Manifest.permission.CAMERA,MIC=android.Manifest.permission.RECORD_AUDIO;
 static final int CAPTURE=31;
 PermissionRequest capture;
 boolean asking,visible,callActive,callVideo,callView,callRunning,callCamera;
 static String[] capturePermissions(String[] resources,boolean active,boolean video){
  boolean audio=false,camera=false;
  for(String resource:resources){
   if(PermissionRequest.RESOURCE_AUDIO_CAPTURE.equals(resource)&&!audio&&active)audio=true;
   else if(PermissionRequest.RESOURCE_VIDEO_CAPTURE.equals(resource)&&!camera&&(!active||video))camera=true;
   else return null;
  }
  if(audio&&camera)return new String[]{MIC,CAMERA};
  return audio?new String[]{MIC}:camera?new String[]{CAMERA}:null;
 }
 String[] allowedCapture(PermissionRequest request){
  Uri origin=request.getOrigin();
  String url=web==null?null:web.getUrl();
  if(!visible||isFinishing()||url==null||!url.split("[?#]",2)[0].equals(ORIGIN+"index.html")
    ||!"https".equals(origin.getScheme())||!"camp.minehealth.invalid".equals(origin.getAuthority()))return null;
  return capturePermissions(request.getResources(),callActive,callVideo);
 }
 void finishCapture(boolean granted){
  PermissionRequest pending=capture;capture=null;
  if(pending==null)return;
  String[] required=granted?allowedCapture(pending):null;
  if(required==null){pending.deny();return;}
  for(String permission:required)if(checkSelfPermission(permission)!=0){pending.deny();return;}
  boolean audio=Arrays.asList(required).contains(MIC),camera=Arrays.asList(required).contains(CAMERA);
  boolean addCamera=callActive&&camera&&!callCamera;
  if(addCamera)callCamera=true;
  if(callActive&&(callRunning?addCamera:audio)){
   try{
    startForegroundService(new Intent(this,CallService.class));
    callRunning=true;
    setVolumeControlStream(android.media.AudioManager.STREAM_VOICE_CALL);
   }catch(RuntimeException unavailable){endCall(true);pending.deny();return;}
  }
  ArrayList<String> approved=new ArrayList<>();
  if(audio)approved.add(PermissionRequest.RESOURCE_AUDIO_CAPTURE);
  if(camera)approved.add(PermissionRequest.RESOURCE_VIDEO_CAPTURE);
  pending.grant(approved.toArray(new String[0]));
 }
 void endCall(boolean notify){
  if(!callActive)return;
  callActive=callVideo=callView=callCamera=false;
  web.getSettings().setMediaPlaybackRequiresUserGesture(!breatheView);
  finishCapture(false);
  if(callRunning){
   callRunning=false;
   stopService(new Intent(this,CallService.class));
   setVolumeControlStream(android.media.AudioManager.USE_DEFAULT_STREAM_TYPE);
  }
  if(notify)event("call-end","");
 }
 WebView web; ValueCallback<Uri[]> choose;String export;
 public void onCreate(Bundle b){
  super.onCreate(b);current=new java.lang.ref.WeakReference<>(this);
  getWindow().setStatusBarColor(0xff121729);getWindow().setNavigationBarColor(0xff121729);
  try{
   java.util.List<android.content.pm.ShortcutInfo> actions=new ArrayList<>();
   String[] names={"Board question","Focus timer","Alarms"},ids={"boards","focus","alarm"};
   for(int k=0;k<3;k++)actions.add(new android.content.pm.ShortcutInfo.Builder(this,ids[k]).setShortLabel(names[k]).setIcon(android.graphics.drawable.Icon.createWithResource(this,getApplicationInfo().icon)).setIntent(new Intent(this,Camp.class).setAction(ids[k])).build());
   getSystemService(android.content.pm.ShortcutManager.class).setDynamicShortcuts(actions);
  }catch(Exception ignored){}
  if(Build.VERSION.SDK_INT>=33)setRecentsScreenshotEnabled(false);
  web=new WebView(this);setContentView(web);web.setBackgroundColor(0xff11142a);
  if(Build.VERSION.SDK_INT>=35)getWindow().getDecorView().setOnApplyWindowInsetsListener((v,insets)->{
   android.graphics.Insets t=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime());
   v.setPadding(t.left,t.top,t.right,t.bottom);return WindowInsets.CONSUMED;});
  WebSettings s=web.getSettings();s.setJavaScriptEnabled(true);s.setDomStorageEnabled(true);s.setAllowFileAccess(false);s.setAllowContentAccess(false);
  s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
  web.setWebViewClient(new WebViewClient(){
   public void onPageStarted(WebView w,String url,android.graphics.Bitmap icon){endCall(false);finishCapture(false);}
   public boolean shouldOverrideUrlLoading(WebView w,WebResourceRequest r){return !r.getUrl().toString().startsWith(ORIGIN+"index.html");}
   public WebResourceResponse shouldInterceptRequest(WebView w,WebResourceRequest r){
    Uri u=r.getUrl();if(!u.toString().startsWith(ORIGIN))return null;
    String name=u.getLastPathSegment();
    if(name!=null&&ASSET_NAME.matcher(name).matches()&&!name.contains(".."))try{
     if(name.endsWith(".gif"))return new WebResourceResponse("image/gif",null,getAssets().open(name));
     if(name.endsWith(".ogg"))return new WebResourceResponse("audio/ogg",null,getAssets().open(name));
     return new WebResourceResponse(name.endsWith(".js")?"application/javascript":name.endsWith(".png")?"image/png":"text/html","UTF-8",getAssets().open(name));
    }catch(IOException ignored){}
    return new WebResourceResponse("text/plain","UTF-8",404,"Missing",null,new ByteArrayInputStream(new byte[0]));
   }
  });
  web.setWebChromeClient(new WebChromeClient(){
   public void onPermissionRequest(PermissionRequest request){
    String[] required=allowedCapture(request);
    if(asking||capture!=null||required==null){request.deny();return;}
    capture=request;
    ArrayList<String> missing=new ArrayList<>();
    for(String permission:required)if(checkSelfPermission(permission)!=0)missing.add(permission);
    if(missing.isEmpty())finishCapture(true);
    else{
     asking=true;
     requestPermissions(missing.toArray(new String[0]),CAPTURE);
    }
   }
   public void onPermissionRequestCanceled(PermissionRequest request){if(capture==request)capture=null;}
   public boolean onShowFileChooser(WebView w,ValueCallback<Uri[]> cb,FileChooserParams p){
    if(choose!=null)choose.onReceiveValue(null);choose=cb;
    String type=Arrays.asList(p.getAcceptTypes()).contains("image/*")?"image/*":"*/*";
    try{startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType(type),10);}catch(Exception ex){choose=null;cb.onReceiveValue(null);}return true;}
  });
  web.addJavascriptInterface(new Bridge(),"CampAndroid");
  web.loadUrl(ORIGIN+"index.html"+(capturePair(getIntent())?"#Sync":route(getIntent().getAction())));
 }
 public void onNewIntent(Intent i){
  super.onNewIntent(i);setIntent(i);
  if(capturePair(i))event("pair-ready","");
  else if(!route(i.getAction()).isEmpty())event("route",route(i.getAction()));
 }
 void event(String type,String value){
  runOnUiThread(()->{try{
   JSONObject msg=new JSONObject().put("type",type).put(type.equals("response")?"body":"text",value);
   if(type.equals("permissions"))msg.put("usage",Grove.allowed(this)).put("notify",getSystemService(NotificationManager.class).areNotificationsEnabled()).put("exact",Bell.precise(this));
   if(web!=null)web.evaluateJavascript("window.campEvent && window.campEvent("+msg.toString()+")",null);
  }catch(Exception ignored){}});
 }
 void permissions(){event("permissions","");}
 protected void onStart(){super.onStart();visible=true;}
 protected void onResume(){super.onResume();permissions();try{Bell.restore(this);}catch(Exception ignored){}}
 public void onRequestPermissionsResult(int r,String[] p,int[] g){super.onRequestPermissionsResult(r,p,g);if(r==CAPTURE){asking=false;finishCapture(g.length>0);}permissions();}
 protected void onActivityResult(int r,int code,Intent i){
  super.onActivityResult(r,code,i);Uri url=code==RESULT_OK&&i!=null?i.getData():null;
  if(r==10&&choose!=null){choose.onReceiveValue(url==null?null:new Uri[]{url});choose=null;}
  if(r==20){String data=export;export=null;if(url!=null&&data!=null)new Thread(()->{
    try(OutputStream s=getContentResolver().openOutputStream(url,"wt")){s.write(data.getBytes(StandardCharsets.UTF_8));event("feedback","Backup saved");}
    catch(Exception ex){event("feedback","Could not save backup");}
  }).start();}
 }
 private boolean roomView,breatheView;
 private int priorBars,priorBehavior;
 private void immersivePause(boolean open){
  if(breatheView==open)return;
  breatheView=open;
  WebSettings settings=web.getSettings();
  settings.setMediaPlaybackRequiresUserGesture(!open&&!callActive);
  if(open)web.evaluateJavascript("window.dispatchEvent(new Event('breathe-audio-ready'))",null);
  View decor=getWindow().getDecorView();
  if(Build.VERSION.SDK_INT>=30){
   WindowInsetsController bars=getWindow().getInsetsController();
   if(bars==null)return;
   if(open){
    priorBehavior=bars.getSystemBarsBehavior();
    bars.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
    bars.hide(WindowInsets.Type.systemBars()|WindowInsets.Type.ime());
   }else{
    bars.setSystemBarsBehavior(priorBehavior);
    bars.show(WindowInsets.Type.systemBars());
   }
  }else if(open){
   priorBars=decor.getSystemUiVisibility();
   decor.setSystemUiVisibility(priorBars|View.SYSTEM_UI_FLAG_FULLSCREEN|View.SYSTEM_UI_FLAG_HIDE_NAVIGATION|View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
  }else decor.setSystemUiVisibility(priorBars);
 }
 private static final int STAR=30729;
 public void onBackPressed(){
  if(callView){event("call-back","");return;}
  if(breatheView){event("breathe-close","");return;}
  if(roomView){event("chat-close","");return;}
  if(callActive){moveTaskToBack(true);return;}
  if(web.canGoBack())web.goBack();else moveTaskToBack(true);
 }
 protected void onStop(){
  visible=false;
  if(roomView&&choose==null&&!callActive)event("chat-close","");
  super.onStop();
 }
 void roomStar(boolean lit){
  NotificationManager manager=getSystemService(NotificationManager.class);
  if(!lit){manager.cancel(STAR);return;}
  if(hasWindowFocus()||!getPreferences(MODE_PRIVATE).getBoolean("stars",false)||!manager.areNotificationsEnabled())return;
  if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)return;
  manager.createNotificationChannel(new NotificationChannel("stars","Camp stars",NotificationManager.IMPORTANCE_LOW));
  PendingIntent launch=PendingIntent.getActivity(this,STAR,new Intent(this,Camp.class).setAction("daily"),
    PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE);
  manager.notify(STAR,new Notification.Builder(this,"stars")
    .setSmallIcon(android.R.drawable.btn_star_big_on).setContentTitle("Minehealth").setContentText("✦")
    .setContentIntent(launch).setAutoCancel(true).setOnlyAlertOnce(true)
    .setVisibility(Notification.VISIBILITY_SECRET).build());
 }
 public void onDestroy(){endCall(false);finishCapture(false);stopService(new Intent(this,Grove.class));if(current.get()==this)current.clear();WebView w=web;web=null;if(w!=null)w.destroy();super.onDestroy();}
 void playMeow(){
  if(!roomView||!hasWindowFocus())return;
  android.media.MediaPlayer player=new android.media.MediaPlayer();
  try(android.content.res.AssetFileDescriptor file=getAssets().openFd("meow1.wav")){
   player.setDataSource(file.getFileDescriptor(),file.getStartOffset(),file.getLength());
   player.setVolume(.65f,.65f);
   player.setOnCompletionListener(p->p.release());
   player.setOnErrorListener((p,what,extra)->{p.release();return true;});
   player.setOnPreparedListener(p->{if(roomView&&hasWindowFocus())p.start();else p.release();});
   player.prepareAsync();
  }catch(Exception ignored){player.release();}
 }
 class Bridge{
  @JavascriptInterface public boolean packEmotes(){try(InputStream s=getAssets().open("pack-pepeclap.gif")){return true;}catch(IOException e){return false;}}
  @JavascriptInterface public boolean roomFeatures(){return true;}
  @JavascriptInterface public boolean linkPreviews(){return true;}
  @JavascriptInterface public void post(String raw){
   try{JSONObject m=new JSONObject(raw);String cmd=m.getString("cmd");
    if("sync".equals(cmd)){new Thread(()->pair(m)).start();return;}
    runOnUiThread(()->handle(cmd,m));
   }catch(Exception ignored){}
  }}
 // Only the sender's explicit Send action requests HTML. Never follow redirects,
 // attach session data, or read more than a small prefix of the public page.
 static boolean publicAddress(InetAddress address){
  byte[] bytes=address.getAddress();int first=bytes[0]&255,second=bytes[1]&255;
  if(bytes.length==16)return (first&224)==32&&!(first==32&&second==2);
  return first>0&&first<224&&first!=10&&first!=127&&!(first==100&&second>=64&&second<=127)
   &&!(first==169&&second==254)&&!(first==172&&second>=16&&second<=31)
   &&!(first==192&&(second==0||second==168))&&!(first==198&&(second==18||second==19));
 }
 static String linkMarkup(String address){
  javax.net.ssl.HttpsURLConnection request=null;
  long deadline=SystemClock.elapsedRealtime()+2300;
  try{
   if(address.length()>2100)return "";
   URI uri=new URI(address);
   String host=uri.getHost();
   if(!"https".equals(uri.getScheme())||uri.getRawUserInfo()!=null||host==null||!host.contains(".")
     ||host.matches("[0-9.]+")||host.endsWith(".local")||uri.getPort()!=-1)return "";
   for(InetAddress ip:InetAddress.getAllByName(host))if(!publicAddress(ip))return "";
   if(SystemClock.elapsedRealtime()>=deadline)return "";
   request=(javax.net.ssl.HttpsURLConnection)uri.toURL().openConnection(Proxy.NO_PROXY);
   request.setInstanceFollowRedirects(false);request.setUseCaches(false);
   request.setConnectTimeout(1400);request.setReadTimeout(900);
   request.setRequestProperty("Accept","text/html");
   String type=request.getContentType();
   if(request.getResponseCode()!=200||type==null||!type.split(";",2)[0].trim().equalsIgnoreCase("text/html"))return "";
   try(InputStream stream=request.getInputStream();ByteArrayOutputStream out=new ByteArrayOutputStream()){
    byte[] buffer=new byte[2048];
    while(out.size()<32768&&SystemClock.elapsedRealtime()<deadline){
     int count=stream.read(buffer,0,Math.min(buffer.length,32768-out.size()));
     if(count<0)break;
     out.write(buffer,0,count);
    }
    return android.util.Base64.encodeToString(out.toByteArray(),android.util.Base64.NO_WRAP);
   }
  }catch(Exception ignored){return "";}
  finally{if(request!=null)request.disconnect();}
 }
 boolean previewRunning;
 void previewLink(String id,String address){
  if(!roomView||previewRunning||!id.matches("[0-9]{1,12}"))return;
  previewRunning=true;
  new Thread(()->{
   String body=linkMarkup(address);
   runOnUiThread(()->{
    previewRunning=false;
    try{
     JSONObject msg=new JSONObject().put("type","link-preview").put("id",id).put("body",body);
     if(web!=null)web.evaluateJavascript("window.campEvent && window.campEvent("+msg.toString()+")",null);
    }catch(JSONException ignored){}
   });
  }).start();
 }
 void reviewGuard(){
  AlertDialog.Builder dialog=new AlertDialog.Builder(this)
   .setTitle("Allow the optional Shorts guard?")
   .setMessage("Android Accessibility lets Minehealth inspect screen controls. It checks the YouTube player and visible browser addresses to detect Shorts, then presses Back or Home to leave the feed.\n\nIf you turn on scroll tolls, time in Instagram, Reddit, Snapchat or TikTok can return you to a practice question. This includes time spent messaging.\n\nChecks run on this phone. The guard does not save or send screen text, addresses or app names. Event IDs, types and times are stored locally and included in optional personal sync.\n\nYou can use Camp without this. Stop access in Android Accessibility settings at any time.")
   .setNegativeButton("Cancel",null)
   .setPositiveButton("Agree and open settings",(d,w)->{
    ShortsGuard.settings(this).edit().putBoolean("consentV1",true).apply();
    startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS));
   });
  if(ShortsGuard.consent(this))dialog.setNeutralButton("Withdraw access",(d,w)->{
    ShortsGuard.settings(this).edit().remove("consentV1").remove("pending").remove("expires").apply();
    permissions();
    startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS));
   });
  dialog.show();
 }
 void handle(String cmd,JSONObject m){
 try{switch(cmd){
 case "call-view":callView=m.optBoolean("open");break;
 case "call-active":
  if(!m.optBoolean("active"))endCall(false);
  else if(!callActive){
   if(!visible||isFinishing()){event("call-end","");break;}
   finishCapture(false);
   callActive=true;
   web.getSettings().setMediaPlaybackRequiresUserGesture(false);
   callVideo=m.optBoolean("video");
  }
  break;
 case "pair-check":if(pendingPair!=null)event("pair-ready","");break;
 case "pair-take":
  if(pendingPair!=null){String code=pendingPair;pendingPair=null;event("pair-link",code);}
  break;
 case "focus-clock":Bell.timer(this,m.optLong("end"),m.optBoolean("rest"));break;
 case "leaf":Bell.grove(this,m.optBoolean("cheer")?"Your partner sent a leaf.":"Your partner asked for a little encouragement.",324);break;
 case "board-status":event("board-state",ShortsGuard.state(this).toString());break;
 case "board-config":ShortsGuard.configure(this,m);event("board-state",ShortsGuard.state(this).toString());break;
 case "board-access":reviewGuard();break;
 case "usage":startActivity(new Intent(Settings.ACTION_USAGE_ACCESS_SETTINGS));break;
 case "guard":
  long until=m.optLong("until");
  Intent guard=new Intent(this,Grove.class);
  if(until<=System.currentTimeMillis()){stopService(guard);break;}
  if(!Grove.allowed(this)||!getSystemService(NotificationManager.class).areNotificationsEnabled()){event("guard-stopped",m.optString("session"));break;}
  try{startForegroundService(guard.putExtra("joint",m.optBoolean("joint")).putExtra("until",until).putExtra("session",m.optString("session")).putExtra("browsers",m.optBoolean("browsers")).putExtra("extra",m.optString("extra")));}catch(Exception ignored){event("guard-stopped",m.optString("session"));event("feedback","Open Together to enable reminders.");}
  break;
 case "room-meow":playMeow();break;
 case "breathe-view":
 case "room-view":
  if("breathe-view".equals(cmd))immersivePause(m.optBoolean("open"));
  else roomView=m.optBoolean("open");
  if(roomView||breatheView)getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
  else getWindow().clearFlags(WindowManager.LayoutParams.FLAG_SECURE);
  break;
 case "room-alerts":
  boolean enabled=m.optBoolean("enabled");
  getPreferences(MODE_PRIVATE).edit().putBoolean("stars",enabled).apply();
  if(!enabled)roomStar(false);
  else if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)
   requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},2);
  break;
 case "room-star":roomStar(m.optBoolean("lit"));break;
 case "alarms":Bell.update(this,m.getJSONArray("list"));break;
 case "status":permissions();break;
 case "notify":if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)
  requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},2);
  else startActivity(new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Settings.EXTRA_APP_PACKAGE,getPackageName()));break;
 case "exact":if(Build.VERSION.SDK_INT>=31)startActivity(new Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM,Uri.parse("package:"+getPackageName())));else permissions();break;
 case "test":if(!getSystemService(NotificationManager.class).areNotificationsEnabled()){event("feedback","Enable notifications first");break;}Bell.alert(this,"_test");break;
 case "chime":android.media.RingtoneManager.getRingtone(this,Settings.System.DEFAULT_NOTIFICATION_URI).play();break;
 case "link":Uri u=Uri.parse(m.getString("url"));if("https".equals(u.getScheme())||"http".equals(u.getScheme()))startActivity(new Intent(Intent.ACTION_VIEW,u));break;
 case "link-preview":previewLink(m.getString("id"),m.getString("url"));break;
 case "backup":export=m.getString("body");startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("application/octet-stream").putExtra(Intent.EXTRA_TITLE,"Minehealth.camp"),20);break;
 }}catch(Exception e){event("feedback","Action unavailable. Check phone settings.");}
 }
 // The validated MH2 body is ASCII. Bound temporary encoding buffers even for a 12 MiB transfer.
 static void writePairBody(OutputStream out,String body)throws IOException{
  byte[] chunk=new byte[Math.min(16384,body.length())];
  for(int offset=0;offset<body.length();offset+=chunk.length){
   int size=Math.min(chunk.length,body.length()-offset);
   for(int i=0;i<size;i++)chunk[i]=(byte)body.charAt(offset+i);
   out.write(chunk,0,size);
  }
  out.flush(); // Keep the socket open for the response.
 }
 void pair(JSONObject m){
 try(Socket s=new Socket()){
  String ip=m.getString("ip"),route=m.getString("route"),body=m.getString("body");
  if(body.length()>12582912||!ip.matches("[0-9]{1,3}(\\.[0-9]{1,3}){3}")||!route.matches("[a-f0-9]{12}")||!body.matches("MH2\\.[a-zA-Z0-9+/=.]+"))throw new IOException();
  InetAddress address=InetAddress.getByName(ip);if(!address.isSiteLocalAddress()||!(address instanceof Inet4Address))throw new IOException();
  s.connect(new InetSocketAddress(address,48763),3500);s.setSoTimeout(6000);
  OutputStream out=s.getOutputStream();
  out.write(("POST /pair/"+route+" HTTP/1.1\r\nHost: "+ip+":48763\r\nContent-Length: "+body.length()+"\r\nConnection: close\r\n\r\n").getBytes(StandardCharsets.US_ASCII));
  writePairBody(out,body);
  BufferedReader rd=new BufferedReader(new InputStreamReader(s.getInputStream(),StandardCharsets.US_ASCII));
  if(!"HTTP/1.1 200 OK".equals(rd.readLine()))throw new IOException();
  String line;int len=0;while(!(line=rd.readLine()).isEmpty())if(line.startsWith("Content-Length: "))len=Integer.parseInt(line.substring(16));
  if(len<40||len>12582912)throw new IOException();char[] data=new char[len];int pos=0;while(pos<len){int n=rd.read(data,pos,len-pos);if(n<1)throw new IOException();pos+=n;}
  event("response",new String(data));
 }catch(Exception e){event("response","");}
 }
}
