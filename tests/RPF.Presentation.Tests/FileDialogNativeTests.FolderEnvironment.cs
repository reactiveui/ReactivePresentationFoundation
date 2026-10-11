// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises environment expansion in the real GTK folder-name entry.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Typed environment references take precedence over existing literal folders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeFolderEnvironmentNamesSelectExpandedTarget()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_ENVIRONMENT_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1 and RPF_FOLDER_ENVIRONMENT_TESTS=1.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(data, Path.GetTempPath()) || !GlibUsesRecentDirectory(data!) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) || string.Equals(data, state, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh, empty rpf-dialog-test-* temporary directories.");
            return;
        }

        // Each invocation owns its variable and directory tree, including the literal collision.
        var variable = $"RPF_UNIQUE_FOLDER_{Guid.NewGuid():N}";
        var original = Environment.GetEnvironmentVariable(variable);
        var root = Directory.CreateTempSubdirectory("rpf-folder-environment-");
        try
        {
            var initial = Directory.CreateDirectory(Path.Combine(root.FullName, "initial")).FullName;
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "expanded target")).FullName;
            var token = $"%{variable}%";
            var literal = Directory.CreateDirectory(Path.Combine(initial, token)).FullName;
            await AssertEnvironmentCases(initial, token, variable, target, literal);

            Environment.SetEnvironmentVariable(variable, target);
            var hinted = ExerciseFolderEnvironment(initial, token, validateNames: true, multiselect: false, initialHint: true);
            await Assert.That(hinted.Result).IsTrue();
            await Assert.That(hinted.Names).IsEquivalentTo(new[] { target });

            var selected = ExerciseFolderEnvironment(initial, token, validateNames: true, multiselect: true, nativeSelection: true);
            await Assert.That(selected.Result).IsTrue();
            await Assert.That(selected.Names).IsEquivalentTo(new[] { literal });
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the defined and undefined name combinations.</summary>
    /// <param name="initial">Initial folder.</param>
    /// <param name="token">Environment variable expression.</param>
    /// <param name="variable">Environment variable name.</param>
    /// <param name="target">Expanded target folder.</param>
    /// <param name="literal">Literal folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertEnvironmentCases(string initial, string token, string variable, string target, string literal)
    {
        var cases = from defined in new[] { true, false }
                    from validateNames in new[] { true, false }
                    from multiselect in new[] { false, true }
                    from quoted in new[] { false, true }
                    select (defined, validateNames, multiselect, quoted);
        foreach (var (defined, validateNames, multiselect, quoted) in cases)
        {
            Environment.SetEnvironmentVariable(variable, defined ? target : null);
            var observed = ExerciseFolderEnvironment(initial, quoted ? $"\"{token}\"" : token, validateNames, multiselect);
            var expected = defined ? target : literal;
            await Assert.That(observed.Submitted).IsTrue();
            await Assert.That(observed.ValidationMessage).IsFalse();
            await Assert.That(observed.Result).IsTrue();
            await Assert.That(observed.Events).IsEqualTo(1);
            await Assert.That(observed.EventNames).IsEquivalentTo(new[] { expected });
            await Assert.That(observed.Names).IsEquivalentTo(new[] { expected });
        }
    }

    /// <summary>Submits one name through the native entry on a dedicated caller dispatcher.</summary>
    /// <param name="initial">The folder containing the literal collision.</param>
    /// <param name="text">The typed name.</param>
    /// <param name="validateNames">Whether name validation is enabled.</param>
    /// <param name="multiselect">Whether multiple selection is enabled.</param>
    /// <param name="initialHint">Whether the text is the untouched initial name.</param>
    /// <param name="nativeSelection">Whether to select the literal folder through GTK.</param>
    /// <returns>The native interaction and public dialog observations.</returns>
    private static (bool Submitted, bool ValidationMessage, bool? Result, int Events, string[] EventNames, string[] Names)
        ExerciseFolderEnvironment(string initial, string text, bool validateNames, bool multiselect, bool initialHint = false, bool nativeSelection = false)
    {
        var interaction = new FolderEnvironmentInteraction(initial, text, initialHint, nativeSelection);
        bool? result = null;
        var events = 0;
        string[] eventNames = [];
        string[] names = [];
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var dialog = new OpenFolderDialog
                {
                    InitialDirectory = initial,
                    AddToRecent = false,
                    ValidateNames = validateNames,
                    Multiselect = multiselect,
                    FolderName = initialHint ? text : string.Empty,
                };
                dialog.FolderOk += (_, _) =>
                {
                    events++;
                    eventNames = dialog.FolderNames;
                };
                result = Drive(() => dialog.ShowDialog(), interaction.Handle);
                names = dialog.FolderNames;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return (interaction.Submitted, interaction.ValidationMessage, result, events, eventNames, names);
    }

    /// <summary>Drives a native folder dialog for one environment expression.</summary>
    /// <param name="initial">The initial folder.</param>
    /// <param name="text">The entry text.</param>
    /// <param name="initialHint">Whether text is prefilled.</param>
    /// <param name="nativeSelection">Whether to select the literal folder.</param>
    private sealed class FolderEnvironmentInteraction(string initial, string text, bool initialHint, bool nativeSelection)
    {
        /// <summary>Gets whether the entry was submitted.</summary>
        public bool Submitted { get; private set; }

        /// <summary>Gets whether a validation message appeared.</summary>
        public bool ValidationMessage { get; private set; }

        /// <summary>Handles a native dialog tick.</summary>
        /// <param name="window">The native window.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The driver tick.</param>
        public void Handle(nint window, bool message, int tick)
        {
            if (message)
            {
                ValidationMessage = true;
                NativeMethods.Respond(window, Cancel);
                return;
            }

            ContinueChooser(window, tick);
        }

        /// <summary>Submits the entry or closes the chooser after validation failure.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="tick">The driver tick.</param>
        private void ContinueChooser(nint window, int tick)
        {
            if (ValidationMessage)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (Submitted || tick < SelectionTick || entry == 0 || CurrentFolder(window) != initial)
            {
                return;
            }

            if (nativeSelection && !SelectedNames(window).SequenceEqual([Path.Combine(initial, text)], StringComparer.Ordinal))
            {
                NativeMethods.SelectAll(window);
                return;
            }

            if (!initialHint && !nativeSelection)
            {
                _ = Call("SetEntryText", entry, text);
            }

            Submitted = true;
            ClickFolderSelect(window);
        }
    }
}
