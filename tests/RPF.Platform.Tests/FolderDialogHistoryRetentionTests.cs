// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks recovery for many independent dialog clients.</summary>
public sealed class FolderDialogHistoryRetentionTests
{
    /// <summary>The number of independent clients used to exercise retention.</summary>
    private const int ClientCount = 512;

    /// <summary>Accepted folders remain available when persistence later fails or was unavailable from the start.</summary>
    /// <param name="writesSucceed">Whether the initial writes reach the simulated store.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ManyClientsRetainTheirAcceptedFoldersDuringStorageOutage(bool writesSucceed)
    {
        var clients = new Guid[ClientCount];
        var folders = new string[ClientCount];
        var persisted = new Dictionary<Guid, string>();
        var available = true;
        var store = new DialogClientStateStore(null, null, Read, Write);
        var history = new FolderDialogHistory(store);
        for (var index = 0; index < ClientCount; index++)
        {
            clients[index] = Guid.NewGuid();
            folders[index] = Path.GetFullPath($"rpf-history-client-{index}");
            history.Remember(clients[index], folders[index]);
        }

        available = false;
        for (var index = 0; index < ClientCount; index++)
        {
            var actual = history.ChooseInitial(clients[index], string.Empty, string.Empty, static path => string.IsNullOrEmpty(path) ? null : path);
            await Assert.That(actual).IsEqualTo(folders[index]);
        }

        string? Read(Guid client) => available && persisted.TryGetValue(client, out var folder) ? folder : null;

        bool Write(Guid client, string folder)
        {
            if (!writesSucceed)
            {
                return false;
            }

            persisted[client] = folder;
            return true;
        }
    }

    /// <summary>Observed external updates remain available after storage stops responding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManyClientsRetainExternallyObservedFoldersDuringStorageOutage()
    {
        var clients = new Guid[ClientCount];
        var folders = new string[ClientCount];
        var persisted = new Dictionary<Guid, string>();
        var available = true;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, Read, static (_, _) => true));
        for (var index = 0; index < ClientCount; index++)
        {
            clients[index] = Guid.NewGuid();
            folders[index] = Path.GetFullPath($"rpf-history-external-{index}");
            persisted[clients[index]] = folders[index];
            var actual = history.ChooseInitial(clients[index], string.Empty, string.Empty, static path => string.IsNullOrEmpty(path) ? null : path);
            await Assert.That(actual).IsEqualTo(folders[index]);
        }

        available = false;
        for (var index = 0; index < ClientCount; index++)
        {
            var actual = history.ChooseInitial(clients[index], string.Empty, string.Empty, static path => string.IsNullOrEmpty(path) ? null : path);
            await Assert.That(actual).IsEqualTo(folders[index]);
        }

        string? Read(Guid client) => available && persisted.TryGetValue(client, out var folder) ? folder : null;
    }
}
