// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optional capability for disambiguating active dialog owners by native keyboard focus.</summary>
/// <remarks>Read this property on the host's owner thread. It reports the latest state processed by the backend.</remarks>
public interface IDialogOwnerFocusHost : IWindowHost
{
    /// <summary>Gets whether the native window or one of its popups has keyboard focus, or null when the focus state is unknown.</summary>
    bool? HasDialogOwnerFocus { get; }
}
