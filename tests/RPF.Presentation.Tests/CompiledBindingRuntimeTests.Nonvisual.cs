// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Checks nonvisual expression ownership, context and source-writing policies.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks logical inheritance, local context precedence and exact old-root cleanup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunTracksInheritedAndLocalDataContext()
    {
        var first = new Model { Text = InitialText };
        var second = new Model { Text = ChangedText };
        var local = new Model { Text = ReplacementText };
        var parent = new Paragraph { DataContext = first };
        var run = new Run();
        parent.Inlines.Add(run);
        using var expression = BindingOperations.SetBinding(run, Run.TextProperty, CreateDefinition());
        var initial = run.Text;
        parent.DataContext = second;
        var inherited = run.Text;
        var firstDetached = first.ListenerCount;
        run.DataContext = local;
        var own = run.Text;
        var secondDetached = second.ListenerCount;
        run.ClearValue(FrameworkContentElement.DataContextProperty);
        var restored = run.Text;
        var localDetached = local.ListenerCount;
        BindingOperations.ClearBinding(run, Run.TextProperty);
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(inherited).IsEqualTo(ChangedText);
        await Assert.That(own).IsEqualTo(ReplacementText);
        await Assert.That(restored).IsEqualTo(ChangedText);
        await Assert.That(firstDetached).IsEqualTo(0);
        await Assert.That(secondDetached).IsEqualTo(0);
        await Assert.That(localDetached).IsEqualTo(0);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks explicit null never adopts the content target's context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualExplicitNullSourceUsesFallback()
    {
        var source = new Model { Text = InitialText };
        var run = new Run { DataContext = source };
        var definition = CreateDefinition();
        definition.Source = null;
        definition.FallbackValue = FallbackText;
        using var expression = BindingOperations.SetBinding(run, Run.TextProperty, definition);
        source.Text = ChangedText;
        var value = run.Text;
        await Assert.That(value).IsEqualTo(FallbackText);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks metadata mode and update trigger apply to plain dependency objects.</summary>
    /// <param name="explicitTrigger">Whether edits require a manual source update.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonvisualMetadataDefaultsPreserveTwoWay(bool explicitTrigger)
    {
        var source = new Model { Text = InitialText };
        var target = new NonvisualOwner();
        var definition = CreateDefinition();
        definition.Source = source;
        var property = explicitTrigger ? NonvisualOwner.DeferredProperty : NonvisualOwner.ValueProperty;
        using var expression = BindingOperations.SetBinding(target, property, definition);
        target.SetCurrentValue(property, ChangedText);
        var pending = source.Text;
        var dirty = expression.IsDirty;
        expression.UpdateSource();
        var installed = target.ReadLocalValue(property);
        await Assert.That(pending).IsEqualTo(explicitTrigger ? InitialText : ChangedText);
        await Assert.That(dirty).IsEqualTo(explicitTrigger);
        await Assert.That(source.Text).IsEqualTo(ChangedText);
        await Assert.That(installed).IsSameReferenceAs(expression);
    }

    /// <summary>Checks reverse transfers observe the coerced accepted target value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualTwoWayWritesAcceptedCoercedValue()
    {
        var source = new Model { Text = InitialText };
        var target = new NonvisualOwner();
        var definition = CreateDefinition();
        definition.Source = source;
        using var expression = BindingOperations.SetBinding(target, NonvisualOwner.CoercedProperty, definition);
        var initialSource = source.Text;
        target.SetCurrentValue(NonvisualOwner.CoercedProperty, ChangedText);
        var written = source.Text;
        var accepted = target.GetValue(NonvisualOwner.CoercedProperty);
        var retained = target.ReadLocalValue(NonvisualOwner.CoercedProperty);
        await Assert.That(initialSource).IsEqualTo(InitialText);
        await Assert.That(written).IsEqualTo("CHANGED");
        await Assert.That(accepted).IsEqualTo("CHANGED");
        await Assert.That(retained).IsSameReferenceAs(expression);
    }

    /// <summary>Checks content LostFocus commits a pending edit without replacing its expression.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunLostFocusCommitsTwoWayEdit()
    {
        var source = new Model { Text = InitialText };
        var run = new Run { DataContext = source };
        var definition = CreateDefinition();
        definition.Mode = BindingMode.TwoWay;
        definition.UpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
        using var expression = BindingOperations.SetBinding(run, Run.TextProperty, definition);
        run.SetCurrentValue(Run.TextProperty, ChangedText);
        var pending = source.Text;
        run.RaiseEvent(new(ContentElement.LostFocusEvent));
        var committed = source.Text;
        var retained = run.ReadLocalValue(Run.TextProperty);
        await Assert.That(pending).IsEqualTo(InitialText);
        await Assert.That(committed).IsEqualTo(ChangedText);
        await Assert.That(retained).IsSameReferenceAs(expression);
    }

    /// <summary>Checks OneWayToSource starts from the existing raw target value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualOneWayToSourcePreservesInitialTarget()
    {
        var source = new Model { Text = InitialText };
        var target = new NonvisualOwner();
        target.SetValue(NonvisualOwner.ValueProperty, ChangedText);
        var definition = CreateDefinition();
        definition.Source = source;
        definition.Mode = BindingMode.OneWayToSource;
        using var expression = BindingOperations.SetBinding(target, NonvisualOwner.ValueProperty, definition);
        var firstSource = source.Text;
        var firstTarget = target.GetValue(NonvisualOwner.ValueProperty);
        target.SetCurrentValue(NonvisualOwner.ValueProperty, ReplacementText);
        var edited = source.Text;
        source.Text = FallbackText;
        var finalTarget = target.GetValue(NonvisualOwner.ValueProperty);
        await Assert.That(firstSource).IsEqualTo(ChangedText);
        await Assert.That(firstTarget).IsEqualTo(ChangedText);
        await Assert.That(edited).IsEqualTo(ReplacementText);
        await Assert.That(finalTarget).IsEqualTo(ReplacementText);
    }

    /// <summary>Checks admission rejects unwritable routes before retiring an installed expression.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualReadOnlyRouteAdmissionPreservesExistingExpression()
    {
        var source = new Model { Text = InitialText };
        var target = new NonvisualOwner();
        var definition = CreateDefinition();
        definition.Source = source;
        using var existing = BindingOperations.SetBinding(target, NonvisualOwner.ValueProperty, definition);
        var readOnly = CompiledBinding.Create<Model, string?>(static root => new(root.Text), null, null);
        readOnly.Source = source;
        var rejected = false;
        try
        {
            _ = BindingOperations.SetBinding(target, NonvisualOwner.ValueProperty, readOnly);
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        var retained = target.ReadLocalValue(NonvisualOwner.ValueProperty);
        readOnly.Mode = BindingMode.OneWay;
        var run = new Run();
        using var accepted = BindingOperations.SetBinding(run, Run.TextProperty, readOnly);
        var value = run.Text;
        await Assert.That(rejected).IsTrue();
        await Assert.That(retained).IsSameReferenceAs(existing);
        await Assert.That(value).IsEqualTo(InitialText);
        await Assert.That(source.ListenerCount).IsEqualTo(1);
    }

    /// <summary>Checks invalid target properties are rejected before source observation is acquired.</summary>
    /// <param name="readOnly">Whether the target property is read-only or forbids binding through metadata.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonvisualInvalidTargetAdmissionAcquiresNoSourceListeners(bool readOnly)
    {
        var source = new Model { Text = InitialText };
        var target = new NonvisualOwner();
        var definition = CreateDefinition();
        definition.Source = source;
        var property = readOnly ? NonvisualOwner.ReadOnlyProperty : NonvisualOwner.NoBindingProperty;
        var rejected = false;
        try
        {
            _ = BindingOperations.SetBinding(target, property, definition);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        var installed = BindingOperations.IsDataBound(target, property);
        await Assert.That(rejected).IsTrue();
        await Assert.That(installed).IsFalse();
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks replacement, raw overrides and clearing retire listeners exactly once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualReplacementOverrideAndClearDetachExactly()
    {
        var first = new Model { Text = InitialText };
        var second = new Model { Text = ChangedText };
        var run = new Run();
        var definition = CreateDefinition();
        definition.Source = first;
        using var old = BindingOperations.SetBinding(run, Run.TextProperty, definition);
        var replacement = CreateDefinition();
        replacement.Source = second;
        using var current = BindingOperations.SetBinding(run, Run.TextProperty, replacement);
        var retired = first.ListenerCount;
        var active = second.ListenerCount;
        run.Text = ReplacementText;
        var overridden = second.ListenerCount;
        var unbound = BindingOperations.IsDataBound(run, Run.TextProperty);
        using var final = BindingOperations.SetBinding(run, Run.TextProperty, replacement);
        BindingOperations.ClearBinding(run, Run.TextProperty);
        final.Dispose();
        current.Dispose();
        old.Dispose();
        var cleared = run.ReadLocalValue(Run.TextProperty);
        await Assert.That(retired).IsEqualTo(0);
        await Assert.That(active).IsEqualTo(1);
        await Assert.That(overridden).IsEqualTo(0);
        await Assert.That(unbound).IsFalse();
        await Assert.That(second.ListenerCount).IsEqualTo(0);
        await Assert.That(cleared).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Provides real metadata defaults on a plain nonvisual dependency object.</summary>
    private sealed class NonvisualOwner : DependencyObject
    {
        /// <summary>Identifies a target whose accepted value is normalized by coercion.</summary>
        internal static readonly DependencyProperty CoercedProperty = DependencyProperty.Register(
            "Coerced",
            typeof(string),
            typeof(NonvisualOwner),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                null,
                static (_, value) => value is string text ? text.ToUpperInvariant() : value));

        /// <summary>Identifies an immediately writable default TwoWay target.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(string),
            typeof(NonvisualOwner),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>Identifies a default TwoWay target with deferred source updates.</summary>
        internal static readonly DependencyProperty DeferredProperty = DependencyProperty.Register(
            "Deferred",
            typeof(string),
            typeof(NonvisualOwner),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault) { DefaultUpdateSourceTrigger = UpdateSourceTrigger.Explicit });

        /// <summary>Identifies a target property whose metadata prohibits data binding.</summary>
        internal static readonly DependencyProperty NoBindingProperty = DependencyProperty.Register(
            "NoBinding",
            typeof(string),
            typeof(NonvisualOwner),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.NotDataBindable));

        /// <summary>Identifies a read-only target property.</summary>
        internal static readonly DependencyProperty ReadOnlyProperty = DependencyProperty.RegisterReadOnly(
            "ReadOnly",
            typeof(string),
            typeof(NonvisualOwner),
            new(string.Empty)).DependencyProperty;
    }
}
