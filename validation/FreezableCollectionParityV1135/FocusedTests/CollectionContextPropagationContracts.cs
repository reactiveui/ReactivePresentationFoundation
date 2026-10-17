using System.Reflection;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

public sealed class CollectionContextPropagationContracts
{
    private static readonly DependencyProperty CollectionProperty = DependencyProperty.RegisterAttached(
        "CollectionContextV1236", typeof(DependencyObject), typeof(CollectionContextPropagationContracts), new PropertyMetadata(null));

    [Test]
    public void PublicOwnerAttachmentAndRemovalNotifyOnlyUniquelyOwnedCollectionChildren()
    {
        // Guidance/FreezableCollection.cs.txt, OnInheritanceContextChangedCore:
        // ancestry changes reach entries only while this collection is their context.
        var unique = new ContextChild();
        var ambiguous = new ContextChild();
        var frozen = new ContextChild();
        frozen.Freeze();
        var ordinary = new DependencyObject();
        var collection = new FreezableCollection<DependencyObject>(new DependencyObject[]
        {
            unique, ordinary, frozen, ambiguous,
        });
        var otherOwner = new DependencyObject();
        otherOwner.SetValue(CollectionProperty, ambiguous);

        var uniqueNotifications = 0;
        var skippedNotifications = 0;
        Listen(unique, (_, _) => uniqueNotifications++);
        Listen(ambiguous, (_, _) => skippedNotifications++);
        Listen(frozen, (_, _) => skippedNotifications++);
        Listen(ordinary, (_, _) => skippedNotifications++);

        var owner = new DependencyObject();
        owner.SetValue(CollectionProperty, collection);
        Check(ReferenceEquals(owner.GetValue(CollectionProperty), collection));
        Check(uniqueNotifications == 1 && skippedNotifications == 0);

        owner.ClearValue(CollectionProperty);
        Check(owner.GetValue(CollectionProperty) is null);
        Check(uniqueNotifications == 2 && skippedNotifications == 0);

        // Removing the unique child ends subsequent ancestry notification delivery.
        collection.Remove(unique);
        uniqueNotifications = 0;
        owner.SetValue(CollectionProperty, collection);
        owner.ClearValue(CollectionProperty);
        Check(uniqueNotifications == 0 && skippedNotifications == 0);
        Check(collection.Count == 3);
        otherOwner.ClearValue(CollectionProperty);
    }

    [Test]
    public void EmptyCollectionCanAcquireAndReleaseAnOwnerBeforeMembershipIsAdded()
    {
        var collection = new FreezableCollection<ContextChild>();
        var owner = new DependencyObject();
        owner.SetValue(CollectionProperty, collection);
        owner.ClearValue(CollectionProperty);
        Check(collection.Count == 0 && !collection.IsFrozen);

        var child = new ContextChild();
        collection.Add(child);
        var notifications = 0;
        Listen(child, (_, _) => notifications++);
        owner.SetValue(CollectionProperty, collection);
        owner.ClearValue(CollectionProperty);
        Check(collection.Count == 1 && ReferenceEquals(collection[0], child));
        Check(notifications == 2);
    }

    // Reflection observes the framework's non-public event; all ownership changes
    // above use public dependency-property and collection operations.
    private static void Listen(DependencyObject value, EventHandler handler) =>
        typeof(DependencyObject).GetEvent("InheritanceContextChanged", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetAddMethod(true)!.Invoke(value, new object[] { handler });

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Collection context propagation assertion failed.");
    }

    private sealed class ContextChild : Freezable
    {
        protected override Freezable CreateInstanceCore() => new ContextChild();
    }
}
