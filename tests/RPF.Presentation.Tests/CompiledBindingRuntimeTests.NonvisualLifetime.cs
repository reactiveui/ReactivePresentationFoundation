// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Checks nonvisual inheritance mentors, copy semantics and dispatcher boundaries.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Identifies a reusable attached text target on real Freezable objects.</summary>
    private static readonly DependencyProperty FreezableTextProperty = DependencyProperty.RegisterAttached(
        "CompiledText",
        typeof(string),
        typeof(CompiledBindingRuntimeTests),
        new(string.Empty));

    /// <summary>Checks an unloaded visual mentor suspends its Freezable's source observation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FreezableVisualMentorUnloadReloadOwnsOneSubscription()
    {
        var source = new Model { Text = InitialText };
        var brush = new SolidColorBrush();
        var mentor = new Border { DataContext = source, Background = brush };
        using var expression = BindingOperations.SetBinding(brush, FreezableTextProperty, CreateDefinition());
        var attached = source.ListenerCount;
        mentor.RaiseEvent(new(FrameworkElement.UnloadedEvent));
        var unloaded = source.ListenerCount;
        source.Text = ChangedText;
        var retained = brush.GetValue(FreezableTextProperty);
        mentor.RaiseEvent(new(FrameworkElement.LoadedEvent));
        mentor.RaiseEvent(new(FrameworkElement.LoadedEvent));
        var reloaded = source.ListenerCount;
        var refreshed = brush.GetValue(FreezableTextProperty);
        expression.Dispose();
        await Assert.That(attached).IsEqualTo(1);
        await Assert.That(unloaded).IsEqualTo(0);
        await Assert.That(retained).IsEqualTo(InitialText);
        await Assert.That(reloaded).IsEqualTo(1);
        await Assert.That(refreshed).IsEqualTo(ChangedText);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks Freezable binding context changes detach old mentors and root listeners.</summary>
    /// <param name="contentMentor">Whether the mentor is framework content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FreezableTracksMentorContextAndDetachesOnRemoval(bool contentMentor)
    {
        var first = new Model { Text = InitialText };
        var second = new Model { Text = ChangedText };
        var brush = new SolidColorBrush();
        var definition = CreateDefinition();
        definition.FallbackValue = FallbackText;
        using var expression = BindingOperations.SetBinding(brush, FreezableTextProperty, definition);
        var border = new Border { DataContext = first };
        var run = new Run { DataContext = first };
        if (contentMentor)
        {
            run.Foreground = brush;
        }
        else
        {
            border.Background = brush;
        }

        var initial = brush.GetValue(FreezableTextProperty);
        if (contentMentor)
        {
            run.DataContext = second;
        }
        else
        {
            border.DataContext = second;
        }

        var changed = brush.GetValue(FreezableTextProperty);
        var oldListeners = first.ListenerCount;
        if (contentMentor)
        {
            run.ClearValue(TextElement.ForegroundProperty);
        }
        else
        {
            border.Background = null;
        }

        var detachedListeners = second.ListenerCount;
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(oldListeners).IsEqualTo(0);
        await Assert.That(detachedListeners).IsEqualTo(0);
    }

    /// <summary>Checks multiple Freezable mentors permanently remove inherited context, matching WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FreezableAmbiguousMentorsStayAmbiguousAfterOwnerRemoval()
    {
        var first = new Model { Text = InitialText };
        var second = new Model { Text = ChangedText };
        var brush = new SolidColorBrush();
        var definition = CreateDefinition();
        definition.FallbackValue = FallbackText;
        using var expression = BindingOperations.SetBinding(brush, FreezableTextProperty, definition);
        var firstOwner = new Border { DataContext = first, Background = brush };
        var initial = brush.GetValue(FreezableTextProperty);
        var secondOwner = new Border { DataContext = second, Background = brush };
        var ambiguousFirst = first.ListenerCount;
        var ambiguousSecond = second.ListenerCount;
        firstOwner.Background = null;
        var afterRemoval = brush.GetValue(FreezableTextProperty);
        var firstDetached = first.ListenerCount;
        var secondAttached = second.ListenerCount;
        secondOwner.Background = null;
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(ambiguousFirst).IsEqualTo(0);
        await Assert.That(ambiguousSecond).IsEqualTo(0);

        // WPF Freezable.AddContextToList permanently records multiple inheritance contexts.
        await Assert.That(afterRemoval).IsEqualTo(FallbackText);
        await Assert.That(firstDetached).IsEqualTo(0);
        await Assert.That(secondAttached).IsEqualTo(0);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks a single-owner Freezable adopts a replacement mentor after complete detachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FreezableDetachedUniqueMentorCanBeReplaced()
    {
        var first = new Model { Text = InitialText };
        var second = new Model { Text = ChangedText };
        var brush = new SolidColorBrush();
        using var expression = BindingOperations.SetBinding(brush, FreezableTextProperty, CreateDefinition());
        var firstOwner = new Border { DataContext = first, Background = brush };
        var initial = brush.GetValue(FreezableTextProperty);
        firstOwner.Background = null;
        var retired = first.ListenerCount;
        var secondOwner = new Border { DataContext = second, Background = brush };
        var adopted = brush.GetValue(FreezableTextProperty);
        var attached = second.ListenerCount;
        first.Text = ReplacementText;
        var isolated = brush.GetValue(FreezableTextProperty);
        secondOwner.Background = null;
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(retired).IsEqualTo(0);
        await Assert.That(adopted).IsEqualTo(ChangedText);
        await Assert.That(attached).IsEqualTo(1);
        await Assert.That(isolated).IsEqualTo(ChangedText);
        await Assert.That(second.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks Clone installs independent controllers and current-value copies snapshot the value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FreezableCloneRetainsDefinitionWithIndependentExpression()
    {
        var source = new Model { Text = InitialText };
        var brush = new SolidColorBrush();
        var definition = CreateDefinition();
        definition.Source = source;
        using var expression = BindingOperations.SetBinding(brush, FreezableTextProperty, definition);
        var clone = brush.Clone();
        var snapshot = brush.CloneCurrentValue();
        var cloneExpression = BindingOperations.GetBindingExpressionBase(clone, FreezableTextProperty);
        var listeners = source.ListenerCount;
        var originalCanFreeze = brush.CanFreeze;
        var cloneCanFreeze = clone.CanFreeze;
        var snapshotCanFreeze = snapshot.CanFreeze;
        var snapshotBound = BindingOperations.IsDataBound(snapshot, FreezableTextProperty);
        source.Text = ChangedText;
        var originalValue = brush.GetValue(FreezableTextProperty);
        var clonedValue = clone.GetValue(FreezableTextProperty);
        var snapshotValue = snapshot.GetValue(FreezableTextProperty);
        BindingOperations.ClearBinding(brush, FreezableTextProperty);
        var oneListener = source.ListenerCount;
        BindingOperations.ClearBinding(clone, FreezableTextProperty);
        var clearedClone = clone.ReadLocalValue(FreezableTextProperty);
        await Assert.That(cloneExpression).IsNotNull();
        await Assert.That(cloneExpression).IsNotSameReferenceAs(expression);
        await Assert.That(clearedClone).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(listeners).IsEqualTo(TwoListeners);
        await Assert.That(originalCanFreeze).IsFalse();
        await Assert.That(cloneCanFreeze).IsFalse();
        await Assert.That(snapshotCanFreeze).IsTrue();
        await Assert.That(snapshotBound).IsFalse();
        await Assert.That(originalValue).IsEqualTo(ChangedText);
        await Assert.That(clonedValue).IsEqualTo(ChangedText);
        await Assert.That(snapshotValue).IsEqualTo(InitialText);
        await Assert.That(oneListener).IsEqualTo(1);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks source notifications marshal before any generated nonvisual getter executes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualForeignNotificationReadsOnlyOnTargetDispatcher()
    {
        var source = new Model { Text = InitialText };
        var target = new Run { DataContext = source };
        var ownerThread = Environment.CurrentManagedThreadId;
        var foreignRead = false;
        var definition = CompiledBinding.Create<Model, string?>(
            root =>
            {
                foreignRead |= ownerThread != Environment.CurrentManagedThreadId;
                return new(root.Text);
            },
            null,
            static (root, observer) => observer.Observe(root, nameof(Model.Text)));
        definition.Mode = BindingMode.OneWay;
        using var expression = BindingOperations.SetBinding(target, Run.TextProperty, definition);
        var worker = new Thread(() => source.Text = ChangedText);
        worker.Start();
        var completed = worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        var beforeDispatch = target.Text;
        var frame = new DispatcherFrame();
        _ = target.Dispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);
        var afterDispatch = target.Text;
        await Assert.That(completed).IsTrue();
        await Assert.That(foreignRead).IsFalse();
        await Assert.That(beforeDispatch).IsEqualTo(InitialText);
        await Assert.That(afterDispatch).IsEqualTo(ChangedText);
    }

    /// <summary>Checks nonvisual scalar conversion, culture and reverse transfer reuse the typed controller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualNumericConversionUsesCultureAndTwoWayWriter()
    {
        var source = new Model { Number = InitialNumber };
        var run = new Run { DataContext = source };
        var definition = CompiledBinding.Create<Model, decimal>(
            static root => new(root.Number),
            static (root, value) =>
            {
                root.Number = value;
                return true;
            },
            static (root, observer) => observer.Observe(root, nameof(Model.Number)));
        definition.Mode = BindingMode.TwoWay;
        definition.ConverterCulture = CultureInfo.GetCultureInfo("fr-FR");
        using var expression = BindingOperations.SetBinding(run, Run.TextProperty, definition);
        var initial = run.Text;
        run.SetCurrentValue(Run.TextProperty, "23,5");
        var number = source.Number;
        await Assert.That(initial).IsEqualTo("12,5");
        await Assert.That(number).IsEqualTo(ChangedNumber);
    }
}
