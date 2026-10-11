// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Orders existing value layers when a target write supersedes an expression request.</summary>
internal enum ExpressionValuePriority
{
    /// <summary>A local assignment or an explicit effective-value request.</summary>
    Local,

    /// <summary>A parent template trigger assignment.</summary>
    ParentTemplateTrigger,

    /// <summary>A template attribute or expression assignment.</summary>
    Template,

    /// <summary>A style trigger assignment.</summary>
    StyleTrigger,

    /// <summary>A control template trigger assignment.</summary>
    TemplateTrigger,

    /// <summary>A style setter assignment.</summary>
    Style,

    /// <summary>An inherited assignment.</summary>
    Inherited,
}
