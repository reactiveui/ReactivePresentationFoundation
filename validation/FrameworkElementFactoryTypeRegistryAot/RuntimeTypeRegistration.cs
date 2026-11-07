// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF;

/// <summary>Provides the unrelated generator contract for this isolated fixture.</summary>
/// <typeparam name="T">The registered type.</typeparam>
public static class RuntimeTypeRegistration<T>
{
    /// <summary>Provides the converter-registration contract.</summary>
    public static void RegisterConverter() => GC.KeepAlive(typeof(T));
}
