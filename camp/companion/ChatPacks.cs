using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Input;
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
 static readonly Dictionary<string,string> packNames=packGroups.Values.SelectMany(group=>group)
  .ToDictionary(file=>file.Substring(0,file.Length-4),PackToken,StringComparer.OrdinalIgnoreCase);
 // Keep shortcuts out of URLs, file paths and the middle of ordinary words.
 const string packStart=@"(?:^|(?<=[\s([{""“‘]))";
 const string packEnd=@"(?=[.,!?;]*(?:$|[\s)\]}""”’]))";
 static readonly Regex namedPack=new Regex(packStart+@"(?::([A-Za-z0-9_]+):|/([A-Za-z0-9_]+))"+packEnd);
 static readonly Regex packStem=new Regex(packStart+@"[/:]([A-Za-z0-9_]{0,44})\z");
 static readonly Regex packBoundary=new Regex(@"\G"+packEnd);
 static bool KnownPackName(Match match,out string token){
  string name=match.Groups[1].Success?match.Groups[1].Value:match.Groups[2].Value;
  return packNames.TryGetValue(name,out token);
 }
 static bool EndsInPackName(string text){
  string token;
  foreach(Match hit in namedPack.Matches(text))
   if(hit.Index+hit.Length==text.Length)return KnownPackName(hit,out token);
  return false;
 }
 static bool StartsInPackName(string text){
  string token;
  var hit=namedPack.Match(text);
  return hit.Success&&hit.Index==0&&KnownPackName(hit,out token);
 }
 static string ExpandPackNames(string text){
  if(!text.Contains(":")&&!text.Contains("/"))return text;
  return namedPack.Replace(text,match=>{
   string token;
   return KnownPackName(match,out token)?token:match.Value;
  });
 }
 static string PackPrefix(TextBox editor){
  int at=editor.CaretIndex;
  if(editor.IsReadOnly||editor.SelectionLength!=0||at==0)return null;
  string text=editor.Text;
  if(IsBreathe(text)||!packBoundary.IsMatch(text,at))return null;
  // A 44-character token, its marker and one preceding boundary are sufficient.
  int begin=Math.Max(0,at-46);
  var hit=packStem.Match(text.Substring(begin,at-begin));
  return hit.Success?hit.Groups[1].Value:null;
 }
 static readonly string[] alphabeticalPacks=packNames.Keys.OrderBy(n=>n,StringComparer.OrdinalIgnoreCase).ToArray();
 static string[] MatchingPacks(string query){
  if(query=="")return alphabeticalPacks;
  var leading=new List<string>();
  var other=new List<string>();
  foreach(string name in alphabeticalPacks){
   int index=name.IndexOf(query,StringComparison.OrdinalIgnoreCase);
   if(index==0)leading.Add(name);
   else if(index>0)other.Add(name);
  }
  // In alphabetical order the complete name precedes every longer prefix match.
  leading.AddRange(other);
  return leading.ToArray();
 }
 Func<Key,bool> packKey;
 void AddPackSuggestions(Grid body,TextBox editor){
  const int rowHeight=44;
  var canvas=new Canvas();
  var scroll=Scroll(canvas);
  scroll.MaxHeight=4*rowHeight;
  scroll.VerticalScrollBarVisibility=ScrollBarVisibility.Visible;
  var title=T("",12,ChatAccent,true);
  var hint=T("↑ ↓  Select     Tab  Insert",12,ChatDim);
  var header=Pair(title,hint);
  header.Margin=new Thickness(7,2,7,6);
  var dock=new DockPanel();
  DockPanel.SetDock(header,Dock.Top);
  dock.Children.Add(header);dock.Children.Add(scroll);
  var panel=Box(dock,ChatSurface,7,14,ChatEdge);
  panel.Margin=new Thickness(16,0,16,2);
  panel.VerticalAlignment=VerticalAlignment.Bottom;
  panel.Visibility=Visibility.Collapsed;
  body.Children.Insert(body.Children.IndexOf(emojiSheet),panel);
  string previous=null;
  string[] matches=new string[0];
  int active=-1,columns=2;
  Action hide=delegate{
   previous=null;active=-1;
   panel.Visibility=Visibility.Collapsed;
  };
  Action<int> choose=index=>{
   string query=PackPrefix(editor);
   if(typingBlocked||query==null||query!=previous||index<0||index>=matches.Length)return;
   string token=packNames[matches[index]];
   int length=query.Length+1,start=editor.CaretIndex-length;
   if(editor.Text.Length-length+token.Length>editor.MaxLength){ChatTell("Message is too long for this emote.");return;}
   editor.Select(start,length);
   editor.SelectedText=token;
   editor.CaretIndex=start+token.Length;
   editor.Focus();
  };
  // Reuse visible buttons. The full catalogue needs only a handful of still previews.
  var pool=new List<Button>();
  Action draw=delegate{
   if(previous==null||scroll.ViewportWidth<=0)return;
   columns=Math.Max(1,(int)(scroll.ViewportWidth/158));
   double width=scroll.ViewportWidth/columns;
   canvas.Height=((matches.Length+columns-1)/columns)*rowHeight;
   int first=(int)(scroll.VerticalOffset/rowHeight)*columns;
   int last=Math.Min(matches.Length,first+columns*((int)Math.Ceiling(scroll.ViewportHeight/rowHeight)+1));
   int used=0;
   for(int index=first;index<last;index++){
    if(used==pool.Count){
     Button tile=null;
     tile=Btn("",()=>choose((int)tile.Tag),ChatSubtle,ChatInk,rowHeight-4,12);
     tile.Focusable=false;tile.HorizontalContentAlignment=HorizontalAlignment.Left;
     tile.Padding=new Thickness(6,2,6,2);
     pool.Add(tile);canvas.Children.Add(tile);
    }
    var button=pool[used++];
    string name=matches[index];
    button.Visibility=Visibility.Visible;
    button.Tag=index;button.Width=width-4;
    button.Background=C(active==index?ChatAccent:ChatSubtle);
    button.Foreground=C(active==index?ChatAction:ChatInk);
    if((string)button.ToolTip!=name){
     button.ToolTip=name;
     var content=new DockPanel();
     var image=PackImage(packNames[name],28,false,false);
     image.Margin=new Thickness(0,0,6,0);
     content.Children.Add(image);
     content.Children.Add(new TextBlock{Text=name,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center});
     button.Content=content;
     System.Windows.Automation.AutomationProperties.SetName(button,name);
    }
    Canvas.SetLeft(button,index%columns*width+2);
    Canvas.SetTop(button,index/columns*rowHeight+2);
   }
   for(int i=used;i<pool.Count;i++)pool[i].Visibility=Visibility.Collapsed;
  };
  Action refresh=delegate{
   if(editor!=question||typingBlocked||(!editor.IsKeyboardFocused&&!forestTest)){hide();return;}
   string query=PackPrefix(editor);
   if(previous==query)return;
   if(query==null){hide();return;}
   previous=query;active=-1;
   matches=MatchingPacks(query);
   if(matches.Length==0){hide();return;}
   title.Text=matches.Length+(matches.Length==1?" emote":" emotes");
   panel.Visibility=Visibility.Visible;
   scroll.ScrollToTop();
   draw();
  };
  scroll.ScrollChanged+=delegate{draw();};
  scroll.SizeChanged+=delegate{draw();};
  editor.SelectionChanged+=delegate{refresh();};
  editor.TextChanged+=delegate{refresh();};
  editor.GotKeyboardFocus+=delegate{refresh();};
  editor.LostKeyboardFocus+=delegate{hide();};
  scroll.Focusable=false;
  packKey=key=>{
   if(panel.Visibility!=Visibility.Visible||previous==null)return false;
   if(key==Key.Escape){hide();return true;}
   if(key==Key.Tab||(key==Key.Enter&&active>=0)){choose(Math.Max(0,active));return true;}
   bool horizontal=key==Key.Left||key==Key.Right;
   if(key!=Key.Down&&key!=Key.Up&&!(horizontal&&active>=0))return false;
   int last=matches.Length-1;
   bool forward=key==Key.Down||key==Key.Right;
   int step=horizontal?1:columns;
   if(active<0)active=forward?0:last;
   else if(forward)active=active==last?0:Math.Min(last,active+step);
   else active=active==0?last:Math.Max(0,active-step);
   double top=active/columns*rowHeight;
   if(top<scroll.VerticalOffset)scroll.ScrollToVerticalOffset(top);
   else if(top+rowHeight>scroll.VerticalOffset+scroll.ViewportHeight)
    scroll.ScrollToVerticalOffset(top+rowHeight-scroll.ViewportHeight);
   draw();
   return true;
  };
 }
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
  var filter=Input("",64);
  filter.Background=C(ChatSubtle);filter.Foreground=C(ChatInk);filter.CaretBrush=C(ChatInk);
  filter.BorderBrush=C(ChatEdge);
  System.Windows.Automation.AutomationProperties.SetName(filter,"Search all emotes");
  var prompt=T("Search all emotes…",13,ChatDim);
  prompt.IsHitTestVisible=false;prompt.Margin=new Thickness(11,0,0,0);
  var searchBox=new Grid();searchBox.Children.Add(filter);searchBox.Children.Add(prompt);
  var packChoices=new WrapPanel{Visibility=Visibility.Collapsed};
  var choose=Btn(activePack+"  ▾",()=>{
   packChoices.Visibility=packChoices.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
  },ChatMine,ChatInk,34,13);
  choose.Margin=new Thickness(0,0,6,0);
  var bar=new DockPanel();DockPanel.SetDock(choose,Dock.Left);bar.Children.Add(choose);bar.Children.Add(searchBox);
  var status=T("",12,ChatDim);status.Margin=new Thickness(2,7,0,5);
  var tiles=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
  tiles.SizeChanged+=delegate{tiles.Columns=Math.Max(1,(int)(tiles.ActualWidth/94));};
  var scroll=emojiScroll;
  const int batch=12;
  string[] matches=new string[0];
  int shown=0;
  Button more=null;
  Action append=delegate{
   int visibleRows=(int)Math.Ceiling(scroll.ViewportHeight/78);
   int firstBatch=Math.Max(batch,visibleRows*tiles.Columns);
   int end=Math.Min(shown==0?firstBatch:shown+batch,matches.Length);
   for(;shown<end;shown++){
    string file=matches[shown],name=System.IO.Path.GetFileNameWithoutExtension(file),token=PackToken(file);
    var label=T(name,12,ChatInk,false,true);label.Margin=new Thickness(0,3,0,0);
    var tile=Btn(Stack(PackImage(token,42,true,true),label),()=>{InsertEmoji(token);HideEmojiSheet();},ChatSubtle,ChatInk,74);
    tile.Margin=new Thickness(2);tile.Padding=new Thickness(4);
    tile.ToolTip=name;System.Windows.Automation.AutomationProperties.SetName(tile,name);
    tiles.Children.Add(tile);
   }
   more.Visibility=shown<matches.Length?Visibility.Visible:Visibility.Collapsed;
  };
  more=Btn("Show more emotes",()=>append(),ChatMine,ChatInk,32,12);
  more.Margin=new Thickness(2,6,2,2);
  var panel=Stack(bar,packChoices,status,tiles,more);
  panel.SetBinding(FrameworkElement.WidthProperty,new System.Windows.Data.Binding("ActualWidth"){Source=emojiWrap});
  emojiWrap.Children.Add(panel);
  Action draw=delegate{
   string query=filter.Text.Trim();
   string term=query.Trim(':','/');
   if(term.StartsWith("mh_",StringComparison.OrdinalIgnoreCase))term=term.Substring(3);
   matches=query==""?packGroups[activePack]:packGroups.SelectMany(group=>
    group.Key.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0?group.Value:
    group.Value.Where(file=>System.IO.Path.GetFileNameWithoutExtension(file).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
   status.Text=matches.Length==0?"No emotes match your search.":
    matches.Length+(matches.Length==1?" emote":" emotes")+" · "+(query==""?activePack:"All packs");
   tiles.Children.Clear();shown=0;append();
   scroll.ScrollToTop();
  };
  var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
  delay.Tick+=delegate{delay.Stop();draw();};
  // Materialize the next batch just before the user reaches the last row.
  ScrollChangedEventHandler loadMore=delegate{
   if(shown<matches.Length&&scroll.ViewportHeight>0&&scroll.ScrollableHeight-scroll.VerticalOffset<75)append();
  };
  panel.Loaded+=delegate{scroll.ScrollChanged+=loadMore;};
  panel.Unloaded+=delegate{delay.Stop();scroll.ScrollChanged-=loadMore;};
  foreach(string pack in packGroups.Keys){
   var option=Btn(pack,()=>{
    activePack=pack;choose.Content=pack+"  ▾";packChoices.Visibility=Visibility.Collapsed;
    filter.Clear();delay.Stop();draw();
   },ChatSubtle,ChatInk,30,12);
   option.Margin=new Thickness(2);packChoices.Children.Add(option);
  }
  filter.TextChanged+=delegate{
   prompt.Visibility=filter.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
   packChoices.Visibility=Visibility.Collapsed;
   delay.Stop();delay.Start();
  };
  draw();
 }
 static void CheckPacks(Cat c,UIElement view){
  Require(packFiles.Count==349&&packGroups.Count==7,"complete emote catalogue");
  foreach(string f in packFiles.Values){
   Require(PackPoster(f).PixelWidth>0,"pack image "+f);
   if(f.EndsWith(".gif"))Require(PackLoop(f).animation.KeyFrames.Count>0,"pack loop "+f);
  }
  Require(PackLoop("pack-memebox.gif").animation.KeyFrames.Count==101,"bundled long animation");
  Require(ExpandPackNames("hi :pepeclap: /ROOSIPS!")== "hi :mh_PepeClap: :mh_rooSips:!","typed pack names");
  const string plain="https://example.test/PepeClap /missing /rooSips/next :mh_PepeClap:";
  Require(ExpandPackNames(plain)==plain,"preserve other chat text");
  foreach(var entry in packNames){
   Require(ExpandPackNames("(:"+entry.Key.ToLowerInvariant()+":) /"+entry.Key+"!")== "("+entry.Value+") "+entry.Value+"!","pack spelling "+entry.Key);
  }
  Require(ExpandPackNames("/PepeClap.gif /rooSips.md")=="/PepeClap.gif /rooSips.md","filenames stay literal");
  var probe=new TextBox{Text="say /pepecl"};
  probe.CaretIndex=probe.Text.Length;
  Require(PackPrefix(probe)=="pepecl","emote completion at caret");
  probe.CaretIndex=6;
  Require(PackPrefix(probe)==null,"no partial replacement inside words");
  Require(MatchingPacks("").Length==349,"all packs appear");
  foreach(string query in new[]{"pe","roo","clap","PepeClap"}){
   var expected=packNames.Keys.Where(n=>n.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)
    .OrderBy(n=>n.Equals(query,StringComparison.OrdinalIgnoreCase)?0:n.StartsWith(query,StringComparison.OrdinalIgnoreCase)?1:2)
    .ThenBy(n=>n,StringComparer.OrdinalIgnoreCase);
   Require(MatchingPacks(query).SequenceEqual(expected),"rank all matches "+query);
  }
  var sample=T("");
  c.AddEmojiRuns(sample,":mh_rooSips:",17.5);
  Require(sample.Inlines.FirstInline is System.Windows.Documents.InlineUIContainer,"pack in conversation");
  string token;
  Require(PackAt("a:mh_PepeClap:",1,out token)&&!PackAt(":mh_missing:",0,out token),"only known emotes");
  c.HideEmojiSheet();
  string saved=c.question.Text;
  c.question.Text="hi /pe";c.question.CaretIndex=c.question.Text.Length;
  c.PaintDraftEmoji();
  Draw(view,658,786,"chat-suggestions");
  var results=MatchingPacks("pe");
  Require(results.Length>6&&c.packKey(Key.Up)&&c.packKey(Key.Left)&&c.packKey(Key.Enter),"select beyond first row");
  Require(c.question.Text=="hi "+packNames[results[results.Length-2]],"insert matching name");
  c.question.Text=":clap";c.question.CaretIndex=c.question.Text.Length;
  Require(c.packKey(Key.Tab)&&c.question.Text==packNames[MatchingPacks("clap")[0]],"substring completion");
  c.question.Text=saved;
  c.emojiSheet.Visibility=Visibility.Visible;
  c.emojiCategory="Packs";c.DrawEmojiBoard();Draw(view,658,786,"chat-packs");
 }
}
}
