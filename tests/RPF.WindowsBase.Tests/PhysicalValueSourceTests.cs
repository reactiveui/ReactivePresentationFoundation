// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native physical text modifiers independently of their preserved base producers.</summary>
public sealed class PhysicalValueSourceTests
{
    /// <summary>The ordinary text base.</summary>
    private const string Initial = "abcd";

    /// <summary>The explicit replacement base.</summary>
    private const string Replacement = "replacement";

    /// <summary>The accepted physical projection.</summary>
    private const string Physical = "physical";

    /// <summary>The actual base producers used by the native oracle.</summary>
    public enum SourceKind
    {
        /// <summary>An untouched metadata default.</summary>
        Default,

        /// <summary>A direct text assignment.</summary>
        Local,

        /// <summary>An accepted local binding.</summary>
        Binding,

        /// <summary>An ordinary application style.</summary>
        Style,
    }

    /// <summary>Physical text edits preserve their base source while adding actual current/coercion modifiers.</summary>
    /// <param name="kind">The original producer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SourceKind.Default)]
    [Arguments(SourceKind.Local)]
    [Arguments(SourceKind.Binding)]
    [Arguments(SourceKind.Style)]
    public async Task RunPhysicalEditsRetainNativeBaseSource(SourceKind kind)
    {
        var run = CreateRun(kind);
        var document = new FlowDocument(new Paragraph(run));
        var source = kind switch
        {
            SourceKind.Default => BaseValueSourceInternal.Default,
            SourceKind.Style => BaseValueSourceInternal.Style,
            _ => BaseValueSourceInternal.Local,
        };
        var expression = kind == SourceKind.Binding;
        await AssertSource(run, source, expression, kind == SourceKind.Local);
        run.ContentEnd.InsertTextInRun("!");
        await AssertSource(run, source, expression, true);
        await AssertSource(run, source, expression, true);
        _ = run.Text;
        await AssertSource(run, source, expression, true);
        run.Text = Replacement;
        await AssertSource(run, BaseValueSourceInternal.Local, false, true);
        run.ClearValue(Run.TextProperty);
        await AssertSource(run, kind == SourceKind.Style ? BaseValueSourceInternal.Style : BaseValueSourceInternal.Default, false, false);
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Repeated inspection of a fresh accepted deferred modifier never resolves its provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptedDeferredInspectionNeverEvaluatesProjection()
    {
        var owner = new Owner();
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.ValueProperty, () =>
        {
            calls++;
            return Physical;
        });
        var source = owner.ReadValueSource(Owner.ValueProperty, out var flags);
        var repeated = owner.ReadValueSource(Owner.ValueProperty, out var repeatedFlags);
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(flags).IsEqualTo((false, false, true, true));
        await Assert.That(repeated).IsEqualTo(source);
        await Assert.That(repeatedFlags).IsEqualTo(flags);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Physical);
        await Assert.That(owner.ReadValueSource(Owner.ValueProperty, out var cachedFlags)).IsEqualTo(source);
        await Assert.That(cachedFlags).IsEqualTo(flags);
    }

    /// <summary>Constructs the real native-oracle producer through public APIs.</summary>
    /// <param name="kind">The desired producer.</param>
    /// <returns>The text owner.</returns>
    private static Run CreateRun(SourceKind kind)
    {
        var run = new Run();
        if (kind == SourceKind.Local)
        {
            run.Text = Initial;
        }
        else if (kind == SourceKind.Binding)
        {
            _ = BindingOperations.SetBinding(run, Run.TextProperty, new Binding(nameof(Source.Text)) { Source = new Source(), Mode = BindingMode.OneWay });
        }
        else if (kind == SourceKind.Style)
        {
            var style = new Style(typeof(Run));
            style.Setters.Add(new Setter(Run.TextProperty, Initial));
            run.Style = style;
        }

        return run;
    }

    /// <summary>Reads only passive source/modifier scalars.</summary>
    /// <param name="run">The text owner.</param>
    /// <param name="source">The native selected base producer.</param>
    /// <param name="expression">The native expression flag.</param>
    /// <param name="current">The native current/coerced flags.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSource(Run run, BaseValueSourceInternal source, bool expression, bool current)
    {
        await Assert.That(run.ReadValueSource(Run.TextProperty, out var flags)).IsEqualTo(source);
        await Assert.That(flags).IsEqualTo((expression, false, current, current));
    }

    /// <summary>Exposes a real accepted deferred default without raw local storage.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The independently registered deferred identity.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(Owner), new(string.Empty));
    }

    /// <summary>The binding's normal property producer.</summary>
    private sealed class Source
    {
        /// <summary>Gets the binding input.</summary>
        public string Text => Initial;
    }
}
