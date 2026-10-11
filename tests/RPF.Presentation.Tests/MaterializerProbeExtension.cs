// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>A test-only markup extension that records unexpected construction.</summary>
public sealed class MaterializerProbeExtension : MarkupExtension
{
    /// <summary>Initializes a new instance of the <see cref="MaterializerProbeExtension"/> class.</summary>
    public MaterializerProbeExtension() => Constructions++;

    /// <summary>Gets or sets the number of constructed instances.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the number of invocations.</summary>
    public static int Invocations { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        Invocations++;
        return "unexpected";
    }
}
