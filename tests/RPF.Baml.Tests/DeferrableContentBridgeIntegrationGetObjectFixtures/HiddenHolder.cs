// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Declares the serialized Child owner independently of the hidden derived member.</summary>
public class HiddenHolder
{
    /// <summary>Initializes a new instance of the <see cref="HiddenHolder"/> class.</summary>
    /// <param name="depth">The number of preinitialized child levels.</param>
    protected HiddenHolder(int depth)
    {
        OriginalBaseChild = depth > 0 ? new(depth - 1) : null;
    }

    /// <summary>Gets or sets the base getter invocation count.</summary>
    public static int BaseGets { get; set; }

    /// <summary>Gets or sets the base setter invocation count.</summary>
    public static int BaseSets { get; set; }

    /// <summary>Gets the constructor-created base child.</summary>
    public HiddenParent? OriginalBaseChild { get; }

    /// <summary>Gets or sets the serialized base property.</summary>
    public HiddenParent? Child
    {
        get
        {
            BaseGets++;
            return field ?? OriginalBaseChild;
        }

        set
        {
            BaseSets++;
            field = value;
        }
    }
}
