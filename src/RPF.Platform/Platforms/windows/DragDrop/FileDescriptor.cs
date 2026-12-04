// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>One file of a <c>FILEGROUPDESCRIPTORW</c>: its name and the properties it states.</summary>
/// <param name="Name">The file name, at most 259 characters; the shell takes it relative to the drop folder.</param>
/// <param name="Length">The size of the contents in bytes, or null when the descriptor does not state it.</param>
/// <param name="LastWriteUtc">The time of the last write, or null when the descriptor does not state it.</param>
/// <param name="Attributes">The file attributes, or null when the descriptor does not state them.</param>
internal readonly record struct FileDescriptor(string Name, long? Length = null, DateTime? LastWriteUtc = null, uint? Attributes = null);
