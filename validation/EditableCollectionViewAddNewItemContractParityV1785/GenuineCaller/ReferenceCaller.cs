using System.ComponentModel;

/// <summary>Consumer code compiled only against byte-pinned genuine WindowsDesktop SDK references.</summary>
public static class EditableAddItemReferenceCaller
{
    public static void VerifyAll()
    {
        var consumer = new Consumer();
        IEditableCollectionViewAddNewItem view = consumer;
        IEditableCollectionView inherited = view;
        Require(ReferenceEquals(view, inherited), "inherited interface identity");
        Require(view.CanAddNewItem && consumer.CapabilityReads == 1, "capability getter dispatch");
        object key = new object();
        Require(ReferenceEquals(view.AddNewItem(key), key), "return identity");
        Require(ReferenceEquals(consumer.LastItem, key) && consumer.AddCalls == 1, "argument identity and dispatch");
        Require(inherited.IsAddingNew && ReferenceEquals(inherited.CurrentAddItem, key), "inherited dispatch after addition");
        inherited.CommitNew();
        Require(consumer.Commits == 1 && !inherited.IsAddingNew, "inherited commit dispatch");
        consumer.Allowed = false;
        Require(!view.CanAddNewItem && consumer.CapabilityReads == 2, "mutable consumer capability dispatch");
        var rejected = new object();
        try { view.AddNewItem(rejected); throw new Exception("Consumer rejection did not propagate"); }
        catch (ConsumerRejectedException error) { Require(ReferenceEquals(error.Item, rejected), "custom exception identity"); }
        Require(consumer.AddCalls == 2 && ReferenceEquals(consumer.LastItem, rejected), "rejected argument dispatch");
        var methods = typeof(IEditableCollectionViewAddNewItem).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);
        Require(methods.Length == 2 && methods.All(m => m.IsAbstract && m.GetMethodBody() is null), "two abstract MethodDefs without executable bodies");
        Require(typeof(IEditableCollectionViewAddNewItem).GetProperties().Length == 1, "one declared property");
        Require(typeof(IEditableCollectionViewAddNewItem).GetInterfaces().SequenceEqual(new[] { typeof(IEditableCollectionView) }), "exact inheritance");
    }

    private static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }

    // This is an application consumer for interface dispatch. Its policy is fixture-owned,
    // and provides no production collection-view implementation or behavior oracle.
    private sealed class Consumer : IEditableCollectionViewAddNewItem
    {
        internal bool Allowed = true;
        internal int CapabilityReads, AddCalls, Commits;
        internal object? LastItem;
        public bool CanAddNewItem { get { CapabilityReads++; return Allowed; } }
        public object AddNewItem(object newItem)
        {
            AddCalls++;
            LastItem = newItem;
            if (!Allowed) throw new ConsumerRejectedException(newItem);
            CurrentAddItem = newItem;
            IsAddingNew = true;
            return newItem;
        }
        public NewItemPlaceholderPosition NewItemPlaceholderPosition { get; set; }
        public bool CanAddNew => true;
        public object AddNew() => AddNewItem(new object());
        public void CommitNew() { Commits++; IsAddingNew = false; CurrentAddItem = null; }
        public void CancelNew() { IsAddingNew = false; CurrentAddItem = null; }
        public bool IsAddingNew { get; private set; }
        public object? CurrentAddItem { get; private set; }
        public bool CanRemove => true;
        public void RemoveAt(int index) { RemovedIndex = index; }
        public void Remove(object item) { RemovedItem = item; }
        public void EditItem(object item) { CurrentEditItem = item; IsEditingItem = true; }
        public void CommitEdit() { CurrentEditItem = null; IsEditingItem = false; }
        public void CancelEdit() { CurrentEditItem = null; IsEditingItem = false; }
        public bool CanCancelEdit => true;
        public bool IsEditingItem { get; private set; }
        public object? CurrentEditItem { get; private set; }
        private int RemovedIndex { get; set; }
        private object? RemovedItem { get; set; }
    }

    private sealed class ConsumerRejectedException(object item) : Exception("Consumer rejected the supplied item")
    {
        internal object Item { get; } = item;
    }
}
