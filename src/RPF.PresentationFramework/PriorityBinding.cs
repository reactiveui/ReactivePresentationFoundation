// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted in part from dotnet/wpf PriorityBinding.cs and BindingCollection.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Describes ordered bindings whose first available value supplies a target property.</summary>
[Markup.ContentProperty(nameof(Bindings))]
public class PriorityBinding : BindingBase, Markup.IAddChild
{
    /// <summary>The canonical invalid markup child diagnostic.</summary>
    private static readonly Text.CompositeFormat InvalidChildFormat = Text.CompositeFormat.Parse("'{0}' child does not have type '{1}' : '{2}'.");

    /// <summary>The canonical non-whitespace content diagnostic.</summary>
    private static readonly Text.CompositeFormat InvalidTextFormat = Text.CompositeFormat.Parse("'{0}' text cannot be added because text is not valid in this element.");

    /// <summary>The owned collection of single-source binding definitions.</summary>
    private BindingCollection? _bindings;

#nullable disable annotations
    /// <summary>Gets the ordered child bindings.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<BindingBase> Bindings => _bindings ??= new(this);

    /// <inheritdoc/>
    void Markup.IAddChild.AddChild(object value)
    {
        if (value is BindingBase binding)
        {
            Bindings.Add(binding);
            return;
        }

        throw new ArgumentException(
            string.Format(Globalization.CultureInfo.CurrentCulture, InvalidChildFormat, GetType().Name, nameof(BindingBase), value.GetType().FullName),
            nameof(value));
    }

    /// <inheritdoc/>
    void Markup.IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException(string.Format(Globalization.CultureInfo.CurrentCulture, InvalidTextFormat, text));
    }

#nullable restore annotations
    /// <summary>Reports whether the child collection participates in serialization.</summary>
    /// <returns>Whether at least one child binding is present.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBindings() => Bindings.Count != 0;

    /// <inheritdoc/>
    internal override BindingExpressionBase CreateExpression(FrameworkElement target, DependencyProperty property, bool template) =>
        new PriorityBindingExpression(target, property, this, template, GetSealedBindings());

    /// <inheritdoc/>
    internal override BindingExpressionBase? CreateNonvisualExpression(DependencyObject target, DependencyProperty property)
    {
        ValidateForTarget(target, property);
        var children = GetSealedBindings();
        PriorityBindingExpression.ValidateNonvisualChildren(target, property, children);
        return new PriorityBindingExpression(target, property, this, false, children);
    }

    /// <summary>Seals the parent before taking the ordered child definition snapshot.</summary>
    /// <returns>The child definitions used by a targeted or untargeted expression.</returns>
    internal Binding[] GetSealedBindings()
    {
        SealDefinition();
        var children = new Binding[Bindings.Count];
        for (var index = 0; index < children.Length; index++)
        {
            children[index] = (Binding)Bindings[index];
        }

        return children;
    }

    /// <summary>Preserves the canonical validation order for child collection changes.</summary>
    /// <param name="owner">The definition controlling collection mutability.</param>
    private sealed class BindingCollection(PriorityBinding owner) : Collection<BindingBase>
    {
        /// <summary>The canonical invalid collection child diagnostic.</summary>
        private static readonly Text.CompositeFormat InvalidItemFormat = Text.CompositeFormat.Parse("BindingCollection does not support items of type {0}. Only Binding is allowed.");

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            CheckMutable();
            base.ClearItems();
        }

        /// <inheritdoc/>
        protected override void InsertItem(int index, BindingBase item)
        {
            ValidateItem(item);
            CheckMutable();
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            CheckMutable();
            base.RemoveItem(index);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, BindingBase item)
        {
            ValidateItem(item);
            CheckMutable();
            base.SetItem(index, item);
        }

        /// <summary>Validates a child before considering whether the collection is sealed.</summary>
        /// <param name="item">The requested child binding.</param>
        private static void ValidateItem(BindingBase item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item is Binding)
            {
                return;
            }

            throw new NotSupportedException(string.Format(Globalization.CultureInfo.CurrentCulture, InvalidItemFormat, item.GetType().Name));
        }

        /// <summary>Rejects valid collection changes after attachment.</summary>
        private void CheckMutable() => owner.CheckSealed();
    }
}
