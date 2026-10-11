// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Threading;

namespace DeferredFixture;

/// <summary>Retains isolated converter observations for one deferred-resource test.</summary>
internal sealed class DeferrableContentBridgeIntegrationCustomConverterState
{
    /// <summary>The current asynchronous test state.</summary>
    private static readonly AsyncLocal<DeferrableContentBridgeIntegrationCustomConverterState?> Active = new();

    /// <summary>Gets or sets the current asynchronous test state.</summary>
    internal static DeferrableContentBridgeIntegrationCustomConverterState? Current
    {
        get => Active.Value;
        set => Active.Value = value;
    }

    /// <summary>Gets or sets the resource construction count.</summary>
    internal int ProbeConstructions { get; set; }

    /// <summary>Gets or sets the converter construction count.</summary>
    internal int ConverterConstructions { get; set; }

    /// <summary>Gets or sets the conversion count.</summary>
    internal int Conversions { get; set; }

    /// <summary>Gets or sets the setter count.</summary>
    internal int SetterCalls { get; set; }

    /// <summary>Gets or sets the converter input.</summary>
    internal object? Input { get; set; }

    /// <summary>Gets or sets the converter context.</summary>
    internal ITypeDescriptorContext? Context { get; set; }

    /// <summary>Gets or sets the conversion culture.</summary>
    internal CultureInfo? Culture { get; set; }

    /// <summary>Gets or sets the provider's actual target.</summary>
    internal object? Target { get; set; }

    /// <summary>Gets or sets the provider's actual target property.</summary>
    internal object? TargetProperty { get; set; }

    /// <summary>Gets or sets the failure to raise while converting.</summary>
    internal Exception? Failure { get; set; }
}
