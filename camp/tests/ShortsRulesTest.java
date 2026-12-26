package org.minehealth.camp;
public final class ShortsRulesTest {
 static void check(boolean value){ if(!value)throw new AssertionError(); }
 public static void main(String[] args){
  for(String s:new String[]{"m.youtube.com/shorts/Kd7","https://www.youtube.com/shorts","http://youtube.com/shorts/abc?t=5"})check(ShortsRules.address(s));
  for(String s:new String[]{"https://www.youtube.com/watch?v=AKGrmY8OSHM&t=167s","youtube.com/watch?v=N_nYA4rCM28","youtube.com/@nouboudy","https://wrong.com/youtube.com/shorts/ID","youtube.com/shortstory","youtube.com/results?search_query=shorts"})check(!ShortsRules.address(s));
  check(ShortsRules.player("com.google.android.youtube:id/reel_watch_fragment_root",false));
  check(!ShortsRules.player("com.google.android.youtube:id/shorts_shelf",false));
  check(!ShortsRules.selectedTab(false,"Shorts"));check(ShortsRules.selectedTab(true,"Shorts, tab 2 of 5"));
  check(ShortsRules.threshold(0)==90000&&ShortsRules.threshold(0.9999999)==180000);
  check(ShortsRules.social("com.instagram.android")&&!ShortsRules.social(ShortsRules.YT));
  System.out.println("Player, shelf, URLs, guided videos and social timing passed");
 }
}
