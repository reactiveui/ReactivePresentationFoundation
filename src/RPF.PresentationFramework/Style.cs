// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Style.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Defines dependency-property defaults for compatible elements.</summary>
[Localizability(LocalizationCategory.Ignore)]
[Markup.ContentProperty(nameof(Setters))]
[Markup.DictionaryKeyProperty(nameof(TargetType))]
public partial class Style : Threading.DispatcherObject
{
    /// <summary>Stores inheritance without forcing ambient getter access.</summary>
    private Style? _basedOn;

    /// <summary>Stores the published immutable state.</summary>
    private bool _sealed;

    /// <summary>Stores setters only after their first use.</summary>
    private SetterBaseCollection? _setters;

    /// <summary>Stores triggers only after their first use.</summary>
    private TriggerCollection? _triggers;

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    public Style()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    /// <param name = "targetType">The targetType value.</param>
    public Style(Type targetType)
        : this()
    {
        TargetType = targetType;
    }

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    /// <param name = "targetType">The targetType value.</param>
    /// <param name = "basedOn">The basedOn value.</param>
    public Style(Type targetType, Style basedOn)
        : this(targetType) => BasedOn = basedOn;

    /// <summary>Gets or sets the supported element type.</summary>
    [Markup.Ambient]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public Type TargetType
    {
        get
        {
            VerifyAccess();
            return field;
        }
        set
        {
            CheckMutable();
            ValidateTargetType(value);
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = typeof(IFrameworkInputElement);

    /// <summary>Gets or sets the inherited style.</summary>
    [DefaultValue(null)]
    [Markup.Ambient]
    public Style? BasedOn
    {
        get
        {
            VerifyAccess();
            return _basedOn;
        }
        set
        {
            CheckMutable();
            if (ReferenceEquals(value, this))
            {
                throw new ArgumentException("A Style cannot be based on itself.");
            }

            _basedOn = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets property setters in application order.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public SetterBaseCollection Setters
    {
        get
        {
            VerifyAccess();
            return _setters ?? CreateSetters();
        }
    }

    /// <summary>Gets whether this style is immutable and available to other threads.</summary>
    public bool IsSealed
    {
        get
        {
            VerifyAccess();
            return _sealed;
        }
    }

    /// <summary>Gets the triggers evaluated after style setters.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerCollection Triggers
    {
        get
        {
            VerifyAccess();
            return _triggers ?? CreateTriggers();
        }
    }

    /// <summary>Seals local definitions, inheritance and resources before publishing immutable style state.</summary>
    /// <remarks>
    /// Local setter and trigger collections become immutable before their children are sealed.
    /// A failure preserves all completed phases, including sealed children and read-only resources.
    /// The style itself becomes sealed and loses dispatcher affinity only after shared validation succeeds.
    /// </remarks>
    public void Seal()
    {
        VerifyAccess();
        if (IsSealed)
        {
            return;
        }

        new StyleSealContext().Seal(this);
    }

    /// <summary>Validates and collects one setter.</summary>
    /// <param name = "definition">The setter definition.</param>
    /// <param name = "values">The effective setter values.</param>
    internal static void AddSetterValue(SetterBase definition, Dictionary<DependencyProperty, object?> values)
    {
        var setter = RequireSetter(definition);
        ValidateSetterTarget(setter);

        var property = setter.Property ?? throw new InvalidOperationException("A setter requires a dependency property.");
        if (setter.Value is not null and not Data.BindingBase and not DynamicResourceExtension && !property.PropertyType.IsInstanceOfType(setter.Value))
        {
            throw new ArgumentException("A setter value does not match the dependency property type.");
        }

        values[property] = setter.Value;
    }

    /// <summary>Resolves supported property setters without ignoring another definition type.</summary>
    /// <param name="definition">The collected definition.</param>
    /// <returns>The supported property setter.</returns>
    internal static Setter RequireSetter(SetterBase definition) => definition as Setter
        ?? throw new NotSupportedException("This setter type is not supported by portable styles.");

    /// <summary>
    /// Rejects a style whose setters have bindings as values. An element evaluates such a binding for itself; a content element cannot
    /// do that yet, and must not take the binding itself as the value.
    /// </summary>
    /// <param name="values">The collected setter values.</param>
    /// <exception cref="NotSupportedException">A setter value is a binding or a resource reference.</exception>
    internal static void RejectBoundValues(Dictionary<DependencyProperty, object?> values)
    {
        foreach (var value in values.Values)
        {
            if (value is Data.BindingBase or DynamicResourceExtension)
            {
                throw new NotSupportedException("Binding and DynamicResource values in the setters of a style for a content element are not supported.");
            }
        }
    }

    /// <summary>Collects inherited and local setters with cycle and target validation.</summary>
    /// <param name = "elementType">The element type.</param>
    /// <param name = "visited">The current inheritance path.</param>
    /// <param name = "values">The effective setter values.</param>
    /// <param name="themeProperties">Theme setters displaced by this application style.</param>
    /// <param name="eventSetters">The event setters to attach, or null when the caller cannot attach events.</param>
    internal void CollectValues(
        Type elementType,
        HashSet<Style> visited,
        Dictionary<DependencyProperty, object?> values,
        HashSet<DependencyProperty>? themeProperties = null,
        List<EventSetter>? eventSetters = null)
    {
        VerifyAccess();
        Seal();
        if (!visited.Add(this))
        {
            throw new InvalidOperationException("Style inheritance contains a cycle.");
        }

        ValidateTarget(elementType);
        BasedOn?.CollectValues(elementType, visited, values, themeProperties, eventSetters);
        foreach (var setter in Setters)
        {
            if (setter is EventSetter eventSetter && eventSetters is not null)
            {
                eventSetters.Add(eventSetter);
                continue;
            }

            AddSetterValue(setter, values);
            _ = themeProperties?.Remove(((Setter)setter).Property!);
        }

        foreach (var trigger in Triggers)
        {
            ValidateTrigger(trigger, false);
        }

        _ = visited.Remove(this);
    }

    /// <summary>Rejects immutable definition changes and foreign thread access.</summary>
    internal void CheckMutable()
    {
        VerifyAccess();
        if (!IsSealed)
        {
            return;
        }

        throw new InvalidOperationException("After a 'Style' is in use (sealed), it cannot be modified.");
    }

    /// <summary>Validates a private template trigger container without imposing the Style sealing lifecycle.</summary>
    internal void ValidateTemplateTriggers()
    {
        VerifyAccess();
        ValidateDeclaredTarget();
        foreach (var trigger in Triggers)
        {
            ValidateTrigger(trigger, true);
        }
    }

    /// <summary>Validates the target, then seals local setters and triggers in source order.</summary>
    /// <param name="context">The sequential sealing operation.</param>
    internal void SealDefinitions(StyleSealContext context)
    {
        ValidateDeclaredTarget();
        if (_setters is not null)
        {
            context.Visit(_setters);
        }

        if (_triggers is null)
        {
            return;
        }

        context.Visit(_triggers);
    }

    /// <summary>Seals resources and validates portable shared tables before publishing the sealed style.</summary>
    internal void CompleteSeal()
    {
        if (_resources is not null)
        {
            _resources.IsReadOnly = true;
        }

        ProcessSetterDefinitions();

        if (_triggers is not null)
        {
            foreach (var trigger in _triggers)
            {
                ValidateTrigger(trigger, false);
            }
        }

        _sealed = true;
        DetachFromDispatcher();
    }

    /// <summary>Checks whether all conditions have the required source.</summary>
    /// <param name = "conditions">The conditions.</param>
    /// <param name = "useBindings">Whether binding sources are required.</param>
    /// <returns>Whether every condition is complete.</returns>
    private static bool ValidateConditions(IReadOnlyList<Condition> conditions, bool useBindings)
    {
        foreach (var condition in conditions)
        {
            if (useBindings ? condition.Binding is null : condition.Property is null)
            {
                return false;
            }

            if (useBindings)
            {
                ConditionBindingObserver.ValidateDefinition(condition.Binding!);
            }
        }

        return true;
    }

    /// <summary>Validates the captured single data condition before changing observation ownership.</summary>
    /// <param name="trigger">The sealed data trigger.</param>
    /// <returns>Whether its binding has been supplied.</returns>
    private static bool ValidateDataTrigger(DataTrigger trigger)
    {
        if (trigger.EffectiveBinding is not { } binding)
        {
            return false;
        }

        ConditionBindingObserver.ValidateDefinition(binding);
        return true;
    }

    /// <summary>Rejects incomplete triggers before changing the selected style.</summary>
    /// <param name = "trigger">The trigger to validate.</param>
    /// <param name="allowNamedTargets">Whether actual template conditions and setters may address named elements.</param>
    private static void ValidateTrigger(TriggerBase trigger, bool allowNamedTargets)
    {
        var valid = trigger switch
        {
            Trigger property => property.Property is not null,
            DataTrigger data => ValidateDataTrigger(data),
            MultiTrigger multi => ValidateConditions(multi.EffectiveConditions, false),
            MultiDataTrigger multi => ValidateConditions(multi.EffectiveConditions, true),
            EventTrigger evented => evented.RoutedEvent is not null,
            _ => false,
        };
        if (!valid)
        {
            throw new InvalidOperationException("A trigger requires complete conditions of a supported type.");
        }

        if (!allowNamedTargets && HasNamedSource(trigger))
        {
            throw new InvalidOperationException("Named trigger sources require a control template.");
        }

        foreach (var definition in trigger.Setters)
        {
            ValidateTriggerSetter(definition, allowNamedTargets);
        }
    }

    /// <summary>Reports explicit property source names, including an empty name.</summary>
    /// <param name="trigger">The validated trigger.</param>
    /// <returns>Whether a property trigger or one of its conditions declares a source name.</returns>
    private static bool HasNamedSource(TriggerBase trigger)
    {
        if (trigger is Trigger { SourceName: not null } or EventTrigger { SourceName: not null })
        {
            return true;
        }

        if (trigger is not MultiTrigger multi)
        {
            return false;
        }

        foreach (var condition in multi.EffectiveConditions)
        {
            if (condition.SourceName is not null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Rejects named targets in ordinary styles while building shared style tables.</summary>
    /// <param name="setter">The property setter.</param>
    private static void ValidateSetterTarget(Setter setter)
    {
        if (setter.TargetName is null)
        {
            return;
        }

        throw new InvalidOperationException("Named setter targets require a control template.");
    }

    /// <summary>Validates setter literals while keeping template names separate from style targets.</summary>
    /// <param name="definition">The property setter definition.</param>
    /// <param name="allowNamedTargets">Whether the setter belongs to an actual template.</param>
    private static void ValidateTriggerSetter(SetterBase definition, bool allowNamedTargets)
    {
        var setter = RequireSetter(definition);
        if (!allowNamedTargets)
        {
            ValidateSetterTarget(setter);
        }

        var property = setter.Property ?? throw new InvalidOperationException("A trigger setter requires a dependency property.");
        if (allowNamedTargets)
        {
            Setter.ValidateExpressionSupport(setter.Value);
        }

        if (setter.Value is null or Data.BindingBase || (!allowNamedTargets && setter.Value is DynamicResourceExtension) || property.PropertyType.IsInstanceOfType(setter.Value))
        {
            return;
        }

        throw new ArgumentException("A trigger setter value does not match the dependency property type.");
    }

    /// <summary>Rejects target types outside the framework element families.</summary>
    /// <param name="value">The requested target type.</param>
    private static void ValidateTargetType(Type value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value == typeof(IFrameworkInputElement) ||
            typeof(FrameworkElement).IsAssignableFrom(value) ||
            typeof(FrameworkContentElement).IsAssignableFrom(value))
        {
            return;
        }

        throw new ArgumentException($"'{value.Name}' type must derive from FrameworkElement or FrameworkContentElement.");
    }

    /// <summary>Materializes setters before sealing them so callbacks observe the same collection.</summary>
    /// <returns>The materialized setter collection.</returns>
    private SetterBaseCollection CreateSetters()
    {
        _setters = new(this);
        if (IsSealed)
        {
            new StyleSealContext().Visit(_setters);
        }

        return _setters;
    }

    /// <summary>Materializes triggers before sealing them so callbacks observe the same collection.</summary>
    /// <returns>The materialized trigger collection.</returns>
    private TriggerCollection CreateTriggers()
    {
        _triggers = new(this);
        if (IsSealed)
        {
            new StyleSealContext().Visit(_triggers);
        }

        return _triggers;
    }

    /// <summary>Repeats setter sealing during shared-table processing over the live inheritance chain.</summary>
    private void ProcessSetterDefinitions()
    {
        var context = new StyleSealContext();
        for (Style? current = this; current is not null; current = current._basedOn)
        {
            context.Visit(current.Setters);
            foreach (var definition in current.Setters)
            {
                if (definition is EventSetter)
                {
                    continue;
                }

                ValidateSetterTarget(RequireSetter(definition));
            }
        }
    }

    /// <summary>Checks the supported target family and inherited target relationship before sealing.</summary>
    private void ValidateDeclaredTarget()
    {
        if (TargetType != typeof(IFrameworkInputElement) &&
            !typeof(FrameworkElement).IsAssignableFrom(TargetType) &&
            !typeof(FrameworkContentElement).IsAssignableFrom(TargetType))
        {
            throw new ArgumentException("A style target must be a framework element or framework content element.");
        }

        if (BasedOn?.TargetType is not { } baseType ||
            baseType == typeof(IFrameworkInputElement) ||
            baseType.IsAssignableFrom(TargetType))
        {
            return;
        }

        throw new InvalidOperationException("The base style target type is incompatible with the derived style.");
    }

    /// <summary>Checks the element and inherited style target types.</summary>
    /// <param name = "elementType">The styled element type.</param>
    private void ValidateTarget(Type elementType)
    {
        if (TargetType != typeof(IFrameworkInputElement) && !TargetType.IsAssignableFrom(elementType))
        {
            throw new InvalidOperationException("The style target type is incompatible with the element.");
        }

        if (BasedOn?.TargetType is not { } baseType ||
            baseType == typeof(IFrameworkInputElement) ||
            baseType.IsAssignableFrom(TargetType))
        {
            return;
        }

        throw new InvalidOperationException("The base style target type is incompatible with the derived style.");
    }
}
