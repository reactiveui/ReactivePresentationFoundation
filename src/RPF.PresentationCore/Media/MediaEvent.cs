// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>An immutable ordered event; providers bound diagnostics and omit URI credentials.</summary>
/// <param name="Kind">The notification kind.</param>
/// <param name="Snapshot">State visible before the managed event is raised.</param>
/// <param name="Error">Required for Failed, otherwise absent.</param>
/// <param name="ScriptCommandType">Required for ScriptCommand: the type of the embedded command, such as TEXT or URL; otherwise absent.</param>
/// <param name="ScriptCommandParameter">The parameter of the embedded command for ScriptCommand; otherwise absent.</param>
public sealed record MediaEvent(MediaEventKind Kind, MediaSnapshot Snapshot, Exception? Error = null, string? ScriptCommandType = null, string? ScriptCommandParameter = null);
