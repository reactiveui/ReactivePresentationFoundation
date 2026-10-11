// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Describes the status of a binding.</summary>
public enum BindingStatus
{
    /// <summary>The binding has not yet been attached to its target property.</summary>
    Unattached = 0,

    /// <summary>The binding has not been activated.</summary>
    Inactive = 1,

    /// <summary>The binding has been successfully activated. This means that the binding has been attached to its binding target (target) property and has located the binding source (source),
    /// resolved the <see langword="Path" /> and/or <see langword="XPath" />, and begun transferring values.</summary>
    Active = 2,

    /// <summary>The binding has been detached from its target property.</summary>
    Detached = 3,

    /// <summary>The binding is waiting for an asynchronous operation to complete.</summary>
    AsyncRequestPending = 4,

    /// <summary>The binding was unable to resolve the source path.</summary>
    PathError = 5,

    /// <summary>The binding could not successfully return a source value to update the target value. For more information, see <c>System.Windows.Data.BindingBase.FallbackValue</c>.</summary>
    UpdateTargetError = 6,

    /// <summary>The binding was unable to send the value to the source property.</summary>
    UpdateSourceError = 7,
}
