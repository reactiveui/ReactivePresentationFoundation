// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Separates native acceptance submissions from managed callback delivery.</summary>
    private sealed class FolderAcceptanceDriver
    {
        /// <summary>The existing diagnostic sampling interval in native ticks.</summary>
        private const int DiagnosticTickInterval = 20;

        /// <summary>The folder whose readiness must be observed before accepting.</summary>
        private readonly string _selected;

        /// <summary>The native response observer retained until dialog teardown.</summary>
        private readonly VetoResponseHandler _response;

        /// <summary>The number of submitted native acceptance responses.</summary>
        private int _submissions;

        /// <summary>The number of actual native acceptance signals.</summary>
        private int _responses;

        /// <summary>Whether the native response observer has been connected.</summary>
        private bool _connected;

        /// <summary>Whether a selection request has had a separate GTK turn to settle.</summary>
        private bool _prepared;

        /// <summary>Initializes a new instance of the <see cref="FolderAcceptanceDriver"/> class.</summary>
        /// <param name="selected">The folder to select.</param>
        /// <param name="repeat">Whether a diagnostic run repeats the previous every-tick input.</param>
        internal FolderAcceptanceDriver(string selected, bool repeat)
        {
            _selected = selected;
            Repeats = repeat;
            WaitsForReadiness = !repeat && Environment.GetEnvironmentVariable("RPF_FOLDER_ACCEPTANCE_IMMEDIATE") != "1";
            _response = (_, value, _) =>
            {
                if (value != Accept)
                {
                    return;
                }

                _ = Interlocked.Increment(ref _responses);
            };
        }

        /// <summary>Gets whether the old repeated-submission input is enabled for diagnosis.</summary>
        internal bool Repeats { get; }

        /// <summary>Gets whether selection preparation and native readiness precede the one-shot response.</summary>
        internal bool WaitsForReadiness { get; }

        /// <summary>Gets the number of actual acceptance submissions.</summary>
        internal int Submissions => Volatile.Read(ref _submissions);

        /// <summary>Gets the number of observed native acceptance signals.</summary>
        internal int Responses => Volatile.Read(ref _responses);

        /// <summary>Selects the folder, observes readiness, and submits the requested acceptance.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether the native window is a message dialog.</param>
        /// <param name="tick">The current automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (!CanPrepare(window, message, tick) || !TryPrepare(window, tick))
            {
                return;
            }

            if (!_connected)
            {
                _connected = true;
                _ = NativeMethods.CloseTestConnect(window, "response", Marshal.GetFunctionPointerForDelegate(_response), 0, 0, 0);
            }

            _ = Interlocked.Increment(ref _submissions);
            TraceSelection(window, tick, "submit");
            NativeMethods.Respond(window, Accept);
        }

        /// <summary>Allows preparation only before the intended response has been submitted.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether the window is a message dialog.</param>
        /// <param name="tick">The current automation tick.</param>
        /// <returns>Whether the driver may prepare this selection.</returns>
        private bool CanPrepare(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick)
            {
                return false;
            }

            if (Repeats || Submissions == 0)
            {
                return true;
            }

            if (tick % DiagnosticTickInterval != 0)
            {
                return false;
            }

            TraceSelection(window, tick, "waiting-after-submit");
            return false;
        }

        /// <summary>Lets GTK finish selection-induced navigation before emitting the single response.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="tick">The current automation tick.</param>
        /// <returns>Whether the requested selection is ready for acceptance.</returns>
        private bool TryPrepare(nint window, int tick)
        {
            if (WaitsForReadiness && !FolderChooserReady(window))
            {
                return false;
            }

            if (!WaitsForReadiness || !_prepared)
            {
                _ = Call("SetFileName", window, _selected);
                _prepared = true;
                TraceSelection(window, tick, "selection-requested");
                if (WaitsForReadiness)
                {
                    return false;
                }
            }

            return Array.IndexOf(SelectedNames(window), _selected) >= 0;
        }

        /// <summary>Records readiness and native state only when the existing trace opt-in is enabled.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="tick">The current automation tick.</param>
        /// <param name="phase">The preparation or submission milestone.</param>
        private void TraceSelection(nint window, int tick, string phase)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RPF_NATIVE_TRACE")))
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            var text = entry == 0 ? null : EntryText(entry);
            LogActiveShutdown($"folder-driver phase={phase} tick={tick} wait={WaitsForReadiness} ready={FolderChooserReady(window)} " +
                $"target={_selected} current={CurrentFolder(window)} selected={string.Join('|', SelectedNames(window))} entry={text} " +
                $"submissions={Submissions} responses={Responses}");
        }
    }
}
