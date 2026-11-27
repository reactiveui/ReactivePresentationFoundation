// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Hands out <see cref="FakeTaskbarSession"/> instances for the windows that open one.</summary>
internal sealed class FakeTaskbarBackend : ITaskbarItemBackend
{
    /// <summary>Gets the sessions that were opened.</summary>
    internal List<FakeTaskbarSession> Sessions { get; } = [];

    /// <inheritdoc/>
    public ITaskbarItemSession? Open(Window window)
    {
        var session = new FakeTaskbarSession();
        Sessions.Add(session);
        return session;
    }
}
