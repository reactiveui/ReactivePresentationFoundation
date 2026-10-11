// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Automation;

/// <summary>The kinds of handlers a client registers.</summary>
internal enum EventKind
{
    /// <summary>A handler of an automation event.</summary>
    Automation,

    /// <summary>A handler of property changes.</summary>
    Property,

    /// <summary>A handler of structure changes.</summary>
    Structure,

    /// <summary>A handler of focus changes.</summary>
    Focus,
}
