using System;
using System.ComponentModel;
using System.Windows;
public static class Program
{
    [STAThread]public static void Main()
    {
        _=Owner.ValueProperty;
        Query("before-add",new Added());
        Owner.ValueProperty.AddOwner(typeof(Added));
        var added=new Added();Query("added-unset",added);added.SetValue(Owner.ValueProperty,0);Query("added-set",added);added.ClearValue(Owner.ValueProperty);Query("added-clear",added);
        Query("derived-added",new AddedDerived());Query("owner",new Owner());Query("owner-derived",new OwnerDerived());Query("foreign",new Foreign());
        TypeDescriptor.Refresh(typeof(Added));Query("added-refreshed",added);
        _=TypeDescriptor.GetProperties(typeof(Added));TypeDescriptor.Refresh(typeof(Added));Query("added-metadata-refreshed",added);
        var lazy=new LazyAdded();lazy.SetValue(Owner.ValueProperty,0);var local=TypeDescriptor.GetProvider(lazy).GetExtendedTypeDescriptor(lazy)!.GetProperties(new Attribute[]{new PropertyFilterAttribute(PropertyFilterOptions.SetValues)});Console.WriteLine($"lazy-before-setonly;{local["Owner.Value"] is not null}");Owner.ValueProperty.AddOwner(typeof(LazyAdded));Query("lazy-after",lazy);
        var direct=DependencyPropertyDescriptor.FromProperty(Owner.ValueProperty,typeof(Added));Console.WriteLine($"descriptor;{direct?.IsAttached};{direct?.Name}");
    }
    private static void Query(string label,DependencyObject d)
    {
        foreach(var f in new[]{PropertyFilterOptions.None,PropertyFilterOptions.Valid,PropertyFilterOptions.Invalid,PropertyFilterOptions.SetValues,PropertyFilterOptions.UnsetValues,PropertyFilterOptions.Valid|PropertyFilterOptions.SetValues,PropertyFilterOptions.SetValues|PropertyFilterOptions.UnsetValues,PropertyFilterOptions.All})
        {var props=TypeDescriptor.GetProvider(d).GetExtendedTypeDescriptor(d)!.GetProperties(new Attribute[]{new PropertyFilterAttribute(f)});Console.WriteLine($"{label}-{(int)f};{props["Owner.Value"] is not null}");}
    }
}
public class Owner:DependencyObject
{
    public static readonly DependencyProperty ValueProperty=DependencyProperty.RegisterAttached("Value",typeof(int),typeof(Owner));
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))] public static int GetValue(DependencyObject d)=>(int)d.GetValue(ValueProperty);
    public static void SetValue(DependencyObject d,int value)=>d.SetValue(ValueProperty,value);
}
public sealed class OwnerDerived:Owner{}
public class Added:DependencyObject{}
public sealed class AddedDerived:Added{}
public sealed class Foreign:DependencyObject{}

public sealed class LazyAdded:DependencyObject{}
