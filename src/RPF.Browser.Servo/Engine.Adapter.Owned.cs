// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine;

/// <summary>Preserves native ownership transfers while constructing engine objects.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Releases a native object unless its ownership has transferred upstream.</summary>
    internal sealed class NativeOwnedResource : IDisposable
    {
        /// <summary>References the upstream release function.</summary>
        private readonly nint _free;

        /// <summary>Initializes a new instance of the <see cref="NativeOwnedResource"/> class.</summary>
        /// <param name="pointer">The owned native pointer.</param>
        /// <param name="free">The upstream release function.</param>
        internal NativeOwnedResource(nint pointer, nint free)
        {
            Pointer = pointer;
            _free = free;
        }

        /// <summary>Gets the currently owned pointer, or zero after transfer or release.</summary>
        internal nint Pointer { get; private set; }

        /// <summary>Releases the native object when ownership has not transferred.</summary>
        public void Dispose()
        {
            var pointer = Take();
            if (pointer == 0)
            {
                return;
            }

            ((delegate* unmanaged[Cdecl]<nint, void>)_free)(pointer);
        }

        /// <summary>Transfers ownership of the native pointer to an upstream consuming call.</summary>
        /// <returns>The previously owned native pointer.</returns>
        internal nint Take()
        {
            var pointer = Pointer;
            Pointer = 0;
            return pointer;
        }
    }
}
