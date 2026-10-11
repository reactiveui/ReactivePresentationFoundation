// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Queries ambient type or member metadata from inside a retrieved frame.</summary>
public sealed class XamlGetObjectCompletionParityAmbientExtension : MarkupExtension
{
    /// <summary>Gets or sets whether to request metadata unique to the runtime type.</summary>
    public bool QueryDerived { get; set; }

    /// <summary>Gets or sets whether to query an ambient property instead of an ambient object.</summary>
    public bool QueryProperty { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        var ambient = (IAmbientProvider?)serviceProvider.GetService(typeof(IAmbientProvider))
            ?? throw new InvalidOperationException("The writer did not supply its ambient provider.");
        var schemaProvider = (IXamlSchemaContextProvider?)serviceProvider.GetService(typeof(IXamlSchemaContextProvider))
            ?? throw new InvalidOperationException("The writer did not supply its schema context.");
        var type = schemaProvider.SchemaContext.GetXamlType(QueryDerived
            ? typeof(XamlGetObjectCompletionParityAmbientDerived)
            : typeof(XamlGetObjectCompletionParityAmbientBase));
        if (!QueryProperty)
        {
            return ambient.GetFirstAmbientValue(type)!;
        }

        var name = QueryDerived ? nameof(XamlGetObjectCompletionParityAmbientDerived.DerivedValue) : nameof(XamlGetObjectCompletionParityAmbientBase.BaseValue);
        return ambient.GetFirstAmbientValue(null, type.GetMember(name))?.Value!;
    }
}
