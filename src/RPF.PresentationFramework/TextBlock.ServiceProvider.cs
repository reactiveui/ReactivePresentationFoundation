// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Answers service requests from text tooling.</summary>
public partial class TextBlock : IServiceProvider
{
    /// <summary>Gets a text service. The internal text container and view services that WPF returns have no public type.</summary>
    /// <param name="serviceType">The requested service type.</param>
    /// <returns>Always <see langword="null"/>, because no publicly typed service is offered.</returns>
    object? IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        return null;
    }
}
