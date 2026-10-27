using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

class Item : INotifyPropertyChanged, IEditableObject
{
    public string Name { get; set; } = "new";
    string _group = "G"; int _key;
    public string Group { get => _group; set { _group = value; PropertyChanged?.Invoke(this, new(nameof(Group))); } }
    public void SilentGroup(string value) => _group = value;
    public int Key { get => _key; set { _key = value; PropertyChanged?.Invoke(this, new(nameof(Key))); } }
    public event PropertyChangedEventHandler? PropertyChanged;
    public void BeginEdit() => Console.WriteLine($"BeginEdit {Name}");
    public void CancelEdit() => Console.WriteLine($"CancelEdit {Name}");
    public void EndEdit() => Console.WriteLine($"EndEdit {Name}");
    public override string ToString() => $"{Name}({Key},{Group})";
}
class Program
{
    [STAThread] static void Main()
    {
        foreach (var mode in new[] { "none", "add", "edit" }) Run(mode);
    }
    static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        try { Dispatcher.PushFrame(frame); Console.WriteLine("pump OK"); }
        catch (Exception ex) { Console.WriteLine($"pump THREW {ex.GetType().Name}: {ex.Message}"); }
    }
    static string Fmt(NotifyCollectionChangedEventArgs e) => $"{e.Action} old={e.OldStartingIndex} new={e.NewStartingIndex} olditems=[{Items(e.OldItems)}] newitems=[{Items(e.NewItems)}]";
    static string Items(System.Collections.IList? a) => a is null ? "" : string.Join(",", a.Cast<object>());
    static void Run(string mode)
    {
        Console.WriteLine($"\n=== {mode} ===");
        var a = new Item { Name="a", Key=1 }; var b = new Item { Name="b", Key=2 }; var c = new Item { Name="c", Key=3 };
        var source = new ObservableCollection<Item> { a,b,c };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new SortDescription(nameof(Item.Key), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Group)));
        var live = (ICollectionViewLiveShaping)view; live.IsLiveSorting = true; live.IsLiveGrouping = false;
        var group = (CollectionViewGroup)view.Groups![0]!;
        bool changed = false;
        ((INotifyCollectionChanged)group.Items).CollectionChanged += (_,e) => {
            Console.WriteLine($"leaf {Fmt(e)}; leaf=[{string.Join(",",group.Items.Cast<object>())}]; view=[{string.Join(",",view.Cast<object>())}]; add={view.IsAddingNew} edit={view.IsEditingItem}");
            if (e.Action == NotifyCollectionChangedAction.Move && !changed) { changed=true; Console.WriteLine("handler b.Key=5"); b.Key=5; Console.WriteLine("handler b.Key=5 returned"); }
        };
        ((INotifyCollectionChanged)view).CollectionChanged += (_,e) => Console.WriteLine($"view {Fmt(e)}; leaf=[{string.Join(",",group.Items.Cast<object>())}]; view=[{string.Join(",",view.Cast<object>())}]; add={view.IsAddingNew} edit={view.IsEditingItem}");
        if (mode == "add") { var n=(Item)view.AddNew(); n.Name="n"; n.Key=9; Console.WriteLine($"AddNew returned {n}"); }
        if (mode == "edit") view.EditItem(c);
        c.SilentGroup("H"); Console.WriteLine("silent c.Group=H; a.Key=4");
        try { a.Key=4; Console.WriteLine("a.Key=4 returned"); } catch (Exception ex) { Console.WriteLine($"setter THREW {ex.GetType().Name}: {ex.Message}"); }
        Pump(); State("post pump",view);
        Pump(); State("second pump",view);
        try { if(mode=="add") view.CommitNew(); if(mode=="edit") view.CommitEdit(); Console.WriteLine("commit returned"); } catch(Exception ex) { Console.WriteLine($"commit THREW {ex.GetType().Name}: {ex.Message}"); }
        Pump(); State("post commit",view);
    }
    static void State(string tag, ListCollectionView view) { Console.WriteLine($"{tag}: view=[{string.Join(",",view.Cast<object>())}] groups=[{string.Join(";",view.Groups!.Cast<object>().Select(x => x is CollectionViewGroup g ? $"{g.Name}:[{string.Join(",",g.Items.Cast<object>())}]" : $"ungrouped:{x}"))}] add={view.IsAddingNew} edit={view.IsEditingItem}"); }
}
