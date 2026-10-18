// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the nonvisual name property across actual value, binding, and namescope routes.</summary>
public sealed class FrameworkContentElementNamePropertyTests
{
    /// <summary>The direct local name.</summary>
    private const string LocalName = "LocalName";

    /// <summary>The style's fallback name.</summary>
    private const string StyledName = "StyledName";

    /// <summary>The replacement name.</summary>
    private const string NextName = "NextName";

    /// <summary>The independently registered namescope alias.</summary>
    private const string Alias = "RegisteredAlias";

    /// <summary>The canonical identity and inherited name metadata apply to actual document elements.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task SharedIdentityAndMetadataApplyToDocumentContent()
    {
        var property = FrameworkContentElement.NameProperty;
        var run = new Run();
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Run));
        var descriptor = typeof(FrameworkContentElement).GetProperty(nameof(FrameworkContentElement.Name))!;
        var merge = descriptor.GetCustomAttribute<MergablePropertyAttribute>();
        var localization = descriptor.GetCustomAttribute<LocalizabilityAttribute>();
        var name = run.Name;
        var local = run.ReadLocalValue(property);
        await Assert.That(property).IsSameReferenceAs(FrameworkElement.NameProperty);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(property.Name).IsEqualTo(nameof(FrameworkContentElement.Name));
        await Assert.That(metadata.DefaultValue).IsEqualTo(string.Empty);
        await Assert.That(metadata.IsAnimationProhibited).IsFalse();
        await Assert.That(metadata.Inherits || metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender).IsFalse();
        await Assert.That(name).IsEqualTo(string.Empty);
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(merge?.AllowMerge).IsFalse();
        await Assert.That(localization?.Category).IsEqualTo(LocalizationCategory.NeverLocalize);
    }

    /// <summary>The wrapper, raw DP setter, and style precedence share one effective value.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task LocalClearRestoresStyledNameWithoutVisualOwnerCallbacks()
    {
        var run = new Run();
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(FrameworkContentElement.NameProperty, StyledName));
        run.Style = style;
        var styled = run.Name;
        run.Name = LocalName;
        var local = run.GetValue(FrameworkContentElement.NameProperty);
        run.SetValue(FrameworkContentElement.NameProperty, NextName);
        var next = run.Name;
        run.ClearValue(FrameworkContentElement.NameProperty);
        var restored = run.Name;
        run.Style = null;
        var cleared = run.Name;
        await Assert.That(styled).IsEqualTo(StyledName);
        await Assert.That(local).IsEqualTo(LocalName);
        await Assert.That(next).IsEqualTo(NextName);
        await Assert.That(restored).IsEqualTo(StyledName);
        await Assert.That(cleared).IsEqualTo(string.Empty);
    }

    /// <summary>Explicit nonvisual binding targets and ordinary source observers both use the real name property.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task NameParticipatesInLiveSourceAndTargetBindings()
    {
        var source = new TextBlock { Text = LocalName };
        var run = new Run();
        _ = BindingOperations.SetBinding(run, FrameworkContentElement.NameProperty, new Binding(nameof(TextBlock.Text)) { Source = source, Mode = BindingMode.OneWay });
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(FrameworkContentElement.Name)) { Source = run, Mode = BindingMode.OneWay });
        var initial = run.Name == LocalName && target.Text == LocalName;
        source.Text = NextName;
        var updated = run.Name == NextName && target.Text == NextName;
        BindingOperations.ClearBinding(run, FrameworkContentElement.NameProperty);
        var cleared = run.Name.Length == 0 && target.Text.Length == 0;
        await Assert.That(initial).IsTrue();
        await Assert.That(updated).IsTrue();
        await Assert.That(cleared).IsTrue();
    }

    /// <summary>Invalid names cannot replace an accepted name through either setter route.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task InvalidNamesLeaveTheAcceptedNameIntact()
    {
        var run = new Run { Name = LocalName };
        var nullFailure = Capture(() => run.Name = null!);
        var grammarFailure = Capture(() => run.SetValue(FrameworkContentElement.NameProperty, "9Invalid"));
        var typeFailure = Capture(() => run.SetValue(FrameworkContentElement.NameProperty, new()));
        var accepted = run.Name;
        run.Name = "_Valid9";
        var valid = run.Name;
        await Assert.That(nullFailure is ArgumentException && grammarFailure is ArgumentException && typeFailure is ArgumentException).IsTrue();
        await Assert.That(accepted).IsEqualTo(LocalName);
        await Assert.That(valid).IsEqualTo("_Valid9");
    }

    /// <summary>A value change leaves explicit aliases intact and does not invent name registrations.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task NameChangesPreserveExplicitNamescopeAliases()
    {
        var run = new Run { Name = LocalName };
        var span = new Span(run);
        NameScope.SetNameScope(span, new NameScope());
        run.RegisterName(Alias, run);
        run.Name = NextName;
        var preserved = ReferenceEquals(run.FindName(Alias), run);
        var noImplicitRegistration = run.FindName(LocalName) is null && run.FindName(NextName) is null;
        run.UnregisterName(Alias);
        var removed = run.FindName(Alias) is null;
        await Assert.That(preserved && noImplicitRegistration && removed).IsTrue();
    }

    /// <summary>Both wrapper accessors retain dependency-object dispatcher ownership.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task NameAccessorsRejectAnotherThread()
    {
        var run = new Run { Name = LocalName };
        Exception? readFailure = null;
        Exception? writeFailure = null;
        var thread = new Thread(() =>
        {
            readFailure = Capture(() => _ = run.Name);
            writeFailure = Capture(() => run.Name = NextName);
        });
        thread.Start();
        thread.Join();
        var retained = run.Name;
        await Assert.That(readFailure is InvalidOperationException && writeFailure is InvalidOperationException).IsTrue();
        await Assert.That(retained).IsEqualTo(LocalName);
    }

    /// <summary>Captures the actual rejected-operation exception.</summary>
    /// <param name="action">The attempted operation.</param>
    /// <returns>The original error, or null if accepted.</returns>
    private static Exception? Capture(Action action)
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
}
