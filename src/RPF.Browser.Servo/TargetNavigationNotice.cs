// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Describes an actual native browsing-context navigation transition.</summary>
/// <param name="IsRoot">Whether the target is the root browsing context.</param>
/// <param name="ContextId">The native target browsing-context identity.</param>
/// <param name="FinalUri">The actual target URI after redirects.</param>
/// <param name="Outcome">The native transition or terminal outcome.</param>
internal sealed record TargetNavigationNotice(bool IsRoot, string ContextId, string FinalUri, string Outcome);
