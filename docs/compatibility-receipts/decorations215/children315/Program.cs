using System;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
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