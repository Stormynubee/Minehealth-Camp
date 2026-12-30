package org.minehealth.camp;
import java.nio.file.*;
import java.util.Arrays;
import java.security.SignatureException;

public final class TestFeed {
    public static void main(String[] args) throws Exception {
        if (NativeFeed.CHECK_INTERVAL_MS != java.util.concurrent.TimeUnit.SECONDS.toMillis(30))
            throw new AssertionError("Expected a 30-second update interval");
        int current=NativeFeed.CURRENT;
        if (!NativeFeed.shouldDownload(current+1,current+2)
            || NativeFeed.shouldDownload(current+2,current+2)
            || NativeFeed.shouldDownload(current+2,current+1)
            || NativeFeed.shouldDownload(0,current))
            throw new AssertionError("Cached APK selection changed");
        String[] fields=Files.readAllLines(Paths.get("feed/native-android.txt")).toArray(new String[0]);
        byte[] data=Files.readAllBytes(Paths.get("feed/native-android.bin"));
        byte[] installed=Files.readAllBytes(Paths.get("mobile/artifacts/Minehealth-Community-3.7.3.apk"));
        if (NativeFeed.verify(fields)!=NativeFeed.CURRENT || !Arrays.equals(installed,NativeFeed.decode(fields,data)))
            throw new AssertionError();
        if (args.length>0 && "--live".equals(args[0])) {
            String[] live=new String(NativeFeed.fetch(".txt?check="+System.currentTimeMillis(),2048),"UTF-8").split("\n");
            if (NativeFeed.verify(live)!=NativeFeed.CURRENT || !Arrays.equals(installed,
                NativeFeed.decode(live,NativeFeed.fetch(".bin?v="+live[1],32*1024*1024))))
                throw new AssertionError("Feed does not match the signed installation APK");
            System.out.println("Live Android feed matches APK");
        }
        data[0]^=1;
        try { NativeFeed.decode(fields,data); throw new AssertionError(); } catch (SignatureException expected) {}
        fields[0]="99999";
        try { NativeFeed.verify(fields); throw new AssertionError(); } catch (SignatureException expected) {}
        System.out.println("Android signature, decryption and tamper checks passed");
    }
}
