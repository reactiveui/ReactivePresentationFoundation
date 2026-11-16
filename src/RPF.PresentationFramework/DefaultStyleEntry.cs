// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>A sealed theme style together with when its values take effect on an element.</summary>
/// <param name="Definition">The sealed style.</param>
/// <param name="HasTemplate">Whether the style or a style it is based on supplies a template, which waits for the theme initialization boundary.</param>
/// <param name="DeferValues">Whether every value of the style waits for the theme initialization boundary.</param>
internal sealed record DefaultStyleEntry(Style Definition, bool HasTemplate, bool DeferValues);
