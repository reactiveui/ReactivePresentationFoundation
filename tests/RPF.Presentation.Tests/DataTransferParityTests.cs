// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Verifies typed, audio, file-drop and format registry members of the data transfer types.</summary>
public sealed class DataTransferParityTests
{
    /// <summary>Stores the JSON sample.</summary>
    private static readonly int[] Numbers = [1, 2, 3];

    /// <summary>Stores the audio sample.</summary>
    private static readonly byte[] Audio = [1, 2];

    /// <summary>Predefined formats have their operating system identifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PredefinedFormatsHaveSystemIdentifiers()
    {
        var format = DataFormats.GetDataFormat(DataFormats.FileDrop);
        var byId = DataFormats.GetDataFormat(format.Id);

        await Assert.That(format.Id).IsEqualTo(byId.Id);
        await Assert.That(DataFormats.GetDataFormat("RpfCustomFormat").Id).IsGreaterThan(format.Id);
    }

    /// <summary>JSON data round trips through the typed readers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JsonDataRoundTrips()
    {
        var data = new DataObject();
        data.SetDataAsJson("rpf.numbers", Numbers);

        var read = data.TryGetData<int[]>("rpf.numbers", out var numbers);

        await Assert.That(read).IsTrue();
        await Assert.That(numbers.Length).IsEqualTo(Numbers.Length);
    }

    /// <summary>File drop lists and audio are stored and read back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileDropAndAudioRoundTrip()
    {
        var data = new DataObject();
        data.SetFileDropList(["a.txt", "b.txt"]);
        data.SetAudio(Audio);

        await Assert.That(data.ContainsFileDropList()).IsTrue();
        await Assert.That(data.GetFileDropList()[1]).IsEqualTo("b.txt");
        await Assert.That(data.ContainsAudio()).IsTrue();
        await Assert.That(data.GetAudioStream().Length).IsEqualTo(Audio.Length);
    }
}
