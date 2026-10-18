using System.Windows;
using System.Windows.Controls.Primitives;

public static class ItemStorageReferenceCaller
{
    public static void VerifyAll()
    {
        IContainItemStorage storage = new Probe();
        var probe = (Probe)storage;
        var item = new object();
        var value = new object();
        var dp = DependencyProperty.Register("Probe", typeof(object), typeof(Probe));
        storage.StoreItemValue(item: item, dp: dp, value: value);
        Require(probe.Step == 1 && ReferenceEquals(probe.Item, item) && ReferenceEquals(probe.Property, dp) && ReferenceEquals(probe.Value, value));
        Require(ReferenceEquals(storage.ReadItemValue(item: item, dp: dp), value) && probe.Step == 2);
        storage.ClearItemValue(item: item, dp: dp);
        Require(probe.Step == 3);
        storage.ClearValue(dp: dp);
        Require(probe.Step == 4);
        storage.Clear();
        Require(probe.Step == 5);
        Require(typeof(IContainItemStorage).Assembly.GetName().Name == "PresentationFramework");
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Genuine SDK interface dispatch assertion failed.");
    }

    private sealed class Probe : IContainItemStorage
    {
        internal int Step;
        internal object? Item;
        internal DependencyProperty? Property;
        internal object? Value;
        void IContainItemStorage.StoreItemValue(object item, DependencyProperty dp, object value)
        { Require(Step == 0); Item = item; Property = dp; Value = value; Step = 1; }
        object IContainItemStorage.ReadItemValue(object item, DependencyProperty dp)
        { Require(Step == 1 && ReferenceEquals(Item, item) && ReferenceEquals(Property, dp)); Step = 2; return Value!; }
        void IContainItemStorage.ClearItemValue(object item, DependencyProperty dp)
        { Require(Step == 2 && ReferenceEquals(Item, item) && ReferenceEquals(Property, dp)); Step = 3; }
        void IContainItemStorage.ClearValue(DependencyProperty dp)
        { Require(Step == 3 && ReferenceEquals(Property, dp)); Step = 4; }
        void IContainItemStorage.Clear() { Require(Step == 4); Step = 5; }
    }
}
