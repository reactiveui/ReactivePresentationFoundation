// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Assigns a dependency property through a style.</summary>
public class Setter : SetterBase
{
    /// <summary>Initializes a new instance of the <see cref = "Setter"/> class.</summary>
    public Setter()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Setter"/> class.</summary>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The assigned property value.</param>
    public Setter(DependencyProperty property, object? value)
    {
        ArgumentNullException.ThrowIfNull(property);
        Property = property;
        Value = value;
    }

    /// <summary>Initializes a new instance of the <see cref="Setter"/> class.</summary>
    /// <param name="property">The property to assign.</param>
    /// <param name="value">The assigned value.</param>
    /// <param name="targetName">The target element name.</param>
    public Setter(DependencyProperty property, object? value, string? targetName)
        : this(property, value) => TargetName = targetName;

    /// <summary>Gets or sets the dependency property.</summary>
    [MaybeNull]
    public DependencyProperty Property
    {
        get;
        set
        {
            CheckSealed();
            ArgumentNullException.ThrowIfNull(value);
            if (value.ReadOnly)
            {
                throw new ArgumentException("A setter cannot assign a read-only dependency property.", nameof(value));
            }

            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = null!;

    /// <summary>Gets or sets the assigned value.</summary>
    public object? Value
    {
        get;
        set
        {
            CheckSealed();
            if (ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                throw new ArgumentException("A setter cannot assign UnsetValue.", nameof(value));
            }

            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the name of the template element to update.</summary>
    public string? TargetName
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Rejects an unsupported per-target expression even for object-typed properties.</summary>
    /// <param name="value">The captured setter value.</param>
    internal static void ValidateExpressionSupport(object? value)
    {
        if (value is not Data.BindingBase)
        {
            return;
        }

        throw new NotSupportedException("Binding values in setters require unsupported per-target style expressions.");
    }

    /// <inheritdoc/>
    internal override void ValidateSeal()
    {
        var property = Property ?? throw new InvalidOperationException("A setter requires a dependency property.");
        ValidateExpressionSupport(Value);

        if (ReferenceEquals(Value, DependencyProperty.UnsetValue) || !property.IsValidValue(Value))
        {
            throw new ArgumentException("A setter value is invalid for the dependency property.");
        }

        if (Value is not Freezable { IsFrozen: false } freezable)
        {
            return;
        }

        if (!freezable.CanFreeze)
        {
            throw new NotSupportedException("A setter value that cannot be frozen requires unsupported per-instance value creation.");
        }

        freezable.Freeze();
    }
}
