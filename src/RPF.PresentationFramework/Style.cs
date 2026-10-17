// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines dependency-property defaults for compatible elements.</summary>
public class Style : Threading.DispatcherObject, IStyleSealable
{
    /// <summary>Rejects mutation while validation callbacks inspect the guarded graph.</summary>
    private bool _sealing;

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    public Style()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    /// <param name = "targetType">The targetType value.</param>
    public Style(Type targetType)
        : this()
    {
        ArgumentNullException.ThrowIfNull(targetType);
        TargetType = targetType;
    }

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    /// <param name = "targetType">The targetType value.</param>
    /// <param name = "basedOn">The basedOn value.</param>
    public Style(Type targetType, Style basedOn)
        : this(targetType) => BasedOn = basedOn;

    /// <summary>Gets or sets the supported element type.</summary>
    [System.Windows.Markup.Ambient]
    public Type? TargetType
    {
        get
        {
            VerifyAccess();
            return field;
        }
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the inherited style.</summary>
    public Style? BasedOn
    {
        get
        {
            VerifyAccess();
            return field;
        }
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets property setters in application order.</summary>
    [field: MaybeNull]
    public SetterBaseCollection Setters
    {
        get
        {
            VerifyAccess();
            return field ??= new(this);
        }
    }

    /// <summary>Gets whether this style is immutable and available to other threads.</summary>
    public bool IsSealed { get; private set; }

    /// <summary>Gets the triggers evaluated after style setters.</summary>
    [field: MaybeNull]
    public TriggerCollection Triggers
    {
        get
        {
            VerifyAccess();
            return field ??= new(this);
        }
    }

    /// <summary>Validates and seals the inheritance, setter and trigger definition graph.</summary>
    public void Seal()
    {
        VerifyAccess();
        if (IsSealed)
        {
            return;
        }

        CheckMutable();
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
        if (setter.Value is not null && !property.PropertyType.IsInstanceOfType(setter.Value))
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

    /// <summary>Collects inherited and local setters with cycle and target validation.</summary>
    /// <param name = "elementType">The element type.</param>
    /// <param name = "visited">The current inheritance path.</param>
    /// <param name = "values">The effective setter values.</param>
    internal void CollectValues(Type elementType, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values)
    {
        VerifyAccess();
        Seal();
        if (!visited.Add(this))
        {
            throw new InvalidOperationException("Style inheritance contains a cycle.");
        }

        ValidateTarget(elementType);
        BasedOn?.CollectValues(elementType, visited, values);
        foreach (var setter in Setters)
        {
            AddSetterValue(setter, values);
        }

        foreach (var trigger in Triggers)
        {
            ValidateTrigger(trigger, false);
        }

        _ = visited.Remove(this);
    }

    /// <summary>Rejects immutable or in-progress definition changes.</summary>
    internal void CheckMutable()
    {
        VerifyAccess();
        if (!IsSealed && !_sealing)
        {
            return;
        }

        throw new InvalidOperationException("A sealed style cannot be changed.");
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

    /// <inheritdoc/>
    bool IStyleSealable.IsSealed => IsSealed;

    /// <inheritdoc/>
    void IStyleSealable.PrepareSeal(StyleSealContext context)
    {
        CheckMutable();
        _sealing = true;
        context.Track(this);
        if (BasedOn is { } inherited)
        {
            context.VisitStyle(inherited);
        }

        context.Visit(Setters);
        context.Visit(Triggers);
    }

    /// <inheritdoc/>
    void IStyleSealable.ValidateSeal()
    {
        ValidateDeclaredTarget();

        foreach (var definition in Setters)
        {
            ValidateSetterTarget(RequireSetter(definition));
        }

        foreach (var trigger in Triggers)
        {
            ValidateTrigger(trigger, false);
        }
    }

    /// <inheritdoc/>
    void IStyleSealable.FinishSeal(bool success)
    {
        _sealing = false;
        IsSealed = success;
        if (!success)
        {
            return;
        }

        DetachFromDispatcher();
    }

    /// <summary>Checks whether all conditions have the required source.</summary>
    /// <param name = "conditions">The conditions.</param>
    /// <param name = "useBindings">Whether binding sources are required.</param>
    /// <returns>Whether every condition is complete.</returns>
    private static bool ValidateConditions(Collection<Condition> conditions, bool useBindings)
    {
        foreach (var condition in conditions)
        {
            if (useBindings ? condition.Binding is null : condition.Property is null)
            {
                return false;
            }
        }

        return conditions.Count != 0;
    }

    /// <summary>Rejects incomplete triggers before changing the selected style.</summary>
    /// <param name = "trigger">The trigger to validate.</param>
    /// <param name="allowNamedTargets">Whether actual template setters may address named elements.</param>
    private static void ValidateTrigger(TriggerBase trigger, bool allowNamedTargets)
    {
        var valid = trigger switch
        {
            Trigger property => property.Property is not null,
            DataTrigger data => data.Binding is not null,
            MultiTrigger multi => ValidateConditions(multi.Conditions, false),
            MultiDataTrigger multi => ValidateConditions(multi.Conditions, true),
            _ => false,
        };
        if (!valid)
        {
            throw new InvalidOperationException("A trigger requires complete conditions of a supported type.");
        }

        foreach (var definition in trigger.Setters)
        {
            ValidateTriggerSetter(definition, allowNamedTargets);
        }
    }

    /// <summary>Rejects named targets in ordinary styles before they can become immutable.</summary>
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
        Setter.ValidateExpressionSupport(setter.Value);
        if (setter.Value is null || property.PropertyType.IsInstanceOfType(setter.Value))
        {
            return;
        }

        throw new ArgumentException("A trigger setter value does not match the dependency property type.");
    }

    /// <summary>Checks the supported target family and inherited target relationship before sealing.</summary>
    private void ValidateDeclaredTarget()
    {
        if (TargetType is { } declared && !typeof(FrameworkElement).IsAssignableFrom(declared) &&
            !typeof(FrameworkContentElement).IsAssignableFrom(declared))
        {
            throw new ArgumentException("A style target must be a framework element or framework content element.");
        }

        if (BasedOn?.TargetType is not { } baseType || TargetType is not { } targetType || baseType.IsAssignableFrom(targetType))
        {
            return;
        }

        throw new InvalidOperationException("The base style target type is incompatible with the derived style.");
    }

    /// <summary>Checks the element and inherited style target types.</summary>
    /// <param name = "elementType">The styled element type.</param>
    private void ValidateTarget(Type elementType)
    {
        if (TargetType?.IsAssignableFrom(elementType) == false)
        {
            throw new InvalidOperationException("The style target type is incompatible with the element.");
        }

        if (BasedOn?.TargetType is not { } baseType || TargetType is not { } targetType || baseType.IsAssignableFrom(targetType))
        {
            return;
        }

        throw new InvalidOperationException("The base style target type is incompatible with the derived style.");
    }
}
