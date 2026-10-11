// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.ControlTemplateFactoryReentryTests.VisualObservations;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual template completion, public hook dispatch and owned template-name lookup.</summary>
[NotInParallel]
public sealed class FrameworkTemplateHookTests
{
    /// <summary>The completed original and replacement hook count.</summary>
    private const int CompletedHookCalls = 2;

    /// <summary>The bounded real foreign-thread join.</summary>
    private const int OwnerJoinSeconds = 4;

    /// <summary>The actual named part used by both template roots.</summary>
    private const string PartName = "PART_Content";

    /// <summary>The name of a registered nonvisual dependency object.</summary>
    private const string ResourceName = "TemplateObject";

    /// <summary>The name of a registered object that is not a dependency object.</summary>
    private const string UntypedName = "UntypedObject";

    /// <summary>Both declarations belong to FrameworkElement with their reference public signatures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateHooksHaveReferenceDeclarationShape()
    {
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var lookup = typeof(FrameworkElement).GetMethod("GetTemplateChild", declared);
        var callback = typeof(FrameworkElement).GetMethod(nameof(FrameworkElement.OnApplyTemplate), declared);
        var duplicate = typeof(Control).GetMethod("GetTemplateChild", declared);
        await Assert.That(lookup).IsNotNull();
        await Assert.That(lookup!.IsFamilyOrAssembly && !lookup.IsVirtual && !lookup.IsStatic).IsTrue();
        await Assert.That(lookup.ReturnType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(lookup.GetParameters().Length).IsEqualTo(1);
        await Assert.That(lookup.GetParameters()[0].Name).IsEqualTo("childName");
        await Assert.That(lookup.GetParameters()[0].ParameterType).IsEqualTo(typeof(string));
        await Assert.That(callback).IsNotNull();
        await Assert.That(callback!.IsPublic && callback.IsVirtual && !callback.IsFinal && !callback.IsStatic).IsTrue();
        await Assert.That(callback.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(callback.GetParameters().Length).IsEqualTo(0);
        await Assert.That(duplicate).IsNull();
    }

    /// <summary>A real override sees the committed root, namescope and trigger value before the caller returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActualTemplateCompletionExposesNamesAndTriggersOnce()
    {
        const double appliedOpacity = 0.5;
        var part = new TextBlock { Name = PartName };
        var root = new Border { Child = part };
        var namedObject = new DependencyObject();
        NameScope.SetNameScope(root, new NameScope());
        root.RegisterName(PartName, part);
        root.RegisterName(ResourceName, namedObject);
        root.RegisterName(UntypedName, new());
        var template = new ControlTemplate { Factory = _ => root };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, appliedOpacity));
        template.Triggers.Add(trigger);
        var control = new TemplateProbe { Template = template };
        NameScope.SetNameScope(control, new NameScope());
        control.RegisterName(PartName, new DependencyObject());
        var state = new HookObservation();
        control.Callback = owner => state.Coherent = ReferenceEquals(root.VisualParent, owner) &&
            ReferenceEquals(part.TemplatedParent, owner) && owner.VisualChildren.Count == 1 && owner.Opacity.CompareTo(appliedOpacity) == 0;
        var applied = control.ApplyTemplate();
        var repeated = control.ApplyTemplate();
        var lookedUp = control.Lookup(PartName);
        var resource = control.Lookup(ResourceName);
        var untyped = control.Lookup(UntypedName);
        var missing = control.Lookup("MissingPart");
        var empty = control.Lookup(string.Empty);
        var whitespace = control.Lookup(" ");
        var calls = control.Parts.Count;
        var callbackPart = control.Parts[0];
        await Assert.That(applied && !repeated && state.Coherent).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(callbackPart).IsSameReferenceAs(part);
        await Assert.That(lookedUp).IsSameReferenceAs(part);
        await Assert.That(resource).IsSameReferenceAs(namedObject);
        await Assert.That(untyped).IsNull();
        await Assert.That(missing).IsNull();
        await Assert.That(empty).IsNull();
        await Assert.That(whitespace).IsNull();
    }

    /// <summary>A callback can install a newer template without an old request reporting success or changing that root.</summary>
    /// <param name="throwAfterReplacement">Whether the outer callback then throws its original error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackReplacementRetainsCurrentTreeAndOriginalError(bool throwAfterReplacement)
    {
        var firstPart = new TextBlock { Name = PartName };
        var secondPart = new TextBlock { Name = PartName };
        var first = new Border { Child = firstPart };
        var second = new Border { Child = secondPart };
        var next = new ControlTemplate { Factory = _ => second };
        var expected = new InvalidOperationException("original template hook failure after replacement");
        var state = new HookObservation();
        var control = new TemplateProbe { Template = new ControlTemplate { Factory = _ => first } };
        control.Callback = owner =>
        {
            if (!ReferenceEquals(owner.Lookup(PartName), firstPart))
            {
                return;
            }

            owner.Template = next;
            state.NestedApplied = owner.ApplyTemplate();
            if (!throwAfterReplacement)
            {
                return;
            }

            throw expected;
        };
        var actual = CaptureFailure(() => state.OuterApplied = control.ApplyTemplate());
        var children = SnapshotVisuals(control.VisualChildren);
        var part = control.Lookup(PartName);
        var firstParent = first.VisualParent;
        var secondParent = second.VisualParent;
        var calls = control.Parts.Count;
        await Assert.That(state.NestedApplied && !state.OuterApplied).IsTrue();
        await Assert.That(actual).IsSameReferenceAs(throwAfterReplacement ? expected : null);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(second);
        await Assert.That(part).IsSameReferenceAs(secondPart);
        await Assert.That(firstParent).IsNull();
        await Assert.That(secondParent).IsSameReferenceAs(control);
        await Assert.That(calls).IsEqualTo(CompletedHookCalls);
    }

    /// <summary>A hook error remains the same original error while the completed root stays coherently attached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HookFailureKeepsCommittedRootAndOriginalException()
    {
        var part = new TextBlock { Name = PartName };
        var root = new Border { Child = part };
        var expected = new InvalidOperationException("original applied template hook failure");
        var control = new TemplateProbe
        {
            Template = new ControlTemplate { Factory = _ => root },
            Callback = _ => throw expected,
        };
        var actual = CaptureFailure(() => control.ApplyTemplate());
        var repeated = control.ApplyTemplate();
        var childCount = control.VisualChildren.Count;
        var parent = root.VisualParent;
        var named = control.Lookup(PartName);
        var calls = control.Parts.Count;
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(repeated).IsFalse();
        await Assert.That(childCount).IsEqualTo(1);
        await Assert.That(parent).IsSameReferenceAs(control);
        await Assert.That(named).IsSameReferenceAs(part);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>A throwing factory does not fabricate a template completion callback or retain its names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryFailureNeverReportsTemplateCompletion()
    {
        var expected = new InvalidOperationException("original factory failure before template completion");
        var control = new TemplateProbe { Template = new ControlTemplate { Factory = _ => throw expected } };
        var actual = CaptureFailure(() => control.ApplyTemplate());
        var calls = control.Parts.Count;
        var count = control.VisualChildren.Count;
        var named = control.Lookup(PartName);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(count).IsEqualTo(0);
        await Assert.That(named).IsNull();
    }

    /// <summary>Plain elements return no template object for unmatched names and reject only null input.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainElementLookupDoesNotReturnOrdinaryRegisteredNames()
    {
        var element = new PlainProbe();
        NameScope.SetNameScope(element, new NameScope());
        element.RegisterName(PartName, new DependencyObject());
        var named = element.Lookup(PartName);
        var empty = element.Lookup(string.Empty);
        var whitespace = element.Lookup(" ");
        var invalid = CaptureFailure(() => element.Lookup(null!));
        var count = element.VisualChildren.Count;
        await Assert.That(named).IsNull();
        await Assert.That(empty).IsNull();
        await Assert.That(whitespace).IsNull();
        await Assert.That(invalid).IsTypeOf<ArgumentNullException>();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Real foreign lookup and base-hook access reject before any callback or namescope work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateLookupAndHookCheckActualOwnerThread()
    {
        var control = new TemplateProbe();
        var state = new ForeignObservation();
        var thread = new Thread(() =>
        {
            state.LookupFailure = CaptureFailure(() => control.Lookup(PartName));
            state.HookFailure = CaptureFailure(control.OnApplyTemplate);
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Actual foreign template hook and lookup thread did not finish.");
        }

        var calls = control.Parts.Count;
        var children = control.VisualChildren.Count;
        await Assert.That(state.LookupFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(state.HookFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(children).IsEqualTo(0);
    }

    /// <summary>Captures the original actual callback, factory or owner-check error.</summary>
    /// <param name="action">The actual public operation.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Exposes protected lookup from a genuine derived framework element.</summary>
    private sealed class PlainProbe : FrameworkElement
    {
        /// <summary>Calls inherited lookup for an actual template name.</summary>
        /// <param name="name">The requested name.</param>
        /// <returns>The actual named dependency object or null.</returns>
        public DependencyObject? Lookup(string name) => GetTemplateChild(name);
    }

    /// <summary>Overrides the real public template completion hook on a control.</summary>
    private sealed class TemplateProbe : Control
    {
        /// <summary>Gets the actual named part observed at each completed template.</summary>
        public List<DependencyObject?> Parts { get; } = [];

        /// <summary>Gets or sets the genuine completion callback.</summary>
        public Action<TemplateProbe>? Callback { get; set; }

        /// <summary>Calls the owner-checked base hook before observing the actual current part.</summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            Parts.Add(GetTemplateChild(PartName));
            Callback?.Invoke(this);
        }

        /// <summary>Calls inherited lookup for an actual template name.</summary>
        /// <param name="name">The requested name.</param>
        /// <returns>The actual named dependency object or null.</returns>
        public DependencyObject? Lookup(string name) => GetTemplateChild(name);
    }

    /// <summary>Records actual application outcomes without replacing production behavior.</summary>
    private sealed class HookObservation
    {
        /// <summary>Gets or sets the actual root and trigger coherence observed in the hook.</summary>
        public bool Coherent { get; set; }

        /// <summary>Gets or sets the result of the genuine nested application.</summary>
        public bool NestedApplied { get; set; }

        /// <summary>Gets or sets the result of the genuine outer application.</summary>
        public bool OuterApplied { get; set; }
    }

    /// <summary>Transfers only genuine foreign-thread failures after the bounded join.</summary>
    private sealed class ForeignObservation
    {
        /// <summary>Gets or sets the actual lookup failure.</summary>
        public Exception? LookupFailure { get; set; }

        /// <summary>Gets or sets the actual base-hook owner failure.</summary>
        public Exception? HookFailure { get; set; }
    }
}
