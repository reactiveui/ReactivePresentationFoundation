// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Reports inherited and local namespace mappings through the writer service.</summary>
public sealed class XamlGetObjectCompletionParityScopeExtension : MarkupExtension
{
    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        var resolver = (IXamlNamespaceResolver?)serviceProvider.GetService(typeof(IXamlNamespaceResolver))
            ?? throw new InvalidOperationException("The writer did not supply its namespace resolver.");
        return $"{resolver.GetNamespace("scope")}|{resolver.GetNamespace("local") ?? "<missing>"}";
    }
}
