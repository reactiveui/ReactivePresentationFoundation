// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Exercises compiled bindings through ordinary dependency-property attachment and lifetime.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks inherited source replacement detaches old roots and nested chains.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContextAndIntermediateReplacementDetachOldChains()
    {
        var child = new Model { Text = InitialText };
        var root = new Model { Child = child };
        var target = new TextBlock { DataContext = root };
        using var expression = target.SetBinding(TextBlock.TextProperty, CreateNestedDefinition());
        var initial = target.Text;
        var firstCount = child.ListenerCount;
        root.Child = new() { Text = ChangedText };
        var changed = target.Text;
        var retiredCount = child.ListenerCount;
        target.DataContext = new Model { Child = new() { Text = ReplacementText } };
        var replaced = target.Text;
        var rootCount = root.ListenerCount;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(firstCount).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(retiredCount).IsEqualTo(0);
        await Assert.That(replaced).IsEqualTo(ReplacementText);
        await Assert.That(rootCount).IsEqualTo(0);
    }

    /// <summary>Checks null leaves and unavailable intermediates apply separate policies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullAndUnavailableUseDifferentTargetPolicies()
    {
        var root = new Model();
        var target = new TextBlock { DataContext = root };
        var definition = CreateNestedDefinition();
        definition.FallbackValue = FallbackText;
        definition.TargetNullValue = NullText;
        definition.StringFormat = "<{0}>";
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var missing = target.Text;
        root.Child = new();
        var nullLeaf = target.Text;
        await Assert.That(missing).IsEqualTo(FallbackText);
        await Assert.That(nullLeaf).IsEqualTo(NullText);
    }

    /// <summary>Checks TextBox metadata chooses TwoWay with LostFocus by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultTextBoxModeCommitsOnLostFocus()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBox { DataContext = source };
        using var expression = target.SetBinding(TextBox.TextProperty, CreateDefinition());
        target.Text = ChangedText;
        var pending = source.Text;
        var dirty = expression.IsDirty;
        target.RaiseEvent(new(UIElement.LostFocusEvent));
        var committed = source.Text;
        var clean = !expression.IsDirty;
        await Assert.That(pending).IsEqualTo(InitialText);
        await Assert.That(dirty).IsTrue();
        await Assert.That(committed).IsEqualTo(ChangedText);
        await Assert.That(clean).IsTrue();
    }

    /// <summary>Checks an explicit update trigger retains the binding while target edits wait.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTriggerWaitsForUpdateSource()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBox { DataContext = source };
        var definition = CreateDefinition();
        definition.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        target.Text = ChangedText;
        target.RaiseEvent(new(UIElement.LostFocusEvent));
        var pending = source.Text;
        expression.UpdateSource();
        var installed = ReferenceEquals(expression, BindingOperations.GetBindingExpressionBase(target, TextBox.TextProperty));
        await Assert.That(pending).IsEqualTo(InitialText);
        await Assert.That(source.Text).IsEqualTo(ChangedText);
        await Assert.That(installed).IsTrue();
    }

    /// <summary>Checks scalar conversion supports numeric source editing and explicit cultures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumericSourceConvertsInBothDirections()
    {
        var source = new Model { Number = InitialNumber };
        var target = new TextBox { DataContext = source };
        var definition = CompiledBinding.Create<Model, decimal>(
            static root => new(root.Number),
            static (root, value) =>
            {
                root.Number = value;
                return true;
            },
            static (root, observer) => observer.Observe(root, nameof(Model.Number)));
        definition.ConverterCulture = CultureInfo.GetCultureInfo("fr-FR");
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        var initial = target.Text;
        target.Text = "23,5";
        target.RaiseEvent(new(UIElement.LostFocusEvent));
        var number = source.Number;
        await Assert.That(initial).IsEqualTo("12,5");
        await Assert.That(number).IsEqualTo(ChangedNumber);
    }

    /// <summary>Checks one-time sources install no listeners and refresh for each new root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneTimeHasNoListenersAndRefreshesOnRootReplacement()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { DataContext = source };
        var definition = CreateDefinition();
        definition.Mode = BindingMode.OneTime;
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        source.Text = ChangedText;
        var retained = target.Text;
        var listeners = source.ListenerCount;
        target.DataContext = new Model { Text = ReplacementText };
        var replaced = target.Text;
        await Assert.That(retained).IsEqualTo(InitialText);
        await Assert.That(listeners).IsEqualTo(0);
        await Assert.That(replaced).IsEqualTo(ReplacementText);
    }

    /// <summary>Checks unloading detaches and loading observes the latest context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnloadReloadOwnsExactlyOneSourceSubscription()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { DataContext = source };
        using var expression = target.SetBinding(TextBlock.TextProperty, CreateDefinition());
        var attached = source.ListenerCount;
        target.RaiseEvent(new(FrameworkElement.UnloadedEvent));
        var unloaded = source.ListenerCount;
        source.Text = ChangedText;
        var retained = target.Text;
        target.RaiseEvent(new(FrameworkElement.LoadedEvent));
        target.RaiseEvent(new(FrameworkElement.LoadedEvent));
        var reloaded = source.ListenerCount;
        var refreshed = target.Text;
        expression.Dispose();
        var disposed = source.ListenerCount;
        await Assert.That(attached).IsEqualTo(1);
        await Assert.That(unloaded).IsEqualTo(0);
        await Assert.That(retained).IsEqualTo(InitialText);
        await Assert.That(reloaded).IsEqualTo(1);
        await Assert.That(refreshed).IsEqualTo(ChangedText);
        await Assert.That(disposed).IsEqualTo(0);
    }

    /// <summary>Checks reusable definitions create independent expression source lifetimes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReusedDefinitionDoesNotShareObservers()
    {
        var source = new Model { Text = InitialText };
        var first = new TextBlock { DataContext = source };
        var second = new TextBlock { DataContext = source };
        var definition = CreateDefinition();
        using var firstExpression = first.SetBinding(TextBlock.TextProperty, definition);
        using var secondExpression = second.SetBinding(TextBlock.TextProperty, definition);
        var twoListeners = source.ListenerCount;
        first.Text = ReplacementText;
        var oneListener = source.ListenerCount;
        source.Text = ChangedText;
        var firstValue = first.Text;
        var secondValue = second.Text;
        BindingOperations.ClearBinding(second, TextBlock.TextProperty);
        var noListeners = source.ListenerCount;
        await Assert.That(twoListeners).IsEqualTo(TwoListeners);
        await Assert.That(oneListener).IsEqualTo(1);
        await Assert.That(firstValue).IsEqualTo(ReplacementText);
        await Assert.That(secondValue).IsEqualTo(ChangedText);
        await Assert.That(noListeners).IsEqualTo(0);
    }

    /// <summary>Checks read-only routes fail admission before retiring an installed binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadOnlyDefaultRejectsTextBoxAndAcceptsTextBlock()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBox { DataContext = source };
        using var existing = target.SetBinding(TextBox.TextProperty, CreateDefinition());
        var readOnly = CompiledBinding.Create<Model, string?>(static root => new(root.Text), null, null);
        Exception? error = null;
        try
        {
            _ = target.SetBinding(TextBox.TextProperty, readOnly);
        }
        catch (InvalidOperationException exception)
        {
            error = exception;
        }

        var preserved = ReferenceEquals(BindingOperations.GetBindingExpressionBase(target, TextBox.TextProperty), existing);
        var text = new TextBlock { DataContext = source };
        using var accepted = text.SetBinding(TextBlock.TextProperty, readOnly);
        var value = text.Text;
        await Assert.That(error).IsNotNull();
        await Assert.That(preserved).IsTrue();
        await Assert.That(value).IsEqualTo(InitialText);
    }

    /// <summary>Checks typed dependency-property subscriptions use the ordinary source stream.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DependencyObjectSourcesUseTypedObservableSubscriptions()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBlock { DataContext = source };
        var definition = CompiledBinding.Create<TextBlock, string>(
            static root => new(root.Text),
            null,
            static (root, observer) => observer.Observe(root.ObserveChanges(TextBlock.TextProperty)));
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        source.Text = ChangedText;
        var value = target.Text;
        await Assert.That(value).IsEqualTo(ChangedText);
    }
}
