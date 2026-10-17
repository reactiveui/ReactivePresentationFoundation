using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

public class InvalidationContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("InvalidationValue", typeof(object), typeof(InvalidationContracts), new PropertyMetadata("default"));

    [Test]
    public void MergedChangesFilterOldAndNewKeysAndPreserveExpressionIdentity()
    {
        var target = new FrameworkElement();
        var resource = new object();
        target.Resources["key"] = resource;
        target.SetResourceReference(ValueProperty, "key");
        var expression = target.ReadLocalValue(ValueProperty);
        var merged = target.Resources.MergedDictionaries;
        var other = new ResourceDictionary { ["other"] = 1 };
        target.SetCurrentValue(ValueProperty, "current");
        merged.Add(other);
        Current(target);
        merged[0] = new ResourceDictionary { ["different"] = 2 };
        Current(target);
        merged.RemoveAt(0);
        Current(target);
        var matching = new ResourceDictionary { ["key"] = resource };
        merged.Add(matching);
        Resource(target, resource, expression);
        target.SetCurrentValue(ValueProperty, "current");
        merged[0] = other;
        Resource(target, resource, expression);
        target.SetCurrentValue(ValueProperty, "current");
        merged[0] = matching;
        Resource(target, resource, expression);
        target.SetCurrentValue(ValueProperty, "current");
        merged.RemoveAt(0);
        Resource(target, resource, expression);
        merged.Add(other);
        merged.Add(new ResourceDictionary { ["different"] = 3 });
        target.SetCurrentValue(ValueProperty, "current");
        ((ObservableCollection<ResourceDictionary>)merged).Move(0, 1);
        Current(target);
        merged.Add(matching);
        target.SetCurrentValue(ValueProperty, "current");
        ((ObservableCollection<ResourceDictionary>)merged).Move(2, 0);
        Resource(target, resource, expression);
        target.SetCurrentValue(ValueProperty, "current");
        merged.Clear();
        Resource(target, resource, expression);
    }

    [Test]
    public void UnownedDictionaryNeverCallsChangedKeyEquals()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "resource";
        target.SetResourceReference(ValueProperty, "key");
        target.SetCurrentValue(ValueProperty, "current");
        var hostile = new CallbackKey { Callback = () => throw new InvalidOperationException("Unowned key comparison") };
        new ResourceDictionary().Add(hostile, "unrelated");
        Check(hostile.Calls == 0);
        Current(target);
    }

    [Test]
    public void ReentrantKeyComparisonCannotInvalidateRefreshedOrDetachedExpression()
    {
        var target = new FrameworkElement();
        target.Resources["key"] = "initial";
        target.SetResourceReference(ValueProperty, "key");
        var hostile = new CallbackKey();
        hostile.Callback = () =>
        {
            target.Resources["key"] = "nested";
            Check(Equals(target.GetValue(ValueProperty), "nested"));
            target.SetCurrentValue(ValueProperty, "current");
        };
        target.Resources.Add(hostile, "outer");
        Check(hostile.Calls == 1);
        Current(target);
        var retiring = new CallbackKey { Callback = () => target.SetValue(ValueProperty, "winner") };
        target.Resources.Add(retiring, "outer");
        Check(retiring.Calls == 1);
        Check(Equals(target.GetValue(ValueProperty), "winner"));
        Check(Equals(target.ReadLocalValue(ValueProperty), "winner"));
    }

    [Test]
    public void OwnerReadObservesDirtyPublishedAfterCommittedVersionWasCached()
    {
        ObserveDeferredPublication(false);
        ObserveDeferredPublication(true);
    }

    private static void ObserveDeferredPublication(bool measureFirst)
    {
        var target = new FrameworkElement();
        var first = new ResourceDictionary { ["key"] = "first" };
        var next = new ResourceDictionary { ["key"] = "next" };
        target.Resources.MergedDictionaries.Add(first);
        target.SetResourceReference(ValueProperty, "key");
        Check(Equals(target.GetValue(ValueProperty), "first"));
        var expression = target.ReadLocalValue(ValueProperty);
        using var committed = new ManualResetEventSlim();
        using var resume = new ManualResetEventSlim();
        PropertyChangedEventHandler pause = (_, _) =>
        {
            committed.Set();
            if (!resume.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Owner did not release publication");
        };
        var notifications = (INotifyPropertyChanged)target.Resources.MergedDictionaries;
        notifications.PropertyChanged += pause;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try { target.Resources.MergedDictionaries[0] = next; }
            catch (Exception error) { failure = error; }
        });
        worker.Start();
        try
        {
            Check(committed.Wait(TimeSpan.FromSeconds(10)));
            // Cache the committed generation while the old expression is still clean.
            Check(Equals(target.GetValue(ValueProperty), "first"));
        }
        finally
        {
            resume.Set();
            Check(worker.Join(TimeSpan.FromSeconds(10)));
            notifications.PropertyChanged -= pause;
        }

        Check(failure is null);
        if (measureFirst)
        {
            target.Measure(new Size(1, 1));
        }

        Check(Equals(target.GetValue(ValueProperty), "next"));
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), expression));
    }

    private static void Current(FrameworkElement target) => Check(Equals(target.GetValue(ValueProperty), "current"));
    private static void Resource(FrameworkElement target, object resource, object expression)
    {
        Check(ReferenceEquals(target.GetValue(ValueProperty), resource));
        Check(ReferenceEquals(target.ReadLocalValue(ValueProperty), expression));
    }

    private static void Check(bool value)
    {
        if (!value) throw new InvalidOperationException("Invalidation contract failed");
    }

    private sealed class CallbackKey
    {
        public Action? Callback;
        public int Calls;
        public override int GetHashCode() => 123456789;
        public override bool Equals(object? other)
        {
            Calls++;
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return other is string text && text == "key";
        }
    }
}
