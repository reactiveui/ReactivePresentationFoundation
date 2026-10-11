// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Exposes a constructor-owned generic list to compiled collection replay.</summary>
public sealed class WritableInterfaceParent
{
    /// <summary>Initializes a new instance of the <see cref="WritableInterfaceParent"/> class.</summary>
    public WritableInterfaceParent() => Constructions++;

    /// <summary>Gets or sets the observed constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the observed getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets or sets the observed setter count.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets or sets the number of scalar property assignments.</summary>
    public static int LabelSetterCalls { get; set; }

    /// <summary>Gets or sets whether the collection getter returns null.</summary>
    public static bool ReturnNull { get; set; }

    /// <summary>Gets or sets whether the collection getter throws.</summary>
    public static bool ThrowGetter { get; set; }

    /// <summary>Gets the list retained independently from its replay property.</summary>
    public List<WritableListNode> OriginalChildren { get; } = new();

    /// <summary>Gets or sets the writable collection populated by the SDK fixture.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The genuine SDK-compiled WPF fixture requires a writable collection property; setter calls distinguish retrieval from replacement.")]
    public IList<WritableListNode> Children
    {
        get
        {
            GetterCalls++;
            if (ThrowGetter)
            {
                throw new InvalidOperationException("collection getter failure");
            }

            return ReturnNull ? null! : OriginalChildren;
        }

        set
        {
            SetterCalls++;
            OriginalChildren.Clear();
            OriginalChildren.AddRange(value);
        }
    }

    /// <summary>Gets or sets the scalar serialized after the collection closes.</summary>
    public string? Label
    {
        get;
        set
        {
            LabelSetterCalls++;
            field = value;
        }
    }
}
