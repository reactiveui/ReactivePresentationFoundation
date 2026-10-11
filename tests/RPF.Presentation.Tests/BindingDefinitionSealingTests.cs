// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks canonical definition sealing and the intentionally live validation contracts.</summary>
public sealed class BindingDefinitionSealingTests
{
    /// <summary>The ChangedValue test value.</summary>
    private const string ChangedValue = "changed";

    /// <summary>The SourceValue test value.</summary>
    private const string SourceValue = "value";

    /// <summary>The canonical sealed-definition diagnostic.</summary>
    private const string SealedMessage = "Binding cannot be changed after it has been used.";

    /// <summary>Checks every guarded single-source setter after an actual expression is created.</summary>
    /// <param name="propertyName">The guarded property to assign.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(Binding.Path))]
    [Arguments(nameof(Binding.RelativeSource))]
    [Arguments(nameof(Binding.Source))]
    [Arguments(nameof(Binding.BindsDirectlyToSource))]
    [Arguments(nameof(Binding.ElementName))]
    [Arguments(nameof(Binding.Mode))]
    [Arguments(nameof(Binding.UpdateSourceTrigger))]
    [Arguments(nameof(Binding.Converter))]
    [Arguments(nameof(Binding.ConverterParameter))]
    [Arguments(nameof(Binding.ConverterCulture))]
    [Arguments(nameof(Binding.ValidatesOnExceptions))]
    [Arguments(nameof(Binding.ValidatesOnDataErrors))]
    [Arguments(nameof(Binding.ValidatesOnNotifyDataErrors))]
    [Arguments(nameof(Binding.NotifyOnValidationError))]
    public async Task SingleSourceSettersRejectChanges(string propertyName)
    {
        var definition = CreateSingle();
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        var property = typeof(Binding).GetProperty(propertyName)!;
        var current = property.GetValue(definition);
        var proposed = propertyName.StartsWith("ValidatesOn", StringComparison.Ordinal) || propertyName == nameof(Binding.NotifyOnValidationError)
            ? !(bool)current!
            : current;
        var error = Capture(() => property.SetValue(definition, proposed));
        await Assert.That(error is TargetInvocationException { InnerException: InvalidOperationException { Message: SealedMessage } }).IsTrue();
        await Assert.That(property.GetValue(definition)).IsEqualTo(current);
    }

    /// <summary>Checks shared setters on each actual expression kind.</summary>
    /// <param name="kind">The single, multi, or priority expression kind.</param>
    /// <param name="propertyName">The guarded common property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("single", nameof(BindingBase.FallbackValue))]
    [Arguments("single", nameof(BindingBase.TargetNullValue))]
    [Arguments("single", nameof(BindingBase.StringFormat))]
    [Arguments("single", nameof(BindingBase.BindingGroupName))]
    [Arguments("multi", nameof(BindingBase.FallbackValue))]
    [Arguments("multi", nameof(BindingBase.TargetNullValue))]
    [Arguments("multi", nameof(BindingBase.StringFormat))]
    [Arguments("multi", nameof(BindingBase.BindingGroupName))]
    [Arguments("priority", nameof(BindingBase.FallbackValue))]
    [Arguments("priority", nameof(BindingBase.TargetNullValue))]
    [Arguments("priority", nameof(BindingBase.StringFormat))]
    [Arguments("priority", nameof(BindingBase.BindingGroupName))]
    public async Task CommonSettersRejectEvenIdenticalAssignments(string kind, string propertyName)
    {
        var definition = CreateDefinition(kind);
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        var property = typeof(BindingBase).GetProperty(propertyName)!;
        var error = Capture(() => property.SetValue(definition, property.GetValue(definition)));
        await Assert.That(error is TargetInvocationException { InnerException: InvalidOperationException { Message: SealedMessage } }).IsTrue();
    }

    /// <summary>Checks each currently exposed aggregate-specific setter.</summary>
    /// <param name="propertyName">The guarded aggregate property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(MultiBinding.Mode))]
    [Arguments(nameof(MultiBinding.UpdateSourceTrigger))]
    [Arguments(nameof(MultiBinding.Converter))]
    [Arguments(nameof(MultiBinding.ConverterParameter))]
    [Arguments(nameof(MultiBinding.ConverterCulture))]
    public async Task AggregateSettersRejectEvenIdenticalAssignments(string propertyName)
    {
        var definition = CreateMulti();
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        var property = typeof(MultiBinding).GetProperty(propertyName)!;
        var error = Capture(() => property.SetValue(definition, property.GetValue(definition)));
        await Assert.That(error is TargetInvocationException { InnerException: InvalidOperationException { Message: SealedMessage } }).IsTrue();
    }

    /// <summary>Checks canonical flags permit unchanged values while exception filters remain assignable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidationNoOpsAndExceptionFilterRemainPermitted()
    {
        var definition = CreateSingle();
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        definition.ValidatesOnExceptions = false;
        definition.ValidatesOnDataErrors = false;
        definition.ValidatesOnNotifyDataErrors = true;
        definition.NotifyOnValidationError = false;
        UpdateSourceExceptionFilterCallback filter = static (_, error) => error;
        definition.UpdateSourceExceptionFilter = filter;
        await Assert.That(definition.UpdateSourceExceptionFilter).IsSameReferenceAs(filter);
    }

    /// <summary>Checks the canonical validation collection stays live and keeps null rejection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidationRulesRemainMutableAfterAttachment()
    {
        var definition = CreateSingle();
        var rules = definition.ValidationRules;
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        var first = new ExceptionValidationRule();
        var second = new DataErrorValidationRule();
        rules.Add(first);
        rules[0] = second;
        await Assert.That(definition.ValidationRules).IsSameReferenceAs(rules);
        await Assert.That(definition.ValidationRules[0]).IsSameReferenceAs(second);
        await Assert.That(() => rules.Add(null!)).Throws<ArgumentNullException>();
        _ = rules.Remove(second);
        rules.Add(first);
        rules.Clear();
        await Assert.That(definition.ShouldSerializeValidationRules()).IsFalse();
    }

    /// <summary>Checks deferred markup does not freeze definitions or their aggregate collections.</summary>
    /// <param name="kind">The actual binding definition kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("single")]
    [Arguments("multi")]
    [Arguments("priority")]
    public async Task DeferredMarkupRemainsMutable(string kind)
    {
        var definition = CreateDefinition(kind);
        var result = definition.ProvideValue(null!);
        definition.StringFormat = "changed:{0}";
        definition.FallbackValue = "fallback";
        await Assert.That(result).IsSameReferenceAs(definition);
        await Assert.That(definition.StringFormat).IsEqualTo("changed:{0}");
    }

    /// <summary>Checks failed aggregate creation freezes both parent properties and its collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedAggregateCreationStillSealsTheDefinition()
    {
        var definition = new MultiBinding();
        definition.Bindings.Add(CreateSingle());
        await Assert.That(() => new TextBlock().SetBinding(TextBlock.TextProperty, definition)).Throws<InvalidOperationException>();
        await Assert.That(() => definition.ConverterParameter = ChangedValue).Throws<InvalidOperationException>();
        await Assert.That(() => definition.Bindings.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => definition.Bindings.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => definition.Bindings.Add(new MultiBinding())).Throws<NotSupportedException>();
        await Assert.That(() => definition.Bindings[0] = null!).Throws<ArgumentNullException>();
        await Assert.That(() => definition.Bindings[0] = new MultiBinding()).Throws<NotSupportedException>();
    }

    /// <summary>Checks aggregate collection edits use the owning definition's sealed state.</summary>
    /// <param name="kind">The aggregate expression kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("multi")]
    [Arguments("priority")]
    public async Task AggregateCollectionsRejectEveryValidMutation(string kind)
    {
        var definition = CreateDefinition(kind);
        var children = definition is MultiBinding multi ? multi.Bindings : ((PriorityBinding)definition).Bindings;
        var original = children[0];
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(() => children.Add(CreateSingle())).Throws<InvalidOperationException>();
        await Assert.That(() => children[0] = CreateSingle()).Throws<InvalidOperationException>();
        await Assert.That(() => children.Remove(original)).Throws<InvalidOperationException>();
        await Assert.That(() => children.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => children.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => children.Add(new MultiBinding())).Throws<NotSupportedException>();
        await Assert.That(() => children[0] = null!).Throws<ArgumentNullException>();
        await Assert.That(() => children[0] = new MultiBinding()).Throws<NotSupportedException>();
        await Assert.That(children[0]).IsSameReferenceAs(original);
    }

    /// <summary>Checks a sealed definition remains reusable and stays sealed after both owners detach.</summary>
    /// <param name="kind">The actual binding expression kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("single")]
    [Arguments("multi")]
    [Arguments("priority")]
    public async Task ReuseAndDisposalPreserveSealing(string kind)
    {
        var definition = CreateDefinition(kind);
        var first = new TextBlock();
        var second = new TextBlock();
        using var firstExpression = first.SetBinding(TextBlock.TextProperty, definition);
        using var secondExpression = second.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(first.Text).IsEqualTo(SourceValue);
        await Assert.That(second.Text).IsEqualTo(SourceValue);
        firstExpression.Dispose();
        secondExpression.Dispose();
        await Assert.That(() => definition.StringFormat = ChangedValue).Throws<InvalidOperationException>();
    }

    /// <summary>Checks user source getters see frozen parent and active child definitions.</summary>
    /// <param name="kind">The actual binding expression kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("single")]
    [Arguments("multi")]
    [Arguments("priority")]
    public async Task SourceCallbacksObserveSealedDefinitions(string kind)
    {
        var source = new CallbackSource();
        var child = new Binding(nameof(CallbackSource.Value)) { Source = source };
        var definition = CreateDefinition(kind, child);
        source.OnRead = () =>
        {
            source.ParentSealed = Capture(() => definition.FallbackValue = ChangedValue) is InvalidOperationException { Message: SealedMessage };
            source.ChildSealed = Capture(() => child.Path = new(ChangedValue)) is InvalidOperationException { Message: SealedMessage };
        };
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(source.ParentSealed).IsTrue();
        await Assert.That(source.ChildSealed).IsTrue();
    }

    /// <summary>Checks the nonvisual constructor route freezes definitions before reading application sources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualSourceCallbackObservesSealedDefinition()
    {
        var source = new CallbackSource();
        var definition = new Binding(nameof(CallbackSource.Value)) { Source = source };
        source.OnRead = () => source.ChildSealed = Capture(() => definition.Source = null) is InvalidOperationException { Message: SealedMessage };
        var target = new DependencyObject();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);
        await Assert.That(source.ChildSealed).IsTrue();
        await Assert.That(target.GetValue(TextBlock.TextProperty)).IsEqualTo(SourceValue);
    }

    /// <summary>Creates one supported single-source definition.</summary>
    /// <returns>The mutable definition.</returns>
    private static Binding CreateSingle() => new() { Source = SourceValue };

    /// <summary>Creates a formatted aggregate without application conversion callouts.</summary>
    /// <returns>The mutable aggregate.</returns>
    private static MultiBinding CreateMulti()
    {
        var definition = new MultiBinding { StringFormat = "{0}" };
        definition.Bindings.Add(CreateSingle());
        return definition;
    }

    /// <summary>Creates each real definition kind with one optional child.</summary>
    /// <param name="kind">The single, multi, or priority kind.</param>
    /// <param name="child">The optional supplied single-source child.</param>
    /// <returns>The mutable concrete definition.</returns>
    private static BindingBase CreateDefinition(string kind, Binding? child = null)
    {
        child ??= CreateSingle();
        if (kind == "single")
        {
            return child;
        }

        if (kind == "multi")
        {
            var multi = new MultiBinding { StringFormat = "{0}" };
            multi.Bindings.Add(child);
            return multi;
        }

        var priority = new PriorityBinding();
        priority.Bindings.Add(child);
        return priority;
    }

    /// <summary>Captures application mutation errors without throwing through source callbacks.</summary>
    /// <param name="action">The requested application operation.</param>
    /// <returns>The actual error, or null when accepted.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Exposes an application getter that probes definition mutability.</summary>
    private sealed class CallbackSource
    {
        /// <summary>Gets or sets the application callback invoked by the getter.</summary>
        public Action? OnRead { get; set; }

        /// <summary>Gets or sets whether the aggregate was frozen during the getter.</summary>
        public bool ParentSealed { get; set; }

        /// <summary>Gets or sets whether the active child was frozen during the getter.</summary>
        public bool ChildSealed { get; set; }

        /// <summary>Gets an actual source value after probing definition mutability.</summary>
        public string Value
        {
            get
            {
                OnRead?.Invoke();
                return SourceValue;
            }
        }
    }
}
