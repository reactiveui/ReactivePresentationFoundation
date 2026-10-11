// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Dynamic;

#nullable disable annotations
namespace System.Windows.Interop;

/// <summary>Enables scripting against the HTML DOM for browser-hosted applications; deprecated and inert as in WPF on .NET.</summary>
/// <remarks>Every member reports that it did not handle the operation, so dynamic call sites throw as they do in WPF.</remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1181", Justification = "The WPF contract overrides every dynamic operation, each returning false.")]
public sealed class DynamicScriptObject : DynamicObject
{
    /// <summary>Initializes a new instance of the <see cref="DynamicScriptObject"/> class; kept internal as in WPF.</summary>
    [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Dynamic objects create call sites, which may need run-time code generation.")]
    internal DynamicScriptObject()
    {
    }

    /// <inheritdoc/>
    public override bool TryInvokeMember(InvokeMemberBinder binder, object[] args, out object result)
    {
        result = null;
        return false;
    }

    /// <inheritdoc/>
    public override bool TryGetMember(GetMemberBinder binder, out object result)
    {
        result = null;
        return false;
    }

    /// <inheritdoc/>
    public override bool TrySetMember(SetMemberBinder binder, object value) => false;

    /// <inheritdoc/>
    public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object result)
    {
        result = null;
        return false;
    }

    /// <inheritdoc/>
    public override bool TrySetIndex(SetIndexBinder binder, object[] indexes, object value) => false;

    /// <inheritdoc/>
    public override bool TryInvoke(InvokeBinder binder, object[] args, out object result)
    {
        result = null;
        return false;
    }

    /// <inheritdoc/>
    public override string ToString() => string.Empty;
}
#nullable restore annotations
