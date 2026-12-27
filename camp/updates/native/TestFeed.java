package org.minehealth.camp;
import java.nio.file.*;
import java.util.Arrays;
import java.security.SignatureException;

public final class TestFeed {
    public static void main(String[] args) throws Exception {
        String[] fields=Files.readAllLines(Paths.get("feed/native-android.txt")).toArray(new String[0]);
        byte[] data=Files.readAllBytes(Paths.get("feed/native-android.bin"));
        byte[] installed=Files.readAllBytes(Paths.get("mobile/artifacts/Minehealth-Community-3.7.3.apk"));
        if (NativeFeed.verify(fields)!=NativeFeed.CURRENT || !Arrays.equals(installed,NativeFeed.decode(fields,data)))
            throw new AssertionError();
        data[0]^=1;
        try { NativeFeed.decode(fields,data); throw new AssertionError(); } catch (SignatureException expected) {}
        fields[0]="99999";
        try { NativeFeed.verify(fields); throw new AssertionError(); } catch (SignatureException expected) {}
        System.out.println("Android signature, decryption and tamper checks passed");
    }
}
