using System;
using System.Linq;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Media3D;
public static class Program
{
    [STAThread] public static void Main()
    {
        _=Owner.DirectProperty;_=VisualOwner.DirectProperty;
        var direct = new AttachedPropertyBrowsableForChildrenAttribute();
        var deep = new AttachedPropertyBrowsableForChildrenAttribute { IncludeDescendants=true };
        Console.WriteLine($"api;{typeof(AttachedPropertyBrowsableForChildrenAttribute).Assembly.GetName().Name};{direct.IncludeDescendants};{direct.Equals(new AttachedPropertyBrowsableForChildrenAttribute())};{direct.Equals(deep)};{direct.GetHashCode()};{deep.GetHashCode()}");
        var api=typeof(AttachedPropertyBrowsableForChildrenAttribute);
        var usage=api.GetCustomAttribute<AttributeUsageAttribute>()!;
        var accessors=api.GetProperty("IncludeDescendants")!.GetAccessors(); Console.WriteLine("accessors-generated;"+string.Join(";",accessors.Select(m=>m.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute),false))));
        Console.WriteLine($"usage;{usage.ValidOn};{usage.AllowMultiple};{usage.Inherited};{api.IsSealed};{api.Attributes.HasFlag(TypeAttributes.BeforeFieldInit)}");
        foreach(var member in api.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).OrderBy(m=>m.ToString(),StringComparer.Ordinal))Console.WriteLine($"member;{member.MemberType};{member}");
        var root=new Owner(); var immediate=new StackPanel(); var grand=new Border(); root.Children.Add(immediate); immediate.Children.Add(grand);
        Show("owner",root); Show("immediate",immediate); Show("grandchild",grand); Show("detached",new Border());
        immediate.Children.Remove(grand); Show("removed",grand);
        var text=new TextBlock(); var run=new Run("x");text.Inlines.Add(run);root.Children.Add(text);Show("text",text);Show("run",run);
        var visualRoot=new VisualOwner(); var visualChild=new Border();visualRoot.Add(visualChild);ShowVisual("visual-child",visualChild);
        var container=new ContainerVisual();var drawing=new DrawingVisual();container.Children.Add(drawing);visualRoot.Add(container);ShowVisual("raw-container",container);ShowVisual("raw-grandchild",drawing);
        var ui=new UiTarget { UiParent=root }; Show("ui-parent",ui); var isolated=new UiTarget { UiParent=root };var predicate=typeof(AttachedPropertyBrowsableForChildrenAttribute).GetMethod("IsBrowsable",BindingFlags.NonPublic|BindingFlags.Instance)!;Console.WriteLine($"ui-isolated;{predicate.Invoke(direct,new object[]{isolated,Owner.DirectProperty})};{isolated.Calls}");
        ui.UiParent=new DependencyObject();Show("ui-invalid",ui);
        var dual=new Border();root.OwnLogical(dual);visualRoot.Add(dual);Show("logical-wins",dual);ShowVisual("visual-loses",dual);
        var rawContent=new ContentElement();ContentOperations.SetParent(rawContent,root);Show("raw-content",rawContent);
        var contentBridge=new ContentElement();ContentOperations.SetParent(contentBridge,root);var fce=new FrameworkContentElement();ContentOperations.SetParent(fce,contentBridge);Show("content-bridge",fce);
        var viewport=new Viewport3DVisual();var model=new ModelVisual3D();viewport.Children.Add(model);visualRoot.Add(viewport);ShowVisual("visual3d-bridge",model);
        var mentorRoot=new Owner();var mentored=new Border();var brush=new VisualBrush(mentored);mentorRoot.SetValue(Owner.BrushProperty,brush);Show("visualbrush-mentor",mentored);
        brush.Visual=null;Show("mentor-cleared",mentored);
        brush.Visual=mentored;Show("mentor-readded",mentored);
        var second=new VisualBrush(mentored);var otherRoot=new Owner();otherRoot.SetValue(Owner.BrushProperty,second);Show("mentor-second-owned",mentored);
        brush.Visual=null;Show("mentor-first-removed",mentored);
        var shared=new Border();var sharedA=new VisualBrush(shared);var sharedB=new VisualBrush(shared);mentorRoot.SetValue(Owner.BrushProperty,sharedA);otherRoot.SetValue(Owner.BrushProperty,sharedB);Show("mentor-shared",shared);sharedB.Visual=null;Show("mentor-shared-removed",shared);
        var parented=new Border();var parentBrush=new VisualBrush(parented);mentorRoot.SetValue(Owner.BrushProperty,parentBrush);Show("mentor-before-parent",parented);otherRoot.Children.Add(parented);Show("mentor-parented",parented);otherRoot.Children.Remove(parented);Show("mentor-parent-detached",parented);
        var bitmapChild=new Border();var bitmap=new BitmapCacheBrush(bitmapChild);mentorRoot.SetValue(Owner.BrushProperty,bitmap);Show("bitmap-mentor",bitmapChild);bitmap.Target=null;Show("bitmap-cleared",bitmapChild);

        var replacing=new VisualBrush();var replacementRoot=new Owner();replacementRoot.SetValue(Owner.BrushProperty,replacing);var candidate=new Border();var latest=new Border();candidate.Initialized+=(_,_)=>replacing.Visual=latest;replacing.Visual=candidate;Show("initialized-retired",candidate);Show("initialized-latest",latest);Console.WriteLine($"initialized-values;{ReferenceEquals(replacing.Visual,latest)};{candidate.IsInitialized};{latest.IsInitialized}");
        var ancestorRoot=new Owner();var descendantOwner=new Owner();ancestorRoot.Children.Add(descendantOwner);var ancestorBrush=new VisualBrush();descendantOwner.SetValue(Owner.BrushProperty,ancestorBrush);ancestorBrush.Visual=ancestorRoot;Show("effective-cycle-rejected",ancestorRoot);
        var plainTarget=new Border();new DependencyObject().SetValue(Owner.ObjectProperty,plainTarget);Console.WriteLine($"plain-context-initialized;{plainTarget.IsInitialized}");
        var contentTarget=new Border();new FrameworkContentElement().SetValue(Owner.ObjectProperty,contentTarget);Console.WriteLine($"content-context-initialized;{contentTarget.IsInitialized}");
        var frameTarget=new Border();new Owner().SetValue(Owner.ObjectProperty,frameTarget);Console.WriteLine($"framework-context-initialized;{frameTarget.IsInitialized}");
        var method=typeof(AttachedPropertyBrowsableForChildrenAttribute).GetMethod("IsBrowsable",BindingFlags.NonPublic|BindingFlags.Instance)!;
        foreach(var pair in new (object?,object?)[]{(null,Owner.DirectProperty),(root,null)})
        {try{method.Invoke(direct,new[]{pair.Item1,pair.Item2});}catch(TargetInvocationException e){var x=e.InnerException!;Console.WriteLine($"null;{x.GetType().Name};{(x as ArgumentException)?.ParamName}");}}
    }
    private static void Show(string label,DependencyObject target)=>Query(label,target,"Owner");
    private static void ShowVisual(string label,DependencyObject target)=>Query(label,target,"VisualOwner");
    private static void Query(string label,DependencyObject target,string prefix)
    {
        var all=TypeDescriptor.GetProvider(target).GetExtendedTypeDescriptor(target)!.GetProperties(new Attribute[]{new PropertyFilterAttribute(PropertyFilterOptions.Valid)});
        Console.WriteLine($"{label};{all[prefix+".Direct"] is not null};{all[prefix+".Deep"] is not null}");
    }
}
public class Owner:StackPanel
{
    public void OwnLogical(DependencyObject child)=>AddLogicalChild(child);
    public static readonly DependencyProperty ObjectProperty=DependencyProperty.Register("Object",typeof(DependencyObject),typeof(Owner));
    public static readonly DependencyProperty BrushProperty=DependencyProperty.Register("Brush",typeof(Brush),typeof(Owner));
    public static readonly DependencyProperty DirectProperty=DependencyProperty.RegisterAttached("Direct",typeof(int),typeof(Owner));
    public static readonly DependencyProperty DeepProperty=DependencyProperty.RegisterAttached("Deep",typeof(int),typeof(Owner));
    [AttachedPropertyBrowsableForChildren]public static int GetDirect(DependencyObject d)=>(int)d.GetValue(DirectProperty);
    [AttachedPropertyBrowsableForChildren(IncludeDescendants=true)]public static int GetDeep(DependencyObject d)=>(int)d.GetValue(DeepProperty);
}
public class VisualOwner:FrameworkElement
{
    public static readonly DependencyProperty DirectProperty=DependencyProperty.RegisterAttached("Direct",typeof(int),typeof(VisualOwner));
    public static readonly DependencyProperty DeepProperty=DependencyProperty.RegisterAttached("Deep",typeof(int),typeof(VisualOwner));
    public void Add(Visual child)=>AddVisualChild(child);
    [AttachedPropertyBrowsableForChildren]public static int GetDirect(DependencyObject d)=>(int)d.GetValue(DirectProperty);
    [AttachedPropertyBrowsableForChildren(IncludeDescendants=true)]public static int GetDeep(DependencyObject d)=>(int)d.GetValue(DeepProperty);
}
public class UiTarget:FrameworkElement
{
    public DependencyObject? UiParent {get;set;}
    public int Calls {get;private set;}
    protected override DependencyObject? GetUIParentCore(){Calls++;return UiParent;}
}
