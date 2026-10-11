// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides inherited entry to actual control-template application.</summary>
public partial class FrameworkElement
{
    /// <summary>Builds the current supported template tree if this element needs one.</summary>
    /// <returns>Whether this call installed a current template root.</returns>
    public bool ApplyTemplate()
    {
        VerifyAccess();
        return ApplyTemplateCore();
    }

    /// <summary>Dispatches actual template construction to the owning control implementation.</summary>
    /// <returns>False for a plain framework element, which has no supported control template.</returns>
    internal virtual bool ApplyTemplateCore() => false;
}
