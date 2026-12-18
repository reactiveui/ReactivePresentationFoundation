// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>Carries the sequence number of a key through a <c>ProcessKeyEvent</c> call to its answer. The objects are reused once answered.</summary>
internal sealed class IBusKeyCall
{
    /// <summary>The input method that waits for the answer.</summary>
    private readonly IBusTextInput _owner;

    /// <summary>Initializes a new instance of the <see cref="IBusKeyCall"/> class.</summary>
    /// <param name="owner">The input method that waits for the answer.</param>
    internal IBusKeyCall(IBusTextInput owner) => _owner = owner;

    /// <summary>Gets or sets the sequence number of the key.</summary>
    internal ulong Sequence { get; set; }

    /// <summary>Hands the answer to the input method.</summary>
    /// <param name="handled">Whether the engine used the key.</param>
    /// <returns>The answer.</returns>
    internal bool Answer(bool handled)
    {
        _owner.OnKeyAnswer(this, handled);
        return handled;
    }
}
