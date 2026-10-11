// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Checks nonvisual compiled bindings share the established transfer policies.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks explicit target refresh reads a generated route without notification subscriptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualManualTargetRefreshUsesTypedRoute()
    {
        var source = new Model { Text = InitialText };
        var target = new Run();
        var definition = CompiledBinding.Create<Model, string?>(static root => new(root.Text), null, null);
        definition.Source = source;
        definition.Mode = BindingMode.OneWay;
        using var expression = BindingOperations.SetBinding(target, Run.TextProperty, definition);
        source.Text = ChangedText;
        var retained = target.Text;
        expression.UpdateTarget();
        var refreshed = target.Text;
        await Assert.That(retained).IsEqualTo(InitialText);
        await Assert.That(refreshed).IsEqualTo(ChangedText);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks the native Run text default requires a writable compiled source before replacing an existing expression.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunDefaultModeRejectsReadOnlyTypedRouteBeforeReplacement()
    {
        var source = new Model { Text = InitialText };
        var target = new Run { DataContext = source };
        using var original = BindingOperations.SetBinding(target, Run.TextProperty, CreateDefinition());
        var reads = 0;
        var readOnly = CompiledBinding.Create<Model, string?>(
            root =>
            {
                reads++;
                return new(root.Text);
            },
            null,
            null);
        Exception? failure = null;
        try
        {
            _ = BindingOperations.SetBinding(target, Run.TextProperty, readOnly);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        var raw = target.ReadLocalValue(Run.TextProperty);
        var retained = BindingOperations.GetBindingExpressionBase(target, Run.TextProperty);
        source.Text = ChangedText;
        var forwarded = target.Text;
        var listeners = source.ListenerCount;
        var twoWayDefault = ((FrameworkPropertyMetadata)Run.TextProperty.GetMetadata(typeof(Run))).BindsTwoWayByDefault;
        await Assert.That(twoWayDefault).IsTrue();
        await Assert.That(readOnly.Mode).IsEqualTo(BindingMode.Default);
        await Assert.That(failure).IsNotNull();
        await Assert.That(raw).IsSameReferenceAs(original);
        await Assert.That(retained).IsSameReferenceAs(original);
        await Assert.That(reads).IsEqualTo(0);
        await Assert.That(forwarded).IsEqualTo(ChangedText);
        await Assert.That(listeners).IsEqualTo(1);
    }

    /// <summary>Checks a writable compiled route follows the native Run default mode and immediate source-update timing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunDefaultModeWritesTypedSourceOnCurrentAssignment()
    {
        var source = new Model { Text = InitialText };
        var target = new Run { DataContext = source };
        var definition = CreateDefinition();
        using var expression = BindingOperations.SetBinding(target, Run.TextProperty, definition);
        target.SetCurrentValue(Run.TextProperty, ChangedText);
        var written = source.Text;
        var raw = target.ReadLocalValue(Run.TextProperty);
        var dirty = expression.IsDirty;
        await Assert.That(definition.Mode).IsEqualTo(BindingMode.Default);
        await Assert.That(definition.UpdateSourceTrigger).IsEqualTo(UpdateSourceTrigger.Default);
        await Assert.That(written).IsEqualTo(ChangedText);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(dirty).IsFalse();
    }

    /// <summary>Checks one-time content bindings refresh on a new root without observing the old root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualOneTimeRefreshesOnlyWhenContextChanges()
    {
        var source = new Model { Text = InitialText };
        var target = new Run { DataContext = source };
        var definition = CreateDefinition();
        definition.Mode = BindingMode.OneTime;
        using var expression = BindingOperations.SetBinding(target, Run.TextProperty, definition);
        source.Text = ChangedText;
        var retained = target.Text;
        var listeners = source.ListenerCount;
        target.DataContext = new Model { Text = ReplacementText };
        var replaced = target.Text;
        await Assert.That(retained).IsEqualTo(InitialText);
        await Assert.That(listeners).IsEqualTo(0);
        await Assert.That(replaced).IsEqualTo(ReplacementText);
    }

    /// <summary>Checks missing routes, null leaves and converters preserve separate fallback policies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualNullFallbackAndConverterPoliciesRemainDistinct()
    {
        var source = new Model();
        var target = new Run { DataContext = source };
        var definition = CreateNestedDefinition();
        definition.FallbackValue = FallbackText;
        definition.TargetNullValue = NullText;
        definition.StringFormat = "<{0}>";
        using var expression = BindingOperations.SetBinding(target, Run.TextProperty, definition);
        var missing = target.Text;
        source.Child = new();
        var nullLeaf = target.Text;
        var converter = new PolicyConverter { Forward = Binding.DoNothing };
        definition.Converter = converter;
        source.Child.Text = ChangedText;
        var declined = target.Text;
        converter.Forward = DependencyProperty.UnsetValue;
        source.Child.Text = ReplacementText;
        var fallback = target.Text;
        await Assert.That(missing).IsEqualTo(FallbackText);
        await Assert.That(nullLeaf).IsEqualTo(NullText);
        await Assert.That(declined).IsEqualTo(NullText);
        await Assert.That(fallback).IsEqualTo(FallbackText);
    }

    /// <summary>Checks nonvisual expression disposal idempotently retires both nested source subscriptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualNestedReplacementAndDisposalDetachCompleteChain()
    {
        var firstChild = new Model { Text = InitialText };
        var secondChild = new Model { Text = ChangedText };
        var source = new Model { Child = firstChild };
        var target = new Run { DataContext = source };
        using var expression = BindingOperations.SetBinding(target, Run.TextProperty, CreateNestedDefinition());
        var attachedRoot = source.ListenerCount;
        var attachedChild = firstChild.ListenerCount;
        source.Child = secondChild;
        var value = target.Text;
        var retiredChild = firstChild.ListenerCount;
        var currentChild = secondChild.ListenerCount;
        expression.Dispose();
        expression.Dispose();
        await Assert.That(attachedRoot).IsEqualTo(1);
        await Assert.That(attachedChild).IsEqualTo(1);
        await Assert.That(value).IsEqualTo(ChangedText);
        await Assert.That(retiredChild).IsEqualTo(0);
        await Assert.That(currentChild).IsEqualTo(1);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
        await Assert.That(secondChild.ListenerCount).IsEqualTo(0);
    }
}
