// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FluentThemeState.cs.
namespace System.Windows;

/// <summary>The theme mode that is applied and whether it uses the light colors.</summary>
/// <param name="ThemeMode">The theme mode.</param>
/// <param name="UseLightColors">Whether the light colors are in use.</param>
/// <param name="AccentColor">The accent color of the system that the dictionary was built with.</param>
internal readonly record struct FluentThemeState(ThemeModeKind ThemeMode, bool UseLightColors, Color AccentColor);
