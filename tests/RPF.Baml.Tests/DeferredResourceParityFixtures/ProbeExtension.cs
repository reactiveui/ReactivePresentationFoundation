// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Markup;
using System.Xaml;

namespace DeferredFixture;

/// <summary>A root markup extension that records its native writer services.</summary>
public sealed class ProbeExtension : MarkupExtension
{
    /// <summary>Gets the returned resource instance.</summary>
    public static object Sentinel { get; } = new();

    /// <summary>Gets or sets whether the target service was provided.</summary>
    public static bool HasTarget { get; set; }

    /// <summary>Gets or sets the target object observed during the callback.</summary>
    public static object? TargetObject { get; set; }

    /// <summary>Gets or sets the target property observed during the callback.</summary>
    public static object? TargetProperty { get; set; }

    /// <summary>Gets or sets the received root object.</summary>
    public static object? Root { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var target = serviceProvider.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
        HasTarget = target is not null;
        TargetObject = target?.TargetObject;
        TargetProperty = target?.TargetProperty;
        Root = (serviceProvider.GetService(typeof(IRootObjectProvider)) as IRootObjectProvider)?.RootObject;
        return Sentinel;
    }
}
