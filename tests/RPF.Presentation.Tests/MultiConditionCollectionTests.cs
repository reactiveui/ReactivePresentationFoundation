// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks condition collection API, trigger content and ordered seal failures.</summary>
public sealed class MultiConditionCollectionTests
{
    /// <summary>A valid dimension for property conditions and setters.</summary>
    private const double Dimension = 25D;

    /// <summary>The canonical sealed collection diagnostic.</summary>
    private const string CollectionSealedMessage = "After a 'ConditionCollection' is in use (sealed), it cannot be modified.";

    /// <summary>The canonical sealed condition diagnostic.</summary>
    private const string ConditionSealedMessage = "After a 'Condition' is in use (sealed), it cannot be modified.";

    /// <summary>The canonical binding source-name diagnostic.</summary>
    private const string SourceNameMessage = "Cannot specify SourceName property for a DataTrigger or MultiDataTrigger.";

    /// <summary>Both triggers declare the exact collection types, metadata and base setter identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaredCollectionsAndContentMatchReference()
    {
        var property = new MultiTrigger();
        var data = new MultiDataTrigger();
        await Assert.That(property.Setters).IsSameReferenceAs(((TriggerBase)property).Setters);
        await Assert.That(data.Setters).IsSameReferenceAs(((TriggerBase)data).Setters);
        await Assert.That(property.Conditions.IsSealed).IsFalse();
        await Assert.That(data.Conditions.IsSealed).IsFalse();
        await Assert.That(typeof(ConditionCollection).BaseType).IsEqualTo(typeof(Collection<Condition>));
        await Assert.That(typeof(ConditionCollection).IsSealed).IsTrue();
        foreach (var type in new[] { typeof(MultiTrigger), typeof(MultiDataTrigger) })
        {
            var conditions = type.GetProperty(nameof(MultiTrigger.Conditions), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
            var setters = type.GetProperty(nameof(MultiTrigger.Setters), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
            await Assert.That(type.GetCustomAttribute<ContentPropertyAttribute>()?.Name).IsEqualTo(nameof(MultiTrigger.Setters));
            await Assert.That(typeof(IAddChild).IsAssignableFrom(type)).IsTrue();
            await Assert.That(conditions.PropertyType).IsEqualTo(typeof(ConditionCollection));
            await Assert.That(setters.PropertyType).IsEqualTo(typeof(SetterBaseCollection));
            await Assert.That(conditions.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility)
                .IsEqualTo(DesignerSerializationVisibility.Content);
            await Assert.That(setters.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility)
                .IsEqualTo(DesignerSerializationVisibility.Content);
        }
    }

    /// <summary>Mutable collections reject null insertion and replacement using the canonical parameter name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullEntriesFailBeforeMutation()
    {
        var collection = new ConditionCollection();
        var first = new Condition();
        collection.Add(first);
        var insertion = await Assert.That(() => collection.Add(null!)).Throws<ArgumentNullException>();
        var replacement = await Assert.That(() => collection[0] = null!).Throws<ArgumentNullException>();
        await Assert.That(insertion!.ParamName).IsEqualTo("value");
        await Assert.That(replacement!.ParamName).IsEqualTo("value");
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
    }

    /// <summary>Collection mutation guards and condition guards run before proposed-value validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SealedGuardsWinBeforeNullAndOppositeSources()
    {
        var condition = new Condition(FrameworkElement.WidthProperty, Dimension);
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(condition);
        var style = CreateStyle(trigger);
        style.Seal();
        var insertion = await Assert.That(() => trigger.Conditions.Add(null!)).Throws<InvalidOperationException>();
        var replacement = await Assert.That(() => trigger.Conditions[0] = null!).Throws<InvalidOperationException>();
        await Assert.That(() => trigger.Conditions.RemoveAt(0)).Throws<InvalidOperationException>();
        await Assert.That(trigger.Conditions.Clear).Throws<InvalidOperationException>();
        var binding = await Assert.That(() => condition.Binding = new Binding()).Throws<InvalidOperationException>();
        var value = await Assert.That(() => condition.Value = new NullExtension()).Throws<InvalidOperationException>();
        await Assert.That(() => condition.Property = null!).Throws<InvalidOperationException>();
        await Assert.That(() => condition.SourceName = string.Empty).Throws<InvalidOperationException>();
        await Assert.That(insertion!.Message).IsEqualTo(CollectionSealedMessage);
        await Assert.That(replacement!.Message).IsEqualTo(CollectionSealedMessage);
        await Assert.That(binding!.Message).IsEqualTo(ConditionSealedMessage);
        await Assert.That(value!.Message).IsEqualTo(ConditionSealedMessage);
        await Assert.That(trigger.Conditions.IsSealed).IsTrue();
    }

    /// <summary>Condition failure seals earlier and failing entries while later entries remain mutable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionFailurePreservesOrderedPartialSealing()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var first = new Condition(Border.BackgroundProperty, brush);
        var invalid = new Condition();
        var later = new Condition(FrameworkElement.WidthProperty, Dimension);
        var setter = new Setter(FrameworkElement.WidthProperty, Dimension);
        var trigger = new MultiTrigger();
        trigger.Setters.Add(setter);
        trigger.Conditions.Add(first);
        trigger.Conditions.Add(invalid);
        trigger.Conditions.Add(later);
        var style = CreateStyle(trigger);
        var failure = await Assert.That(style.Seal).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("Must have non-null value for 'Property'.");
        await Assert.That(style.IsSealed).IsFalse();
        await Assert.That(setter.IsSealed && trigger.Setters.IsSealed && trigger.Conditions.IsSealed).IsTrue();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(() => first.Value = null!).Throws<InvalidOperationException>();
        await Assert.That(() => invalid.Property = FrameworkElement.WidthProperty).Throws<InvalidOperationException>();
        later.Value = Dimension;
        await Assert.That(later.Value).IsEqualTo((object)Dimension);
    }

    /// <summary>Value validation fails after marking the condition sealed and before freezing its invalid value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidPropertyValueLeavesConditionSealed()
    {
        var condition = new Condition { Property = FrameworkElement.WidthProperty, Value = nameof(Condition) };
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(condition);
        var style = CreateStyle(trigger);
        var failure = await Assert.That(style.Seal).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("'Condition' is not a valid value for property 'Width'.");
        await Assert.That(() => condition.Value = Dimension).Throws<InvalidOperationException>();
        await Assert.That(trigger.Conditions.IsSealed).IsTrue();
    }

    /// <summary>Empty condition collections stay mutable after either containing trigger seals.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyConditionCollectionsStayMutableAfterTriggerSeal()
    {
        var property = new MultiTrigger();
        var data = new MultiDataTrigger();
        var style = CreateStyle(property);
        style.Triggers.Add(data);
        style.Seal();
        property.Conditions.Add(new());
        data.Conditions.Add(new());
        property.Conditions.Clear();
        data.Conditions.Clear();
        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(property.Conditions.IsSealed).IsFalse();
        await Assert.That(data.Conditions.IsSealed).IsFalse();
    }

    /// <summary>Empty multi-trigger conditions permit setters that apply during style value lookup.</summary>
    /// <param name="useBindings">Whether to exercise the binding trigger.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyConditionTriggerSettersApply(bool useBindings)
    {
        TriggerBase trigger = useBindings ? new MultiDataTrigger() : new MultiTrigger();
        var setter = new Setter(FrameworkElement.WidthProperty, Dimension);
        trigger.Setters.Add(setter);
        var style = CreateStyle(trigger);
        var element = new FrameworkElement { Style = style };
        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(setter.IsSealed && trigger.Setters.IsSealed).IsTrue();
        await Assert.That(element.Width).IsEqualTo(Dimension);
        element.Style = null;
        await Assert.That(double.IsNaN(element.Width)).IsTrue();
    }

    /// <summary>Late additions to an empty sealed trigger cannot change its compiled setter conditions.</summary>
    /// <param name="useBindings">Whether to exercise the binding trigger.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptySealedTriggerRetainsCompiledConditions(bool useBindings)
    {
        TriggerBase trigger = useBindings ? new MultiDataTrigger() : new MultiTrigger();
        var conditions = useBindings ? ((MultiDataTrigger)trigger).Conditions : ((MultiTrigger)trigger).Conditions;
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, Dimension));
        var style = CreateStyle(trigger);
        style.Seal();
        var first = new FrameworkElement { Style = style };
        var late = useBindings
            ? new Condition(new Binding(nameof(FrameworkElement.Height)), Dimension)
            : new Condition(FrameworkElement.HeightProperty, Dimension);
        late.SourceName = "MissingSource";
        conditions.Add(late);
        conditions.Add(new());
        first.Height = Dimension;
        await Assert.That(first.Width).IsEqualTo(Dimension);
        var second = new FrameworkElement { Style = style };
        await Assert.That(second.Width).IsEqualTo(Dimension);
        await Assert.That(conditions.IsSealed).IsFalse();
        await Assert.That(conditions).IsSameReferenceAs(useBindings ? ((MultiDataTrigger)trigger).Conditions : ((MultiTrigger)trigger).Conditions);
        late.Value = 0D;
        conditions.RemoveAt(1);
        conditions[0] = new();
        await Assert.That(first.Width).IsEqualTo(Dimension);
        await Assert.That(second.Width).IsEqualTo(Dimension);
        first.Style = null;
        first.Style = style;
        await Assert.That(first.Width).IsEqualTo(Dimension);
        conditions.Clear();
        second.Style = null;
        await Assert.That(double.IsNaN(second.Width)).IsTrue();
    }

    /// <summary>Setter validation callbacks contribute conditions before a trigger compiles its snapshot.</summary>
    /// <param name="useBindings">Whether to exercise the binding trigger.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetterCallbackConditionsAreCompiled(bool useBindings)
    {
        Action? validate = null;
        var property = DependencyProperty.RegisterAttached($"ConditionSnapshot{Guid.NewGuid():N}", typeof(double), typeof(MultiConditionCollectionTests), new(0D), _ =>
        {
            validate?.Invoke();
            return true;
        });
        TriggerBase trigger = useBindings ? new MultiDataTrigger() : new MultiTrigger();
        var conditions = useBindings ? ((MultiDataTrigger)trigger).Conditions : ((MultiTrigger)trigger).Conditions;
        trigger.Setters.Add(new Setter(property, Dimension));
        var condition = useBindings
            ? new Condition(new Binding(nameof(FrameworkElement.Height)) { RelativeSource = RelativeSource.Self }, Dimension)
            : new Condition(FrameworkElement.HeightProperty, Dimension);
        validate = () =>
        {
            validate = null;
            conditions.Add(condition);
        };
        var style = CreateStyle(trigger);
        style.Seal();
        await Assert.That(conditions.Count).IsEqualTo(1);
        await Assert.That(conditions.IsSealed).IsTrue();
        var element = new FrameworkElement { Style = style };
        await Assert.That(element.GetValue(property)).IsEqualTo((object)0D);
        element.Height = Dimension;
        await Assert.That(element.GetValue(property)).IsEqualTo((object)Dimension);
        element.Height = 0D;
        await Assert.That(element.GetValue(property)).IsEqualTo((object)0D);
    }

    /// <summary>Nonempty binding source names fail only after every condition has sealed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataSourceNameFailureFollowsWholeCollectionSealing()
    {
        var first = new Condition(new Binding(), Dimension) { SourceName = nameof(Condition) };
        var later = new Condition(new Binding(), Dimension);
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(first);
        trigger.Conditions.Add(later);
        var failure = await Assert.That(CreateStyle(trigger).Seal).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo(SourceNameMessage);
        await Assert.That(trigger.Conditions.IsSealed).IsTrue();
        await Assert.That(() => first.SourceName = null!).Throws<InvalidOperationException>();
        await Assert.That(() => later.Value = null!).Throws<InvalidOperationException>();
    }

    /// <summary>A later missing binding wins over an earlier unsupported SourceName.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LaterMissingBindingPrecedesEarlierSourceNameFailure()
    {
        var first = new Condition(new Binding(), Dimension) { SourceName = nameof(Condition) };
        var missing = new Condition();
        var later = new Condition(new Binding(), Dimension);
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(first);
        trigger.Conditions.Add(missing);
        trigger.Conditions.Add(later);
        var failure = await Assert.That(CreateStyle(trigger).Seal).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("Must have non-null value for 'Binding'.");
        await Assert.That(() => first.Value = null!).Throws<InvalidOperationException>();
        await Assert.That(() => missing.Binding = new Binding()).Throws<InvalidOperationException>();
        later.Value = null!;
        await Assert.That(later.Value).IsNull();
    }

    /// <summary>Null and empty SourceName values are accepted for binding conditions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataConditionsAllowNullAndEmptySourceNames()
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new(new Binding(), Dimension));
        trigger.Conditions.Add(new(new Binding(), Dimension) { SourceName = string.Empty });
        var style = CreateStyle(trigger);
        style.Seal();
        await Assert.That(style.IsSealed && trigger.Conditions.IsSealed).IsTrue();
    }

    /// <summary>Both trigger child interfaces accept only Setter children and whitespace text.</summary>
    /// <param name="useBindings">Whether to exercise the binding trigger.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildInterfacesAcceptOnlySettersAndWhitespace(bool useBindings)
    {
        TriggerBase trigger = useBindings ? new MultiDataTrigger() : new MultiTrigger();
        var child = (IAddChild)trigger;
        var setter = new Setter(FrameworkElement.WidthProperty, Dimension);
        child.AddChild(setter);
        child.AddText(null!);
        child.AddText(string.Empty);
        child.AddText(" \t\r\n\u2003");
        var missing = await Assert.That(() => child.AddChild(null!)).Throws<ArgumentNullException>();
        var wrong = await Assert.That(() => child.AddChild(new())).Throws<ArgumentException>();
        var text = await Assert.That(() => child.AddText(nameof(Condition))).Throws<ArgumentException>();
        await Assert.That(trigger.Setters[0]).IsSameReferenceAs(setter);
        await Assert.That(missing!.ParamName).IsEqualTo("o");
        await Assert.That(wrong!.ParamName).IsEqualTo("o");
        await Assert.That(text!.Message).IsEqualTo("'Condition' text cannot be added because text is not valid in this element.");
        await Assert.That(text.ParamName).IsNull();
    }

    /// <summary>Creates a style that visits the supplied trigger during sealing.</summary>
    /// <param name="trigger">The trigger to seal.</param>
    /// <returns>The containing style.</returns>
    private static Style CreateStyle(TriggerBase trigger)
    {
        var style = new Style(typeof(FrameworkElement));
        style.Triggers.Add(trigger);
        return style;
    }
}
