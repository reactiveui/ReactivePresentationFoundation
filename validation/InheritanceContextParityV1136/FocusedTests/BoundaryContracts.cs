using System.Reflection;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

public sealed class BoundaryContracts
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly DependencyProperty Child = DependencyProperty.RegisterAttached(
        "BoundaryChildV1223", typeof(DependencyObject), typeof(BoundaryContracts), new PropertyMetadata(null));

    private static object? Context(DependencyObject child) =>
        typeof(DependencyObject).GetProperty("InheritanceContext", Hidden)!.GetValue(child);

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Inheritance boundary assertion failed.");
    }

    [Test]
    public void IdenticalFieldChildUpdatesPreserveExactlyOneOwnershipLink()
    {
        var owner = new Probe();
        var child = new Probe();
        var notifications = 0;
        EventHandler listener = (_, _) => notifications++;
        typeof(DependencyObject).GetEvent("InheritanceContextChanged", Hidden)!
            .GetAddMethod(true)!.Invoke(child, [listener]);

        owner.Change(null, null);
        owner.Change(null, child);
        Check(ReferenceEquals(Context(child), owner) && notifications == 1);
        owner.Change(child, child);
        Check(ReferenceEquals(Context(child), owner) && notifications == 1);
        owner.Change(child, null);
        Check(Context(child) is null && notifications == 2);
    }

    [Test]
    public void GetterReplacementDuringOwnershipCompletionKeepsNewestChild()
    {
        var first = new Probe();
        var newest = new Probe();
        var owner = new ReentrantGetterOwner { Replacement = newest };

        owner.SetValue(Child, first);

        Check(owner.Replacements == 1);
        Check(ReferenceEquals(owner.GetValue(Child), newest));
        Check(Context(first) is null && ReferenceEquals(Context(newest), owner));
        owner.ClearValue(Child);
        Check(Context(newest) is null);
    }

    [Test]
    public void FirstFrozenChildAssignmentRemainsDetachedAndCanBeReplaced()
    {
        var owner = new DependencyObject();
        var frozen = new Probe();
        frozen.Freeze();
        owner.SetValue(Child, frozen);
        Check(ReferenceEquals(owner.GetValue(Child), frozen) && Context(frozen) is null);

        var mutable = new Probe();
        owner.SetValue(Child, mutable);
        Check(ReferenceEquals(Context(mutable), owner));
        owner.ClearValue(Child);
        Check(Context(mutable) is null && Context(frozen) is null);
    }

    private sealed class Probe : Freezable
    {
        internal void Change(DependencyObject? before, DependencyObject? after) =>
            OnFreezablePropertyChanged(before!, after!);

        protected override Freezable CreateInstanceCore() => new Probe();
    }

    private sealed class ReentrantGetterOwner : DependencyObject
    {
        private bool _replaceOnRead;
        internal required Probe Replacement { get; init; }
        internal int Replacements { get; private set; }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
        {
            base.OnPropertyChanged(args);
            if (args.Property == Child && Replacements == 0) _replaceOnRead = true;
        }

        protected override object GetValueCore(DependencyProperty property)
        {
            var value = base.GetValueCore(property);
            if (property == Child && _replaceOnRead)
            {
                _replaceOnRead = false;
                Replacements++;
                SetValue(Child, Replacement);
            }

            return value;
        }
    }
}
