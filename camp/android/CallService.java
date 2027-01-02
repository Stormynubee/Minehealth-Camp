package org.minehealth.camp;

import android.app.*;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.media.*;
import android.os.*;

// Capture and signaling belong to the live Camp WebView. Never restart a call
// after process death, or start capture from a notification or an incoming ring.
public final class CallService extends Service {
 static final int ID=30730;
 static final String CHANNEL="camp-calls";
 AudioManager audio;
 AudioFocusRequest focus;
 boolean changedMode;
 public IBinder onBind(Intent i){return null;}

 public int onStartCommand(Intent intent,int flags,int id){
  Camp camp=Camp.current.get();
  if(intent==null||camp==null||!camp.callRunning){
   stopSelf(id);
   return START_NOT_STICKY;
  }
  if("hangup".equals(intent.getAction())){
   camp.endCall(true);
   return START_NOT_STICKY;
  }
  try{
   getSystemService(NotificationManager.class).createNotificationChannel(
     new NotificationChannel(CHANNEL,"Ongoing calls",NotificationManager.IMPORTANCE_LOW));
   PendingIntent open=PendingIntent.getActivity(this,ID,new Intent(this,Camp.class),PendingIntent.FLAG_IMMUTABLE);
   PendingIntent end=PendingIntent.getService(this,ID,new Intent(this,CallService.class).setAction("hangup"),PendingIntent.FLAG_IMMUTABLE);
   Notification.Builder builder=new Notification.Builder(this,CHANNEL)
     .setSmallIcon(android.R.drawable.sym_call_incoming).setContentTitle("Minehealth")
     .setContentText(camp.callVideo?"Video call in progress":"Voice call in progress")
     .setCategory(Notification.CATEGORY_CALL).setVisibility(Notification.VISIBILITY_PRIVATE)
     .setContentIntent(open).setOngoing(true).setOnlyAlertOnce(true)
     .addAction(new Notification.Action.Builder(null,"Hang up",end).build());
   if(Build.VERSION.SDK_INT>=31)builder.setForegroundServiceBehavior(Notification.FOREGROUND_SERVICE_IMMEDIATE);
   Notification notice=builder.build();
   if(Build.VERSION.SDK_INT>=30){
    int types=ServiceInfo.FOREGROUND_SERVICE_TYPE_MICROPHONE;
    if(camp.callCamera)types|=ServiceInfo.FOREGROUND_SERVICE_TYPE_CAMERA;
    startForeground(ID,notice,types);
   }else startForeground(ID,notice);
  }catch(RuntimeException denied){
   camp.endCall(true);
   stopSelf(id);
   return START_NOT_STICKY;
  }
  // Let Android/WebRTC choose the earpiece or connected headset and follow
  // device changes. Forcing speakerphone can leak a call when a headset connects.
  if(audio==null){
   audio=getSystemService(AudioManager.class);
   focus=new AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN_TRANSIENT)
     .setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_VOICE_COMMUNICATION)
       .setContentType(AudioAttributes.CONTENT_TYPE_SPEECH).build()).build();
   if(audio.requestAudioFocus(focus)==AudioManager.AUDIOFOCUS_REQUEST_GRANTED
     &&audio.getMode()==AudioManager.MODE_NORMAL){
    audio.setMode(AudioManager.MODE_IN_COMMUNICATION);
    changedMode=true;
   }
  }
  return START_NOT_STICKY;
 }
 public void onDestroy(){
  if(changedMode&&audio.getMode()==AudioManager.MODE_IN_COMMUNICATION)audio.setMode(AudioManager.MODE_NORMAL);
  if(focus!=null)audio.abandonAudioFocusRequest(focus);
  super.onDestroy();
 }
}
