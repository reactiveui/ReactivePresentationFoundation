// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Markup;

/// <summary>Stores service objects by their registered service types.</summary>
[Browsable(false)]
[EditorBrowsable(EditorBrowsableState.Never)]
#nullable disable annotations
public class ServiceProviders : IServiceProvider
{
    /// <summary>The services registered with this provider.</summary>
    private readonly Dictionary<Type, object> _services = [];

    /// <summary>Adds a service, allowing the same instance to be registered repeatedly.</summary>
    /// <param name="serviceType">The type used to identify the service.</param>
    /// <param name="service">The service object.</param>
    /// <exception cref="ArgumentNullException">A required argument is null.</exception>
    /// <exception cref="ArgumentException">A different service is already registered for the type.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1104", Justification = "Preserves observable custom Type hash and equality callbacks.")]
    public void AddService(Type serviceType, object service)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(service);
        if (_services.ContainsKey(serviceType))
        {
            if (!ReferenceEquals(_services[serviceType], service))
            {
                throw new ArgumentException("A different service is already registered for this type.", nameof(serviceType));
            }
        }
        else
        {
            _services.Add(serviceType, service);
        }
    }

    /// <summary>Gets the service registered for the specified type.</summary>
    /// <param name="serviceType">The registered service type.</param>
    /// <returns>The registered service, or null when no service is registered.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1104", Justification = "Preserves observable custom Type hash and equality callbacks.")]
    public object GetService(Type serviceType) => _services.ContainsKey(serviceType) ? _services[serviceType] : null;
}
#nullable restore annotations
