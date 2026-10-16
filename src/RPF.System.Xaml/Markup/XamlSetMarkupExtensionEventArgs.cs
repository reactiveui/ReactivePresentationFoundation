// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Supplies event data for a markup extension assignment.</summary>
public class XamlSetMarkupExtensionEventArgs : XamlSetValueEventArgs
{
    /// <summary>Retains the service provider supplied for the assignment.</summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>Initializes a new instance of the <see cref="XamlSetMarkupExtensionEventArgs"/> class.</summary>
    /// <param name="member">The member being assigned.</param>
    /// <param name="value">The markup extension value.</param>
    /// <param name="serviceProvider">The service provider.</param>
    public XamlSetMarkupExtensionEventArgs(XamlMember member, MarkupExtension value, IServiceProvider serviceProvider)
        : base(member, value) => _serviceProvider = serviceProvider;

    /// <summary>Gets the markup extension being assigned.</summary>
    public MarkupExtension MarkupExtension => Value as MarkupExtension;

    /// <summary>Gets the service provider.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public IServiceProvider ServiceProvider
    {
        get => _serviceProvider;
    }

    /// <summary>Gets or sets the current callback position in the type hierarchy.</summary>
    internal XamlType CurrentType { get; set; }

    /// <summary>Gets or sets the object receiving the assignment.</summary>
    internal object TargetObject { get; set; }

    /// <summary>Invokes the handler on the next base XAML type.</summary>
    public override void CallBase()
    {
        if (CurrentType is null)
        {
            return;
        }

        var baseType = CurrentType.BaseType;
        if (baseType is null)
        {
            return;
        }

        CurrentType = baseType;
        baseType.Invoker.SetMarkupExtensionHandler?.Invoke(TargetObject, this);
    }
}
