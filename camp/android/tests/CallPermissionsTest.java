package org.minehealth.camp;

import android.webkit.PermissionRequest;
import java.util.Arrays;

public final class CallPermissionsTest {
 static final String A=PermissionRequest.RESOURCE_AUDIO_CAPTURE,V=PermissionRequest.RESOURCE_VIDEO_CAPTURE;
 static void check(boolean active,boolean video,String[] resources,String... expected){
  String[] permissions=Camp.capturePermissions(resources,active,video);
  if(!Arrays.equals(permissions,expected.length==0?null:expected))throw new AssertionError(Arrays.toString(resources));
 }
 public static void main(String[] args){
  check(false,false,new String[]{V},Camp.CAMERA); // QR
  check(false,false,new String[]{A});
  check(false,true,new String[]{A,V});
  check(true,false,new String[]{A},Camp.MIC);
  check(true,false,new String[]{A,V});
  check(true,false,new String[]{V});
  check(true,true,new String[]{V,A},Camp.MIC,Camp.CAMERA);
  check(true,true,new String[]{A,V},Camp.MIC,Camp.CAMERA);
  check(true,true,new String[]{A,A});
  check(true,true,new String[]{V,V});
  check(true,true,new String[]{A,V,"future"});
  check(true,true,new String[]{});
  System.out.println("Call permission checks passed");
 }
}
