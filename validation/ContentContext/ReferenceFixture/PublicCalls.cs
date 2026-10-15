using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ContentContextFixture;

/// <summary>Genuine reference callers for the canonical FCE context surface and bounded RPF behavior.</summary>
public static class Entry
{
    /// <summary>Checks the actual FCE property/DP owner registration, inherited metadata and local clear.</summary>
    public static int ProbePropertyAndMetadata()
    {
        var child = new FrameworkContentElement();
        var property = FrameworkContentElement.DataContextProperty;
        var metadata = property.GetMetadata(typeof(FrameworkContentElement));
        var initial = child.DataContext is null;
        var value = new object();
        child.DataContext = value;
        var written = ReferenceEquals(child.GetValue(property), value) && ReferenceEquals(child.DataContext, value);
        child.ClearValue(property);
        var cleared = child.DataContext is null;
        var inherits = metadata is FrameworkPropertyMetadata framework && framework.Inherits;
        var sharedIdentity = ReferenceEquals(property, FrameworkElement.DataContextProperty);
        var nullDefault = metadata.DefaultValue is null;
        Console.WriteLine(JsonSerializer.Serialize(new { initial, written, cleared, inherits, sharedIdentity, nullDefault }));
        return initial && written && cleared && inherits && sharedIdentity && nullDefault ? 31 : 1;
    }

    /// <summary>Uses the actual canonical event delegate, sender and committed old/new/property arguments.</summary>
    public static int ProbeCanonicalEventSubscription()
    {
        var child = new FrameworkContentElement();
        var changes = new List<Change>();
        DependencyPropertyChangedEventHandler handler = (sender, args) => changes.Add(new(sender, args.Property, args.OldValue, args.NewValue));
        child.DataContextChanged += handler;
        var first = new object();
        var second = new object();
        child.DataContext = first;
        child.DataContext = second;
        child.DataContextChanged -= handler;
        child.DataContext = new object();
        var exact = changes.Count == 2 && Match(changes[0], child, null, first) && Match(changes[1], child, first, second);
        Console.WriteLine(JsonSerializer.Serialize(new { exact, eventCount = changes.Count, subscribedDelegate = handler.GetType().FullName }));
        return exact ? 31 : 1;
    }

    /// <summary>Exercises inherited adoption, local override/clear, detach and reparent without binding-order assumptions.</summary>
    public static int ProbeLogicalAdoptionClearAndReparent()
    {
        var firstContext = new object();
        var nextContext = new object();
        var localContext = new object();
        var owner = new ContentControl { DataContext = firstContext };
        var nextOwner = new UserControl { DataContext = nextContext };
        var child = new FrameworkContentElement();
        var changes = new List<Change>();
        DependencyPropertyChangedEventHandler handler = (sender, args) => changes.Add(new(sender, args.Property, args.OldValue, args.NewValue));
        child.DataContextChanged += handler;
        owner.Content = child;
        var adopted = ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.DataContext, firstContext);
        child.DataContext = localContext;
        child.ClearValue(FrameworkContentElement.DataContextProperty);
        var clearedLocal = ReferenceEquals(child.DataContext, firstContext);
        owner.Content = null;
        var detached = child.Parent is null && child.DataContext is null;
        nextOwner.Content = child;
        var reparented = ReferenceEquals(child.Parent, nextOwner) && ReferenceEquals(child.DataContext, nextContext);
        child.DataContextChanged -= handler;
        nextOwner.Content = null;
        var removedUnsubscribed = child.Parent is null && child.DataContext is null;
        var exactEvents = changes.Count == 5 && Match(changes[0], child, null, firstContext) &&
            Match(changes[1], child, firstContext, localContext) && Match(changes[2], child, localContext, firstContext) &&
            Match(changes[3], child, firstContext, null) && Match(changes[4], child, null, nextContext);
        Console.WriteLine(JsonSerializer.Serialize(new { adopted, clearedLocal, detached, reparented, removedUnsubscribed, exactEvents, eventCount = changes.Count }));
        return adopted && clearedLocal && detached && reparented && removedUnsubscribed && exactEvents ? 31 : 1;
    }

    private static bool Match(Change change, object sender, object? oldValue, object? newValue) =>
        ReferenceEquals(change.Sender, sender) && ReferenceEquals(change.Property, FrameworkContentElement.DataContextProperty) &&
        ReferenceEquals(change.Old, oldValue) && ReferenceEquals(change.New, newValue);

    private sealed record Change(object Sender, DependencyProperty Property, object? Old, object? New);
}
