using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Miso {
public partial class Cat {
 Window requestEditor;
 const int RequestLimit=500;

 // null means ordinary chat. An empty string opens a blank form.
 static string RequestPrefill(string raw){
  var match=Regex.Match(raw,@"^\s*/[ \t]*req(?:uest)?(?=\s|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  return match.Success?raw.Substring(match.Length).Trim():null;
 }
 static string RequestValue(string kind,string description){
  string text=description.Trim();
  if(text.Length==0||text.Length>RequestLimit)return null;
  return Store.Json().Serialize(new{kind=kind,text=text});
 }
 void CloseRequest(){
  var editor=requestEditor;
  requestEditor=null;
  if(editor!=null)editor.Close();
 }
 void ShowRequest(string raw,string prefill){
  if(requestEditor!=null||!ChatVisible||typingBlocked)return;
  if(reconnecting||!chatPaired||chatRoom==""||!String.IsNullOrEmpty(chatError)){
   ChatTell("Check your room before sending a request.");return;
  }
  int session=chatSession;
  string room=chatRoom,kind="feature";
  var editor=new Window{Title="Moonrise · New request",Owner=chat,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   Width=380,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height,
   ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=C(ChatPaper)};
  requestEditor=editor;
  bool sending=false;
  editor.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(sending&&requestEditor==editor)e.Cancel=true;};
   editor.Closed+=delegate{if(requestEditor==editor){requestEditor=null;if(ChatVisible)question.Focus();}};
  var choices=new WrapPanel();
  foreach(string label in new[]{"Feature","Bug","Other"}){
   string value=label.ToLowerInvariant();
   var option=Btn(label,delegate{
    kind=value;
    foreach(Button button in choices.Children){
     bool selected=(string)button.Tag==kind;
     button.Background=C(selected?ChatAccent:ChatSubtle);
     button.Foreground=C(selected?ChatAction:ChatInk);
    }
   },value==kind?ChatAccent:ChatSubtle,value==kind?ChatAction:ChatInk);
   option.Tag=value;option.Margin=new Thickness(0,0,6,0);choices.Children.Add(option);
  }
  // Keep long prefills intact so the sender can decide what to cut.
  var field=Input(prefill,0);
  field.AcceptsReturn=true;field.TextWrapping=TextWrapping.Wrap;field.Height=132;
  field.VerticalContentAlignment=VerticalAlignment.Top;field.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  field.Background=C(ChatSurface);field.Foreground=C(ChatInk);field.CaretBrush=C(ChatInk);field.BorderBrush=C(ChatEdge);
  System.Windows.Automation.AutomationProperties.SetName(field,"Request description");
  var count=T("",12,ChatDim);
  var feedback=T("",12,ChatInk,false,true);
  var cancel=Btn("Cancel",delegate{editor.Close();},ChatSubtle,ChatInk);
  cancel.IsCancel=true;
  var send=Btn("Send request",async delegate{
   if(sending||requestEditor!=editor||session!=chatSession||room!=chatRoom)return;
   string value=RequestValue(kind,field.Text);
   if(value==null)return;
   sending=true;editor.IsEnabled=false;feedback.Text="Sending…";
   bool accepted=await SendChatValue(value,"","request",feedback);
   sending=false;
   if(requestEditor!=editor||session!=chatSession||room!=chatRoom)return;
   if(!accepted){
    editor.IsEnabled=true;
    if(feedback.Text=="Sending…")feedback.Text="Can’t send right now. Check your room and try again.";
    return;
   }
   if(question.Text==raw)question.Clear();
   editor.Close();
  },ChatAccent,ChatAction);
  Action validate=delegate{
   int length=field.Text.Trim().Length;
   count.Text=length+" / "+RequestLimit;
   send.IsEnabled=length>0&&length<=RequestLimit;
   feedback.Text=length==0?"Enter a description.":length>RequestLimit?"Shorten the description to 500 characters.":"";
  };
  field.TextChanged+=delegate{validate();};validate();
  var form=Stack(T("New request",20,ChatInk,true),Gap(14),choices,Gap(14),
   Pair(T("Description",13,ChatInk,true),count),Gap(5),field,Gap(6),feedback,Gap(12),Row(cancel,send));
  form.Margin=new Thickness(18);editor.Content=Scroll(form);
  editor.ContentRendered+=delegate{field.Focus();field.CaretIndex=field.Text.Length;};
  editor.ShowDialog();
 }
 static void CheckRequestComposer(){
  Require(RequestPrefill("/request")==""&&RequestPrefill(" / request ")==""&&RequestPrefill("/req")=="","request commands");
  Require(RequestPrefill("/ REQUEST  one\ntwo ")=="one\ntwo"&&RequestPrefill("/req test")=="test","request prefill");
  Require(RequestPrefill("/requests")==null&&RequestPrefill("a /request")==null&&RequestPrefill("/PepeClap")==null,"ordinary chat");
  string full=new string('x',500);
  Require(RequestPrefill("/request "+full+"x")==full+"x","preserve long prefill");
  Require(RequestValue("bug"," \n")==null&&RequestValue("other",full+"x")==null,"request bounds");
  foreach(string kind in new[]{"feature","bug","other"}){
   foreach(string text in new[]{"x",full,"quote \"\nsecond line"}){
    var data=Store.Json().Deserialize<System.Collections.Generic.Dictionary<string,string>>(RequestValue(kind," "+text+" "));
    Require(data.Count==2&&data["kind"]==kind&&data["text"]==text,"request payload");
   }
  }
 }
}
}
