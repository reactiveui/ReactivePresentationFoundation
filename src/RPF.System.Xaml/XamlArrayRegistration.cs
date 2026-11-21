// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF;

/// <summary>Registers a typed array factory and vector type for opt-in Native AOT XAML array operations.</summary>
/// <typeparam name="T">The exact element type.</typeparam>
/// <remarks>Set the RPF.XamlArrayDynamicCodeFallbackEnabled switch to false to use registered factories and writer type lookup.
/// When trimming, supply the switch as a trim-enabled runtime host configuration option before publishing.</remarks>
public static class XamlArrayRegistration<T>
{
    /// <summary>Registers the element type without requiring runtime generic code generation.</summary>
    public static void Register() => XamlArrayRegistry.Register(typeof(T), typeof(T[]), static count => new T[count]);
}
