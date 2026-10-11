// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Threading;

/// <summary>Creates Primitives sequencers for portable dispatchers.</summary>
public static class DispatcherSequencerExtensions
{
    /// <summary>Extension members for dispatchers.</summary>
    /// <param name="dispatcher">The owning UI dispatcher.</param>
    extension(Dispatcher dispatcher)
    {
        /// <summary>Creates a sequencer at normal priority.</summary>
        /// <returns>A UI sequencer.</returns>
        public ISequencer ToSequencer() => new DispatcherSequencer(dispatcher);

        /// <summary>Creates a sequencer using this dispatcher's queue and clock.</summary>
        /// <param name="priority">The work priority.</param>
        /// <returns>A UI sequencer.</returns>
        public ISequencer ToSequencer(DispatcherPriority priority) => new DispatcherSequencer(dispatcher, priority);

        /// <summary>Creates a sequencer using this dispatcher's queue and clock.</summary>
        /// <param name="priority">The work priority.</param>
        /// <returns>A UI sequencer.</returns>
        public ISequencer GetSequencer(DispatcherPriority priority) => dispatcher.ToSequencer(priority);
    }
}
