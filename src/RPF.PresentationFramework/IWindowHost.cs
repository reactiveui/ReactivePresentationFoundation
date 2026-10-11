// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides i window host behavior.</summary>
public interface IWindowHost : IDisposable
{
    /// <summary>Gets the is open.</summary>
    bool IsOpen { get; }

    /// <summary>Gets or sets the topmost.</summary>
    bool Topmost { get; set; }

    /// <summary>Performs the show operation.</summary>
    void Show();

    /// <summary>Performs the pump operation.</summary>
    void Pump();

    /// <summary>Performs the invalidate operation.</summary>
    void Invalidate();
}
