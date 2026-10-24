// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Owns exact descriptor event registration and retirement.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Defers removal until an application-owned registration call has completed.</summary>
    /// <param name="source">The property owner.</param>
    /// <param name="descriptor">The exact descriptor.</param>
    /// <param name="handler">The guarded weak receiving relay.</param>
    private sealed class DescriptorSubscription(object source, PropertyDescriptor descriptor, EventHandler handler) : IDisposable
    {
        /// <summary>Identifies synchronous registration.</summary>
        private bool _registering;

        /// <summary>Retires callbacks before application-owned removal occurs.</summary>
        private bool _disposed;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_registering)
            {
                return;
            }

            descriptor.RemoveValueChanged(source, handler);
        }

        /// <summary>Preserves registration failure while cleaning a synchronously retired listener.</summary>
        internal void Register()
        {
            _registering = true;
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                descriptor.AddValueChanged(source, handler);
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            _registering = false;
            if (_disposed)
            {
                try
                {
                    descriptor.RemoveValueChanged(source, handler);
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            failure?.Throw();
        }
    }
}
