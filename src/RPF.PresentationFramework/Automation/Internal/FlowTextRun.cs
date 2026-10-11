// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Automation;

/// <summary>A stretch of text whose formatting comes from one element.</summary>
/// <param name="Start">The offset of the first character.</param>
/// <param name="End">The offset after the last character.</param>
/// <param name="Source">The element whose properties format the stretch.</param>
internal readonly record struct FlowTextRun(int Start, int End, DependencyObject Source);
