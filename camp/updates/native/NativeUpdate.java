package org.minehealth.camp;

import android.app.*;
import android.content.*;
import android.content.pm.*;
import android.net.Uri;
import android.os.*;
import android.provider.Settings;
import android.widget.Toast;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.Arrays;
import java.util.concurrent.atomic.AtomicBoolean;

public final class NativeUpdate extends BroadcastReceiver {
    private static final AtomicBoolean busy = new AtomicBoolean();
    private static volatile long nextCheck;
    private static Intent confirmation;
    private static boolean waitingPermission;
    private static volatile boolean downloaded,automatic;
    private static final String RESUME="camp-update-resume";
    private static final int UPDATED=30717;

    private static volatile int session = -1;
    private static final Handler ui = new Handler(Looper.getMainLooper());

    private static volatile String phase="idle";
    private static volatile long checked;
    private static volatile int targetVersion;
    static String status(Camp activity) throws org.json.JSONException {
        return new org.json.JSONObject().put("current",NativeFeed.CURRENT).put("manual",true).put("auto",automatic).put("phase",phase)
            .put("checked",checked).put("target",targetVersion)
            .put("allowed",activity.getPackageManager().canRequestPackageInstalls()).toString();
    }

    // Do not retain an Activity between checks, or wake a background phone.
    private static final Runnable periodic = () -> {
        Camp activity=Camp.current.get();
        if (activity!=null && activity.hasWindowFocus()) resume(activity);
    };
    private static void schedule(long delay) {
        nextCheck=SystemClock.elapsedRealtime()+delay;
        ui.removeCallbacks(periodic);
        ui.postDelayed(periodic,delay);
    }

    static void resume(Camp activity) {
        activity.getSystemService(NotificationManager.class).cancel(UPDATED);
        if (confirmation!=null) {
            Intent intent=confirmation;
            confirmation=null;
            try { activity.startActivity(intent); } catch (Exception ignored) { session=-1; phase="error"; }
            return;
        }
        if (waitingPermission) {
            waitingPermission=false;
            if (activity.getPackageManager().canRequestPackageInstalls()) start(activity,true,false);
            return;
        }
        if (downloaded || SystemClock.elapsedRealtime()<nextCheck) return;
        start(activity,false,false);
    }

    static void apply(Camp activity,int target) {
        if (automatic && "ready".equals(phase) && target==targetVersion && activity.hasWindowFocus())
            start(activity,true,false);
    }

    static void manual(Camp activity,boolean install,int target) {
        if (!activity.hasWindowFocus()) return;
        if (install && (!downloaded || target!=targetVersion || target<=NativeFeed.CURRENT)) return;
        // Checking alone must never install an APK, even if one is cached.
        start(activity,install,true);
    }

    private static void start(Camp activity,boolean installCached,boolean manual) {
        if (session!=-1 || !busy.compareAndSet(false,true)) return;
        downloaded=false;
        automatic=false;
        int expected=installCached ? targetVersion : 0;
        targetVersion=0;
        checked=System.currentTimeMillis();
        phase="checking";
        new Thread(() -> {
            try { check(activity,expected,manual); }
            catch (Exception ex) { phase="error"; android.util.Log.w("Minehealth","Native update unavailable",ex); }
            finally {
                // A slow download must never consume the only scheduled retry.
                schedule(NativeFeed.CHECK_INTERVAL_MS);
                busy.set(false);
            }
        },"Camp update").start();
    }
    private static void check(Camp activity,int expected,boolean manual) throws Exception {
        File file=new File(activity.getCacheDir(),"native-update.apk");
        File meta=new File(activity.getCacheDir(),"native-update.txt");
        String[] fields=null;
        if (meta.isFile() && file.isFile()) {
            try {
                String[] cached=new String(Files.readAllBytes(meta.toPath()),StandardCharsets.UTF_8).split("\n");
                if (NativeFeed.verify(cached)>NativeFeed.CURRENT &&
                    NativeFeed.hash(Files.readAllBytes(file.toPath())).equals(cached[2])) fields=cached;
            } catch (Exception ignored) {}
        }
        if (fields==null) { file.delete(); meta.delete(); expected=0; }
        if (expected==0) {
            int cached=fields==null ? 0 : NativeFeed.verify(fields);
            try {
                byte[] manifest=NativeFeed.fetch(".txt?check="+checked,2048);
                String[] offered=new String(manifest,StandardCharsets.UTF_8).split("\n");
                int version=NativeFeed.verify(offered);
                // A missing file during an install requires another confirmation.
                if (NativeFeed.shouldDownload(cached,version)) {
                    targetVersion=version;
                    phase="downloading";
                    byte[] apk=NativeFeed.decode(offered,NativeFeed.fetch(".bin?v="+offered[1],32*1024*1024));
                    File tmp=new File(activity.getCacheDir(),"native-update.apk.tmp");
                    Files.write(tmp.toPath(),apk);
                    Files.move(tmp.toPath(),file.toPath(),java.nio.file.StandardCopyOption.REPLACE_EXISTING);
                    fields=offered;
                    Files.write(meta.toPath(),manifest);
                    automatic=!manual;
                    downloaded=true;
                    phase="ready";
                    ui.post(() -> {
                        if (activity.hasWindowFocus())
                            Toast.makeText(activity,manual?"Update ready in App updates.":"Update ready. Camp will install it when idle.",Toast.LENGTH_LONG).show();
                    });
                    return;
                }
                if (fields==null) { phase="current"; return; }
            } catch (Exception ex) {
                if (fields==null || NativeFeed.verify(fields)!=cached) throw ex;
                // The previously verified APK is still available while offline.
            }
        }
        targetVersion=NativeFeed.verify(fields);
        PackageManager pm=activity.getPackageManager();
        PackageInfo info=pm.getPackageArchiveInfo(file.getPath(),PackageManager.GET_SIGNATURES);
        PackageInfo here=pm.getPackageInfo(activity.getPackageName(),PackageManager.GET_SIGNATURES);
        if (info==null || !here.packageName.equals(info.packageName) || info.versionCode!=NativeFeed.verify(fields)
            || info.versionCode<=here.versionCode || here.signatures==null || !Arrays.equals(here.signatures,info.signatures)) {
            file.delete(); meta.delete(); phase="error"; return;
        }
        if (expected!=targetVersion) { automatic=!manual; downloaded=true; phase="ready"; return; }
        if (!activity.hasWindowFocus()) { automatic=!manual; downloaded=true; phase="ready"; return; }
        if (!pm.canRequestPackageInstalls()) {
            downloaded=true;
            phase="permission";
            ui.post(() -> {
                if (!activity.hasWindowFocus()) return;
                new AlertDialog.Builder(activity).setTitle("Camp update ready")
                    .setMessage("Allow Minehealth to install its signed updates on this phone? You can change this later in Android settings.")
                    .setNegativeButton("Later",null).setPositiveButton("Open settings",(dialog,which) -> {
                        waitingPermission=true;
                        try { activity.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                            Uri.parse("package:"+activity.getPackageName()))); }
                        catch (Exception e) { waitingPermission=false; }
                    }).show();
            });
            return;
        }
        phase="installing";
        PackageInstaller installer=pm.getPackageInstaller();
        PackageInstaller.SessionParams params=new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
        params.setAppPackageName(here.packageName);
        params.setSize(file.length());
        if (Build.VERSION.SDK_INT>=31)
            params.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);
        int id=installer.createSession(params);
        try (PackageInstaller.Session target=installer.openSession(id)) {
            try (InputStream in=new FileInputStream(file); OutputStream out=target.openWrite("base.apk",0,file.length())) {
                byte[] bytes=new byte[65536];
                int n;
                while ((n=in.read(bytes))!=-1) out.write(bytes,0,n);
                target.fsync(out);
            }
            Intent result=new Intent(activity,NativeUpdate.class).setAction("org.minehealth.bosstrail.UPDATE");
            int flags=PendingIntent.FLAG_UPDATE_CURRENT | (Build.VERSION.SDK_INT>=31 ? PendingIntent.FLAG_MUTABLE : 0);
            if (!activity.hasWindowFocus() || Camp.current.get()!=activity) {
                installer.abandonSession(id);
                automatic=!manual; downloaded=true; phase="ready";
                return;
            }
            // A system replacement kills this process. Only resume a recent
            // foreground installation of the precise version we requested.
            if (!activity.getSharedPreferences(RESUME,0).edit().putInt("version",targetVersion)
                    .putLong("time",System.currentTimeMillis()).commit()) throw new IOException();
            session=id;
            target.commit(PendingIntent.getBroadcast(activity,id,result,flags).getIntentSender());
        } catch (Exception e) {
            session=-1;
            activity.getSharedPreferences(RESUME,0).edit().clear().apply();
            installer.abandonSession(id);
            throw e;
        }
    }
    private static void replaced(Context context) {
        SharedPreferences state=context.getSharedPreferences(RESUME,0);
        long age=System.currentTimeMillis()-state.getLong("time",0);
        int version=state.getInt("version",0);
        state.edit().clear().apply();
        if (version!=NativeFeed.CURRENT || age<0 || age>120000) return;
        Camp current=Camp.current.get();
        if (current!=null && current.hasWindowFocus()) return;
        Intent open=new Intent(context,Camp.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
        // Some Android versions silently decline background activity starts.
        // The notification is removed as soon as Camp regains focus.
        NotificationManager nm=context.getSystemService(NotificationManager.class);
        if (nm.areNotificationsEnabled()) {
            String channel="camp-updates";
            nm.createNotificationChannel(new NotificationChannel(channel,"App updates",NotificationManager.IMPORTANCE_LOW));
            PendingIntent tap=PendingIntent.getActivity(context,0,open,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
            nm.notify(UPDATED,new Notification.Builder(context,channel)
                .setSmallIcon(context.getApplicationInfo().icon).setContentTitle("Minehealth updated")
                .setContentText("Tap to return to Camp").setContentIntent(tap).setAutoCancel(true).build());
        }
        try { context.startActivity(open); }
        catch (RuntimeException e) { android.util.Log.i("Minehealth","Android requires a tap to reopen Camp"); }
    }
    public void onReceive(Context context,Intent result) {
        if (Intent.ACTION_MY_PACKAGE_REPLACED.equals(result.getAction())) { replaced(context); return; }
        if (!"org.minehealth.bosstrail.UPDATE".equals(result.getAction())) return;
        int status=result.getIntExtra(PackageInstaller.EXTRA_STATUS,PackageInstaller.STATUS_FAILURE);
        if (status==PackageInstaller.STATUS_PENDING_USER_ACTION) {
            phase="confirm";
            confirmation=result.getParcelableExtra(Intent.EXTRA_INTENT);
            Camp activity=Camp.current.get();
            if (activity!=null && activity.hasWindowFocus()) resume(activity);
            return;
        }
        session=-1;
        downloaded=status!=PackageInstaller.STATUS_SUCCESS;
        phase=status==PackageInstaller.STATUS_SUCCESS?"installed":"postponed";
        if (status!=PackageInstaller.STATUS_SUCCESS) {
            context.getSharedPreferences(RESUME,0).edit().clear().apply();
            Toast.makeText(context,"Camp update postponed. Your current version is still installed.",Toast.LENGTH_LONG).show();
        }
    }
}
