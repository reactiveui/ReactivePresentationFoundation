// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Managed sideband ownership of the most recently dequeued native mouse event.</summary>
/// <param name="CaptureGeneration">The explicit native capture request generation.</param>
/// <param name="GestureGeneration">The implicit native button gesture generation.</param>
internal readonly record struct NativeMouseInputProvenance(ulong CaptureGeneration, ulong GestureGeneration);
