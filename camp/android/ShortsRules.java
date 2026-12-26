package org.minehealth.camp;

import java.util.Locale;
import java.util.regex.Pattern;

/** Classifies only the player and the visible browser address. No video titles or history. */
public final class ShortsRules {
 static final String YT="com.google.android.youtube";
 static boolean social(String p){
  return "com.instagram.android".equals(p)||"com.reddit.frontpage".equals(p)
   ||"com.snapchat.android".equals(p)||"com.zhiliaoapp.musically".equals(p)
   ||"com.ss.android.ugc.trill".equals(p);
 }
 static boolean browser(String p){
  return "com.android.chrome".equals(p)||"com.brave.browser".equals(p)
   ||"com.microsoft.emmx".equals(p)||"org.mozilla.firefox".equals(p)
   ||"com.sec.android.app.sbrowser".equals(p);
 }
 private static final Pattern URL=Pattern.compile("^(?:https?://)?(?:(?:www|m|music)\\.)?youtube\\.com(?::443)?/shorts(?:[/?#].*)?$",Pattern.CASE_INSENSITIVE);
 static boolean address(CharSequence raw){
  return raw!=null&&raw.length()<8192&&URL.matcher(raw.toString().trim()).matches();
 }
 static boolean player(String raw,boolean selected){
  if(raw==null)return false;
  int cut=raw.lastIndexOf('/');
  String id=raw.substring(cut+1).toLowerCase(Locale.ROOT);
  return id.equals("reel_watch_fragment_root")||id.equals("reel_watch_player")||id.equals("reel_player")
   ||id.equals("reel_player_page_container")||id.equals("reel_recycler")
   ||id.equals("reel_player_overlay")||id.equals("shorts_player")
   ||id.equals("reel_watch_player_container")||id.equals("shorts_player_container")
   ||id.equals("reel_watch_pager")||id.equals("reel_player_pager")
   ||(selected&&id.equals("shorts_tab"));
 }
 static boolean selectedTab(boolean selected,CharSequence desc){
  if(!selected||desc==null||desc.length()>45)return false;
  String d=desc.toString().trim().toLowerCase(Locale.ROOT);
  return d.equals("shorts")||d.startsWith("shorts, tab")||d.equals("शॉर्ट्स");
 }
 static boolean urlBar(String id){
  if(id==null)return false;
  return id.endsWith("/url_bar")||id.endsWith("/mozac_browser_toolbar_url_view")
   ||id.endsWith("/location_bar_edit_text")||id.endsWith("/url_bar_title");
 }
 static int threshold(double roll){return 90000+(int)(roll*90001);}
 static final long HEAL=120000, EXPIRY=600000;
}

