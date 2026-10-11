// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides declared visual-child hooks used by the actual visual-tree traversal.</summary>
public partial class Visual
{
    /// <summary>Gets the declared visual child count.</summary>
    internal int DeclaredVisualChildrenCount
    {
        get
        {
            VerifyAccess();
            return VisualChildrenCount;
        }
    }

    /// <summary>Gets the number of declared visual children.</summary>
    protected virtual int VisualChildrenCount => _children.Count;

    /// <summary>Stores the DeclaredVisualChild value.</summary>
    /// <param name="index">The index value.</param>
    /// <returns>The computed value.</returns>
    internal Visual DeclaredVisualChild(int index)
    {
        VerifyAccess();
        return GetVisualChild(index);
    }

    /// <summary>Returns the declared child at the supplied index.</summary>
    /// <param name="index">The index value.</param>
    /// <returns>The computed value.</returns>
#nullable disable annotations
    protected virtual Visual GetVisualChild(int index)
#nullable restore annotations
        => _children[index];
}
