// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

// Retain the canonical oblivious generic argument annotations of the inherited collection contract.
#nullable disable annotations
/// <summary>Combines XAML namescope services with dictionary enumeration and collection access.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2320", Justification = "Preserves WPF's exact interface contract without adding a new GetEnumerator slot.")]
public interface INameScopeDictionary : INameScope, IDictionary<string, object>;
#nullable restore annotations
