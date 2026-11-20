// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks the actual native chooser button labels under the chosen UI culture.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyGtkButtonLabels()
    {
        var previous = CultureInfo.CurrentUICulture;
        var culture = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CULTURE") ?? "en-US";
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var labels = culture switch
            {
                "fr-FR" or "fr-CA" => new[] { "A_nnuler", "_Sélectionner", "_Ouvrir", "_Enregistrer" },
                "ja-JP" => new[] { "キャンセル(_C)", "選択(_S)", "開く(_O)", "保存(_S)" },
                _ => new[] { "_Cancel", "_Select", "_Open", "_Save" },
            };
            await VerifyGtkButtons(new OpenFolderDialog { AddToRecent = false }, 1, labels[0], labels[1]);
            await VerifyGtkButtons(new OpenFileDialog { AddToRecent = false }, Accept, labels[0], labels[2]);
            await VerifyGtkButtons(new SaveFileDialog { AddToRecent = false }, Accept, labels[0], labels[3]);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Reads labels from the chooser and dismisses it.</summary>
    /// <param name="dialog">The common dialog.</param>
    /// <param name="acceptResponse">The GTK affirmative response.</param>
    /// <param name="expectedCancel">The expected cancel label.</param>
    /// <param name="expectedAccept">The expected affirmative label.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyGtkButtons(CommonDialog dialog, int acceptResponse, string expectedCancel, string expectedAccept)
    {
        string? cancelLabel = null;
        string? acceptLabel = null;
        var result = Drive(() => dialog.ShowDialog(), (window, message, _) =>
        {
            if (message)
            {
                return;
            }

            cancelLabel = ReadButtonLabel(window, Cancel);
            acceptLabel = ReadButtonLabel(window, acceptResponse);
            NativeMethods.Respond(window, Cancel);
        });
        await Assert.That(cancelLabel).IsEqualTo(expectedCancel);
        await Assert.That(acceptLabel).IsEqualTo(expectedAccept);
        await Assert.That(result).IsFalse();
    }

    /// <summary>Reads a GTK response button's mnemonic label.</summary>
    /// <param name="window">The dialog window.</param>
    /// <param name="response">The GTK response identifier.</param>
    /// <returns>The label, or null if no button exists.</returns>
    private static string? ReadButtonLabel(nint window, int response)
    {
        var button = NativeMethods.ResponseWidget(window, response);
        return button == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.ButtonLabel(button));
    }

    /// <summary>Declares GTK button inspection.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the borrowed button label.</summary>
        /// <param name="button">The GTK button.</param>
        /// <returns>The UTF-8 label.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_button_get_label")]
        internal static partial nint ButtonLabel(nint button);
    }
}
