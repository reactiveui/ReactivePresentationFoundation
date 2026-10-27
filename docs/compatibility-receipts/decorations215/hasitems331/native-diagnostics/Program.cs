using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Console.WriteLine($"RUNTIME {Environment.Version}; OS {Environment.OSVersion}");
        var type = typeof(ItemsControl);
        var property = type.GetProperty(nameof(ItemsControl.HasItems), BindingFlags.Public | BindingFlags.Instance)!;
        Console.WriteLine($"PROPERTY {property}");
        Console.WriteLine($"PROPERTY_ATTRIBUTES {string.Join(",", property.GetCustomAttributesData().Select(a => a.AttributeType.FullName + (a.ConstructorArguments.Count > 0 ? "(" + string.Join(",", a.ConstructorArguments.Select(x => x.Value)) + ")" : "")))}");
        var dp = (DependencyProperty)type.GetField(nameof(ItemsControl.HasItemsProperty), BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
        Console.WriteLine($"DP {dp.Name}; Owner={dp.OwnerType.FullName}; Type={dp.PropertyType.FullName}; ReadOnly={dp.ReadOnly}");
        var metadata = (FrameworkPropertyMetadata)dp.GetMetadata(type);
        Console.WriteLine($"METADATA {metadata.GetType().FullName}; Default={metadata.DefaultValue}; BindsTwoWayByDefault={metadata.BindsTwoWayByDefault}; DefaultUpdateSourceTrigger={metadata.DefaultUpdateSourceTrigger}; IsNotDataBindable={metadata.IsNotDataBindable}; AffectsMeasure={metadata.AffectsMeasure}; AffectsArrange={metadata.AffectsArrange}; AffectsRender={metadata.AffectsRender}; Inherits={metadata.Inherits}; Journal={metadata.Journal}");
        Console.WriteLine($"READONLY_KEY_FIELD {type.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static).Where(f => f.FieldType == typeof(DependencyPropertyKey) && f.Name.Contains("HasItems", StringComparison.Ordinal)).Select(f => f.Name).DefaultIfEmpty("<none>").Aggregate((a,b)=>a+","+b)}");

        var control = new ProbeItemsControl();
        control.BeginInit();
        control.Initialized += (_, _) => Console.WriteLine($"INITIALIZED HasItems={control.HasItems}; Count={control.Items.Count}");
        control.EndInit();
        var first = new ObservableCollection<string>();
        first.CollectionChanged += (_, e) => Console.WriteLine($"FIRST_COLLECTION {e.Action} HasItems={control.HasItems}; Count={control.Items.Count}");
        control.ItemsSource = first;
        Console.WriteLine($"SET_EMPTY_SOURCE HasItems={control.HasItems}; Count={control.Items.Count}");
        first.Add("one");
        Console.WriteLine($"AFTER_ADD HasItems={control.HasItems}; Count={control.Items.Count}");
        first.RemoveAt(0);
        Console.WriteLine($"AFTER_REMOVE HasItems={control.HasItems}; Count={control.Items.Count}");
        first.Add("two");
        first.Clear();
        Console.WriteLine($"AFTER_CLEAR HasItems={control.HasItems}; Count={control.Items.Count}");
        var second = new ObservableCollection<string>{"replacement"};
        control.ItemsSource = second;
        Console.WriteLine($"AFTER_REPLACE HasItems={control.HasItems}; Count={control.Items.Count}");
        try { control.SetValue(ItemsControl.HasItemsProperty, true); Console.WriteLine("DIRECT_SET unexpectedly succeeded"); }
        catch(Exception ex) { Console.WriteLine($"DIRECT_SET {ex.GetType().FullName}: {ex.Message}"); }
        try { BindingOperations.SetBinding(control, ItemsControl.HasItemsProperty, new Binding("HasItems")); Console.WriteLine("BINDING unexpectedly succeeded"); }
        catch(Exception ex) { Console.WriteLine($"BINDING_SET {ex.GetType().FullName}: {ex.Message}"); }

        var local = new ProbeItemsControl();
        local.Items.Filter = _ => false;
        local.Items.Add("hidden");
        Console.WriteLine($"LOCAL_FILTER_FALSE HasItems={local.HasItems}; Count={local.Items.Count}");
        local.Items.Filter = _ => true;
        local.Items.Refresh();
        Console.WriteLine($"LOCAL_FILTER_TRUE_REFRESH HasItems={local.HasItems}; Count={local.Items.Count}");

        var sourceFiltered = new ProbeItemsControl();
        var filterSource = new ObservableCollection<string>{"keep"};
        var view = new ListCollectionView(filterSource);
        view.Filter = _ => false;
        sourceFiltered.ItemsSource = view;
        Console.WriteLine($"SOURCE_VIEW_FILTER_FALSE HasItems={sourceFiltered.HasItems}; Count={sourceFiltered.Items.Count}");
        filterSource.Add("also-hidden");
        Console.WriteLine($"SOURCE_VIEW_ADD_FILTERED HasItems={sourceFiltered.HasItems}; Count={sourceFiltered.Items.Count}");
        view.Filter = _ => true;
        view.Refresh();
        Console.WriteLine($"SOURCE_VIEW_FILTER_TRUE_REFRESH HasItems={sourceFiltered.HasItems}; Count={sourceFiltered.Items.Count}");
    }
}

sealed class ProbeItemsControl : ItemsControl
{
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        Console.WriteLine($"ON_ITEMS_CHANGED {e.Action} HasItems={HasItems}; Count={Items.Count}");
        base.OnItemsChanged(e);
        Console.WriteLine($"ON_ITEMS_CHANGED_AFTER_BASE {e.Action} HasItems={HasItems}; Count={Items.Count}");
    }
}
