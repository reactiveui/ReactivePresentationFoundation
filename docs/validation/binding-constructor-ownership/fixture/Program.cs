using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
var cases=new JsonArray();
foreach(var style in new[]{false,true})foreach(var throwingRemove in new[]{false,true})foreach(var nested in new[]{false,true}){
 var leaf=new ProbeSource{ThrowOnRemove=throwingRemove};var source=nested?new ProbeSource{ThrowOnAdd=false,ThrowOnRemove=throwingRemove,Child=leaf}:leaf;var observation=Construct(source,style,nested);Collect();var alive=observation.Target.IsAlive;var before=source.Subscribers;var late=Capture(source.Raise);var removed=source.Removes;
 cases.Add((JsonNode)new JsonObject{["kind"]=style?"StyleDataTrigger":"DirectBinding",["nestedPath"]=nested,["leafRemainingSubscriptions"]=leaf.Subscribers,["removeThrowsAfterRelease"]=throwingRemove,["originalExceptionPreserved"]=ReferenceEquals(observation.Error,leaf.SetupFailure),["error"]=observation.Error?.ToString(),["bindingInstalledAfterFailure"]=observation.Installed,["remainingSubscriptionsAfterPublicRetirement"]=before,["targetAliveWithOnlySourceRoot"]=alive,["lateError"]=late?.ToString(),["adds"]=source.Adds,["removes"]=removed});GC.KeepAlive(source);
}
Console.WriteLine(new JsonObject{["cases"]=cases,["scope"]="Actual public SetBinding or Style DataTrigger; source event add really stores handler then throws; optional remove actually releases then throws. Public binding/style retirement, bounded fullGC and genuine producer delivery. No target internals, reflection, synthetic subscriptions or WPF implementation bodies."}.ToJsonString(new(){WriteIndented=true}));
[MethodImpl(MethodImplOptions.NoInlining)]static (WeakReference Target,Exception? Error,bool Installed) Construct(ProbeSource source,bool style,bool nested){var target=new Control();Exception? failure;if(style){var definition=new Style(typeof(Control));var trigger=new DataTrigger{Binding=new Binding(nested?"Child.Flag":"Flag"){Source=source},Value=true};trigger.Setters.Add(new Setter(UIElement.OpacityProperty,0.5));definition.Triggers.Add(trigger);failure=Capture(()=>target.Style=definition);target.Style=null;}else{failure=Capture(()=>BindingOperations.SetBinding(target,UIElement.OpacityProperty,new Binding(nested?"Child.Number":"Number"){Source=source}));BindingOperations.ClearBinding(target,UIElement.OpacityProperty);}var installed=BindingOperations.GetBindingExpression(target,UIElement.OpacityProperty)is not null;return(new WeakReference(target),failure,installed);}
static Exception? Capture(Action action){try{action();return null;}catch(Exception e){return e;}}
static void Collect(){for(var i=0;i<3;i++){GC.Collect(GC.MaxGeneration,GCCollectionMode.Forced,true,true);GC.WaitForPendingFinalizers();}}
sealed class ProbeSource:INotifyPropertyChanged{
 private PropertyChangedEventHandler? _handlers;
 public readonly InvalidOperationException SetupFailure=new("original add accessor failed after storing handler");
 public bool ThrowOnAdd{get;init;}=true;public ProbeSource? Child{get;init;}public bool ThrowOnRemove{get;init;}
 public int Adds{get;private set;}
 public int Removes{get;private set;}
 public int Subscribers=>_handlers?.GetInvocationList().Length??0;
 public bool Flag=>true;
 public double Number=>0.5;
 public event PropertyChangedEventHandler? PropertyChanged{add{_handlers+=value;Adds++;if(ThrowOnAdd)throw SetupFailure;}remove{_handlers-=value;Removes++;if(ThrowOnRemove)throw new InvalidOperationException("cleanup remove failed after releasing handler");}}
 public void Raise()=>_handlers?.Invoke(this,new PropertyChangedEventArgs(null));
}
