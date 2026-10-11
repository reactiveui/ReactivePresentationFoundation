// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks native content style publication and callback ordering.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class FrameworkContentElementStyleChangedParityTests
{
    /// <summary>The number of native style-change parameters.</summary>
    private const int StyleChangeParameterCount = 2;

    /// <summary>The hook has the native protected-internal virtual signature.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookHasNativeSignature()
    {
        var method = typeof(FrameworkContentElement).GetMethod("OnStyleChanged", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(method.IsFamilyOrAssembly).IsTrue();
        await Assert.That(method.IsVirtual).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        var parameters = method.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(StyleChangeParameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(Style));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(Style));
    }

    /// <summary>A metadata default publishes its setters and virtual hook before the derived constructor body.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataDefaultPublishesInsideBaseConstructor()
    {
        MetadataStyleObserver.ConstructionTrace.Clear();
        var element = new MetadataStyleObserver();
        await Assert.That(element.Style).IsSameReferenceAs(MetadataStyleObserver.DefaultStyle);
        await Assert.That(string.Join("|", MetadataStyleObserver.ConstructionTrace)).IsEqualTo("field|tag:>default|hook:ready:default|constructor");
    }

    /// <summary>Local changes install setter values inside the property change before invoking the hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalChangesExposeOldBeforeBaseAndNewInsideHook()
    {
        var element = new StyleObserver();
        var first = CreateStyle("a");
        var second = CreateStyle("b");
        element.Style = first;
        element.Style = first;
        element.Style = second;
        element.Style = null;
        element.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|hook::a:a|after:a|before:a|hook:a:b:b|after:b|before:b|hook:b::|after:");
    }

    /// <summary>Resource selection changes and local override transitions publish real effective styles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitStylesAndLocalOverridePublishTransitions()
    {
        var element = new StyleObserver();
        var first = CreateStyle("a");
        var second = CreateStyle("b");
        element.Resources[typeof(StyleObserver)] = first;
        _ = element.Style;
        element.Resources[typeof(StyleObserver)] = second;
        _ = element.Style;
        element.Style = null;
        element.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|hook::a:a|after:a|before:a|hook:a:b:b|after:b|before:b|hook:b::|after:|before:|hook::b:b|after:b");
    }

    /// <summary>Hook-triggered style edits publish nested callbacks synchronously and win.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookReentryPublishesNestedStyleSynchronously()
    {
        var element = new StyleObserver();
        var first = CreateStyle("a");
        var second = CreateStyle("b");
        element.Replacement = second;
        element.Style = first;
        await Assert.That(element.Style).IsSameReferenceAs(second);
        await Assert.That(element.Tag).IsEqualTo("b");
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|hook::a:a|before:a|hook:a:b:b|after:b|nested:b|after:b");
    }

    /// <summary>Setter callbacks can replace the selection without discarding the outer notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetterReentryKeepsOuterHookAndNewerSelection()
    {
        var element = new StyleObserver();
        var first = CreateStyle("a");
        var second = CreateStyle("b");
        _ = element.Tag;
        element.ReplaceOnTag = second;
        element.Style = first;
        await Assert.That(element.Style).IsSameReferenceAs(second);
        await Assert.That(element.Tag).IsEqualTo("b");
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|before:a|hook:a:b:b|after:b|tag-reentered|hook::a:b|after:b");
    }

    /// <summary>A derived pre-base callback can assign a nested style before the original style completes.</summary>
    /// <param name="useCurrentValue">Whether the nested assignment uses the current-value API.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentryBeforeBaseReturnsToOuterStyle(bool useCurrentValue)
    {
        var element = new StyleObserver { UseCurrentBeforeBase = useCurrentValue };
        var first = CreateStyle("a");
        var second = CreateStyle("b");
        element.ReplaceBeforeBase = second;
        element.Style = first;
        await Assert.That(element.Style).IsSameReferenceAs(first);
        await Assert.That(element.GetValue(FrameworkContentElement.StyleProperty)).IsSameReferenceAs(second);
        await Assert.That(element.ReadLocalValue(FrameworkContentElement.StyleProperty)).IsSameReferenceAs(second);
        await Assert.That(element.Tag).IsEqualTo("a");
        await Assert.That(element.StyleSnapshots[0].Style).IsNull();
        await Assert.That(element.StyleSnapshots[0].Effective).IsSameReferenceAs(first);
        await Assert.That(element.StyleSnapshots[1].Style).IsNull();
        await Assert.That(element.StyleSnapshots[1].Effective).IsSameReferenceAs(second);
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|before:|hook:a:b:b|after:b|before-base-reentered|hook::a:a|after:a");
        element.Style = second;
        await Assert.That(element.Style).IsSameReferenceAs(first);
        await Assert.That(element.Tag).IsEqualTo("a");
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|before:|hook:a:b:b|after:b|before-base-reentered|hook::a:a|after:a");
    }

    /// <summary>The native CLR cache remains readable from another thread independently of dependency storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublishedStyleCacheCanBeReadFromAnotherThread()
    {
        var element = new StyleObserver();
        var first = CreateStyle("a");
        element.ReplaceBeforeBase = CreateStyle("b");
        element.Style = first;
        Style? observed = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                observed = element.Style;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        worker.Start();
        worker.Join();
        await Assert.That(failure).IsNull();
        await Assert.That(observed).IsSameReferenceAs(first);
    }

    /// <summary>Hook failures keep the committed style and are not retried on equal assignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookFailureRetainsCommittedStyleWithoutReplay()
    {
        var element = new StyleObserver { FailHook = true };
        var style = CreateStyle("a");
        await Assert.That(() => element.Style = style).Throws<FormatException>();
        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.Tag).IsEqualTo("a");
        element.FailHook = false;
        element.Style = style;
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:|hook::a:a");
    }

    /// <summary>A failed setter callback stops the style hook while preserving the accepted style and value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetterFailureStopsHookAndKeepsCommittedValues()
    {
        var element = new StyleObserver { FailTag = true };
        var style = CreateStyle("a");
        _ = element.Tag;
        await Assert.That(() => element.Style = style).Throws<FormatException>();
        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.Tag).IsEqualTo("a");
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:");
    }

    /// <summary>A failed setter invalidation does not resume the remaining setters on subsequent reads or equal assignment.</summary>
    /// <param name="operation">The operation performed after the failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("style-read")]
    [Arguments("same-set")]
    [Arguments("first-read")]
    [Arguments("second-read")]
    public async Task SetterFailureDoesNotResumeRemainingSetters(string operation)
    {
        var element = new StyleObserver { FailTag = true };
        var style = CreateStyle("a");
        style.Setters.Add(new Setter(StyleObserver.AdditionalProperty, "new"));
        _ = element.Tag;
        _ = element.GetValue(StyleObserver.AdditionalProperty);
        await Assert.That(() => element.Style = style).Throws<FormatException>();
        if (operation == "style-read")
        {
            _ = element.Style;
        }
        else if (operation == "same-set")
        {
            element.Style = style;
        }
        else if (operation == "first-read")
        {
            _ = element.Tag;
        }
        else
        {
            _ = element.GetValue(StyleObserver.AdditionalProperty);
        }

        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.Tag).IsEqualTo("a");
        await Assert.That(element.GetValue(StyleObserver.AdditionalProperty)).IsEqualTo("old");
        await Assert.That(string.Join("|", element.Trace)).IsEqualTo("before:");
    }

    /// <summary>Creates a distinguishable style setter layer.</summary>
    /// <param name="value">The value visible through the setter.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(string value)
    {
        var style = new Style(typeof(StyleObserver));
        style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, value));
        return style;
    }

    /// <summary>Observes native metadata style publication during construction.</summary>
    private sealed class MetadataStyleObserver : FrameworkContentElement
    {
        /// <summary>The style shared by this runtime type's metadata.</summary>
        public static readonly Style DefaultStyle = CreateDefaultStyle();

        /// <summary>Records field initialization before the framework constructor executes.</summary>
        private readonly string _constructionState = RecordFieldInitialization();

        /// <summary>Initializes static members of the <see cref="MetadataStyleObserver"/> class.</summary>
        static MetadataStyleObserver() => StyleProperty.OverrideMetadata(typeof(MetadataStyleObserver), new FrameworkPropertyMetadata(DefaultStyle));

        /// <summary>Initializes a new instance of the <see cref="MetadataStyleObserver"/> class.</summary>
        public MetadataStyleObserver() => ConstructionTrace.Add("constructor");

        /// <summary>Gets the constructor publication order.</summary>
        public static List<string> ConstructionTrace { get; } = [];

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (e.Property == TagProperty)
            {
                ConstructionTrace.Add($"tag:{e.OldValue}>{e.NewValue}");
            }

            base.OnPropertyChanged(e);
        }

        /// <inheritdoc/>
        protected override void OnStyleChanged(Style oldStyle, Style newStyle)
        {
            ConstructionTrace.Add($"hook:{_constructionState}:{Tag}");
            base.OnStyleChanged(oldStyle, newStyle);
        }

        /// <summary>Creates the shared metadata default.</summary>
        /// <returns>The sealed style.</returns>
        private static Style CreateDefaultStyle()
        {
            var style = new Style(typeof(MetadataStyleObserver));
            style.Setters.Add(new Setter(TagProperty, "default"));
            style.Seal();
            return style;
        }

        /// <summary>Records the derived field initialization before entering the base constructor.</summary>
        /// <returns>The initialized field value.</returns>
        private static string RecordFieldInitialization()
        {
            ConstructionTrace.Add("field");
            return "ready";
        }
    }

    /// <summary>Observes property and style notification ordering.</summary>
    private sealed class StyleObserver : FrameworkContentElement
    {
        /// <summary>Identifies a setter invalidated after Tag in the native dependency property order.</summary>
        public static readonly DependencyProperty AdditionalProperty = DependencyProperty.Register(
            "Additional",
            typeof(string),
            typeof(StyleObserver),
            new FrameworkPropertyMetadata("old"));

        /// <summary>Gets the ordered callback trace.</summary>
        public List<string> Trace { get; } = [];

        /// <summary>Gets the cache and effective identities observed before each base callback.</summary>
        public List<(Style? Style, Style? Effective)> StyleSnapshots { get; } = [];

        /// <summary>Gets or sets a style to install inside the hook.</summary>
        public Style? Replacement { get; set; }

        /// <summary>Gets or sets a style to install inside a setter notification.</summary>
        public Style? ReplaceOnTag { get; set; }

        /// <summary>Gets or sets a style to install before the base property callback.</summary>
        public Style? ReplaceBeforeBase { get; set; }

        /// <summary>Gets or sets whether a pre-base replacement uses the current-value API.</summary>
        public bool UseCurrentBeforeBase { get; set; }

        /// <summary>Gets or sets whether the hook throws.</summary>
        public bool FailHook { get; set; }

        /// <summary>Gets or sets whether the setter notification throws once.</summary>
        public bool FailTag { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (e.Property == StyleProperty)
            {
                StyleSnapshots.Add((Style, GetValue(StyleProperty) as Style));
                Trace.Add($"before:{Tag}");
                ReplaceStyleBeforeBase();
            }

            if (e.Property == TagProperty && ReplaceOnTag is { } next)
            {
                ReplaceOnTag = null;
                Style = next;
                Trace.Add("tag-reentered");
            }

            if (e.Property == TagProperty && FailTag)
            {
                FailTag = false;
                throw new FormatException();
            }

            base.OnPropertyChanged(e);
            if (e.Property != StyleProperty)
            {
                return;
            }

            Trace.Add($"after:{Tag}");
        }

        /// <inheritdoc/>
        protected override void OnStyleChanged(Style oldStyle, Style newStyle)
        {
            Trace.Add($"hook:{GetStyleTag(oldStyle)}:{GetStyleTag(newStyle)}:{Tag}");
            if (Replacement is { } next)
            {
                Replacement = null;
                Style = next;
                Trace.Add($"nested:{Tag}");
            }

            if (FailHook)
            {
                throw new FormatException();
            }

            base.OnStyleChanged(oldStyle, newStyle);
        }

        /// <summary>Gets the test setter from an optional style.</summary>
        /// <param name="style">The style.</param>
        /// <returns>The setter text.</returns>
        private static object? GetStyleTag(Style? style) => style is null ? null : ((Setter)style.Setters[0]).Value;

        /// <summary>Runs a pending nested style assignment before the base callback.</summary>
        private void ReplaceStyleBeforeBase()
        {
            if (ReplaceBeforeBase is not { } replacement)
            {
                return;
            }

            ReplaceBeforeBase = null;
            if (UseCurrentBeforeBase)
            {
                SetCurrentValue(StyleProperty, replacement);
            }
            else
            {
                Style = replacement;
            }

            Trace.Add("before-base-reentered");
        }
    }
}
