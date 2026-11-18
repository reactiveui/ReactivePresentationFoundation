// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/IWindowService.cs.
namespace System.Windows;

/// <summary>The service a host window gives the elements below it through the inheritable property <c>Window.IWindowServiceProperty</c>.</summary>
internal interface IWindowService
{
    /// <summary>Gets the window that hosts the elements.</summary>
    Window HostWindow { get; }
}
