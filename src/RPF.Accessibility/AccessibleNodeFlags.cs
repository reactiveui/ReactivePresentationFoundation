// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility;

/// <summary>Facts about an element that refine its control type.</summary>
[Flags]
internal enum AccessibleNodeFlags : uint
{
    /// <summary>No refinement.</summary>
    None = 0,

    /// <summary>The element is the application root.</summary>
    Application = 1,

    /// <summary>The element holds a password.</summary>
    Password = 2,

    /// <summary>The element is a dialog.</summary>
    Dialog = 4,

    /// <summary>The element can be checked, such as a check menu item.</summary>
    Checkable = 8,

    /// <summary>The element is a heading.</summary>
    Heading = 16,
}
