// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.ContentAlignment.Measurements;

/// <summary>Records actual thread allocation and elapsed timestamp ticks.</summary>
/// <param name="AllocatedBytes">The measured allocated bytes.</param>
/// <param name="ElapsedTicks">The measured elapsed timestamp ticks.</param>
/// <param name="TimestampFrequency">The timer frequency.</param>
internal readonly record struct Sample(long AllocatedBytes, long ElapsedTicks, long TimestampFrequency);
