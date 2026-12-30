package org.minehealth.camp;

import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.security.spec.X509EncodedKeySpec;
import java.util.Base64;
import javax.crypto.*;
import javax.crypto.spec.*;

final class NativeFeed {
    static final String BASE = "https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/camp-updates/native-android";
    static final int CURRENT = @VERSION@;
    static final long CHECK_INTERVAL_MS = 30 * 1000L;

    // An explicit install always stays pinned to the version the user saw.
    // On a new check, a verified cached APK remains usable if the feed is offline.
    static boolean shouldDownload(int cached, int offered) {
        return offered>Math.max(CURRENT,cached);
    }

    static byte[] fetch(String suffix, int max) throws IOException {
        HttpURLConnection c = (HttpURLConnection)new URL(BASE+suffix).openConnection();
        c.setInstanceFollowRedirects(false);
        c.setUseCaches(false);
        c.setConnectTimeout(max<=4096 ? 15000 : 30000);
        c.setReadTimeout(max<=4096 ? 15000 : 90000);
        try {
            if (c.getResponseCode()!=200 || c.getContentLengthLong()>max) throw new IOException();
            try (InputStream in = c.getInputStream(); ByteArrayOutputStream out = new ByteArrayOutputStream()) {
                byte[] buffer = new byte[65536];
                int n;
                while ((n=in.read(buffer))!=-1) {
                    if (out.size()+n>max) throw new IOException();
                    out.write(buffer,0,n);
                }
                return out.toByteArray();
            }
        } finally { c.disconnect(); }
    }
    static int verify(String[] fields) throws GeneralSecurityException {
        if (fields.length!=4 || !fields[1].matches("[0-9a-f]{64}") ||
            !fields[2].matches("[0-9a-f]{64}")) throw new SignatureException();
        Signature signature = Signature.getInstance("SHA256withRSA");
        signature.initVerify(KeyFactory.getInstance("RSA").generatePublic(
            new X509EncodedKeySpec(Base64.getDecoder().decode("@SPKI@"))));
        signature.update(("camp-native-1\nandroid\n"+fields[0]+"\n"+fields[1]+"\n"+fields[2])
            .getBytes(StandardCharsets.UTF_8));
        if (!signature.verify(Base64.getDecoder().decode(fields[3]))) throw new SignatureException();
        return Integer.parseInt(fields[0]);
    }
    static String hash(byte[] data) throws GeneralSecurityException {
        StringBuilder value = new StringBuilder();
        for (byte b : MessageDigest.getInstance("SHA-256").digest(data))
            value.append(String.format("%02x",b&255));
        return value.toString();
    }
    static byte[] decode(String[] fields, byte[] payload) throws GeneralSecurityException {
        verify(fields);
        if (!hash(payload).equals(fields[1])) throw new SignatureException();
        Cipher cipher = Cipher.getInstance("AES/CBC/PKCS5Padding");
        cipher.init(Cipher.DECRYPT_MODE,new SecretKeySpec(Base64.getDecoder().decode("@KEY@"),"AES"),
            new IvParameterSpec(payload,0,16));
        byte[] apk = cipher.doFinal(payload,16,payload.length-16);
        if (!hash(apk).equals(fields[2])) throw new SignatureException();
        return apk;
    }
}
