// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Resolves a named object or requests its forward-reference token from the active XAML service.</summary>
[ContentProperty("Name")]
public class Reference : MarkupExtension
{
    /// <summary>The name supplied by construction, assignment or a service callback.</summary>
    private string? _name;

    /// <summary>Initializes a new instance of the <see cref="Reference"/> class without a name.</summary>
    public Reference()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Reference"/> class with the supplied name.</summary>
    /// <param name="name">The name to resolve, including null before initialization.</param>
#nullable disable annotations
    public Reference(string name)
#nullable restore annotations
    {
        _name = name;
    }

    /// <summary>Gets or sets the name requested from the active resolver.</summary>
    [ConstructorArgument("name")]
#nullable disable annotations
    public string Name
#nullable restore annotations
    {
        get => _name;
        set => _name = value;
    }

    /// <summary>Returns the resolved object or the resolver's direct-assignment fixup token.</summary>
    /// <param name="serviceProvider">The provider supplying <see cref="IXamlNameResolver"/>.</param>
    /// <returns>The resolved object or opaque provider token, including a possible null token.</returns>
#nullable disable annotations
    public override object ProvideValue(IServiceProvider serviceProvider)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        if (serviceProvider.GetService(typeof(IXamlNameResolver)) is not IXamlNameResolver resolver)
        {
            throw new InvalidOperationException("Reference requires an IXamlNameResolver service.");
        }

        if (string.IsNullOrEmpty(_name))
        {
            throw new InvalidOperationException("Reference requires a name before ProvideValue is called.");
        }

        // Service callbacks may change Name. A failed lookup requests the current name,
        // including null; the resolver owns token policy and any later settlement.
        var value = resolver.Resolve(_name);
        if (value is not null)
        {
            return value;
        }

        string[] names = [_name];
        return resolver.GetFixupToken(names, canAssignDirectly: true);
    }
}
