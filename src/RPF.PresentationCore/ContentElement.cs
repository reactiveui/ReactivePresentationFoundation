// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides dependency properties for nonvisual content.</summary>
public partial class ContentElement : DependencyObject
{
    /// <summary>Gets or sets the nonvisual parent association owned by this element.</summary>
    internal DependencyObject? ContentParent
    {
        get
        {
            VerifyAccess();
            return field;
        }

        set
        {
            VerifyAccess();
            field = value;
        }
    }
}
