using System.Reflection;
using System.Windows;
using System.Windows.Documents;
using static FrameworkContentResourcesReferenceCaller;

public sealed class ResourceContracts
{
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register("ResourceV1715", typeof(object), typeof(ResourceContracts), new System.Windows.PropertyMetadata("default"));
    private static readonly DependencyProperty InheritedProperty = DependencyProperty.Register("InheritedResourceV1715", typeof(object), typeof(ResourceContracts), new FrameworkPropertyMetadata("inherited-default", FrameworkPropertyMetadataOptions.Inherits));

    [Test]
    public void ResourceScopesAndExpressions()
    {
        ClosureGuard.Verify();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { Scenarios(); }
            catch (Exception error) { failure = error; }
        });
        thread.Start();
        thread.Join();
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static void Scenarios()
    {
        FrameworkContentResourcesReferenceCaller.Run();
        var owner = new FrameworkContentElement();
        Equal(null, owner.DataContext);
        Equal("inherited-default", owner.GetValue(InheritedProperty));
        Equal("default", owner.GetValue(ValueProperty));
        Throws<ArgumentNullException>(() => owner.GetValue(null!));
        var first = owner.Resources;
        owner.Resources = null!;
        owner.Resources = null!;
        Equal(false, owner.ShouldSerializeResources());
        if (ReferenceEquals(first, owner.Resources)) throw new Exception("Clearing must create a fresh dictionary.");
        var missing = Throws<ResourceReferenceKeyNotFoundException>(() => owner.FindResource("absent"));
        Equal("absent", missing.Key);
        Exception? foreignFailure = null;
        var checkedForeign = new Thread(() =>
        {
            try
            {
                Throws<InvalidOperationException>(() => _ = owner.Resources);
                Throws<InvalidOperationException>(() => owner.Resources = first);
                Throws<InvalidOperationException>(() => owner.ShouldSerializeResources());
                Throws<InvalidOperationException>(() => owner.FindResource("a"));
                Throws<InvalidOperationException>(() => owner.TryFindResource("a"));
                Throws<InvalidOperationException>(() => owner.GetValue(ValueProperty));
            }
            catch (Exception error) { foreignFailure = error; }
        });
        checkedForeign.Start(); checkedForeign.Join();
        if (foreignFailure is not null) throw foreignFailure;

        var host = new Host();
        var paragraph = new Paragraph();
        var span = new Span();
        var run = new Run("descendant");
        paragraph.Inlines.Add(span); span.Inlines.Add(run); host.Attach(paragraph);
        host.Resources["k"] = "framework";
        Equal("framework", run.FindResource("k"));
        paragraph.Resources["k"] = "paragraph";
        Equal("paragraph", run.FindResource("k"));
        span.Resources["k"] = null!;
        Equal(null, run.FindResource("k"));
        span.Resources.Clear();
        var lower = new ResourceDictionary { ["k"] = "lower" };
        var upper = new ResourceDictionary { ["k"] = "upper" };
        span.Resources.MergedDictionaries.Add(lower);
        span.Resources.MergedDictionaries.Add(upper);
        Equal("upper", run.FindResource("k"));
        upper["k"] = null!; Equal(null, run.FindResource("k"));
        upper.Remove("k"); Equal("lower", run.FindResource("k"));
        lower.MergedDictionaries.Add(span.Resources);
        Throws<InvalidOperationException>(() => run.TryFindResource("cycle-miss"));
        span.Resources = new ResourceDictionary();

        var expression = new DynamicResourceExtension("k").ProvideValue(null!);
        run.SetValue(ValueProperty, expression);
        Equal("paragraph", run.GetValue(ValueProperty));
        Equal("paragraph", run.GetValue(ValueProperty)); // Cached read.
        paragraph.Resources["k"] = "mutated";
        Equal("mutated", run.GetValue(ValueProperty));
        paragraph.Resources = new ResourceDictionary { ["k"] = "replaced" };
        Equal("replaced", run.GetValue(ValueProperty));
        var replaced = paragraph.Resources;
        paragraph.Resources = replaced;
        Equal("replaced", run.GetValue(ValueProperty));
        paragraph.Resources = null!;
        Equal("framework", run.GetValue(ValueProperty));
        replaced["k"] = "retired";
        Equal("framework", run.GetValue(ValueProperty));
        host.Resources.Remove("k"); Equal("default", run.GetValue(ValueProperty));
        paragraph.Resources["k"] = null!; Equal("default", run.GetValue(ValueProperty));
        paragraph.Resources["k"] = "returned"; Equal("returned", run.GetValue(ValueProperty));
        var merged = new ResourceDictionary { ["k"] = "merged-live" };
        paragraph.Resources = new ResourceDictionary(); paragraph.Resources.MergedDictionaries.Add(merged);
        Equal("merged-live", run.GetValue(ValueProperty));
        merged["k"] = "merged-mutated"; Equal("merged-mutated", run.GetValue(ValueProperty));
        paragraph.Resources.MergedDictionaries.Clear(); Equal("default", run.GetValue(ValueProperty));

        var hook = new HookDictionary { ["k"] = "hook" };
        paragraph.Resources = hook;
        var cachedCalls = hook.Calls;
        paragraph.Resources = hook;
        Equal("hook", run.GetValue(ValueProperty));
        Equal(cachedCalls, hook.Calls);
        hook.Cache = false;
        hook.Read = value => "transformed";
        hook["k"] = "hook";
        Equal("transformed", run.FindResource("k"));
        var noncachedCalls = hook.Calls;
        Equal("transformed", run.GetValue(ValueProperty));
        Equal(noncachedCalls + 1, hook.Calls);
        Equal("transformed", run.GetValue(ValueProperty));
        Equal(noncachedCalls + 2, hook.Calls);

        // Reads during any resolution use the accepted value, including notification-driven resolution.
        hook.Read = value =>
        {
            Equal("transformed", run.GetValue(ValueProperty));
            return "read-reentrant";
        };
        var recursiveCalls = hook.Calls;
        hook["k"] = "read-trigger";
        Equal(recursiveCalls + 1, hook.Calls);
        hook.Read = null;

        // Notifications may nest even while read-triggered recursion is suppressed.
        hook.Read = value =>
        {
            if (Equals(value, "outer-trigger"))
            {
                hook["k"] = "newer-notification";
                Equal("newer-notification", run.GetValue(ValueProperty));
                return "obsolete-outer";
            }

            return value;
        };
        hook["k"] = "outer-trigger";
        Equal("newer-notification", run.GetValue(ValueProperty));

        hook.Read = value => throw new MarkerException();
        Throws<MarkerException>(() => hook["k"] = "throwing");
        Throws<MarkerException>(() => run.TryFindResource("k"));
        var failedReadCalls = hook.Calls;
        Throws<MarkerException>(() => run.GetValue(ValueProperty));
        Equal(failedReadCalls + 1, hook.Calls);
        Throws<MarkerException>(() => run.GetValue(ValueProperty));
        Equal(failedReadCalls + 2, hook.Calls);
        hook.Read = null;
        Equal("throwing", run.GetValue(ValueProperty));
        Equal(failedReadCalls + 3, hook.Calls);

        // Worker mutations invalidate the cache without running owner-bound resolution there.
        hook.Cache = true;
        Equal("throwing", run.GetValue(ValueProperty));
        var workerCalls = hook.Calls;
        Exception? workerFailure = null;
        var worker = new Thread(() =>
        {
            try { hook["k"] = "worker-mutated"; }
            catch (Exception error) { workerFailure = error; }
        });
        worker.Start(); worker.Join();
        if (workerFailure is not null) throw workerFailure;
        Equal(workerCalls, hook.Calls);
        Equal("worker-mutated", run.GetValue(ValueProperty));
        Equal(workerCalls + 1, hook.Calls);
        Equal("worker-mutated", run.GetValue(ValueProperty));
        Equal(workerCalls + 1, hook.Calls);
        hook.Read = value =>
        {
            hook.Read = null;
            paragraph.Resources = new ResourceDictionary { ["k"] = "reentrant" };
            return "obsolete";
        };
        hook["k"] = "trigger";
        Equal("reentrant", run.GetValue(ValueProperty));
        var throwingReplacement = new HookDictionary { ["k"] = "committed" };
        throwingReplacement.Read = value => throw new MarkerException();
        Throws<MarkerException>(() => paragraph.Resources = throwingReplacement);
        Equal(throwingReplacement, paragraph.Resources);
        throwingReplacement.Read = null;
        Equal("committed", run.GetValue(ValueProperty));
        run.SetValue(ValueProperty, "local");
        var refresh = expression.GetType().GetMethod("RefreshResource", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Equal(true, refresh.Invoke(expression, null)); // Retired real expression cannot publish.
        Equal("local", run.GetValue(ValueProperty));

        // Initial attachment also enters RefreshResource before a value hook can read the target.
        var initializing = new FrameworkContentElement();
        var initialHook = new HookDictionary { ["initial"] = "attached" };
        initializing.Resources = initialHook;
        initialHook.Read = value =>
        {
            Equal("default", initializing.GetValue(ValueProperty));
            return value;
        };
        initializing.SetValue(ValueProperty, new DynamicResourceExtension("initial").ProvideValue(null!));
        Equal(1, initialHook.Calls);
        Equal("attached", initializing.GetValue(ValueProperty));
        Equal(1, initialHook.Calls);
        initialHook.Read = null;

        // Existing FE consumers still use the same shared lookup and invalidation.
        var fe = new FrameworkElement();
        var bridge = new VisualBridge(fe);
        Equal(null, fe.TryFindResource("through-raw-visual"));
        fe.Resources["k"] = "fe"; fe.SetResourceReference(ValueProperty, "k");
        Equal("fe", fe.GetValue(ValueProperty));
        fe.Resources["k"] = "fe-next"; Equal("fe-next", fe.GetValue(ValueProperty));
        Equal("fe-next", fe.FindResource("k"));
        Equal(null, fe.TryFindResource("missing"));
        Throws<ArgumentNullException>(() => fe.TryFindResource(null!));

        // Non-framework owners retain the existing application-only expression behavior.
        var plain = new DependencyObject();
        plain.SetValue(ValueProperty, new DynamicResourceExtension("app-key").ProvideValue(null!));
        Equal("default", plain.GetValue(ValueProperty));
        var app = new Application();
        app.Startup += (_, _) =>
        {
            app.Resources["app-key"] = "application";
            Equal("application", run.FindResource("app-key"));
            Equal("application", plain.GetValue(ValueProperty));
            Equal("application", fe.TryFindResource("app-key"));
            app.Resources["app-null"] = null!;
            Equal(null, run.FindResource("app-null"));
            Equal(null, run.TryFindResource("app-missing"));
            run.Resources["app-key"] = "local-over-app";
            Equal("local-over-app", run.FindResource("app-key"));
            app.Resources.Clear();
            Equal("default", plain.GetValue(ValueProperty));
            app.Shutdown();
        };
        Equal(0, app.Run());
    }

    private sealed class Host : FrameworkElement
    {
        public void Attach(object child) => AddLogicalChild(child);
    }
    private sealed class VisualBridge : System.Windows.Media.Visual
    {
        private readonly System.Windows.Media.Visual child;
        public VisualBridge(System.Windows.Media.Visual child)
        {
            this.child = child;
            AddVisualChild(child);
        }
        protected override int VisualChildrenCount => 1;
        protected override System.Windows.Media.Visual GetVisualChild(int index) => index == 0 ? child : throw new ArgumentOutOfRangeException(nameof(index));
    }
    private sealed class MarkerException : Exception;
    private sealed class HookDictionary : ResourceDictionary
    {
        public bool Cache = true;
        public int Calls;
        public Func<object, object>? Read;
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            Calls++;
            canCache = Cache;
            if (Read is { } callback) value = callback(value);
        }
    }
}
