// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Records child construction and ordered collection content.</summary>
public sealed class WritableListNode
{
    /// <summary>Initializes a new instance of the <see cref="WritableListNode"/> class.</summary>
    public WritableListNode() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets whether the compiled label setter throws.</summary>
    public static bool ThrowLabelSetter { get; set; }

    /// <summary>Gets or sets the number of label setter entries.</summary>
    public static int LabelSetterCalls { get; set; }

    /// <summary>Gets or sets the compiled scalar label.</summary>
    public string? Label
    {
        get;
        set
        {
            LabelSetterCalls++;
            if (ThrowLabelSetter)
            {
                throw new InvalidOperationException("compiled label setter failure");
            }

            field = value;
        }
    }
}
