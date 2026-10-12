// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines dependency-property defaults for compatible elements.</summary>
public sealed class Style
{
    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    public Style()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Style"/> class.</summary>
    /// <param name = "targetType">The targetType value.</param>
    public Style(Type targetType)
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
    public Type? TargetType
    {
        get;
        set
        {
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the inherited style.</summary>
    public Style? BasedOn
    {
        get;
        set
        {
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets property setters in application order.</summary>
    public Collection<Setter> Setters { get; } = new StyleMutationCollection<Setter>();

    /// <summary>Gets the triggers evaluated after style setters.</summary>
    public TriggerCollection Triggers { get; } = [];

    /// <summary>Validates and collects one setter.</summary>
    /// <param name = "setter">The setter.</param>
    /// <param name = "values">The effective setter values.</param>
    internal static void AddSetterValue(Setter setter, Dictionary<DependencyProperty, object?> values)
    {
        if (setter.TargetName is not null)
        {
            throw new InvalidOperationException("Named setter targets require a control template.");
        }

        var property = setter.Property ?? throw new InvalidOperationException("A setter requires a dependency property.");
        if (setter.Value is not null && !property.PropertyType.IsInstanceOfType(setter.Value))
        {
            throw new ArgumentException("A setter value does not match the dependency property type.");
        }

        values[property] = setter.Value;
    }

    /// <summary>Collects inherited and local setters with cycle and target validation.</summary>
    /// <param name = "elementType">The element type.</param>
    /// <param name = "visited">The current inheritance path.</param>
    /// <param name = "values">The effective setter values.</param>
    internal void CollectValues(Type elementType, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values)
    {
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
            ValidateTrigger(trigger);
        }

        _ = visited.Remove(this);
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
    private static void ValidateTrigger(TriggerBase trigger)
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

        foreach (var setter in trigger.Setters)
        {
            var property = setter.Property ?? throw new InvalidOperationException("A trigger setter requires a dependency property.");
            if (setter.Value is not null && !property.PropertyType.IsInstanceOfType(setter.Value))
            {
                throw new ArgumentException("A trigger setter value does not match the dependency property type.");
            }
        }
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
