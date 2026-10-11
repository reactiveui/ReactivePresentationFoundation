// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>What a lookup of one text asks for.</summary>
/// <param name="Role">The part the text plays.</param>
/// <param name="KeepCaseAllowed">Whether a word that has to keep its capitalisation may match.</param>
/// <param name="RequiredFlag">The flag the stem has to carry for a <see cref="LookupRole.RuleLast"/> part.</param>
internal readonly record struct LookupContext(LookupRole Role, bool KeepCaseAllowed, int RequiredFlag);
