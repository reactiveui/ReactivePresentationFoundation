using System.Windows;

public static class RefreshAuthorityCalls
{
    public static object AcceptedRetirementReturningOldCandidate() => Run(false);
    public static object RejectedValidationReturningOldCandidate() => Run(true);

    private static object Run(bool rejected)
    {
        var target = new Element();
        var resource = new NonCachingDictionary();
        resource[typeof(Element)] = new Style(typeof(Element));
        target.Resources.MergedDictionaries.Add(resource);
        target.SetValue(Element.ValueProperty, 1);
        target.SetCurrentValue(Element.ValueProperty, 2);
        var before = target.GetValue(Element.ValueProperty);
        var failure = new InvalidOperationException("Original post-retirement resource lookup failure.");
        var failures = new List<Exception>();
        target.Coercing = value =>
        {
            resource.Failure = failure;
            try { target.SetValue(Element.ValueProperty, rejected ? -1 : 3); }
            catch (Exception exception) { failures.Add(exception); }
            finally { resource.Failure = null; }
            return value;
        };
        target.CoerceValue(dp: Element.ValueProperty);
        var after = target.GetValue(Element.ValueProperty);
        var raw = target.ReadLocalValue(Element.ValueProperty);
        target.CoerceValue(dp: Element.ValueProperty);
        return new
        {
            rejected,
            before,
            raw,
            effectiveAfterOuter = after,
            effectiveAfterFreshCoercion = target.GetValue(Element.ValueProperty),
            caught = failures.FirstOrDefault()?.GetType().FullName,
            originalLookupFailurePreserved = ReferenceEquals(failures.FirstOrDefault(), failure),
            lookupFaults = resource.Faults,
        };
    }

    private sealed class Element : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Element), new PropertyMetadata(0, null, static (owner, value) => ((Element)owner).Coerce(value)), static value => value is int number && number >= 0);
        public Func<object?, object?>? Coercing { get; set; }
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    private sealed class NonCachingDictionary : ResourceDictionary
    {
        public Exception? Failure { get; set; }
        public int Faults { get; private set; }
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            canCache = false;
            if (Failure is { } failure)
            {
                Faults++;
                throw failure;
            }
        }
    }
}
