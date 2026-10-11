// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Creates ActiveX controls for hosts; the Windows backend registers one. This interface is an RPF addition to WPF.</summary>
public interface IActiveXControlProvider
{
    /// <summary>Creates the control object of a class and the site that serves it.</summary>
    /// <param name="clsid">The class identifier of the control.</param>
    /// <param name="owner">The host the site reports to.</param>
    /// <returns>The control, in the loaded state.</returns>
    IActiveXControl CreateControl(Guid clsid, IActiveXControlOwner owner);
}
