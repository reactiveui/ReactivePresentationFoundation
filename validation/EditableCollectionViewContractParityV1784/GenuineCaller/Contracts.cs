using System.ComponentModel;
using System.Reflection;

#nullable disable annotations

/// <summary>Consumer-only contract dispatch; this does not implement a production collection view.</summary>
public static class EditableCollectionViewContractReferenceCallerV1784
{
    public static void VerifyAll()
    {
        var consumer = new ExplicitConsumer();
        IEditableCollectionView view = consumer;
        Require((int)NewItemPlaceholderPosition.None == 0, "None literal");
        Require((int)NewItemPlaceholderPosition.AtBeginning == 1, "AtBeginning literal");
        Require((int)NewItemPlaceholderPosition.AtEnd == 2, "AtEnd literal");
        foreach (var position in new[] { NewItemPlaceholderPosition.None, NewItemPlaceholderPosition.AtBeginning, NewItemPlaceholderPosition.AtEnd })
        {
            view.NewItemPlaceholderPosition = position;
            Require(view.NewItemPlaceholderPosition == position, "placeholder accessor dispatch");
        }

        Require(view.CanAddNew, "CanAddNew dispatch");
        Require(ReferenceEquals(view.AddNew(), consumer.Item), "AddNew dispatch");
        view.CommitNew();
        view.CancelNew();
        Require(view.IsAddingNew, "IsAddingNew dispatch");
        Require(ReferenceEquals(view.CurrentAddItem, consumer.Item), "CurrentAddItem dispatch");
        Require(view.CanRemove, "CanRemove dispatch");
        view.RemoveAt(17);
        view.Remove(consumer.Item);
        view.Remove(null);
        view.EditItem(consumer.Item);
        view.EditItem(null);
        view.CommitEdit();
        view.CancelEdit();
        Require(view.CanCancelEdit, "CanCancelEdit dispatch");
        Require(view.IsEditingItem, "IsEditingItem dispatch");
        Require(ReferenceEquals(view.CurrentEditItem, consumer.Item), "CurrentEditItem dispatch");
        Require(consumer.Trace.SequenceEqual(new[]
        {
            "set:0", "get:0", "set:1", "get:1", "set:2", "get:2", "CanAddNew", "AddNew", "CommitNew", "CancelNew", "IsAddingNew", "CurrentAddItem", "CanRemove", "RemoveAt:17", "Remove:item", "Remove:null", "EditItem:item", "EditItem:null", "CommitEdit", "CancelEdit", "CanCancelEdit", "IsEditingItem", "CurrentEditItem",
        }), "complete explicit consumer dispatch trace");

        var contract = typeof(IEditableCollectionView);
        Require(contract.Assembly.GetName().Name == "WindowsBase", "canonical interface defining assembly");
        Require(contract.Assembly == typeof(NewItemPlaceholderPosition).Assembly, "canonical enum defining assembly");
        Require(contract.GetInterfaces().Length == 0, "no inherited ICollectionView contract");
        var methods = contract.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(methods.Length == 17 && methods.All(m => m.IsAbstract && m.IsVirtual && m.GetMethodBody() is null), "17 abstract methods/accessors, zero executable production bodies");
        Require(contract.GetProperties().Length == 8, "8 property rows");
        var map = consumer.GetType().GetInterfaceMap(contract);
        Require(map.InterfaceMethods.Length == 17 && map.TargetMethods.All(m => m.IsPrivate && m.IsFinal && m.IsVirtual), "complete explicit consumer implementation");
        Console.WriteLine("PASS all 17 abstract interface methods/accessors and 3 enum literals through SDK-compiled explicit consumer; production behavior and coverage N/A");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class ExplicitConsumer : IEditableCollectionView
    {
        internal readonly object Item = new();
        internal readonly List<string> Trace = [];
        private NewItemPlaceholderPosition position;

        NewItemPlaceholderPosition IEditableCollectionView.NewItemPlaceholderPosition
        {
            get { Trace.Add("get:" + (int)position); return position; }
            set { Trace.Add("set:" + (int)value); position = value; }
        }

        bool IEditableCollectionView.CanAddNew { get { Trace.Add("CanAddNew"); return true; } }
        object IEditableCollectionView.AddNew() { Trace.Add("AddNew"); return Item; }
        void IEditableCollectionView.CommitNew() => Trace.Add("CommitNew");
        void IEditableCollectionView.CancelNew() => Trace.Add("CancelNew");
        bool IEditableCollectionView.IsAddingNew { get { Trace.Add("IsAddingNew"); return true; } }
        object IEditableCollectionView.CurrentAddItem { get { Trace.Add("CurrentAddItem"); return Item; } }
        bool IEditableCollectionView.CanRemove { get { Trace.Add("CanRemove"); return true; } }
        void IEditableCollectionView.RemoveAt(int index) => Trace.Add("RemoveAt:" + index);
        void IEditableCollectionView.Remove(object item) => Trace.Add("Remove:" + (item is null ? "null" : "item"));
        void IEditableCollectionView.EditItem(object item) => Trace.Add("EditItem:" + (item is null ? "null" : "item"));
        void IEditableCollectionView.CommitEdit() => Trace.Add("CommitEdit");
#if !OMIT_CANCEL_EDIT
        void IEditableCollectionView.CancelEdit() => Trace.Add("CancelEdit");
#endif
        bool IEditableCollectionView.CanCancelEdit { get { Trace.Add("CanCancelEdit"); return true; } }
        bool IEditableCollectionView.IsEditingItem { get { Trace.Add("IsEditingItem"); return true; } }
        object IEditableCollectionView.CurrentEditItem { get { Trace.Add("CurrentEditItem"); return Item; } }
    }
}

#nullable restore annotations
