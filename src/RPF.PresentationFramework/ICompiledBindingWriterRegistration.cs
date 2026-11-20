// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.CompiledBindings;

/// <summary>Registers a closed compiled-binding expression for XAML writer conversion.</summary>
internal interface ICompiledBindingWriterRegistration
{
    /// <summary>Ensures the expression's converter is registered.</summary>
    void EnsureWriterConverter();
}
