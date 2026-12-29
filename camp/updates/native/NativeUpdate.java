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
    private static volatile boolean downloaded;

    private static volatile int session = -1;
    private static final Handler ui = new Handler(Looper.getMainLooper());

    private static volatile String phase="idle";
    private static volatile long checked;
    private static volatile int targetVersion;
    static String status(Camp activity) throws org.json.JSONException {
        return new org.json.JSONObject().put("current",NativeFeed.CURRENT).put("manual",true).put("phase",phase)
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
        start(activity,true,false);
    }

    static void manual(Camp activity,boolean install) {
        if (!activity.hasWindowFocus()) return;
        // Checking alone must never install an APK, even if one is cached.
        start(activity,install,true);
    }

    private static void start(Camp activity,boolean installCached,boolean manual) {
        if (session!=-1 || !busy.compareAndSet(false,true)) return;
        schedule(3600000);
        downloaded=false;
        targetVersion=0;
        checked=System.currentTimeMillis();
        phase="checking";
        new Thread(() -> {
            try { check(activity,installCached,manual); }
            catch (Exception ex) { schedule(300000); phase="error"; android.util.Log.w("Minehealth","Native update unavailable",ex); }
            finally { busy.set(false); }
        },"Camp update").start();
    }
    private static void check(Camp activity,boolean installCached,boolean manual) throws Exception {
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
        if (fields==null) {
            file.delete(); meta.delete();
            byte[] manifest=NativeFeed.fetch(manual ? ".txt?check="+checked : ".txt",2048);
            fields=new String(manifest,StandardCharsets.UTF_8).split("\n");
            targetVersion=NativeFeed.verify(fields);
            if (targetVersion<=NativeFeed.CURRENT) { phase="current"; return; }
            phase="downloading";
            byte[] apk=NativeFeed.decode(fields,NativeFeed.fetch(".bin?v="+fields[1],32*1024*1024));
            Files.write(file.toPath(),apk);
            Files.write(meta.toPath(),manifest);
            // Defer installation to a fresh process so a download cannot interrupt a fight.
            downloaded=true;
            phase="ready";
            ui.post(() -> {
                if (activity.hasWindowFocus())
                    Toast.makeText(activity,"Camp update downloaded. It will install on the next fresh launch.",Toast.LENGTH_LONG).show();
            });
            return;
        }
        targetVersion=NativeFeed.verify(fields);
        PackageManager pm=activity.getPackageManager();
        PackageInfo info=pm.getPackageArchiveInfo(file.getPath(),PackageManager.GET_SIGNATURES);
        PackageInfo here=pm.getPackageInfo(activity.getPackageName(),PackageManager.GET_SIGNATURES);
        if (info==null || !here.packageName.equals(info.packageName) || info.versionCode!=NativeFeed.verify(fields)
            || info.versionCode<=here.versionCode || here.signatures==null || !Arrays.equals(here.signatures,info.signatures)) {
            file.delete(); meta.delete(); phase="error"; return;
        }
        if (!installCached) { downloaded=true; phase="ready"; return; }
        if (!activity.hasWindowFocus()) { phase="ready"; nextCheck=0; return; }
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
            session=id;
            target.commit(PendingIntent.getBroadcast(activity,id,result,flags).getIntentSender());
        } catch (Exception e) {
            session=-1;
            installer.abandonSession(id);
            throw e;
        }
    }
    public void onReceive(Context context,Intent result) {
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
        if (status!=PackageInstaller.STATUS_SUCCESS)
            Toast.makeText(context,"Camp update postponed. Your current version is still installed.",Toast.LENGTH_LONG).show();
    }
}
