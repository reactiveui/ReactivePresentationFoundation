// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides the typography values of text elements.</summary>
public abstract partial class TextElement
{
    /// <summary>Gets the typography values of this element, which its children inherit.</summary>
    public Typography Typography => new(this);
}
