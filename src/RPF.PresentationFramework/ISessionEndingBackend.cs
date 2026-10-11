// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Connects <c>Application.SessionEnding</c> to the session manager of the operating system. This interface is an RPF addition to WPF.</summary>
public interface ISessionEndingBackend
{
    /// <summary>Starts or stops listening for the end of the session.</summary>
    /// <param name="wanted">True while the application has a handler of <c>Application.SessionEnding</c>.</param>
    void Listen(bool wanted);
}
