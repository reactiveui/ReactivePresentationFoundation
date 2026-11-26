// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>The actual child-process outcome and its retained observation journal.</summary>
/// <param name="Outcome">The actual termination reason.</param>
/// <param name="ExitCode">The child exit code after it has been joined.</param>
/// <param name="Transcript">The recorded native dialog and dispatcher observations.</param>
/// <param name="ReceiptPath">The new temporary receipt retained for inspection.</param>
internal sealed record FolderShutdownResult(FolderShutdownOutcome Outcome, int ExitCode, string Transcript, string ReceiptPath);
