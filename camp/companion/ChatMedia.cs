using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Drawing=System.Drawing;

namespace Miso {
public partial class Cat {
 const string GifPrefix="data:image/gif;base64,";
 static readonly string[] loops={"Paw heart","Huh?","Sleepy","Playtime","Study time","Slow blink","Love it","Zoomies","AFK","Wait, what?"};
 static string LoopData(int i){return GifPrefix+Convert.ToBase64String(Store.Bytes("loop"+i));}

 // Read full composited frames. GIF patches may cover only a portion of a frame.
 // Check the logical screen before allocating pixels, then cap the decoded sequence.
 sealed class GifClip {
  internal BitmapSource poster;
  internal ObjectAnimationUsingKeyFrames animation=new ObjectAnimationUsingKeyFrames{RepeatBehavior=RepeatBehavior.Forever};
  internal GifClip(string url){
   if(!url.StartsWith(GifPrefix)||url.Length>200000)throw new InvalidDataException();
   var bytes=Convert.FromBase64String(url.Substring(GifPrefix.Length));
   if(bytes.Length<13||bytes[0]!='G'||bytes[1]!='I'||bytes[2]!='F')throw new InvalidDataException();
   int w=BitConverter.ToUInt16(bytes,6),h=BitConverter.ToUInt16(bytes,8);
   if(w<1||h<1||w>800||h>800)throw new InvalidDataException();
   using(var stream=new MemoryStream(bytes))
   using(var gif=Drawing.Image.FromStream(stream,false,false)){
    var time=Drawing.Imaging.FrameDimension.Time;
    int count=gif.GetFrameCount(time);
    if(count<1||count>100||w*h*count>4000000||gif.Width!=w||gif.Height!=h)throw new InvalidDataException();
    var delays=gif.PropertyIdList.Contains(0x5100)?gif.GetPropertyItem(0x5100).Value:new byte[0];
    int ms=0;
    using(var canvas=new Drawing.Bitmap(w,h,Drawing.Imaging.PixelFormat.Format32bppPArgb))
    using(var g=Drawing.Graphics.FromImage(canvas)){
     g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
     for(int i=0;i<count;i++){
      gif.SelectActiveFrame(time,i);
      g.DrawImage(gif,new Drawing.Rectangle(0,0,w,h));
      var pixels=canvas.LockBits(new Drawing.Rectangle(0,0,w,h),Drawing.Imaging.ImageLockMode.ReadOnly,canvas.PixelFormat);
      BitmapSource frame;
      try{frame=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels.Scan0,pixels.Stride*h,pixels.Stride);frame.Freeze();}
      finally{canvas.UnlockBits(pixels);}
      if(i==0)poster=frame;
      animation.KeyFrames.Add(new DiscreteObjectKeyFrame(frame,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms))));
      int delay=delays.Length>=4*i+4?BitConverter.ToInt32(delays,4*i):10;
      ms+=Math.Max(4,Math.Min(1000,delay))*10;
     }
    }
    animation.Duration=TimeSpan.FromMilliseconds(ms);animation.Freeze();
   }
  }
  internal void Show(Image target){
   target.BeginAnimation(Image.SourceProperty,null);
   target.Source=poster;
   if(SystemParameters.ClientAreaAnimation&&animation.KeyFrames.Count>1)target.BeginAnimation(Image.SourceProperty,animation);
  }
  internal void Bind(Image target){
   target.Source=poster;
   target.IsVisibleChanged+=delegate{
    if(target.IsVisible)Show(target);
    else target.BeginAnimation(Image.SourceProperty,null);
   };
  }
 }
 void PickGif(string data){
  if(ChatLockActive){ChatTell(ChatLockText);return;}
  try{
   var clip=new GifClip(data);
   pendingImage=data;HideEmojiSheet();clip.Show(previewThumb);
   UpdateChatControls();question.Focus();
  }catch{ChatTell("Choose a smaller GIF · 146 KB, 800 px, 100 frames and 4 MP total.");}
 }
 void DrawGifBoard(){
  var browse=Btn("Choose a GIF from this PC",delegate{HideEmojiSheet();AttachImage(true);},ChatMine,ChatInk,36,13);
  browse.Margin=new Thickness(4,0,4,10);browse.Width=240;
  emojiWrap.Children.Add(browse);
  var limit=T("Up to 146 KB  ·  4 MP across all frames",12,ChatDim);
  limit.Margin=new Thickness(6,8,4,14);emojiWrap.Children.Add(limit);
  for(int i=0;i<loops.Length;i++){
   string data=LoopData(i);
   var pic=new Image{Width=114,Height=90,Stretch=Stretch.Uniform};
   RenderOptions.SetBitmapScalingMode(pic,BitmapScalingMode.NearestNeighbor);
   new GifClip(data).Bind(pic);
   var tile=Btn(Stack(pic,T(loops[i],12,ChatInk,true,true)),()=>PickGif(data),ChatSubtle,ChatInk,126,12);
   tile.Width=124;tile.Margin=new Thickness(4);tile.Padding=new Thickness(2);
   System.Windows.Automation.AutomationProperties.SetName(tile,loops[i]);
   emojiWrap.Children.Add(tile);
  }
 }

 static readonly Dictionary<string,string> aliases=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {":sob:","😭"},{":skull:","💀"},{":skull_crossbones:","☠️"},{":dead:","💀"},{":clown:","🤡"},{":fire:","🔥"},
  {":heart:","❤️"},{":eyes:","👀"},{":100:","💯"},{":cap:","🧢"},{":sus:","🤨"},{":moai:","🗿"},{":salute:","🫡"},
  {":pleading_face:","🥺"},{":melting_face:","🫠"},{":sparkles:","✨"},{":pray:","🙏"},{":joy:","😂"},{":nerd:","🤓"},
  {":cat:","🐱"},{":joy_cat:","😹"},{":smile_cat:","😸"},{":smirk_cat:","😼"},{":crying_cat_face:","😿"},
  {":heart_eyes_cat:","😻"},{":kissing_cat:","😽"},{":scream_cat:","🙀"},{":pouting_cat:","😾"},{":cat2:","🐈"},
  {":black_cat:","🐈‍⬛"},{":paws:","🐾"},{":paw_prints:","🐾"},{":thumbsup:","👍"},{":wave:","👋"},{":gg:","🏆"},
  {":miso:","🐱‍🌟"},{":loaf:","🐱‍💤"},{":catjam:","🐱‍🎵"},{":boop:","🐱‍💗"},{":huh:","🐱‍❓"},{":studycat:","🐱‍📚"}
 };
 static readonly string[] catTokens={"🐱‍🌟","🐱‍💤","🐱‍🎵","🐱‍💗","🐱‍❓","🐱‍📚"};
 static readonly int[] catPoses={0,3,5,4,2,1};
 static string ExpandAliases(string text){
  if(!text.Contains(":"))return text;
  return System.Text.RegularExpressions.Regex.Replace(text,@":[a-zA-Z0-9_]{1,24}:",match=>{
   string glyph;return aliases.TryGetValue(match.Value,out glyph)?glyph:match.Value;
  });
 }
}
}
