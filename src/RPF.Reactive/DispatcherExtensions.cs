// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive;

/// <summary>Creates dispatcher sequencers on native WPF and portable RPF.</summary>
public static class DispatcherExtensions
{
    /// <summary>Extension members for a UI dispatcher.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    extension(Dispatcher dispatcher)
    {
        /// <summary>Creates a sequencer at normal priority.</summary>
        /// <returns>The dispatcher sequencer.</returns>
        public ISequencer ToRpfSequencer() => dispatcher.ToRpfSequencer(DispatcherPriority.Normal);

        /// <summary>Creates a sequencer at the requested priority.</summary>
        /// <param name="priority">The scheduling priority.</param>
        /// <returns>The dispatcher sequencer.</returns>
        public ISequencer ToRpfSequencer(DispatcherPriority priority)
        {
#if WINDOWS
        return new NativeDispatcherSequencer(dispatcher, priority);
#else
            return new Threading.DispatcherSequencer(dispatcher, priority);
#endif
        }
    }
}
