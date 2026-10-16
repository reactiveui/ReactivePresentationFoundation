// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ExplicitSourceBindingFixture;

/// <summary>Reports unchanged public binding checks to the existing private-owner observer.</summary>
public static class Probe
{
    /// <summary>The successful observer marker.</summary>
    private const int Success = 31;

    /// <summary>Exercises a nonvisual one-time binding.</summary>
    /// <returns>The successful marker when all public checks pass.</returns>
    public static int OneTime() => BindingCaller.OneTime() ? Success : 0;

    /// <summary>Exercises an ordinary dependency-object one-way binding.</summary>
    /// <returns>The successful marker when all public checks pass.</returns>
    public static int Ordinary() => BindingCaller.Ordinary() ? Success : 0;

    /// <summary>Exercises a content-element one-way binding.</summary>
    /// <returns>The successful marker when all public checks pass.</returns>
    public static int Content() => BindingCaller.Content() ? Success : 0;

    /// <summary>Exercises a mutable Freezable one-way binding.</summary>
    /// <returns>The successful marker when all public checks pass.</returns>
    public static int Freezable() => BindingCaller.Freezable() ? Success : 0;

    /// <summary>Exercises a mutable Animatable one-way binding.</summary>
    /// <returns>The successful marker when all public checks pass.</returns>
    public static int Animatable() => BindingCaller.Animatable() ? Success : 0;
}
