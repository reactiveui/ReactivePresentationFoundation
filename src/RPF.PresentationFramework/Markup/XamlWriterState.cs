// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Describes possible writing states for a custom XAML writer.</summary>
public enum XamlWriterState
{
    /// <summary>The <c>System.Windows.Markup.XamlWriter</c> has started its operation.</summary>
    Starting = 0,

    /// <summary>The <c>System.Windows.Markup.XamlWriter</c> has completed its operation.</summary>
    Finished = 1,
}
