using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

internal static class Program
{
    private static readonly List<string> Rows = [];
    [STAThread]
    private static void Main()
    {
        Probe("nonnull->bound-null", () => {
            var c = new ItemsControl(); c.ItemsSource = new object[] { "a", "b" };
            var changed = 0; var descriptor = DependencyPropertyDescriptor.FromProperty(ItemsControl.ItemsSourceProperty, typeof(ItemsControl))!;
            descriptor.AddValueChanged(c, (_, _) => changed++);
            var b = new Border { Tag = null }; BindingOperations.SetBinding(c, ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = b });
            Pump(); Row("nonnull->bound-null.dp-change", $"count={changed}"); return c;
        });
        Probe("initial-bound-null", () => {
            var c = new ItemsControl(); var before = Count(c);
            var changed = 0; var descriptor = DependencyPropertyDescriptor.FromProperty(ItemsControl.ItemsSourceProperty, typeof(ItemsControl))!;
            descriptor.AddValueChanged(c, (_, _) => changed++);
            var b = new Border { Tag = null }; BindingOperations.SetBinding(c, ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = b });
            Pump(); Row("initial-bound-null.dp-change", $"count={changed} itemCount={Count(c)} before={before}"); return c;
        });
        Probe("local-items->bound-null", () => {
            var c = new ItemsControl(); c.Items.Add("local");
            var b = new Border { Tag = null }; BindingOperations.SetBinding(c, ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = b });
            Pump(); return c;
        });
        Probe("nonnull->bound-null-clear", () => {
            var c = new ItemsControl(); c.ItemsSource = new object[] { "a" };
            var b = new Border { Tag = new object[] { "b" } }; BindingOperations.SetBinding(c, ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = b }); Pump();
            b.Tag = null; Pump(); Snapshot("after-null", c);
            BindingOperations.ClearBinding(c, ItemsControl.ItemsSourceProperty); Pump();
            Row("clear-binding", State(c)); return c;
        });
        Probe("bound-null-clear-same", () => {
            var c = new ItemsControl(); c.ItemsSource = new object[] { "a" };
            var b = new Border { Tag = null }; BindingOperations.SetBinding(c, ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = b }); Pump();
            BindingOperations.ClearBinding(c, ItemsControl.ItemsSourceProperty); Pump();
            Row("clear-same-null", State(c)); return c;
        });
        Probe("source-null-explicit", () => {
            var c = new ItemsControl(); var b = new Border { Tag = new object[] { "x" } };
            BindingOperations.SetBinding(c, ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = b }); Pump(); Snapshot("before", c);
            b.Tag = null; Pump(); Snapshot("after-null", c); b.Tag = new object[] { "y" }; Pump(); Snapshot("after-nonnull", c); return c;
        });

        foreach (var row in Rows) Console.WriteLine(row);
    }

    private static void Probe(string name, Func<ItemsControl> make)
    {
        try { var c = make(); Snapshot(name, c); View(name, c); }
        catch (Exception ex) { Row(name+".ERROR", ExceptionText(ex)); }
    }
    private static void Snapshot(string name, ItemsControl c) => Row(name, State(c));
    private static string State(ItemsControl c)
    {
        var raw = c.ReadLocalValue(ItemsControl.ItemsSourceProperty);
        var src = c.ItemsSource;
        var items = (IList)c.Items;
        var view = (ICollectionView)c.Items;
        return $"raw={Describe(raw)} source={Describe(src)} count={items.Count} readonly={items.IsReadOnly} fixed={items.IsFixedSize} viewSource={Describe(view.SourceCollection)} sameSource={ReferenceEquals(view.SourceCollection, src)} empty={view.IsEmpty} current={Describe(view.CurrentItem)} pos={view.CurrentPosition}";
    }
    private static void View(string name, ItemsControl c)
    {
        var v = (ICollectionView)c.Items;
        Row(name+".caps", $"filter={v.CanFilter} sort={v.CanSort} group={v.CanGroup}");
        var filter = Capture(() => { v.Filter = null; v.Filter = _ => true; return "null+predicate=ok"; });
        var sort = Capture(() => v.SortDescriptions.Count.ToString());
        var group = Capture(() => v.GroupDescriptions.Count.ToString());
        Row(name+".filter-sort-group", $"filter={filter} sorts={sort} groups={group}");
        var first = Capture(() => $"{v.MoveCurrentToFirst()}@{v.CurrentPosition}:{Describe(v.CurrentItem)}");
        var zero = Capture(() => $"{v.MoveCurrentToPosition(0)}@{v.CurrentPosition}:{Describe(v.CurrentItem)}");
        var next = Capture(() => $"{v.MoveCurrentToNext()}@{v.CurrentPosition}:{Describe(v.CurrentItem)}");
        Row(name+".currency", $"first={first} zero={zero} next={next}");
    }
    private static int Count(ItemsControl c) => ((IList)c.Items).Count;
    private static string Describe(object? value) => value is null ? "null" : ReferenceEquals(value, DependencyProperty.UnsetValue) ? "UnsetValue" : value.GetType().Name + (value is string s ? "("+s+")" : "");
    private static string ExceptionText(Exception ex) => $"{ex.GetType().Name}: {ex.Message.Split('\n')[0]} ParamName={((ex as ArgumentException)?.ParamName ?? "null")}";
    private static string Capture(Func<string> f) { try { return f(); } catch(Exception ex) { return "ERROR "+ExceptionText(ex); } }
    private static void Row(string name, string text) => Rows.Add($"{name}: {text}");
    private static void Pump() { Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.DataBind, new Action(() => { })); }
}
