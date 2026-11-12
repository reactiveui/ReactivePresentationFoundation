// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Answers service requests from text tooling.</summary>
public partial class FlowDocumentScrollViewer : IServiceProvider
{
    /// <summary>Gets a text service from the displayed document.</summary>
    /// <param name="serviceType">The requested service type.</param>
    /// <returns>The service the document offers, or <see langword="null"/> when there is no document or no such service.</returns>
    object? IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        return (Document as IServiceProvider)?.GetService(serviceType);
    }
}
