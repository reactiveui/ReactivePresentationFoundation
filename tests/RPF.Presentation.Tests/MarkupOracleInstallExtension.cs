// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Installs and returns either a raw local value or a binding expression.</summary>
public sealed class MarkupOracleInstallExtension : MarkupExtension
{
    /// <summary>Gets a stable raw value.</summary>
    public static object Token { get; } = new();

    /// <summary>Gets or sets whether the extension returns a binding expression.</summary>
    public static bool ReturnExpression { get; set; }

    /// <summary>Gets or sets whether to return a newly installed binding's current value.</summary>
    public static bool ReturnBindingValue { get; set; }

    /// <summary>Gets or sets whether to throw after setting the local value.</summary>
    public static bool ThrowAfterSet { get; set; }

    /// <summary>Gets or sets the source for the direct binding oracle.</summary>
    public static object? BindingSource { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var target = (IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!;
        var owner = (DependencyObject)target.TargetObject;
        var property = (DependencyProperty)target.TargetProperty;
        if (ReturnExpression || ReturnBindingValue)
        {
            var expression = BindingOperations.SetBinding(owner, property, new Binding { Source = Token });
            return ReturnExpression ? expression : owner.GetValue(property);
        }

        owner.SetValue(property, Token);
        if (ThrowAfterSet)
        {
            throw new InvalidOperationException("extension failure");
        }

        return Token;
    }
}
