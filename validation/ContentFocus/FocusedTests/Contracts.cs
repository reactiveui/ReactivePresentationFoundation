using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
namespace ContentFocus.Focused;
[NotInParallel]
public sealed class Contracts
{
 [Test] public void CanonicalCallerTransfersAndTypedDelivery()=>OnThread(()=>
 {
  var c=new ContentElement();var calls=0;var ev=new RoutedEvent("caller");
  Require(Genuine.Calls.Exercise(c,ev,new RoutedEventArgs(ev),(_,_)=>calls++,(_,_)=>calls++,(_,_)=>calls++,(_,_)=>calls++)==1);Require(calls==1);
  var ui=new Element{Focusable=true};var other=new ContentElement{Focusable=true};
  Require(ReferenceEquals(Genuine.Calls.Transfer(ui),ui));Require(ReferenceEquals(Genuine.Calls.Transfer(c),c));Require(!ui.IsKeyboardFocused&&c.IsKeyboardFocused);
  Require(ReferenceEquals(Genuine.Calls.Transfer(other),other));Require(!c.IsKeyboardFocused&&other.IsKeyboardFocused);Require(ReferenceEquals(Genuine.Calls.Transfer(ui),ui));
  Keyboard.Focus(c);c.KeyDown+=(_,e)=>{Require(e.Key==Key.A);calls++;};c.KeyUp+=(_,_)=>calls++;c.TextInput+=(_,_)=>calls++;
  c.RaiseEvent(new KeyEventArgs(Key.A,ModifierKeys.Control){RoutedEvent=Keyboard.KeyDownEvent});c.RaiseEvent(new KeyEventArgs(Key.A){RoutedEvent=Keyboard.KeyUpEvent});
  c.RaiseEvent(new TextCompositionEventArgs("text"){RoutedEvent=UIElement.TextInputEvent});Require(calls==4);
  Require(Keyboard.Focus(null!) is null&&!c.IsKeyboardFocused);Require(Keyboard.Focus(null!) is null);
  RecordExecution();
 });
 [Test] public void DefaultsPropertyCallbacksAndEligibility()=>OnThread(()=>
 {
  var c=new ContentElement();ContentOperations.SetParent(c,null);Require(!c.Focusable&&c.IsEnabled&&!c.IsKeyboardFocused&&!c.Focus());Throws<InvalidOperationException>(()=>c.SetValue(ContentElement.IsKeyboardFocusedProperty,true));c.Focusable=true;Require(c.Focus());c.Focusable=false;Require(Keyboard.FocusedElement is null&&!c.IsKeyboardFocused);
  c.Focusable=true;c.Focus();c.IsEnabled=false;Require(Keyboard.FocusedElement is null);Require(!c.Focus());c.IsEnabled=true;Require(c.Focus());
  var parent=new ContentElement{IsEnabled=false};ContentOperations.SetParent(c,parent);Require(Keyboard.FocusedElement is null&&!c.Focus());parent.IsEnabled=true;Require(c.Focus());
  var visual=new Element{Focusable=true};ContentOperations.SetParent(parent,visual);Require(c.Focus());visual.IsEnabled=false;Require(Keyboard.FocusedElement is null&&!c.Focus());visual.IsEnabled=true;
  Require(c.Focus());visual.Visibility=Visibility.Hidden;Require(Keyboard.FocusedElement is null&&!c.Focus());visual.Visibility=Visibility.Visible;Require(c.Focus());
  var disabled=new Element{IsEnabled=false};ContentOperations.SetParent(c,disabled);Require(Keyboard.FocusedElement is null&&!c.Focus());ContentOperations.SetParent(c,null);Require(c.Focus());
  ContentOperations.SetParent(c,new DependencyObject());Require(Keyboard.FocusedElement is null&&!c.Focus());ContentOperations.SetParent(c,c);Require(!c.Focus());ContentOperations.SetParent(c,parent);ContentOperations.SetParent(parent,c);Require(!c.Focus());ContentOperations.SetParent(parent,null);Require(c.Focus());
  var foreign=OtherThread(()=>new ContentElement());Throws<InvalidOperationException>(()=>ContentOperations.SetParent(c,foreign));Require(Keyboard.FocusedElement is null&&!c.IsKeyboardFocused&&ReferenceEquals(ContentOperations.GetParent(c),foreign));ContentOperations.SetParent(c,null);
  Require(c.Focus());var outsider=OtherThread(()=>new ContentElement{Focusable=true});Throws<InvalidOperationException>(()=>Keyboard.Focus(outsider));Require(ReferenceEquals(Keyboard.FocusedElement,c));
  var logical=new System.Windows.Documents.Run("x"){Focusable=true};var span=new System.Windows.Documents.Span{IsEnabled=false};span.Inlines.Add(logical);Require(logical.Focus());
 });
 [Test] public void LossAndGainRedirectFailuresAndGenerationStaleness()=>OnThread(()=>
 {
  foreach(var gain in new[]{false,true})foreach(var fail in new[]{false,true})
  {
   var a=new ContentElement{Focusable=true};var b=new ContentElement{Focusable=true};var final=new Element{Focusable=true};a.Focus();
   RoutedEventHandler handler=(_,_)=>{Keyboard.Focus(final);if(fail)throw new Marker();};var subject=gain?b:a;var ev=gain?UIElement.GotKeyboardFocusEvent:UIElement.LostKeyboardFocusEvent;subject.AddHandler(ev,handler);
   if(fail)Throws<Marker>(()=>Keyboard.Focus(b));else Keyboard.Focus(b);Require(ReferenceEquals(Keyboard.FocusedElement,final)&&final.IsKeyboardFocused&&!a.IsKeyboardFocused&&!b.IsKeyboardFocused);Keyboard.Focus(null!);
  }
  foreach(var property in new[]{false,true})foreach(var gain in new[]{false,true})
  {
   var a=new CallbackContent{Focusable=true};var b=new CallbackContent{Focusable=true};var final=new ContentElement{Focusable=true};a.Focus();var subject=gain?b:a;
   if(property)subject.Callback=focused=>{if(focused==gain){Keyboard.Focus(final);throw new Marker();}};else subject.AddHandler(gain?UIElement.GotKeyboardFocusEvent:UIElement.LostKeyboardFocusEvent,new RoutedEventHandler((_,_)=>throw new Marker()));
   Throws<Marker>(()=>Keyboard.Focus(b));Require(ReferenceEquals(Keyboard.FocusedElement,property?final:b));Require(!(property?b:a).IsKeyboardFocused);a.Callback=null;b.Callback=null;Keyboard.Focus(null!);
  }
  foreach(var invalidate in new[]{0,1,2})
  {
   var a=new ContentElement{Focusable=true};a.AddHandler(UIElement.GotKeyboardFocusEvent,new RoutedEventHandler((_,_)=>{if(invalidate==0)a.Focusable=false;else if(invalidate==1)a.IsEnabled=false;else ContentOperations.SetParent(a,new Element{IsEnabled=false});}));Require(!a.Focus());Require(Keyboard.FocusedElement is null&&!a.IsKeyboardFocused);
  }
  var x=new ContentElement{Focusable=true};var y=new ContentElement{Focusable=true};x.Focus();RoutedEventHandler redirect=(_,_)=>{Keyboard.Focus(x);throw new Marker();};x.AddHandler(UIElement.LostKeyboardFocusEvent,redirect);Throws<Marker>(()=>Keyboard.Focus(y));Require(ReferenceEquals(Keyboard.FocusedElement,x)&&x.IsKeyboardFocused&&!y.IsKeyboardFocused);x.RemoveHandler(UIElement.LostKeyboardFocusEvent,redirect);
 });
 [Test] public void ContentDetachAndContainingVisualRespectOnlyContentAssociations()=>OnThread(()=>
 {
  var visual=new Element();var parent=new ContentElement();var c=new ContentElement{Focusable=true};ContentOperations.SetParent(c,parent);ContentOperations.SetParent(parent,visual);c.Focus();RoutedEventHandler reject=(_,_)=>Require(!c.Focus());c.AddHandler(UIElement.LostKeyboardFocusEvent,reject);ContentOperations.SetParent(parent,null);Require(Keyboard.FocusedElement is null);c.RemoveHandler(UIElement.LostKeyboardFocusEvent,reject);Require(c.Focus());Keyboard.Focus(null!);
  var helper=typeof(Keyboard).GetMethod("GetContainingVisual",BindingFlags.Static|BindingFlags.NonPublic)!;Require(Invoke(helper,null,new object?[]{null}) is null);Require(ReferenceEquals(Invoke(helper,null,visual),visual));Require(Invoke(helper,null,c) is null);ContentOperations.SetParent(parent,visual);Require(ReferenceEquals(Invoke(helper,null,c),visual));ContentOperations.SetParent(parent,c);Require(Invoke(helper,null,c) is null);ContentOperations.SetParent(parent,new DependencyObject());Require(Invoke(helper,null,c) is null);ContentOperations.SetParent(parent,OtherThread(()=>new Element()));Throws<InvalidOperationException>(()=>Invoke(helper,null,c));ContentOperations.SetParent(parent,null);
 });
 [Test] public void PrepublicationRedirectAndFailureKeepDerivedFocusCurrent()=>OnThread(()=>
 {
  foreach(var fail in new[]{false,true})
  {
   var target=new MutationContent{Focusable=true};var final=new ContentElement{Focusable=true};target.Mutation=()=>{Keyboard.Focus(final);if(fail)throw new Marker();};
   if(fail)Throws<Marker>(()=>target.Focus());else Require(!target.Focus());Require(ReferenceEquals(Keyboard.FocusedElement,final)&&final.IsKeyboardFocused&&!target.IsKeyboardFocused);
  }
 });
 [Test] public void PrepublicationFailureClearsAnUnacquiredTarget()=>OnThread(()=>
 {
  var eligibility=new GetterContent{Focusable=true};eligibility.FocusableReads=0;eligibility.ThrowAt=2;Throws<Marker>(()=>eligibility.Focus());Require(Keyboard.FocusedElement is null&&!eligibility.IsKeyboardFocused);
  var previous=new ContentElement{Focusable=true};previous.Focus();var target=new MutationContent{Focusable=true};target.Mutation=()=>throw new Marker();Throws<Marker>(()=>target.Focus());Require(Keyboard.FocusedElement is null&&!previous.IsKeyboardFocused&&!target.IsKeyboardFocused);
  var lost=new MutationContent{Focusable=true};lost.Focus();var next=new ContentElement{Focusable=true};lost.Mutation=()=>throw new Marker();Throws<Marker>(()=>Keyboard.Focus(next));Require(ReferenceEquals(Keyboard.FocusedElement,next)&&next.IsKeyboardFocused&&!lost.IsKeyboardFocused);
  Keyboard.Focus(null!);var denied=new MutationContent{Focusable=true};denied.Focus();denied.PersistentFailure=true;Throws<Marker>(()=>Keyboard.Focus(next));Require(ReferenceEquals(Keyboard.FocusedElement,denied)&&denied.IsKeyboardFocused&&!next.IsKeyboardFocused);denied.PersistentFailure=false;Keyboard.Focus(null!);
 });
 [Test] public void AttachmentKeepsFirstErrorAndCleansContentFocus()=>OnThread(()=>
 {
  foreach(var failMeasure in new[]{false,true})
  {
   var disabled=new Element{IsEnabled=false};var child=new Element();var c=new ContentElement{Focusable=true};ContentOperations.SetParent(c,child);c.Focus();var first=new Marker();var second=new Marker();if(failMeasure)child.Invalidated+=(_,_)=>throw first;c.AddHandler(UIElement.LostKeyboardFocusEvent,new RoutedEventHandler((_,_)=>throw second));var observed=Throws<Marker>(()=>disabled.Add(child));Require(ReferenceEquals(observed,failMeasure?first:second)&&ReferenceEquals(child.VisualParent,disabled)&&Keyboard.FocusedElement is null&&!c.IsKeyboardFocused);
  }
  var getter=new GetterContent{Focusable=true,ThrowFocusAt=5};Throws<Marker>(()=>getter.Focus());Require(ReferenceEquals(Keyboard.FocusedElement,getter)&&getter.IsKeyboardFocused);
 });
 [Test] public void UnsupportedCustomInputPolicyIsBeforeMutation()=>OnThread(()=>
 {
  var c=new ContentElement{Focusable=true};c.Focus();var custom=new CustomInput();Throws<ArgumentException>(()=>Keyboard.Focus(custom));Require(ReferenceEquals(Keyboard.FocusedElement,c)&&c.IsKeyboardFocused&&custom.Calls==0);
 });
 [Test] public void DetachScopesCopiesNestingAndReattachment()=>OnThread(()=>
 {
  var begin=typeof(Keyboard).GetMethod("BeginDetachedFocusCancellation",BindingFlags.Static|BindingFlags.NonPublic)!;
  object Begin(DependencyObject root)=>Invoke(begin,null,root)!;
  var root=new Element();var child=new Element();root.Add(child);var c=new ContentElement{Focusable=true};ContentOperations.SetParent(c,child);c.Focus();
  RoutedEventHandler reject=(_,_)=>Require(!c.Focus());c.AddHandler(UIElement.LostKeyboardFocusEvent,reject);root.Remove(child);c.RemoveHandler(UIElement.LostKeyboardFocusEvent,reject);Require(Keyboard.FocusedElement is null);Require(c.Focus());Keyboard.Focus(null!);
  var first=Begin(child);var copied=RuntimeHelpersCopy(first);Require(!c.Focus());var second=Begin(c);((IDisposable)first).Dispose();((IDisposable)second).Dispose();((IDisposable)first).Dispose();Require(c.Focus());Keyboard.Focus(null!);
  var newer=Begin(child);((IDisposable)copied).Dispose();Require(!c.Focus());root.Add(child);Require(c.Focus());((IDisposable)newer).Dispose();Keyboard.Focus(null!);
  ContentOperations.SetParent(c,null);var scope=Begin(c);OtherThread(()=>{((IDisposable)scope).Dispose();return true;});Require(!c.Focus());ContentOperations.SetParent(c,child);Require(c.Focus());((IDisposable)scope).Dispose();Require(c.Focus());
  for(var i=0;i<64;i++){var token=Begin(new ContentElement());((IDisposable)token).Dispose();}
  var weak=DisposedScopeRoot(begin);GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();Require(!weak.IsAlive);
  Invoke(typeof(Contracts).GetMethod(nameof(MeasureScopeAllocation),BindingFlags.Static|BindingFlags.NonPublic)!.MakeGenericMethod(begin.ReturnType),null,begin);
  static object RuntimeHelpersCopy(object value)=>System.Runtime.CompilerServices.RuntimeHelpers.GetObjectValue(value);
 });
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 private static WeakReference DisposedScopeRoot(MethodInfo begin){var root=new ContentElement();var weak=new WeakReference(root);var token=(IDisposable)Invoke(begin,null,root)!;token.Dispose();return weak;}
 private static void MeasureScopeAllocation<TScope>(MethodInfo method)where TScope:struct,IDisposable
 {
  var begin=(Func<DependencyObject,TScope>)method.CreateDelegate(typeof(Func<DependencyObject,TScope>));var root=new ContentElement();
  for(var i=0;i<128;i++){var scope=begin(root);scope.Dispose();}
  var before=GC.GetAllocatedBytesForCurrentThread();for(var i=0;i<4096;i++){var scope=begin(root);scope.Dispose();}Require(GC.GetAllocatedBytesForCurrentThread()==before);
 }
 private sealed class Marker:Exception;
 private sealed class GetterContent:ContentElement
 {
  public int FocusableReads;public int ThrowAt;public int FocusReads;public int ThrowFocusAt;
  protected override object GetValueCore(DependencyProperty dp){if(dp==FocusableProperty&&++FocusableReads==ThrowAt)throw new Marker();if(dp==IsKeyboardFocusedProperty&&++FocusReads==ThrowFocusAt)throw new Marker();return base.GetValueCore(dp);}
 }
 private sealed class MutationContent:ContentElement
 {
  public Action? Mutation;public bool PersistentFailure;
  protected override void VerifyMutationAccess(){base.VerifyMutationAccess();if(PersistentFailure)throw new Marker();var action=Mutation;Mutation=null;action?.Invoke();}
 }
 private sealed class CallbackContent:ContentElement
 {
  public Action<bool>? Callback;
  protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){base.OnPropertyChanged(e);if(e.Property==IsKeyboardFocusedProperty)Callback?.Invoke(IsKeyboardFocused);}
 }
 internal sealed class Element:UIElement
 {
  public void Add(Visual child)=>AddVisualChild(child);
  public void Remove(Visual child)=>RemoveVisualChild(child);
 }
 private sealed class CustomInput:IInputElement
 {
  public int Calls; public bool IsEnabled=>true;public bool IsKeyboardFocused=>false;public bool Focusable{get;set;}
  public bool Focus(){Calls++;return true;}
  public event KeyEventHandler KeyDown{add{}remove{}}public event KeyEventHandler KeyUp{add{}remove{}}public event TextCompositionEventHandler TextInput{add{}remove{}}
  public event MouseWheelEventHandler MouseWheel{add{}remove{}}public event MouseWheelEventHandler PreviewMouseWheel{add{}remove{}}
  public void AddHandler(RoutedEvent routedEvent,Delegate handler)=>Calls++;public void RemoveHandler(RoutedEvent routedEvent,Delegate handler)=>Calls++;public void RaiseEvent(RoutedEventArgs e)=>Calls++;
 }
 internal static void OnThread(Action body)
 {
  Exception? failure=null;var thread=new Thread(()=>{try{body();}catch(Exception e){failure=e;}finally{try{Keyboard.Focus(null!);}catch(Exception e){failure??=e;}}});thread.Start();thread.Join();if(failure is not null)ExceptionDispatchInfo.Capture(failure).Throw();
 }
 internal static T OtherThread<T>(Func<T> body){T result=default!;Exception? failure=null;var t=new Thread(()=>{try{result=body();}catch(Exception e){failure=e;}});t.Start();t.Join();if(failure is not null)ExceptionDispatchInfo.Capture(failure).Throw();return result;}
 internal static object? Invoke(MethodBase method,object? target,params object?[] args){try{return method is ConstructorInfo ctor?ctor.Invoke(args):method.Invoke(target,args);}catch(TargetInvocationException e)when(e.InnerException is not null){ExceptionDispatchInfo.Capture(e.InnerException).Throw();throw;}}
 internal static void Require(bool condition){if(!condition)throw new InvalidOperationException("ContentFocus assertion failed");}
 internal static T Throws<T>(Action action)where T:Exception{try{action();}catch(T error){return error;}throw new InvalidOperationException("Expected "+typeof(T));}
 private static void RecordExecution()
 {
  var path=Environment.GetEnvironmentVariable("CONTENT_FOCUS_EXECUTION_RECORD");if(path is null)throw new InvalidOperationException("CONTENT_FOCUS_EXECUTION_RECORD required");
  var assemblies=new[]{typeof(ContentElement).Assembly,typeof(Genuine.Calls).Assembly,typeof(DependencyObject).Assembly,typeof(FrameworkContentElement).Assembly,System.Reflection.Assembly.Load("RPF.Core"),System.Reflection.Assembly.Load("System.Xaml"),System.Reflection.Assembly.Load("RPF.Wpf.Skia"),System.Reflection.Assembly.Load("RPF.Platform.Rust")};
  var receipt=Environment.GetEnvironmentVariable("CONTENT_FOCUS_PRELAUNCH_RECORD")??throw new InvalidOperationException("CONTENT_FOCUS_PRELAUNCH_RECORD required");using var pinned=JsonDocument.Parse(File.ReadAllText(receipt));
  var collector=Environment.GetEnvironmentVariable("CONTENT_FOCUS_COLLECTOR_ACTIVE")=="1";
  var rows=assemblies.Select(a=>
  {
   var dll=a.Location;var pdb=Path.ChangeExtension(dll,".pdb");var dllHash=Hash(dll);var pdbHash=Hash(pdb);var expected=pinned.RootElement.GetProperty("executionFiles");var originalMvid=pinned.RootElement.GetProperty("executionMvids").GetProperty(dll).GetGuid();var originalDllHash=expected.GetProperty(dll).GetString();var originalPdbHash=expected.GetProperty(pdb).GetString();
   using var peStream=File.OpenRead(dll);using var pe=new PEReader(peStream);var peMetadata=pe.GetMetadataReader();var currentPeMvid=peMetadata.GetGuid(peMetadata.GetModuleDefinition().Mvid);var debugEntry=pe.ReadDebugDirectory().First(e=>e.Type==DebugDirectoryEntryType.CodeView);var codeView=pe.ReadCodeViewDebugDirectoryData(debugEntry);using var pdbStream=File.OpenRead(pdb);using var pdbProvider=MetadataReaderProvider.FromPortablePdbStream(pdbStream);var pdbId=pdbProvider.GetMetadataReader().DebugMetadataHeader!.Id;var pdbGuid=new Guid(pdbId.AsSpan(0,16));var pdbStamp=BitConverter.ToUInt32(pdbId.AsSpan(16,4));
   return new{a.FullName,a.Location,mvid=a.ManifestModule.ModuleVersionId,originalMvid,currentPeMvid,mvidEqual=originalMvid==a.ManifestModule.ModuleVersionId&&currentPeMvid==a.ManifestModule.ModuleVersionId,dllHash,originalDllHash,dllEqual=originalDllHash==dllHash,pdbHash,originalPdbHash,pdbEqual=originalPdbHash==pdbHash,pdbGuid,pdbStamp,pePdbGuid=codeView.Guid,pePdbStamp=debugEntry.Stamp,liveDebugPairEqual=pdbGuid==codeView.Guid&&pdbStamp==debugEntry.Stamp};
  }).ToArray();
  File.WriteAllText(path,JsonSerializer.Serialize(new{process=Environment.ProcessPath,commandLine=Environment.GetCommandLineArgs(),prelaunchReceipt=receipt,prelaunchSha256=Hash(receipt),collectorActive=collector,assemblies=rows},new JsonSerializerOptions{WriteIndented=true}));
  var failures=rows.Where(p=>!p.mvidEqual||!p.liveDebugPairEqual||(!collector&&(!p.pdbEqual||!p.dllEqual))).Select(p=>new{p.Location,p.mvidEqual,p.pdbEqual,p.dllEqual,p.liveDebugPairEqual}).ToArray();if(failures.Length!=0)throw new InvalidOperationException("Inrun identity guards: "+JsonSerializer.Serialize(failures));
  static string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
 }
}
