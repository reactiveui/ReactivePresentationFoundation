// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <content>Characterizes null parsing names with extension options and mixed selection.</content>
public sealed partial class OpenFolderCallbackTransactionOracleTests
{
    /// <summary>The optional selected-name array handle.</summary>
    private const int NamesHandleIndex = 8;

    /// <summary>The selected item's position in the name array.</summary>
    private const int ItemNumberIndex = 9;

    /// <summary>The address of the synthetic item instances.</summary>
    private const int ItemPointersIndex = 10;

    /// <summary>Validated extension processing rolls null parsing names back before FileOk.</summary>
    /// <param name="save">Whether to exercise a save model.</param>
    /// <param name="validate">Whether managed name processing runs.</param>
    /// <param name="filter">Whether to select the extension from a filter.</param>
    /// <param name="cancel">Whether FileOk vetoes the processed selection.</param>
    /// <param name="nullIndex">The null position in an open-file selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false, false, 0)]
    [Arguments(false, false, false, false, 1)]
    [Arguments(false, false, false, false, 2)]
    [Arguments(false, true, false, false, 0)]
    [Arguments(false, true, false, false, 1)]
    [Arguments(false, true, false, false, 2)]
    [Arguments(false, true, true, false, 0)]
    [Arguments(false, true, true, false, 1)]
    [Arguments(false, true, true, false, 2)]
    [Arguments(false, true, false, true, 1)]
    [Arguments(true, false, false, false, 0)]
    [Arguments(true, true, false, false, 0)]
    [Arguments(true, true, true, false, 0)]
    [Arguments(true, true, false, true, 0)]
    public async Task NullNamesWithConfiguredExtensions(bool save, bool validate, bool filter, bool cancel, int nullIndex)
    {
        var model = (FileDialog)CreateModel(!save, validate, save);
        string[] observed = [];
        model.CheckFileExists = false;
        model.DefaultExt = filter ? string.Empty : "txt";
        model.Filter = filter ? "Text|*.txt" : string.Empty;
        if (model is OpenFileDialog open)
        {
            open.Multiselect = true;
        }

        model.FileOk += (_, _) => observed = model.FileNames;
        string?[] names = save ? [null] : ["C:\\first", "C:\\second", "C:\\last.bin"];
        names[nullIndex] = null;
        var expected = (string?[])names.Clone();
        var result = InvokeConfiguredFileOk(model, false, cancel, true, names: names);
        await Assert.That(result.HResult).IsEqualTo(!validate && cancel ? 1 : 0);
        await Assert.That(result.Notifications).IsEqualTo(validate ? 0 : 1);
        if (validate)
        {
            await Assert.That(observed).IsEmpty();
            await Assert.That(model.FileNames).IsEquivalentTo([WindowName]);
            return;
        }

        await Assert.That(observed.SequenceEqual(expected)).IsTrue();
        await Assert.That(model.FileNames.SequenceEqual(cancel ? [WindowName] : expected)).IsTrue();
    }
}
