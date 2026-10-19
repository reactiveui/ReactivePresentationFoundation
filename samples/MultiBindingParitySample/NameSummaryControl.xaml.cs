// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;
using System.Windows.Data;

namespace MultiBindingParitySample;

/// <summary>Presents inline, formatted, resource and attached-property MultiBinding targets.</summary>
public partial class NameSummaryControl : UserControl
{
    /// <summary>The number of child bindings in the reusable definition.</summary>
    private const int ReusableChildCount = 2;

    /// <summary>Initializes a new instance of the <see cref="NameSummaryControl"/> class.</summary>
    public NameSummaryControl()
    {
        InitializeComponent();
        ApplyResourceBindings();
    }

    /// <summary>Gets the independently created expression for the shared resource.</summary>
    public MultiBindingExpression? ResourceExpression => BindingOperations.GetMultiBindingExpression(ResourceName, TextBlock.TextProperty);

    /// <summary>Gets the normal converter output.</summary>
    public string Normal => NormalName.Text;

    /// <summary>Gets the last-first converter output.</summary>
    public string LastFirst => LastFirstName.Text;

    /// <summary>Gets the format-only output.</summary>
    public string Formatted => FormattedName.Text;

    /// <summary>Gets the culture-specific converter output.</summary>
    public string Cultured => CultureName.Text;

    /// <summary>Gets the parent fallback output.</summary>
    public string Fallback => FallbackName.Text;

    /// <summary>Gets the parent null-policy output.</summary>
    public string Alias => NullableName.Text;

    /// <summary>Gets the output containing an explicit OneTime child.</summary>
    public string Frozen => OneTimeName.Text;

    /// <summary>Gets the attached row selected by the aggregate.</summary>
    public int AttachedRow => Grid.GetRow(LayoutMarker);

    /// <summary>Refreshes the aggregate and its explicit OneTime child.</summary>
    public void RefreshOneTime() => BindingOperations.GetMultiBindingExpression(OneTimeName, TextBlock.TextProperty)?.UpdateTarget();

    /// <summary>Applies one keyed definition to two independently owned target expressions.</summary>
    public void ApplyResourceBindings()
    {
        var definition = (MultiBinding)FindResource("ReusableName");
        _ = BindingOperations.SetBinding(ResourceName, TextBlock.TextProperty, definition);
        _ = BindingOperations.SetBinding(ResourceMirror, TextBlock.TextProperty, definition);
    }

    /// <summary>Checks getters, definition identity and expression independence.</summary>
    /// <param name="expected">The expected resource output.</param>
    /// <returns>Whether both targets and every getter agree.</returns>
    public bool MatchesResource(string expected)
    {
        var definition = (MultiBinding)FindResource("ReusableName");
        var expression = ResourceExpression;
        if (ResourceName.Text != expected || ResourceMirror.Text != expected || expression?.BindingExpressions.Count != ReusableChildCount)
        {
            return false;
        }

        return MatchesResourceDefinition(definition, expression);
    }

    /// <summary>Clears one expression and installs a visible local value.</summary>
    public void ClearResourceBinding()
    {
        BindingOperations.ClearBinding(ResourceName, TextBlock.TextProperty);
        ResourceName.Text = "Detached";
    }

    /// <summary>Checks that clearing retired only the chosen target.</summary>
    /// <param name="expectedMirror">The surviving target output.</param>
    /// <returns>Whether the detached target stayed local and its sibling remained live.</returns>
    public bool MatchesDetached(string expectedMirror) => ResourceName.Text == "Detached" && ResourceMirror.Text == expectedMirror &&
        !BindingOperations.IsDataBound(ResourceName, TextBlock.TextProperty) &&
        BindingOperations.GetMultiBinding(ResourceName, TextBlock.TextProperty) is null &&
        BindingOperations.GetBindingExpressionBase(ResourceName, TextBlock.TextProperty) is null;

    /// <summary>Checks the binding APIs for one resource-backed expression.</summary>
    /// <param name="definition">The shared resource definition.</param>
    /// <param name="expression">The expression attached to the primary target.</param>
    /// <returns>Whether all binding inspection APIs retain canonical identities.</returns>
    private bool MatchesResourceDefinition(MultiBinding definition, MultiBindingExpression expression) =>
        !ReferenceEquals(expression, BindingOperations.GetMultiBindingExpression(ResourceMirror, TextBlock.TextProperty)) &&
            ReferenceEquals(definition, expression.ParentMultiBinding) &&
            ReferenceEquals(definition, BindingOperations.GetMultiBinding(ResourceName, TextBlock.TextProperty)) &&
            ReferenceEquals(definition, BindingOperations.GetBindingBase(ResourceName, TextBlock.TextProperty)) &&
            ReferenceEquals(expression, BindingOperations.GetBindingExpressionBase(ResourceName, TextBlock.TextProperty)) &&
            BindingOperations.GetBinding(ResourceName, TextBlock.TextProperty) is null &&
            BindingOperations.GetBindingExpression(ResourceName, TextBlock.TextProperty) is null &&
            BindingOperations.IsDataBound(ResourceName, TextBlock.TextProperty);
}
