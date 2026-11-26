// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Checks safe-name projection for null elements preserved from native results.</summary>
public sealed class OpenFolderNullSafeNameTests
{
    /// <summary>Safe names turn null elements into empty strings without changing the selected names.</summary>
    /// <param name="nullFirst">Whether the first selected element is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task NullElementsProjectToEmptySafeNames(bool nullFirst)
    {
        const string finalName = "other";
        var path = Path.Combine("parent", finalName);
        string?[] names = nullFirst ? [null, path] : [path, null];
        var dialog = new OpenFolderDialog { Multiselect = true };
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        FieldInfo? selection = null;
        var selectionFields = 0;
        foreach (var field in typeof(CommonItemDialog).GetFields(flags))
        {
            if (field.FieldType == typeof(string[]))
            {
                selection = field;
                selectionFields++;
            }
        }

        await Assert.That(selectionFields).IsEqualTo(1);
        selection!.SetValue(dialog, names);

        await Assert.That(dialog.FolderName).IsEqualTo(names[0]);
        await Assert.That(dialog.FolderNames.SequenceEqual(names)).IsTrue();
        await Assert.That(dialog.SafeFolderName).IsEqualTo(nullFirst ? string.Empty : finalName);
        var safeNames = dialog.SafeFolderNames;
        await Assert.That(safeNames.SequenceEqual(nullFirst ? [string.Empty, finalName] : new[] { finalName, string.Empty })).IsTrue();
        safeNames[0] = "changed";
        await Assert.That(dialog.SafeFolderName).IsEqualTo(nullFirst ? string.Empty : finalName);
        await Assert.That(dialog.SafeFolderNames.SequenceEqual(nullFirst ? [string.Empty, finalName] : new[] { finalName, string.Empty })).IsTrue();
        await Assert.That(dialog.FolderNames.SequenceEqual(names)).IsTrue();
    }
}
