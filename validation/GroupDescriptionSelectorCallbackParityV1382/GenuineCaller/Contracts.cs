using System.ComponentModel;
using System.Windows.Data;

#nullable disable annotations

public static class GroupDescriptionSelectorReferenceCaller
{
    public static void Verify()
    {
        static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Group selector contract failed."); }
        var group = new TestGroup();
        GroupDescription result = new PropertyGroupDescription();
        foreach (var level in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            GroupDescriptionSelectorCallback callback = (actualGroup, actualLevel) =>
            {
                Require(ReferenceEquals(group, actualGroup) && actualLevel == level);
                return result;
            };
            Require(ReferenceEquals(callback(group: group, level: level), result));
            callback = (actualGroup, actualLevel) => { Require(actualGroup is null && actualLevel == level); return null; };
            Require(callback(group: null, level: level) is null);
        }
        var order = new List<int>();
        GroupDescriptionSelectorCallback first = (_, _) => { order.Add(1); return null; };
        GroupDescriptionSelectorCallback last = (_, _) => { order.Add(2); return result; };
        var combined = first + last;
        Require(ReferenceEquals(combined(group, 0), result) && order.SequenceEqual(new[] { 1, 2 }));
        order.Clear();
        var failure = new ArgumentException("selector");
        GroupDescriptionSelectorCallback failing = (_, _) => { order.Add(3); throw failure; };
        combined = first + failing + last;
        Exception caught = null;
        try { combined(group, 0); }
        catch (ArgumentException error) { caught = error; }
        Require(ReferenceEquals(caught, failure) && order.SequenceEqual(new[] { 1, 3 }));
        Require(typeof(GroupDescriptionSelectorCallback).BaseType == typeof(MulticastDelegate));
        Require(typeof(GroupDescriptionSelectorCallback).Assembly == typeof(CollectionViewGroup).Assembly);
        Require(typeof(GroupDescription).Assembly.GetName().Name is "WindowsBase" or "RPF.WindowsBase");
    }

    private sealed class TestGroup : CollectionViewGroup
    {
        public TestGroup() : base("parent") { }
        public override bool IsBottomLevel => true;
    }
}
