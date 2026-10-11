// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>
/// The source a binding supplies for the value of a setter, for a binding that reads its source itself instead of through a path,
/// such as a compiled binding. One is created for each element a style or a trigger applies to.
/// </summary>
internal interface ISetterBindingSource : IDisposable
{
    /// <summary>Occurs when the value may have changed.</summary>
    event EventHandler? Changed;

    /// <summary>Starts following the source of the binding for an element: the source the binding names, or else the data context of the element.</summary>
    /// <param name="target">The element the setter applies to.</param>
    void Attach(FrameworkElement target);

    /// <summary>Reads the value for the target.</summary>
    /// <returns>The value; <see cref="DependencyProperty.UnsetValue"/> when the source has none.</returns>
    object? Read();

    /// <summary>Writes a value of the target to the source.</summary>
    /// <param name="value">The value of the target.</param>
    void Write(object? value);
}
