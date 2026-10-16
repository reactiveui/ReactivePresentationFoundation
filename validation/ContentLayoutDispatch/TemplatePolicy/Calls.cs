using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// Finite BEFORE observer only. Template.Factory, VisualParent and private dirty/
// version snapshots are RPF-specific diagnostics, not genuine WPF observations.
public static class TemplatePolicyCalls
{
    private static readonly FieldInfo DirtyField = typeof(ContentControl).GetField("_contentDirty", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingFieldException();
    private static readonly PropertyInfo VersionProperty = typeof(ContentControl).GetProperty("ContentPresentationVersion", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingMemberException();

    public static int Run()
    {
        var cases = new[]
        {
            Observe("normal-template-base", true, false, "none"),
            Observe("normal-template-no-base", false, false, "none"),
            Observe("entry-direct-base", true, false, "direct"),
            Observe("entry-direct-no-base", false, false, "direct"),
            Observe("entry-replace-template-base", true, false, "replace"),
            Observe("entry-throw-after-direct", true, false, "throw"),
            Observe("suppressed-template-notification-no-base", false, true, "none"),
            Observe("suppressed-detach-reentry-base", true, true, "detach"),
        };
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "RPF-only BEFORE template/default cleanup order; all state/ordering observations are native-unverified", ownerThread = Environment.CurrentManagedThreadId, cases }));
        return cases.All(item => item.Unexpected is null) ? 31 : 0;
    }

    private static CaseResult Observe(string name, bool callBase, bool suppressTemplateNotification, string mutation)
    {
        var history = new List<object>();
        var owner = new Probe(history) { CallBase = callBase };
        var original = new Leaf("original", history);
        var replacement = new Leaf("replacement", history);
        var receiver = new Border();
        var templateA = MakeTemplate("A", history);
        var templateB = MakeTemplate("B", history);
        var sentinel = new InvalidOperationException("expected canonical override sentinel");
        owner.Content = original;
        owner.SuppressTemplateNotification = suppressTemplateNotification;
        history.Add(new { phase = "before-template", state = State(owner, original, replacement, receiver) });
        owner.Template = templateA;
        history.Add(new { phase = "after-template", state = State(owner, original, replacement, receiver) });
        if (mutation == "detach")
        {
            original.Detached = () =>
            {
                history.Add(new { phase = "detach-reentry-start", state = State(owner, original, replacement, receiver) });
                owner.SuppressTemplateNotification = false;
                owner.Template = null;
                owner.Content = replacement;
                receiver.Child = original;
                history.Add(new { phase = "detach-reentry-end", state = State(owner, original, replacement, receiver) });
            };
        }

        owner.Entry = mutation switch
        {
            "direct" or "throw" => () =>
            {
                owner.Template = null;
                owner.Content = replacement;
                history.Add(new { phase = "entry-current-direct", state = State(owner, original, replacement, receiver) });
                if (mutation == "throw") throw sentinel;
            },
            "replace" => () =>
            {
                owner.Template = templateB;
                history.Add(new { phase = "entry-current-template-B", state = State(owner, original, replacement, receiver) });
            },
            _ => null,
        };
        Exception? unexpected = null;
        var expectedFailureIdentity = false;
        try { owner.Measure(new Size(100, 80)); }
        catch (Exception failure)
        {
            expectedFailureIdentity = ReferenceEquals(failure, sentinel);
            if (!expectedFailureIdentity) unexpected = failure;
            history.Add(new { phase = "measure-failure", type = failure.GetType().FullName, expectedFailureIdentity });
        }

        history.Add(new { phase = "after-first-measure", state = State(owner, original, replacement, receiver) });
        try { owner.Arrange(new Rect(2, 3, 100, 80)); }
        catch (Exception failure) { unexpected ??= failure; history.Add(new { phase = "arrange-failure", type = failure.GetType().FullName }); }
        history.Add(new { phase = "after-arrange", state = State(owner, original, replacement, receiver) });
        return new CaseResult(name, callBase, suppressTemplateNotification, mutation, expectedFailureIdentity, unexpected?.GetType().FullName, history);
    }

    private static TaggedTemplate MakeTemplate(string tag, List<object> history)
    {
        var template = new TaggedTemplate(tag);
        template.Factory = _ =>
        {
            history.Add(new { phase = "template-factory", tag });
            return new Leaf("template-" + tag, history);
        };
        return template;
    }

    private static object State(Probe owner, Leaf original, Leaf replacement, Border receiver) => new
    {
        content = (owner.Content as Leaf)?.Label,
        template = (owner.Template as TaggedTemplate)?.Tag,
        dirty = (bool)(DirtyField.GetValue(owner) ?? throw new InvalidOperationException()),
        presentationVersion = (ulong)(VersionProperty.GetValue(owner) ?? throw new InvalidOperationException()),
        owner.Measures,
        owner.Arranges,
        owner.DesiredSize,
        owner.RenderSize,
        owner.IsMeasureValid,
        owner.IsArrangeValid,
        originalLogicalOwner = Owner(original.Parent, owner, receiver),
        originalVisualOwner = Owner(original.VisualParent, owner, receiver),
        replacementLogicalOwner = Owner(replacement.Parent, owner, receiver),
        replacementVisualOwner = Owner(replacement.VisualParent, owner, receiver),
        originalMeasures = original.Measures,
        originalArranges = original.Arranges,
        originalDetaches = original.Detaches,
        replacementMeasures = replacement.Measures,
        replacementArranges = replacement.Arranges,
        replacementDetaches = replacement.Detaches,
    };

    private static string? Owner(DependencyObject? value, Probe owner, Border receiver) => value is null ? null : ReferenceEquals(value, owner) ? "owner" : ReferenceEquals(value, receiver) ? "receiver" : value.GetType().Name;

    private sealed class Probe(List<object> history) : ContentControl
    {
        public bool CallBase { get; set; }
        public bool SuppressTemplateNotification { get; set; }
        public Action? Entry { get; set; }
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (SuppressTemplateNotification && e.Property == TemplateProperty)
            {
                history.Add(new { phase = "suppressed-template-notification" });
                return;
            }
            base.OnPropertyChanged(e);
        }

        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            history.Add(new { phase = "canonical-measure-enter", Measures, template = (Template as TaggedTemplate)?.Tag, content = (Content as Leaf)?.Label, visualOwner = (Content as Leaf)?.VisualParent is null ? null : "attached" });
            var callback = Entry;
            Entry = null;
            callback?.Invoke();
            var desired = CallBase ? base.MeasureOverride(constraint) : new Size(42, 24);
            history.Add(new { phase = "canonical-measure-return", desired });
            return desired;
        }

        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            history.Add(new { phase = "canonical-arrange-enter", Arranges });
            return CallBase ? base.ArrangeOverride(arrangeBounds) : new Size(42, 24);
        }
    }

    private sealed class Leaf(string name, List<object> history) : FrameworkElement
    {
        public string Label { get; } = name;
        public Action? Detached { get; set; }
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public int Detaches { get; private set; }
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            history.Add(new { phase = "leaf-parent", Label, removed = oldParent is not null && VisualParent is null, attached = VisualParent is not null });
            if (oldParent is null || VisualParent is not null) return;
            Detaches++;
            var callback = Detached;
            Detached = null;
            callback?.Invoke();
        }

        protected override Size MeasureOverride(Size availableSize) { Measures++; history.Add(new { phase = "leaf-measure", Label, Measures }); return new Size(17, 19); }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; history.Add(new { phase = "leaf-arrange", Label, Arranges }); return finalSize; }
    }

    private sealed class TaggedTemplate(string tag) : ControlTemplate
    {
        public string Tag { get; } = tag;
    }

    private sealed record CaseResult(string Name, bool CallBase, bool SuppressedTemplateNotification, string Mutation, bool ExpectedFailureIdentity, string? Unexpected, List<object> History);
}
