// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf DataTrigger.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

#nullable disable annotations

/// <summary>Applies setters when a binding matches a value.</summary>
[ContentProperty(nameof(Setters))]
[XamlSetMarkupExtension(nameof(ReceiveMarkupExtension))]
public class DataTrigger : TriggerBase, IAddChild
{
    /// <summary>The canonical diagnostic for a sealed data trigger.</summary>
    private const string SealedMessage = "After a 'DataTrigger' is in use (sealed), it cannot be modified.";

    /// <summary>The canonical diagnostic format for unsupported condition markup.</summary>
    private static readonly CompositeFormat MarkupValueFormat = CompositeFormat.Parse("'{0}' is not a valid trigger condition.");

    /// <summary>The canonical diagnostic format for unsupported child text.</summary>
    private static readonly CompositeFormat InvalidTextFormat = CompositeFormat.Parse("'{0}' text cannot be added because text is not valid in this element.");

    /// <summary>The canonical diagnostic format for an unsupported child object.</summary>
    private static readonly CompositeFormat InvalidChildFormat = CompositeFormat.Parse("Parameter is unexpected type '{0}'. Expected type is '{1}'.");

    /// <summary>Retains the binding and comparison value compiled after setters seal.</summary>
    private (BindingBase Binding, object Value)? _sealedCondition;

    /// <summary>Gets or sets the observed binding declaration.</summary>
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public BindingBase Binding
    {
        get;
        set
        {
            CheckConditionMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the matching value.</summary>
    [DependsOn(nameof(Binding))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public object Value
    {
        get;
        set
        {
            CheckConditionMutable();
            field = ValidateValue(value);
            ResourceDictionary.AdvanceVersion();
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets the setters applied when this trigger matches.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public new SetterBaseCollection Setters => base.Setters;

    /// <summary>Gets the compiled binding, or the live declaration before sealing.</summary>
    internal BindingBase EffectiveBinding => _sealedCondition is { } condition ? condition.Binding : Binding;

    /// <summary>Gets the compiled comparison value, or the live value before sealing.</summary>
    internal object EffectiveValue => _sealedCondition is { } condition ? condition.Value : Value;

    /// <summary>Captures binding declarations assigned through XAML.</summary>
    /// <param name="targetObject">The object receiving the assignment.</param>
    /// <param name="eventArgs">The markup extension assignment data.</param>
    public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetObject);
        ArgumentNullException.ThrowIfNull(eventArgs);
        if (targetObject is DataTrigger trigger && eventArgs.Member.Name == nameof(Binding) &&
            eventArgs.MarkupExtension is BindingBase binding)
        {
            trigger.Binding = binding;
            eventArgs.Handled = true;
        }
        else
        {
            eventArgs.CallBase();
        }
    }

    /// <summary>Adds a setter to the trigger's content collection.</summary>
    /// <param name="value">The setter to add.</param>
    void IAddChild.AddChild(object value) => Setters.Add(CheckChildIsSetter(value));

    /// <summary>Accepts whitespace between setter elements.</summary>
    /// <param name="text">The text supplied by the XAML reader.</param>
    void IAddChild.AddText(string text)
    {
        if (text is null)
        {
            return;
        }

        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                throw new ArgumentException(string.Format(
                    CultureInfo.CurrentCulture,
                    InvalidTextFormat,
                    text));
            }
        }
    }

    /// <inheritdoc/>
    internal override void SealAfterSetters()
    {
        StyleSealContext.SealValue(Value);
        _sealedCondition = (Binding, Value);
    }

    /// <summary>Checks the setter content accepted by the canonical child interface.</summary>
    /// <param name="o">The child supplied by the reader.</param>
    /// <returns>The accepted setter.</returns>
    private static Setter CheckChildIsSetter(object o)
    {
        ArgumentNullException.ThrowIfNull(o);
        if (o is not Setter setter)
        {
            throw new ArgumentException(
                string.Format(
                    CultureInfo.CurrentCulture,
                    InvalidChildFormat,
                    o.GetType(),
                    typeof(Setter)),
                nameof(o));
        }

        return setter;
    }

    /// <summary>Rejects expressions and markup extensions without changing the previous value.</summary>
    /// <param name="value">The proposed comparison value.</param>
    /// <returns>The accepted literal value.</returns>
    private static object ValidateValue(object value)
    {
        if (value is MarkupExtension)
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                MarkupValueFormat,
                value.GetType().Name));
        }

        if (value is Expression)
        {
            throw new ArgumentException("Expression type is not a valid trigger condition.");
        }

        return value;
    }

    /// <summary>Checks sealing before inspecting a proposed condition value.</summary>
    private void CheckConditionMutable()
    {
        if (_sealedCondition is not null)
        {
            throw new InvalidOperationException(SealedMessage);
        }

        CheckMutable();
    }
}

#nullable restore annotations
