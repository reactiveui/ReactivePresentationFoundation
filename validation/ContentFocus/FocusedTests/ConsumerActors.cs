using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using RPF.Presentation;
using static ContentFocus.Focused.Contracts;
namespace ContentFocus.Focused;
[NotInParallel]
public sealed class ConsumerActors
{
 [Test] public void ActualRustPacketsReachContentAndRootMembershipIsEnforced()=>OnThread(()=>
 {
  var rust=System.Reflection.Assembly.Load("RPF.Platform.Rust");var dispatcherType=rust.GetType("RPF.Platform.Rust.WindowInputDispatcher",true)!;var packetType=rust.GetType("RPF.Platform.Rust.NativeInputEvent",true)!;
  var root=new Element{Focusable=true};var leaf=new Element{Focusable=true};root.Add(leaf);var middle=new ContentElement();var c=new ContentElement{Focusable=true};ContentOperations.SetParent(c,middle);ContentOperations.SetParent(middle,leaf);
  var dispatcher=Invoke(dispatcherType.GetConstructors(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(),null,root)!;var dispatch=dispatcherType.GetMethod("Dispatch",BindingFlags.Instance|BindingFlags.NonPublic)!;var deactivate=dispatcherType.GetMethod("Deactivate",BindingFlags.Instance|BindingFlags.NonPublic)!;
  void Send(uint kind,uint key=13,uint scalar=0,uint modifiers=0){var packet=Activator.CreateInstance(packetType)!;foreach(var (name,value)in new[]{("Version",1u),("Kind",kind),("Key",key),("Scalar",scalar),("Modifiers",modifiers)})packetType.GetProperty(name,BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(packet,value);Invoke(dispatch,dispatcher,packet);}
  var keys=0;var releases=0;var texts=0;var bubbled=0;c.KeyDown+=(_,e)=>{Require(e.Key==Key.A||e.Key==Key.Tab);keys++;};c.KeyUp+=(_,_)=>releases++;c.TextInput+=(_,e)=>{Require(e.Text=="😀");texts++;};root.KeyDown+=(_,_)=>bubbled++;
  c.Focus();Send(1);Send(2);Send(3,scalar:0x1F600);Require(keys==1&&releases==1&&texts==1&&bubbled==1);
  Send(1,key:2);Require(ReferenceEquals(Keyboard.FocusedElement,root));c.Focus();Send(1,key:2,modifiers:4);Require(ReferenceEquals(Keyboard.FocusedElement,leaf));
  c.Focus();Invoke(deactivate,dispatcher);Require(Keyboard.FocusedElement is null);Invoke(deactivate,dispatcher);
  var external=new ContentElement{Focusable=true};external.Focus();Send(1);Send(3,scalar:0x1F600);Invoke(deactivate,dispatcher);Require(ReferenceEquals(Keyboard.FocusedElement,external)&&keys==3&&texts==1);
  var wrong=new Element();ContentOperations.SetParent(external,wrong);Send(1);Invoke(deactivate,dispatcher);Require(ReferenceEquals(Keyboard.FocusedElement,external));
  root.Focus();Send(1,key:2);Require(ReferenceEquals(Keyboard.FocusedElement,leaf));leaf.Focus();Send(1);Invoke(deactivate,dispatcher);Require(Keyboard.FocusedElement is null);
  var helper=rust.GetType("RPF.Platform.Rust.InputTargetTraversal",true)!.GetMethod("GetContainingVisual",BindingFlags.Static|BindingFlags.NonPublic)!;
  Require(Invoke(helper,null,null,false) is null);Require(Invoke(helper,null,new CustomVisual(),false) is null);
  Require(ReferenceEquals(Invoke(helper,null,root,false),root));Require(ReferenceEquals(Invoke(helper,null,c,true),leaf));middle.IsEnabled=false;Require(Invoke(helper,null,c,true) is null);Require(ReferenceEquals(Invoke(helper,null,c,false),leaf));middle.IsEnabled=true;
  ContentOperations.SetParent(middle,null);Require(Invoke(helper,null,c,false) is null);ContentOperations.SetParent(middle,c);Require(Invoke(helper,null,c,false) is null);ContentOperations.SetParent(middle,new DependencyObject());Require(Invoke(helper,null,c,false) is null);ContentOperations.SetParent(middle,new VisualBoundary());Require(Invoke(helper,null,c,false) is null);
  var foreign=OtherThread(()=>new Element());ContentOperations.SetParent(middle,foreign);Throws<InvalidOperationException>(()=>Invoke(helper,null,c,false));ContentOperations.SetParent(middle,leaf);Throws<InvalidOperationException>(()=>Invoke(helper,null,foreign,false));
 });
 [Test] public void PopupRestoreAndActualRustHostWindowRecipients()=>OnThread(()=>WithHosts(()=>
 {
  var ownerTarget=new Border{Width=80,Height=20};var owner=new Window{Content=ownerTarget};var otherTarget=new Border{Width=80,Height=20};var other=new Window{Content=otherTarget};owner.Show();other.Show();
  try
  {
   var prior=new ContentElement{Focusable=true};ContentOperations.SetParent(prior,ownerTarget);prior.Focus();
   var rust=System.Reflection.Assembly.Load("RPF.Platform.Rust");var hostType=rust.GetType("RPF.Platform.Rust.RustWpfWindow",true)!;using var managedHost=(IDisposable)Activator.CreateInstance(hostType,owner)!;var hostDispatch=hostType.GetMethod("DispatchKeyboard",BindingFlags.Instance|BindingFlags.NonPublic)!;var nativePacket=rust.GetType("RPF.Platform.Rust.NativeInputEvent",true)!;var hostKeys=0;var hostTexts=0;prior.KeyDown+=(_,_)=>hostKeys++;prior.TextInput+=(_,_)=>hostTexts++;foreach(var kind in new[]{1u,3u}){var packet=Activator.CreateInstance(nativePacket)!;foreach(var (name,value)in new[]{("Version",1u),("Kind",kind),("Key",13u),("Scalar",65u)})nativePacket.GetProperty(name,BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(packet,value);Invoke(hostDispatch,managedHost,packet);}Require(hostKeys==1&&hostTexts==1);Throws<ArgumentOutOfRangeException>(()=>Invoke(hostType.GetMethod("ConfigurePopup")!,managedHost,new Rect(0,0,0,1),false));
   var child=new Border{Width=40,Height=20};var popup=new Popup{PlacementTarget=ownerTarget,Child=child,IsOpen=true};var popupWindow=owner.OwnedWindows[0];var content=new ContentElement{Focusable=true};ContentOperations.SetParent(content,child);content.Focus();
   var resolve=System.Reflection.Assembly.Load("RPF.Platform.Rust").GetType("RPF.Platform.Rust.RustWpfWindow",true)!.GetMethod("ResolveKeyboardRecipient",BindingFlags.Static|BindingFlags.NonPublic)!;Require(ReferenceEquals(Invoke(resolve,null,owner),popupWindow));Require(ReferenceEquals(Invoke(resolve,null,other),other));
   var nestedChild=new Border{Width=20,Height=20};var nested=new Popup{PlacementTarget=child,Child=nestedChild,IsOpen=true};var nestedWindow=popupWindow.OwnedWindows[0];var nestedContent=new ContentElement{Focusable=true};ContentOperations.SetParent(nestedContent,nestedChild);nestedContent.Focus();Require(ReferenceEquals(Invoke(resolve,null,owner),nestedWindow));Require(ReferenceEquals(Invoke(resolve,null,popupWindow),nestedWindow));nested.IsOpen=false;Require(ReferenceEquals(Keyboard.FocusedElement,content));
   popup.IsOpen=false;Require(ReferenceEquals(Keyboard.FocusedElement,prior));Require(ReferenceEquals(Invoke(resolve,null,owner),owner));
   popup.IsOpen=true;content.Focus();popup.Child=new Border{Width=30,Height=20};Require(!content.IsKeyboardFocused);popup.IsOpen=false;
   prior.Focus();popup.IsOpen=true;var external=new ContentElement{Focusable=true};ContentOperations.SetParent(external,otherTarget);external.Focus();popup.IsOpen=false;Require(ReferenceEquals(Keyboard.FocusedElement,external));
   popup.IsOpen=true;prior.Focus();popup.IsOpen=false;Require(ReferenceEquals(Keyboard.FocusedElement,prior));
   var unassociated=new ContentElement{Focusable=true};unassociated.Focus();Require(ReferenceEquals(Invoke(resolve,null,owner),owner));
   var ordinaryChild=new Border();var ordinary=new Window{Owner=owner,Content=ordinaryChild};ordinary.Show();var ordinaryFocus=new ContentElement{Focusable=true};ContentOperations.SetParent(ordinaryFocus,ordinaryChild);ordinaryFocus.Focus();Require(ReferenceEquals(Invoke(resolve,null,owner),owner));ordinary.Close();
  }
  finally{owner.Close();other.Close();}
 }));
 [Test] public void RetainedTabsTransferContentFocusAndRejectHiddenContent()=>OnThread(()=>WithHosts(()=>
 {
  var firstRoot=new Border();var secondRoot=new Border();var first=new TabItem{Header="one",Content=firstRoot};var second=new TabItem{Header="two",Content=secondRoot};var tabs=new TabControl{RetainsContent=true};tabs.Items.Add(first);tabs.Items.Add(second);tabs.Measure(new Size(200,200));tabs.Arrange(new Rect(0,0,200,200));
  var c=new ContentElement{Focusable=true};ContentOperations.SetParent(c,firstRoot);Require(c.Focus());tabs.SelectedIndex=1;Require(ReferenceEquals(Keyboard.FocusedElement,second));Require(!c.Focus());tabs.SelectedIndex=0;Require(c.Focus());first.Content=new Border();Require(ReferenceEquals(Keyboard.FocusedElement,first));Require(!c.IsKeyboardFocused);
  var external=new ContentElement{Focusable=true};external.Focus();tabs.SelectedIndex=1;Require(ReferenceEquals(Keyboard.FocusedElement,external));
 }));
 private static void WithHosts(Action body)
 {
  var previous=PresentationRuntime.HostFactory;var previousMeasurer=TextServices.Measurer;try{PresentationRuntime.HostFactory=new HostFactory();TextServices.Measurer=new Measurer();body();}finally{Keyboard.Focus(null!);PresentationRuntime.HostFactory=previous;TextServices.Measurer=previousMeasurer;}
 }
 private sealed class Measurer:ITextMeasurer{public Size Measure(string text,double fontSize)=>new(text.Length*fontSize,fontSize);}
 private sealed class HostFactory:IPresentationHostFactory{public IWindowHost Create(Window window)=>new Host();}
 private sealed class Host:IPopupWindowHost
 {
  public bool IsOpen{get;private set;}public bool Topmost{get;set;}public Point ClientOrigin=>default;public Rect WorkArea=>new(0,0,800,600);public void ConfigurePopup(Rect bounds,bool activate){}public void Show()=>IsOpen=true;public void Pump(){}public void Invalidate(){}public void Dispose()=>IsOpen=false;
 }
 private sealed class VisualBoundary:Visual;
 private sealed class CustomVisual:DependencyObject,IInputElement
 {
  public bool IsEnabled=>true;public bool IsKeyboardFocused=>false;public bool Focusable{get;set;}public bool Focus()=>false;
  public event KeyEventHandler KeyDown{add{}remove{}}public event KeyEventHandler KeyUp{add{}remove{}}public event TextCompositionEventHandler TextInput{add{}remove{}}
  public event MouseWheelEventHandler MouseWheel{add{}remove{}}public event MouseWheelEventHandler PreviewMouseWheel{add{}remove{}}
  public void AddHandler(RoutedEvent routedEvent,Delegate handler){}public void RemoveHandler(RoutedEvent routedEvent,Delegate handler){}public void RaiseEvent(RoutedEventArgs e){}
 }
}
