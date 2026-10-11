// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Drives native Wayland keyboard focus while holding startup Return.</summary>
    /// <param name="gate">The blocked root probe.</param>
    /// <param name="path">The selected filename.</param>
    /// <param name="saving">Whether to save.</param>
    /// <param name="releaseOutside">Whether to release while another window owns focus.</param>
    private sealed class WaylandHeldReturnObservation(RootProbeGate gate, string path, bool saving, bool releaseOutside)
    {
        /// <summary>The held Return observation period.</summary>
        private const int HeldTicks = 30;

        /// <summary>The maximum wait after the first fresh press.</summary>
        private const int AcceptanceTicks = 20;

        /// <summary>The bounded scenario deadline before the generic driver timeout.</summary>
        private const int ScenarioTimeoutTicks = MaximumTicks - HeldTicks;

        /// <summary>The current input stage.</summary>
        private HeldWaylandStage _stage;

        /// <summary>The tick at the last transition.</summary>
        private int _stageTick;

        /// <summary>The independent GTK focus target.</summary>
        private nint _other;

        /// <summary>The native focus and key stages.</summary>
        private enum HeldWaylandStage
        {
            /// <summary>The WaitingForProbe stage.</summary>
            WaitingForProbe,
            /// <summary>The Holding stage.</summary>
            Holding,
            /// <summary>The WaitingForChooser stage.</summary>
            WaitingForChooser,
            /// <summary>The WaitingForOther stage.</summary>
            WaitingForOther,
            /// <summary>The WaitingForReturn stage.</summary>
            WaitingForReturn,
            /// <summary>The WaitingForFresh stage.</summary>
            WaitingForFresh,
            /// <summary>The AcceptanceRequested stage.</summary>
            AcceptanceRequested,
        }

        /// <summary>Gets whether native focus left.</summary>
        internal bool FocusLost { get; private set; }

        /// <summary>Gets whether native focus returned while acceptance remained blocked.</summary>
        internal bool FocusReturned { get; private set; }

        /// <summary>Gets whether Return was released.</summary>
        internal bool Released { get; private set; }

        /// <summary>Gets whether the first fresh Return was sent.</summary>
        internal bool FreshSent { get; private set; }

        /// <summary>Gets the native state captured when the scenario deadline expired.</summary>
        internal string? TimeoutDiagnostic { get; private set; }

        /// <summary>Destroys the temporary native focus target.</summary>
        internal void Detach()
        {
            if (_other == 0)
            {
                return;
            }

            NativeMethods.DestroyTestWidget(_other);
        }

        /// <summary>Advances the real native input scenario.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message dialog.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (tick >= ScenarioTimeoutTicks)
            {
                CancelTimedOutScenario(window);
                return;
            }

            if (message || tick < BlockedResponsiveTicks)
            {
                return;
            }

            CheckNestedInputEnvironment(window);
            if (_stage == HeldWaylandStage.WaitingForProbe && gate.Started && NativeMethods.NestedWindowIsActive(window) != 0)
            {
                BeginHeldReturn(window, tick);
            }
            else if (_stage == HeldWaylandStage.Holding && tick - _stageTick >= BlockedResponsiveTicks)
            {
                gate.Release();
                _stage = HeldWaylandStage.WaitingForChooser;
            }
            else if (_stage == HeldWaylandStage.WaitingForChooser)
            {
                FocusOther(window);
            }
            else
            {
                AdvanceFocus(window, tick);
            }
        }

        /// <summary>Captures the stalled native stage and cancels before the generic driver can throw.</summary>
        /// <param name="window">The chooser.</param>
        private void CancelTimedOutScenario(nint window)
        {
            var focus = NativeMethods.GtkWindowFocus(window);
            var sensitivity = focus == 0 ? -1 : NativeMethods.InitialHintSensitive(focus);
            TimeoutDiagnostic ??= $"stage={_stage}; saving={saving}; releaseOutside={releaseOutside}; " +
                $"focus={focus}; focusSensitive={sensitivity}; " +
                $"active={NativeMethods.NestedWindowIsActive(window)}; other={_other}; gateStarted={gate.Started}; " +
                $"gateReleased={gate.Released}; gateFinished={gate.Finished}; gateTimedOut={gate.TimedOut}";
            gate.Release();
            if (NativeMethods.NestedWindowIsActive(window) != 0)
            {
                _ = SendReturnEdge(window, pressed: false);
            }

            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Sends the initial native Return while the root probe is held.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void BeginHeldReturn(nint window, int tick)
        {
            if (!SendReturnEdge(window, pressed: true))
            {
                throw new InvalidOperationException("The initial Wayland Return press was not sent.");
            }

            _stage = HeldWaylandStage.Holding;
            _stageTick = tick;
        }

        /// <summary>Selects the path and maps another native toplevel.</summary>
        /// <param name="window">The chooser.</param>
        private void FocusOther(nint window)
        {
            var accept = NativeMethods.ResponseWidget(window, Accept);
            if (accept == 0 || NativeMethods.InitialHintSensitive(accept) == 0 || FindRootTree(NativeMethods.ExtraWidget(window)) == 0)
            {
                return;
            }

            if (saving)
            {
                _ = Call("CurrentName", window, Path.GetFileName(path));
            }
            else
            {
                _ = Call("SetFileName", window, path);
            }

            NativeMethods.EscapeGrabFocus(accept);
            _other = NativeMethods.CreateTestWindow(0);
            NativeMethods.ShowTestWidget(_other);
            _stage = HeldWaylandStage.WaitingForOther;
        }

        /// <summary>Releases outside or holds through native focus returning.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void AdvanceFocus(nint window, int tick)
        {
            if (_stage == HeldWaylandStage.WaitingForOther && NativeMethods.NestedWindowIsActive(_other) != 0 && NativeMethods.NestedWindowIsActive(window) == 0)
            {
                FocusLost = true;
                if (releaseOutside)
                {
                    Released = SendNestedWestonKey(_other, 0xff0d, pressed: false, focusChooser: true);
                }

                NativeMethods.DestroyTestWidget(_other);
                _other = 0;
                _stage = HeldWaylandStage.WaitingForReturn;
                _stageTick = tick;
            }
            else if (_stage == HeldWaylandStage.WaitingForReturn && NativeMethods.NestedWindowIsActive(window) != 0 && tick - _stageTick >= HeldTicks)
            {
                FocusReturned = true;
                if (!releaseOutside)
                {
                    Released = SendReturnEdge(window, pressed: false);
                }

                _stage = HeldWaylandStage.WaitingForFresh;
                _stageTick = tick;
            }
            else
            {
                AdvanceAcceptance(window, tick);
            }
        }

        /// <summary>Sends exactly one fresh Return and bounds the acceptance wait.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void AdvanceAcceptance(nint window, int tick)
        {
            if (_stage == HeldWaylandStage.WaitingForFresh && tick - _stageTick >= BlockedResponsiveTicks)
            {
                FreshSent = SendReturn(window);
                _stage = HeldWaylandStage.AcceptanceRequested;
                _stageTick = tick;
            }
            else if (_stage == HeldWaylandStage.AcceptanceRequested && tick - _stageTick >= AcceptanceTicks)
            {
                NativeMethods.Respond(window, Cancel);
            }
        }
    }
}
