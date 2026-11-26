// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.FileDialogManagedContract;

/// <summary>Compares null-element safe-name projection without showing a native chooser.</summary>
public sealed class FileDialogNullSafeNameTests
{
    /// <summary>Native-result null elements project to empty safe names while original names remain unchanged.</summary>
    /// <param name="save">Whether to use the save dialog instead of the open dialog.</param>
    /// <param name="nullFirst">Whether the null result precedes the valid path.</param>
    /// <returns>The shared WPF and RPF assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NullElementsProjectToEmptySafeNames(bool save, bool nullFirst)
    {
        const string FinalName = "other.txt";
        var path = Path.Combine("parent", FinalName);
        string?[] names = nullFirst ? [null, path] : [path, null];
        FileDialog dialog = save ? new SaveFileDialog() : new OpenFileDialog();
        var selection = FindSelection();
        await Assert.That(selection.Count).IsEqualTo(1);
        selection.Field!.SetValue(dialog, names);
        await Assert.That(dialog.FileName).IsEqualTo(names[0]);
        await Assert.That(dialog.FileNames.Length).IsEqualTo(names.Length);
        await Assert.That(dialog.FileNames[0]).IsEqualTo(names[0]);
        await Assert.That(dialog.FileNames[1]).IsEqualTo(names[1]);
        await Assert.That(dialog.SafeFileName).IsNotNull();
        await Assert.That(dialog.SafeFileName).IsEqualTo(nullFirst ? string.Empty : FinalName);
        var safeNames = dialog.SafeFileNames;
        await Assert.That(safeNames.Length).IsEqualTo(names.Length);
        await Assert.That(safeNames[0]).IsNotNull();
        await Assert.That(safeNames[0]).IsEqualTo(nullFirst ? string.Empty : FinalName);
        await Assert.That(safeNames[1]).IsNotNull();
        await Assert.That(safeNames[1]).IsEqualTo(nullFirst ? FinalName : string.Empty);
        safeNames[0] = "changed safe snapshot";
        var originalSnapshot = dialog.FileNames;
        originalSnapshot[0] = "changed original snapshot";
        await Assert.That(dialog.FileName).IsEqualTo(names[0]);
        await Assert.That(dialog.FileNames[0]).IsEqualTo(names[0]);
        await Assert.That(dialog.FileNames[1]).IsEqualTo(names[1]);
        await Assert.That(dialog.SafeFileName).IsNotNull();
        await Assert.That(dialog.SafeFileName).IsEqualTo(nullFirst ? string.Empty : FinalName);
        await Assert.That(dialog.SafeFileNames[0]).IsEqualTo(nullFirst ? string.Empty : FinalName);
        await Assert.That(dialog.SafeFileNames[1]).IsEqualTo(nullFirst ? FinalName : string.Empty);
    }

    /// <summary>Finds the native-result storage shape shared by genuine WPF and RPF.</summary>
    /// <returns>The unique string-array field and the count used to guard that reflection assumption.</returns>
    private static (FieldInfo? Field, int Count) FindSelection()
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        FieldInfo? selection = null;
        var count = 0;
        foreach (var field in typeof(CommonItemDialog).GetFields(Flags))
        {
            if (field.FieldType != typeof(string[]))
            {
                continue;
            }

            selection = field;
            count++;
        }

        return (selection, count);
    }
}
