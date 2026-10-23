// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf MultiDataTrigger.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Markup;

namespace System.Windows;

#nullable disable annotations

/// <summary>Applies setters when all binding conditions match.</summary>
[ContentProperty(nameof(Setters))]
public sealed class MultiDataTrigger : TriggerBase, IAddChild
{
    /// <summary>The canonical diagnostic for named binding condition sources.</summary>
    private const string SourceNameMessage = "Cannot specify SourceName property for a DataTrigger or MultiDataTrigger.";

    /// <summary>The canonical diagnostic format for unsupported child text.</summary>
    private static readonly CompositeFormat InvalidTextFormat = CompositeFormat.Parse("'{0}' text cannot be added because text is not valid in this element.");

    /// <summary>The canonical diagnostic format for an unsupported child object.</summary>
    private static readonly CompositeFormat InvalidChildFormat = CompositeFormat.Parse("Parameter is unexpected type '{0}'. Expected type is '{1}'.");

    /// <summary>Retains the conditions compiled when this trigger seals.</summary>
    private Condition[] _sealedConditions;

    /// <summary>Gets the conditions that must all match.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ConditionCollection Conditions { get; } = [];

    /// <summary>Gets the setters applied when all conditions match.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public new SetterBaseCollection Setters => base.Setters;

    /// <summary>Gets the compiled conditions, or the live definitions before sealing completes.</summary>
    internal IReadOnlyList<Condition> EffectiveConditions => _sealedConditions ?? (IReadOnlyList<Condition>)Conditions;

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
                throw new ArgumentException(
                    string.Format(
                        CultureInfo.CurrentCulture,
                        InvalidTextFormat,
                        text));
            }
        }
    }

    /// <inheritdoc/>
    internal override void PrepareChildren(StyleSealContext context)
    {
        if (Conditions.Count == 0)
        {
            _sealedConditions = [];
            return;
        }

        Conditions.Seal(true);

        foreach (var condition in Conditions)
        {
            if (!string.IsNullOrEmpty(condition.SourceName))
            {
                throw new InvalidOperationException(SourceNameMessage);
            }
        }

        var snapshot = new Condition[Conditions.Count];
        Conditions.CopyTo(snapshot, 0);
        _sealedConditions = snapshot;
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
}

#nullable restore annotations
