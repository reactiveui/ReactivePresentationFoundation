// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Checks ownership, precedence, and source-notification dispatcher boundaries.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Bounds foreign notification thread completion.</summary>
    private const int WorkerTimeoutSeconds = 5;

    /// <summary>Checks source-writing admission retains the existing target value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneWayToSourceInitiallyWritesExistingTargetAndNeverReadsIntoIt()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBox { Text = ChangedText, DataContext = source };
        var definition = CreateDefinition();
        definition.Mode = BindingMode.OneWayToSource;
        definition.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        var initialSource = source.Text;
        var initialTarget = target.Text;
        target.Text = ReplacementText;
        var edited = source.Text;
        source.Text = FallbackText;
        var sourceNotification = target.Text;
        await Assert.That(initialSource).IsEqualTo(ChangedText);
        await Assert.That(initialTarget).IsEqualTo(ChangedText);
        await Assert.That(edited).IsEqualTo(ReplacementText);
        await Assert.That(sourceNotification).IsEqualTo(ReplacementText);
    }

    /// <summary>Checks template bindings retain an independently updated base beneath local overrides.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateBindingUpdatesBeneathLocalOverrideAndClearRestoresBase()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { Text = ReplacementText, DataContext = source };
        using var expression = target.SetTemplateBinding(TextBlock.TextProperty, CreateDefinition());
        var initial = target.Text;
        source.Text = ChangedText;
        var overridden = target.Text;
        target.ClearValue(TextBlock.TextProperty);
        var restored = target.Text;
        var retained = ReferenceEquals(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty), expression);
        target.ClearBinding(TextBlock.TextProperty);
        var detached = source.ListenerCount;
        await Assert.That(initial).IsEqualTo(ReplacementText);
        await Assert.That(overridden).IsEqualTo(ReplacementText);
        await Assert.That(restored).IsEqualTo(ChangedText);
        await Assert.That(retained).IsTrue();
        await Assert.That(detached).IsEqualTo(0);
    }

    /// <summary>Checks replacing a binding detaches its source before admitting the next definition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementRetiresTheOldExpressionAndItsSubscriptions()
    {
        var first = new Model { Text = InitialText };
        var second = new Model { Text = ChangedText };
        var target = new TextBlock();
        var firstDefinition = CreateDefinition();
        firstDefinition.Source = first;
        using var firstExpression = target.SetBinding(TextBlock.TextProperty, firstDefinition);
        var secondDefinition = CreateDefinition();
        secondDefinition.Source = second;
        using var secondExpression = target.SetBinding(TextBlock.TextProperty, secondDefinition);
        first.Text = ReplacementText;
        var value = target.Text;
        var oldCount = first.ListenerCount;
        var currentCount = second.ListenerCount;
        await Assert.That(value).IsEqualTo(ChangedText);
        await Assert.That(oldCount).IsEqualTo(0);
        await Assert.That(currentCount).IsEqualTo(1);
    }

    /// <summary>Checks foreign source notifications marshal before any generated getter executes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignNotificationReadsOnlyOnTargetDispatcher()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { DataContext = source };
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
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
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

    /// <summary>Checks nonvisual targets retain the real expression and observe their explicit source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualTargetsInstallCompiledDefinitions()
    {
        var definition = CreateDefinition();
        var source = new Model { Text = InitialText };
        definition.Source = source;
        var run = new System.Windows.Documents.Run();
        using var expression = BindingOperations.SetBinding(run, System.Windows.Documents.Run.TextProperty, definition);
        var initial = run.Text;
        source.Text = ChangedText;
        var changed = run.Text;
        var local = run.ReadLocalValue(System.Windows.Documents.Run.TextProperty);
        var retainedDefinition = BindingOperations.GetBindingBase(run, System.Windows.Documents.Run.TextProperty);
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(local).IsSameReferenceAs(expression);
        await Assert.That(retainedDefinition).IsSameReferenceAs(definition);
    }
}
