using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Documents;
namespace ContentElementRouting.Focused;
public sealed class Contracts
{
    [Test]
    public void AllRouteStrategiesAndSourceIdentities()
    {
        foreach(var strategy in new[]{RoutingStrategy.Bubble,RoutingStrategy.Tunnel,RoutingStrategy.Direct})
        foreach(var mixed in new[]{false,true})
        foreach(var explicitSource in new[]{false,true})
        {
            var leaf=new ContentElement(); var middle=new ContentElement(); var root=new ContentElement(); var ui=new Element(); var top=new Element();
            ContentOperations.SetParent(leaf,middle); ContentOperations.SetParent(middle,mixed?ui:root); top.Add(ui);
            var ev=new RoutedEvent("route",strategy); var trace=new List<string>(); var source=explicitSource?new object():leaf;
            foreach(var (node,name) in new (ContentElement,string)[]{(leaf,"l"),(middle,"m"),(root,"r")}) node.AddHandler(ev,new RoutedEventHandler((s,e)=>{ Require(ReferenceEquals(s,node)&&ReferenceEquals(e.Source,source)&&ReferenceEquals(e.OriginalSource,source));trace.Add(name);}));
            foreach(var (node,name) in new[]{(ui,"u"),(top,"t")}) node.AddHandler(ev,new RoutedEventHandler((s,e)=>{Require(ReferenceEquals(s,node)&&ReferenceEquals(e.Source,source));trace.Add(name);}));
            var args=new RoutedEventArgs(ev,explicitSource?source:null!);leaf.RaiseEvent(args);
            var expected=strategy==RoutingStrategy.Direct?new[]{"l"}:mixed?new[]{"l","m","u","t"}:new[]{"l","m","r"};
            Equal(trace,strategy==RoutingStrategy.Tunnel?expected.Reverse():expected);
            Require(ReferenceEquals(args.Source,source)&&ReferenceEquals(args.OriginalSource,source));
        }
    }

    [Test]
    public void BoundariesAndDirectIgnoreAncestors()
    {
        var leaf=new ContentElement(); var parent=new ContentElement();var ui=new Element();var top=new Element();top.Add(ui);
        var ev=new RoutedEvent("boundary");var trace=new List<string>();leaf.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("leaf")));parent.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("parent")));ui.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("ui")));top.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("top")));
        ContentOperations.SetParent(leaf,new DependencyObject());leaf.RaiseEvent(new(ev));Equal(trace,["leaf"]);trace.Clear();ContentOperations.SetParent(leaf,OnThread(()=>new DependencyObject()));leaf.RaiseEvent(new(ev));Equal(trace,["leaf"]);
        trace.Clear();ContentOperations.SetParent(leaf,parent);ContentOperations.SetParent(parent,ui);ui.RaiseEvent(new(ev));Equal(trace,["ui","top"]);
        var visualBoundary=new VisualBoundary();visualBoundary.Add(ui.DetachFrom(top));trace.Clear();leaf.RaiseEvent(new(ev));Equal(trace,["leaf","parent","ui"]);
        var foreign=OnThread(()=>new ContentElement());ContentOperations.SetParent(leaf,foreign);var direct=new RoutedEvent("direct",RoutingStrategy.Direct);leaf.AddHandler(direct,new RoutedEventHandler((_,_)=>trace.Add("direct")));trace.Clear();leaf.RaiseEvent(new(direct));Equal(trace,["direct"]);
        ContentOperations.SetParent(leaf,leaf);trace.Clear();leaf.RaiseEvent(new(direct));Equal(trace,["direct"]);
        var run=new Run("x");var span=new Span();span.Inlines.Add(run);Require(ReferenceEquals(run.Parent,span));trace.Clear();span.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("logical")));run.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("run")));run.RaiseEvent(new(ev));Equal(trace,["run"]);
    }

    [Test]
    public void DuplicateMulticastLastContiguousRemovalAndFlags()
    {
        var node=new ContentElement();var ev=new RoutedEvent("remove");var trace=new List<string>();RoutedEventHandler a=(_,_)=>trace.Add("a"),b=(_,_)=>trace.Add("b"),c=(_,_)=>trace.Add("c");
        node.RemoveHandler(ev,a);node.AddHandler(ev,a+b);node.AddHandler(ev,a);node.AddHandler(ev,b);node.RemoveHandler(ev,a+b);node.RaiseEvent(new(ev));Equal(trace,["a","b"]);
        trace.Clear();node.RemoveHandler(ev,b+a);node.RemoveHandler(ev,c);node.RemoveHandler(ev,a+b);node.RaiseEvent(new(ev));Equal(trace,[]);
        node.AddHandler(ev,a+b+a);node.RemoveHandler(ev,a+b);trace.Clear();node.RaiseEvent(new(ev));Equal(trace,["a"]);node.RemoveHandler(ev,a);
        node.AddHandler(ev,a);node.AddHandler(ev,c);node.AddHandler(ev,b);node.RemoveHandler(ev,a+b);trace.Clear();node.RaiseEvent(new(ev));Equal(trace,["a","c","b"]);node.RemoveHandler(ev,a+c+b);
        foreach(var include in new[]{false,true}){node.AddHandler(ev,a,include);node.AddHandler(ev,a,!include);node.RemoveHandler(ev,a);trace.Clear();node.RaiseEvent(new(ev){Handled=true});Equal(trace,include?["a"]:[]);node.RemoveHandler(ev,a);}
        node.AddHandler(ev,a+b,true);node.RemoveHandler(ev,b);trace.Clear();node.RaiseEvent(new(ev){Handled=true});Equal(trace,["a"]);node.RemoveHandler(ev,a);node.RemoveHandler(ev,a);
        EventHandler<RoutedEventArgs> compatible=(_,_)=>trace.Add("compat");node.AddHandler(ev,compatible);trace.Clear();node.RaiseEvent(new(ev));Equal(trace,["compat"]);node.RemoveHandler(ev,compatible);
    }

    [Test]
    public void HandledClassOrderAndTransitions()
    {
        foreach(var prehandled in new[]{false,true})
        {
            var ev=new RoutedEvent("classes");var trace=new List<string>();
            EventManager.RegisterClassHandler(typeof(DerivedContent),ev,new RoutedEventHandler((_,e)=>{trace.Add("derived");e.Handled=true;}));
            EventManager.RegisterClassHandler(typeof(DerivedContent),ev,new RoutedEventHandler((_,e)=>{trace.Add("observe");e.Handled=false;}),true);
            EventManager.RegisterClassHandler(typeof(BaseContent),ev,new RoutedEventHandler((_,e)=>{trace.Add("base");e.Handled=true;}));
            EventManager.RegisterClassHandler(typeof(ContentElement),ev,new RoutedEventHandler((_,_)=>trace.Add("forbidden")));
            var node=new DerivedContent();node.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("forbidden-instance")));node.AddHandler(ev,new RoutedEventHandler((_,e)=>{trace.Add("instance-observe");e.Handled=false;}),true);node.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("instance")));
            node.RaiseEvent(new(ev){Handled=prehandled});Equal(trace,prehandled?["observe","base","instance-observe","instance"]:["derived","observe","base","instance-observe","instance"]);
        }
    }

    [Test]
    public void EntireRouteSnapshotsSurviveClassInstanceAndTreeMutationAndNesting()
    {
        foreach(var strategy in new[]{RoutingStrategy.Bubble,RoutingStrategy.Tunnel})
        {
            var leaf=new DerivedContent();var parent=new DerivedContent();var ui=new Element();var top=new Element();top.Add(ui);ContentOperations.SetParent(leaf,parent);ContentOperations.SetParent(parent,ui);
            var ev=new RoutedEvent("snapshots",strategy);var trace=new List<string>();var changed=false;var nested=false;
            RoutedEventHandler old=(_,_)=>trace.Add(nested?"nested-old":"old"),added=(_,_)=>trace.Add(nested?"nested-new":"new");
            parent.AddHandler(ev,old);EventManager.RegisterClassHandler(typeof(DerivedContent),ev,new RoutedEventHandler((s,_)=>trace.Add((nested?"nested-class:":"class:")+(ReferenceEquals(s,leaf)?"leaf":"parent"))));
            var first=strategy==RoutingStrategy.Bubble?(object)leaf:top;
            RoutedEventHandler mutate=(_,_)=>{trace.Add(nested?"nested-first":"first");if(changed)return;changed=true;parent.RemoveHandler(ev,old);parent.AddHandler(ev,added);ContentOperations.SetParent(leaf,new ContentElement());top.Remove(ui);EventManager.RegisterClassHandler(typeof(DerivedContent),ev,new RoutedEventHandler((_,_)=>trace.Add(nested?"nested-added-class":"added-class")));nested=true;leaf.RaiseEvent(new(ev));nested=false;};
            if(first is ContentElement ce)ce.AddHandler(ev,mutate);else ((Element)first).AddHandler(ev,mutate);
            ui.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("ui")));top.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("top")));
            leaf.RaiseEvent(new(ev));
            Equal(trace,strategy==RoutingStrategy.Bubble?["class:leaf","first","nested-class:leaf","nested-added-class","nested-first","class:parent","old","ui","top"]:["first","nested-class:leaf","nested-added-class","top","ui","class:parent","old","class:leaf"]);
            trace.Clear();ContentOperations.SetParent(leaf,parent);top.Add(ui);leaf.RaiseEvent(new(ev));Equal(trace,strategy==RoutingStrategy.Bubble?["class:leaf","added-class","first","class:parent","added-class","new","ui","top"]:["first","top","ui","class:parent","added-class","new","class:leaf","added-class"]);
        }
    }

    [Test]
    public void RegisteredAndSyntheticDelegatePoliciesAndVirtualArgsIdentity()
    {
        var node=new ContentElement();var ev=EventManager.RegisterRoutedEvent("registered"+Guid.NewGuid(),RoutingStrategy.Bubble,typeof(Custom),typeof(Contracts));var seen=new List<Delegate>();var count=0;Custom typed=(_,_)=>count++;RoutedEventHandler universal=(_,_)=>count++;
        Throws<ArgumentException>(()=>node.AddHandler(ev,new EventHandler<RoutedEventArgs>((_,_)=>{})),"handler");Throws<ArgumentException>(()=>node.AddHandler(ev,new OtherCustom((_,_)=>{})),"handler");
        Custom classHandler=(_,_)=>count++;EventManager.RegisterClassHandler(typeof(ContentElement),ev,classHandler);node.AddHandler(ev,typed);node.AddHandler(ev,universal,true);var args=new InspectArgs(ev,seen);node.RaiseEvent(args);Require(count==3&&seen.Count==2&&ReferenceEquals(seen[0],classHandler)&&ReferenceEquals(seen[1],typed));node.RemoveHandler(ev,typed);node.RemoveHandler(ev,universal);
        var synthetic=new RoutedEvent("synthetic");var customArgs=new SpecialArgs(synthetic);var specialCount=0;Special custom=(_,_)=>specialCount++;node.AddHandler(synthetic,custom);node.RaiseEvent(customArgs);Require(specialCount==1);node.RemoveHandler(synthetic,custom);
        node.AddHandler(synthetic,new Custom((_,_)=>count++));node.RaiseEvent(new(synthetic));Require(count==4);
        Throws<ArgumentException>(()=>node.AddHandler(synthetic,new Action(()=>{})));Throws<ArgumentException>(()=>node.AddHandler(synthetic,new Func<object,RoutedEventArgs,int>((_,_)=>0)));Throws<ArgumentException>(()=>node.AddHandler(synthetic,new WrongSender((_,_)=>{})));Throws<ArgumentException>(()=>node.AddHandler(synthetic,new WrongArgs((_,_)=>{})));
        node.RemoveHandler(synthetic,new Action(()=>{}));
    }

    [Test]
    public void KeyboardHooksRunFirstAndUpdateModifiers()
    {
        var leaf=new ContentElement();var ui=new Element();var top=new Element();top.Add(ui);ContentOperations.SetParent(leaf,ui);var trace=new List<string>();ui.Trace=trace;top.Trace=trace;ui.Label="ui";top.Label="top";
        EventManager.RegisterClassHandler(typeof(Element),UIElement.KeyDownEvent,new KeyEventHandler((s,e)=>{trace.Add(((Element)s).Label+"-class");Require(Keyboard.Modifiers==e.Modifiers);}),true);
        leaf.AddHandler(UIElement.KeyDownEvent,new KeyEventHandler((_,_)=>trace.Add("leaf")));
        ui.AddHandler(UIElement.KeyDownEvent,new KeyEventHandler((_,_)=>trace.Add("ui-instance")),true);top.AddHandler(UIElement.KeyDownEvent,new KeyEventHandler((_,_)=>trace.Add("top-instance")),true);
        ui.HandleHook=true;leaf.RaiseEvent(new KeyEventArgs(Key.A,ModifierKeys.Control){RoutedEvent=UIElement.KeyDownEvent});Equal(trace,["leaf","ui-hook","ui-class","ui-instance","top-class","top-instance"]);Require(Keyboard.Modifiers==ModifierKeys.Control);
        trace.Clear();leaf.RaiseEvent(new KeyEventArgs(Key.A,ModifierKeys.Shift){RoutedEvent=UIElement.KeyDownEvent,Handled=true});Equal(trace,["ui-class","ui-instance","top-class","top-instance"]);Require(Keyboard.Modifiers==ModifierKeys.Shift);
        trace.Clear();leaf.RaiseEvent(new KeyEventArgs(Key.A,ModifierKeys.Alt){RoutedEvent=UIElement.KeyUpEvent});Require(Keyboard.Modifiers==ModifierKeys.Alt);Equal(trace,["ui-up","top-up"]);
    }

    [Test]
    public void ExistingUIElementProtectedTypedHandlersAndRemovalRemainIntact()
    {
        var node=new Element();var ev=new RoutedEvent("protected");var count=0;Custom a=(_,_)=>count++,b=(_,_)=>count+=10;node.AddCustom(ev,a+b);node.AddCustom(ev,a);node.AddCustom(ev,b);node.RemoveCustom(ev,a+b);node.RaiseEvent(new(ev));Require(count==11);node.RemoveCustom(ev,a+b);node.RaiseEvent(new(ev));Require(count==11);node.RemoveCustom(ev,a);node.AddCustom(ev,a);node.RemoveHandler(ev,a);node.RaiseEvent(new(ev));Require(count==11);
        node.AddHandler(ev,new EventHandler<RoutedEventArgs>((_,_)=>count++));node.RaiseEvent(new(ev));Require(count==12);Custom publicCustom=(_,_)=>count+=100;node.AddHandler(ev,publicCustom,true);node.RaiseEvent(new(ev){Handled=true});Require(count==112);node.RemoveHandler(ev,publicCustom);node.RaiseEvent(new(ev){Handled=true});Require(count==112);
    }

    [Test]
    public void ArgumentAndOwnerValidationAndNoEvent()
    {
        var node=new ContentElement();var ev=new RoutedEvent("validation");RoutedEventHandler h=(_,_)=>{};
        Throws<ArgumentNullException>(()=>node.AddHandler(null!,h),"routedEvent");Throws<ArgumentNullException>(()=>node.AddHandler(ev,null!),"handler");Throws<ArgumentNullException>(()=>node.AddHandler(null!,h,true),"routedEvent");Throws<ArgumentNullException>(()=>node.AddHandler(ev,null!,true),"handler");Throws<ArgumentNullException>(()=>node.RemoveHandler(null!,h),"routedEvent");Throws<ArgumentNullException>(()=>node.RemoveHandler(ev,null!),"handler");Throws<ArgumentNullException>(()=>node.RaiseEvent(null!),"e");
        var args=new RoutedEventArgs();node.RaiseEvent(args);Require(ReferenceEquals(args.Source,node));var source=new object();node.RaiseEvent(new(){Source=source,Handled=true});var ui=new Element();ContentOperations.SetParent(node,ui);node.RaiseEvent(new());ui.RaiseEvent(new());ui.RaiseEvent(new(){Source=source});
        foreach(var operation in new Action[]{()=>node.AddHandler(ev,h),()=>node.RemoveHandler(ev,h),()=>node.RaiseEvent(new(ev))}){var failure=OnThread(()=>Capture(operation));Require(failure is InvalidOperationException);}
    }

    [Test]
    public void EveryParticipatingNodeAccessAndCyclesFailBeforeHandlers()
    {
        foreach(var strategy in new[]{RoutingStrategy.Bubble,RoutingStrategy.Tunnel})
        {
            var leaf=new ContentElement();var parent=new ContentElement();var ev=new RoutedEvent("access",strategy);var calls=0;leaf.AddHandler(ev,new RoutedEventHandler((_,_)=>calls++));ContentOperations.SetParent(leaf,parent);ContentOperations.SetParent(parent,OnThread(()=>new ContentElement()));Throws<InvalidOperationException>(()=>leaf.RaiseEvent(new(ev)));Require(calls==0);
            ContentOperations.SetParent(parent,OnThread(()=>new Element()));Throws<InvalidOperationException>(()=>leaf.RaiseEvent(new(ev)));Require(calls==0);
            ContentOperations.SetParent(parent,leaf);Throws<InvalidOperationException>(()=>leaf.RaiseEvent(new(ev)));Require(calls==0);ContentOperations.SetParent(parent,parent);Throws<InvalidOperationException>(()=>leaf.RaiseEvent(new(ev)));Require(calls==0);
        }
    }

    [Test]
    public void UIElementOriginStrategiesUseOnlyVisualAncestors()
    {
        foreach(var strategy in new[]{RoutingStrategy.Bubble,RoutingStrategy.Tunnel,RoutingStrategy.Direct}){var leaf=new Element();var parent=new Element();parent.Add(leaf);var content=new ContentElement();ContentOperations.SetParent(content,leaf);var ev=new RoutedEvent("visual-origin",strategy);var trace=new List<string>();leaf.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("leaf")));parent.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("parent")));content.AddHandler(ev,new RoutedEventHandler((_,_)=>trace.Add("forbidden-content")));leaf.RaiseEvent(new(ev));Equal(trace,strategy==RoutingStrategy.Direct?["leaf"]:strategy==RoutingStrategy.Tunnel?["parent","leaf"]:["leaf","parent"]);}
    }

    [Test]
    public void SameArgsReentryGuardAndCallbackCleanup()
    {
        var node=new ContentElement();var other=new ContentElement();var ev=new RoutedEvent("reentry");var replacement=new RoutedEvent("replacement");var depth=0;var trace=new List<string>();
        RoutedEventHandler a=(_,e)=>{trace.Add("a"+depth);Require(ReferenceEquals(e.Source,node));e.RoutedEvent=ev;Throws<InvalidOperationException>(()=>e.RoutedEvent=replacement);if(depth==0){depth++;other.RaiseEvent(e);depth--;Throws<InvalidOperationException>(()=>e.RoutedEvent=replacement);}};
        node.AddHandler(ev,a);other.AddHandler(ev,new RoutedEventHandler((s,e)=>{trace.Add("other");Require(ReferenceEquals(s,other)&&ReferenceEquals(e.OriginalSource,node));}));var args=new RoutedEventArgs(ev);node.RaiseEvent(args);Equal(trace,["a0","other"]);args.RoutedEvent=replacement;Require(ReferenceEquals(args.RoutedEvent,replacement));
        RoutedEventHandler fail=(_,_)=>throw new Marker();node.AddHandler(ev,fail);var inspected=new InspectArgs(ev,[]);Throws<Marker>(()=>node.RaiseEvent(inspected));inspected.RoutedEvent=replacement;node.RemoveHandler(ev,fail);inspected.RoutedEvent=ev;node.RaiseEvent(inspected);Require(inspected.Seen.Count==5&&ReferenceEquals(inspected.Seen[0],a)&&ReferenceEquals(inspected.Seen[3],a));
        Custom custom=(_,_)=>throw new Marker();node.AddHandler(replacement,custom);Throws<Marker>(()=>node.RaiseEvent(new(replacement)));node.RemoveHandler(replacement,custom);
    }

    [Test]
    public void SourceCallbackFailureAndSourceChangesRetainOriginalAndCleanup()
    {
        var node=new ContentElement();var ev=new RoutedEvent("source");var other=new RoutedEvent("after");var args=new SourceArgs(ev){Throw=true};Throws<Marker>(()=>node.RaiseEvent(args));args.RoutedEvent=other;Require(ReferenceEquals(args.Source,node)&&ReferenceEquals(args.OriginalSource,node));args.Throw=false;args.RoutedEvent=ev;var source=new object();var count=0;node.AddHandler(ev,new RoutedEventHandler((s,e)=>{Require(ReferenceEquals(s,node));e.Source=source;count++;}));node.RaiseEvent(args);Require(count==1&&ReferenceEquals(args.Source,source)&&ReferenceEquals(args.OriginalSource,node)&&args.Notifications==2);
        var fresh=new RoutedEventArgs(ev,source);node.RaiseEvent(fresh);Require(ReferenceEquals(fresh.OriginalSource,source));
    }

    [Test]
    public void GenuineUnchangedReferenceCompiledCallerAndSelectedMetadata()
    {
        Require(Genuine.Calls.Run(new ContentElement(),new RoutedEvent("genuine"))==2);
        var execution=Environment.GetEnvironmentVariable("CONTENT_ROUTING_EXECUTION_RECORD");if(execution is not null)File.WriteAllText(execution,System.Text.Json.JsonSerializer.Serialize(new{process=Environment.ProcessPath,commandLine=Environment.GetCommandLineArgs(),assemblies=new[]{typeof(ContentElement).Assembly,typeof(Genuine.Calls).Assembly,typeof(DependencyObject).Assembly,typeof(FrameworkContentElement).Assembly}.Select(a=>new{a.FullName,a.Location,mvid=a.ManifestModule.ModuleVersionId}).ToArray()},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
        var nullability=new NullabilityInfoContext();var methods=typeof(ContentElement).GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly).Where(m=>m.Name is "AddHandler" or "RemoveHandler" or "RaiseEvent").ToArray();Require(methods.Length==4);
        foreach(var method in methods)
        {
            var attributes=method.Name=="AddHandler"&&method.GetParameters().Length==3
                ? MethodAttributes.Public|MethodAttributes.HideBySig
                : MethodAttributes.Public|MethodAttributes.Final|MethodAttributes.Virtual|MethodAttributes.HideBySig|MethodAttributes.NewSlot;
            Require(method.Attributes==attributes&&method.ReturnType==typeof(void));
            foreach(var parameter in method.GetParameters().Where(p=>!p.ParameterType.IsValueType))
                Require(nullability.Create(parameter).ReadState==NullabilityState.Unknown&&nullability.Create(parameter).WriteState==NullabilityState.Unknown);
        }
    }

    private delegate void Custom(object sender,RoutedEventArgs e);
    private delegate void OtherCustom(object sender,RoutedEventArgs e);
    private delegate void Special(object sender,SpecialArgs e);
    private delegate void WrongSender(string sender,RoutedEventArgs e);
    private delegate void WrongArgs(object sender,EventArgs e);
    private sealed class Marker:Exception;
    private class BaseContent:ContentElement;
    private sealed class DerivedContent:BaseContent;
    private sealed class SpecialArgs(RoutedEvent ev):RoutedEventArgs(ev);
    private sealed class InspectArgs(RoutedEvent ev,List<Delegate> seen):RoutedEventArgs(ev){public List<Delegate> Seen=>seen;protected override void InvokeEventHandler(Delegate handler,object target){seen.Add(handler);base.InvokeEventHandler(handler,target);}}
    private sealed class SourceArgs(RoutedEvent ev):RoutedEventArgs(ev){public bool Throw{get;set;}public int Notifications{get;private set;}protected override void OnSetSource(object source){Notifications++;if(Throw)throw new Marker();}}
    private sealed class VisualBoundary:Visual{public void Add(Visual child)=>AttachVisual(child);}
    private sealed class Element:UIElement
    {
        public List<string>? Trace{get;set;}public string Label{get;set;}="";public bool HandleHook{get;set;}
        public void Add(Visual child)=>AttachVisual(child);public void Remove(Visual child)=>DetachVisual(child);public Element DetachFrom(Element? parent){parent?.Remove(this);return this;}
        public void AddCustom(RoutedEvent ev,Custom callback)=>AddTypedHandler(ev,callback,static (h,s,e)=>h(s,e));public void RemoveCustom(RoutedEvent ev,Custom callback)=>RemoveTypedHandler(ev,callback);
        protected override void OnKeyDown(KeyEventArgs e){Trace?.Add(Label+"-hook");Require(Keyboard.Modifiers==e.Modifiers);e.Handled=HandleHook;}
        protected override void OnKeyUp(KeyEventArgs e){Trace?.Add(Label+"-up");Require(Keyboard.Modifiers==e.Modifiers);}
    }
    private static T OnThread<T>(Func<T> action){T result=default!;Exception? failure=null;var thread=new Thread(()=>{try{result=action();}catch(Exception e){failure=e;}});thread.Start();thread.Join();if(failure is not null)throw failure;return result;}
    private static Exception? Capture(Action action){try{action();return null;}catch(Exception e){return e;}}
    private static void Throws<T>(Action action,string? parameter=null) where T:Exception{var exception=Capture(action);Require(exception is T,"Expected "+typeof(T).Name+", got "+exception?.GetType().Name);if(parameter is not null)Require(exception is ArgumentException a&&a.ParamName==parameter,"Wrong parameter "+(exception as ArgumentException)?.ParamName);}
    private static void Equal(IEnumerable<string> actual,IEnumerable<string> expected)=>Require(actual.SequenceEqual(expected),"Trace: "+string.Join(",",actual)+" expected "+string.Join(",",expected));
    private static void Require(bool value,string message="Contract failed"){if(!value)throw new InvalidOperationException(message);}
}
