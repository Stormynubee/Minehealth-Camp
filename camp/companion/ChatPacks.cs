using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Miso {
public partial class Cat {
 // A name is the stable wire ID. Only catalogue entries can resolve to artwork.
 static readonly Dictionary<string,string[]> packGroups=Store.Json().Deserialize<Dictionary<string,string[]>>(Store.Read("packs"));
 static string PackToken(string file){return ":mh_"+file.Substring(0,file.Length-4)+":";}
 static readonly Dictionary<string,string> packFiles=packGroups.Values.SelectMany(x=>x).ToDictionary(PackToken,x=>"pack-"+x.ToLowerInvariant());
 static bool PackAt(string text,int index,out string token){
  token="";
  int end=text.IndexOf(':',index+1);
  if(end<0||end-index>48)return false;
  token=text.Substring(index,end-index+1);
  return packFiles.ContainsKey(token);
 }
 static readonly Dictionary<string,WeakReference> packClips=new Dictionary<string,WeakReference>();
 static GifClip PackLoop(string file){
  WeakReference hit;
  var clip=packClips.TryGetValue(file,out hit)?hit.Target as GifClip:null;
  if(clip==null){
   clip=new GifClip(GifPrefix+Convert.ToBase64String(Store.Bytes(file)),true);
   packClips[file]=new WeakReference(clip);
  }
  return clip;
 }
 // These six loops begin with mostly transparent frames.
 static readonly HashSet<string> latePosters=new HashSet<string>{
  "pack-teamvalor.gif","pack-teaminstinct.gif","pack-tsillinessincoming.gif",
  "pack-teammystic.gif","pack-tspooky.gif","pack-pepesmol.gif"
 };
 static readonly Dictionary<string,BitmapSource> posters=new Dictionary<string,BitmapSource>();
 static BitmapSource PackPoster(string file){
  BitmapSource result;
  if(posters.TryGetValue(file,out result))return result;
  if(latePosters.Contains(file)){
   var frames=PackLoop(file).animation.KeyFrames;
   result=(BitmapSource)frames[frames.Count/2].Value;
  }else result=Art(file);
  return posters[file]=result;
 }
 static Image PackImage(string token,double edge,bool animate,bool tile){
  string file=packFiles[token];
  var poster=PackPoster(file);
  var img=new Image{Width=edge,Height=edge,Stretch=Stretch.Uniform,Source=poster,ToolTip=token.Substring(4,token.Length-5)};
  RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
  if(!animate||!file.EndsWith(".gif")||!SystemParameters.ClientAreaAnimation)return img;
  // Don't expand hundreds of frames for every tile or offscreen chat bubble.
  GifClip loop=null;
  Action<bool> play=on=>{
   if(on&&loop==null){
    try{loop=PackLoop(file);loop.Show(img);}catch{loop=null;}
   }else if(!on&&loop!=null){
    img.BeginAnimation(Image.SourceProperty,null);img.Source=poster;loop=null;
   }
  };
  if(tile){
   img.MouseEnter+=delegate{play(true);};img.MouseLeave+=delegate{play(false);};
   img.Unloaded+=delegate{play(false);};
  }else{
   ScrollViewer host=null;
   Action update=delegate{
    if(!img.IsVisible||host==null){play(false);return;}
    var y=img.TranslatePoint(new Point(),host).Y;
    play(y+edge>0&&y<host.ActualHeight);
   };
   ScrollChangedEventHandler changed=delegate{update();};
   img.Loaded+=delegate{
    DependencyObject parent=img;
    while(parent!=null&&!(parent is ScrollViewer))parent=VisualTreeHelper.GetParent(parent);
    host=parent as ScrollViewer;
    if(host!=null)host.ScrollChanged+=changed;
    update();
   };
   img.IsVisibleChanged+=delegate{update();};
   img.Unloaded+=delegate{if(host!=null)host.ScrollChanged-=changed;host=null;play(false);};
  }
  return img;
 }
 string activePack="Pepe Paradise";
 void DrawPackBoard(){
  var grid=new WrapPanel();
  var groups=Btn(activePack+"  ▾",delegate{},ChatMine,ChatInk,34,13);
  groups.Width=147;groups.Margin=new Thickness(2);
  groups.HorizontalContentAlignment=HorizontalAlignment.Center;
  var filter=new TextBox{Width=142,Height=34,Background=C(ChatSubtle),BorderBrush=C(ChatEdge),Foreground=C(ChatInk),CaretBrush=C(ChatInk),Padding=new Thickness(7),Margin=new Thickness(2),MaxLength=40,ToolTip="Search all packs"};
  System.Windows.Automation.AutomationProperties.SetName(filter,"Search all packs");
  System.Windows.Automation.AutomationProperties.SetName(groups,"Emote pack");
  var box=new Grid();
  var prompt=T("Search packs…",13,ChatDim);prompt.IsHitTestVisible=false;prompt.Margin=new Thickness(12,0,0,0);
  box.Children.Add(filter);box.Children.Add(prompt);
  var bar=new WrapPanel();bar.Children.Add(groups);bar.Children.Add(box);
  var hint=T("",12,ChatDim);hint.Margin=new Thickness(4,4,0,8);
  var panel=Stack(bar,hint,grid);
  panel.SetBinding(FrameworkElement.WidthProperty,new System.Windows.Data.Binding("ActualWidth"){Source=emojiWrap});
  emojiWrap.Children.Add(panel);
  Action draw=delegate{
   grid.Children.Clear();prompt.Visibility=filter.Text==""?Visibility.Visible:Visibility.Collapsed;
   string query=filter.Text.Trim();
   var names=query==""?packGroups[activePack]:packGroups.Values.SelectMany(g=>g).Where(f=>f.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
   hint.Text=names.Length+"  ·  Search all packs or hover to preview";
   foreach(var name in names){
    var token=PackToken(name);
    var tile=Btn(PackImage(token,44,true,true),()=>{InsertEmoji(token);HideEmojiSheet();},ChatSubtle,ChatInk,54);
    tile.Width=54;tile.Margin=new Thickness(2);tile.Padding=new Thickness(2);
    tile.ToolTip=name.Substring(0,name.Length-4);
    System.Windows.Automation.AutomationProperties.SetName(tile,(string)tile.ToolTip);
    grid.Children.Add(tile);
   }
  };
  groups.Click+=delegate{
   var menu=new ContextMenu{PlacementTarget=groups,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
   foreach(var group in packGroups.Keys){
    var option=new MenuItem{Header=group,IsChecked=group==activePack};
    option.Click+=delegate{activePack=group;groups.Content=group+"  ▾";if(filter.Text=="")draw();else filter.Clear();};
    menu.Items.Add(option);
   }
   menu.IsOpen=true;
  };
  filter.TextChanged+=delegate{draw();};draw();
 }
 static void CheckPacks(Cat c,UIElement view){
  Require(packFiles.Count==349&&packGroups.Count==7,"complete emote catalogue");
  foreach(string f in packFiles.Values){
   Require(PackPoster(f).PixelWidth>0,"pack image "+f);
   if(f.EndsWith(".gif"))Require(PackLoop(f).animation.KeyFrames.Count>0,"pack loop "+f);
  }
  Require(PackLoop("pack-memebox.gif").animation.KeyFrames.Count==101,"bundled long animation");
  var sample=T("");
  AddEmojiRuns(sample,":mh_rooSips:",17.5);
  Require(sample.Inlines.FirstInline is System.Windows.Documents.InlineUIContainer,"pack in conversation");
  string token;
  Require(PackAt("a:mh_PepeClap:",1,out token)&&!PackAt(":mh_missing:",0,out token),"only known emotes");
  c.emojiCategory="Packs";c.DrawEmojiBoard();Draw(view,658,786,"chat-packs");
 }
}
}
