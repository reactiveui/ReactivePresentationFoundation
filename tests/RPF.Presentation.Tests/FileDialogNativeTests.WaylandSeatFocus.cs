// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that the private X pointer agrees with the GTK position.</summary>
    /// <param name="display">The private X connection.</param>
    /// <param name="host">The verified private RDP client.</param>
    /// <param name="expectedX">The expected root-relative X coordinate.</param>
    /// <param name="expectedY">The expected root-relative Y coordinate.</param>
    /// <param name="observation">The sampled private X state.</param>
    /// <returns>Whether the host, position and input mask agree.</returns>
    private static bool IsObservedPrivateHostPointer(nint display, nuint host, int expectedX, int expectedY, out string observation)
    {
        var root = NativeMethods.EscapeRootWindow(display);
        var queried = NativeMethods.SeatFocusQueryPointer(display, root, out var pointerRoot, out var child, out var x, out var y, out _, out _, out var mask) != 0;
        observation = $"queried={queried}, root=0x{pointerRoot:x}, expected-root=0x{root:x}, child=0x{child:x}, host=0x{host:x}, " +
            $"observed=({x},{y}), expected=({expectedX},{expectedY}), mask=0x{mask:x}";
        return queried && pointerRoot == root && child == host && mask == 0 && x == expectedX && y == expectedY;
    }

    /// <summary>Requires GTK's named native file list to be mapped and have an empty model.</summary>
    /// <param name="window">The live chooser.</param>
    /// <returns>The borrowed empty native list.</returns>
    private static nint GetEmptyFocusTree(nint window)
    {
        var type = (nuint)Call("GetFileChooserWidgetType")!;
        var tree = NativeMethods.GetChooserTemplateChild(FileChooser(window), type, "browse_files_tree_view");
        var model = tree == 0 ? 0 : NativeMethods.RefreshTreeModel(tree);
        if (model == 0 || NativeMethods.CountTreeChildren(model, 0) != 0 ||
            NativeMethods.SeatWidgetVisible(tree) == 0 || NativeMethods.SeatWidgetMapped(tree) == 0)
        {
            throw new InvalidOperationException(
                $"The native file list is not visibly mapped with a verified empty model: tree=0x{tree:x}, model=0x{model:x}, " +
                $"rows={(model == 0 ? -1 : NativeMethods.CountTreeChildren(model, 0))}, " +
                $"visible={(tree == 0 ? 0 : NativeMethods.SeatWidgetVisible(tree))}, mapped={(tree == 0 ? 0 : NativeMethods.SeatWidgetMapped(tree))}.");
        }

        return tree;
    }

    /// <summary>Derives the target from the native list's actual bin-window allocation.</summary>
    /// <param name="window">The chooser coordinate target.</param>
    /// <param name="tree">The empty list widget.</param>
    /// <param name="bin">The native list content window.</param>
    /// <returns>The chooser-relative center of the empty content region.</returns>
    private static (int X, int Y) GetEmptyFocusPoint(nint window, nint tree, nint bin)
    {
        const int midpoint = 2;
        var width = bin == 0 ? 0 : NativeMethods.SeatFocusWindowWidth(bin);
        var height = bin == 0 ? 0 : NativeMethods.SeatFocusWindowHeight(bin);
        if (width <= midpoint || height <= midpoint)
        {
            throw new InvalidOperationException($"The native empty list has no usable content allocation: tree=0x{tree:x}, bin=0x{bin:x}, size=({width},{height}).");
        }

        NativeMethods.FileListToWidget(tree, width / midpoint, height / midpoint, out var x, out var y);
        if (NativeMethods.FileListTranslate(tree, window, x, y, out var topX, out var topY) == 0)
        {
            throw new InvalidOperationException("The empty list target cannot be translated to chooser coordinates.");
        }

        return (topX, topY);
    }

    /// <summary>Requires GTK to report the exact chooser-relative native target.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="target">The native target.</param>
    /// <param name="observation">The stored native pointer sample, without fixture paths.</param>
    /// <returns>Whether GTK reports the target.</returns>
    private static bool IsEmptyFocusTargetObserved(nint window, (int X, int Y) target, out string observation)
    {
        var inside = TryGetChooserPointer(window, out var x, out var y);
        observation = $"inside={inside}, target=({target.X},{target.Y}), observed=({x},{y})";
        return inside && x == target.X && y == target.Y;
    }

    /// <summary>Proves the native content target and submits one button press and release.</summary>
    /// <param name="display">The private Xvfb connection.</param>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="bin">The empty list content window.</param>
    private static void SubmitEmptyFocusClick(nint display, nint window, nint bin)
    {
        var top = NativeMethods.EscapeGdkWindow(window);
        var seat = NativeMethods.NestedPointerSeat(NativeMethods.EscapeGdkDisplay(top));
        var pointer = seat == 0 ? 0 : NativeMethods.NestedPointerDevice(seat);
        if (pointer == 0 || NativeMethods.NestedPointerAt(pointer, out _, out _) != bin)
        {
            throw new InvalidOperationException("The witnessed pointer is not over the empty native list content.");
        }

        var down = NativeMethods.FileListButton(display, 1, 1, 0);
        var up = NativeMethods.FileListButton(display, 1, 0, 0);
        _ = NativeMethods.EscapeSync(display, 0);
        if (down != 0 && up != 0)
        {
            return;
        }

        throw new InvalidOperationException("The private focus click could not be submitted.");
    }

    /// <summary>Declares read-only native empty-list bounds.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the tree's content window, excluding headers.</summary>
        /// <param name="tree">The native tree widget.</param>
        /// <returns>The borrowed GDK content window.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_tree_view_get_bin_window")]
        internal static partial nint SeatFocusBinWindow(nint tree);

        /// <summary>Gets the allocated GDK window width.</summary>
        /// <param name="window">The native content window.</param>
        /// <returns>The width in logical coordinates.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_width")]
        internal static partial int SeatFocusWindowWidth(nint window);

        /// <summary>Gets the allocated GDK window height.</summary>
        /// <param name="window">The native content window.</param>
        /// <returns>The height in logical coordinates.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_height")]
        internal static partial int SeatFocusWindowHeight(nint window);

        /// <summary>Reads the pointer on the private X server without changing it.</summary>
        /// <param name="display">The private X connection.</param>
        /// <param name="window">The private root window.</param>
        /// <param name="root">The pointer's root window.</param>
        /// <param name="child">The root child beneath the pointer.</param>
        /// <param name="rootX">The root-relative X coordinate.</param>
        /// <param name="rootY">The root-relative Y coordinate.</param>
        /// <param name="windowX">The queried-window-relative X coordinate.</param>
        /// <param name="windowY">The queried-window-relative Y coordinate.</param>
        /// <param name="mask">The current modifier and button mask.</param>
        /// <returns>Nonzero when the pointer is on the root's screen.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XQueryPointer")]
        internal static partial int SeatFocusQueryPointer(nint display, nuint window, out nuint root, out nuint child, out int rootX, out int rootY, out int windowX, out int windowY, out uint mask);
    }

    /// <summary>Activates only a witnessed empty native list through the private RDP client.</summary>
    private sealed partial class SeatRdpInput
    {
        /// <summary>The initial value for an observation that has not been sampled.</summary>
        private const string NotSampled = "not-sampled";

        /// <summary>The maximum number of ticks to wait for the existing pointer position.</summary>
        private const int ExistingPointerWaitLimit = 20;

        /// <summary>The unchanged folder captured before pointer input.</summary>
        private string? _focusFolder;

        /// <summary>The unchanged native selection captured before pointer input.</summary>
        private string[]? _focusSelection;

        /// <summary>Whether the single click has already been submitted.</summary>
        private bool _focusClicked;

        /// <summary>The prior readiness sample, compared again on a later GTK tick.</summary>
        private string[]? _focusPendingSelection;

        /// <summary>The sole submitted move, retained without owning native objects.</summary>
        private (nint Window, nint Bin, nuint Host, int TargetX, int TargetY, int RootX, int RootY)? _focusMove;

        /// <summary>The last focus-probe phase, retained after native cleanup.</summary>
        private string _focusPhase = "not-started";

        /// <summary>Whether the last readiness folder matched the expected fixture.</summary>
        private bool? _focusExpectedFolderMatches;

        /// <summary>Whether consecutive readiness selection samples matched.</summary>
        private bool? _focusSelectionStable;

        /// <summary>The last GTK pointer sample, retained without owning native objects.</summary>
        private string _focusGtkObservation = NotSampled;

        /// <summary>The last private X pointer sample, retained without owning native objects.</summary>
        private string _focusXObservation = NotSampled;

        /// <summary>Whether the submitted identities and coordinate mapping still match.</summary>
        private bool? _focusMoveMatches;

        /// <summary>The last replacement-pointer readiness sample.</summary>
        private string _focusPointerReadiness = NotSampled;

        /// <summary>The number of ticks allowed for the existing pointer position to settle.</summary>
        private int _focusExistingWaits;

        /// <summary>The last existing-position guard sample.</summary>
        private string _focusExistingObservation = NotSampled;

        /// <summary>Gets whether the pre-click folder and native selection were captured.</summary>
        internal bool FocusBeforeVerified => _focusSelection is not null && !string.IsNullOrEmpty(_focusFolder);

        /// <summary>Gets whether a later GTK tick preserved the folder and selection after clicking.</summary>
        internal bool FocusAfterVerified { get; private set; }

        /// <summary>Gets the stored focus observations without inspecting disposed native objects.</summary>
        internal string FocusDiagnostics =>
            $"focus-phase={_focusPhase}\nfocus-expected-folder-matches={_focusExpectedFolderMatches}\n" +
            $"focus-selection-stable={_focusSelectionStable}\nfocus-before-verified={FocusBeforeVerified}\n" +
            $"focus-after-verified={FocusAfterVerified}\nfocus-move={_focusMove}\n" +
            $"focus-move-matches={_focusMoveMatches}\nfocus-pointer-readiness={_focusPointerReadiness}\n" +
            $"focus-gtk-pointer={_focusGtkObservation}\nfocus-x-pointer={_focusXObservation}\n" +
            $"focus-existing-waits={_focusExistingWaits}\nfocus-existing={_focusExistingObservation}\n";

        /// <summary>Moves once toward a verified empty list, then waits for matching native observations.</summary>
        /// <param name="window">The live chooser.</param>
        /// <param name="expectedFolder">The empty fixture folder required before input.</param>
        /// <param name="expectedSeat">The observed replacement seat identity.</param>
        /// <returns>Whether click delivery has had a GTK dispatch tick and preserved state.</returns>
        internal bool TryFocusEmptyList(nint window, string expectedFolder, nint expectedSeat)
        {
            if (Environment.GetEnvironmentVariable("RPF_SEAT_TEST_FOCUS_EMPTY_LIST") != "1")
            {
                _focusPhase = "disabled";
                return true;
            }

            _focusPhase = "validating-environment";
            if (!IsEnvironmentReady())
            {
                return false;
            }

            if (!CaptureFocusSelection(window, expectedFolder))
            {
                return false;
            }

            _focusPhase = "verifying-folder-and-selection";
            VerifyFocusSelection(window);
            if (_focusClicked)
            {
                _focusPhase = "click-preserved-folder-and-selection";
                return true;
            }

            if (!IsFocusPointerReady(window, expectedSeat))
            {
                return false;
            }

            _focusPhase = "checking-empty-mapped-list";
            var tree = GetEmptyFocusTree(window);
            var bin = NativeMethods.SeatFocusBinWindow(tree);
            var target = GetEmptyFocusPoint(window, tree, bin);
            var display = NativeMethods.NestedOpenDisplay(0);
            if (display == 0)
            {
                throw new InvalidOperationException("The private Xvfb display is unavailable.");
            }

            try
            {
                _focusPhase = "checking-private-host";
                var host = FindHost(display);
                _ = NativeMethods.EscapeSetFocus(display, host, 1, 0);
                _ = NativeMethods.EscapeSync(display, 0);
                _focusClicked = AdvanceEmptyFocusPointer(display, window, host, bin, target);
                return false;
            }
            finally
            {
                _ = NativeMethods.NestedCloseDisplay(display);
            }
        }

        /// <summary>Requires the same folder and selection after focus input and F8 delivery.</summary>
        /// <param name="window">The live chooser.</param>
        internal void VerifyFocusSelection(nint window)
        {
            if (_focusSelection is not null &&
                (!string.Equals(CurrentFolder(window), _focusFolder, StringComparison.Ordinal) ||
                !SelectedNames(window).SequenceEqual(_focusSelection, StringComparer.Ordinal)))
            {
                throw new InvalidOperationException("The focus-only click changed the chooser folder or selection.");
            }

            FocusAfterVerified |= _focusClicked;
        }

        /// <summary>Waits for the replacement seat's pointer to be witnessed inside the chooser.</summary>
        /// <param name="window">The live GTK chooser.</param>
        /// <param name="expectedSeat">The observed replacement seat identity.</param>
        /// <returns>Whether the replacement pointer is available inside the chooser.</returns>
        private bool IsFocusPointerReady(nint window, nint expectedSeat)
        {
            _focusPhase = "waiting-replacement-pointer";
            var top = NativeMethods.EscapeGdkWindow(window);
            var display = top == 0 ? 0 : NativeMethods.EscapeGdkDisplay(top);
            var seat = display == 0 ? 0 : NativeMethods.NestedPointerSeat(display);
            var pointer = seat == 0 ? 0 : NativeMethods.NestedPointerDevice(seat);
            var x = 0;
            var y = 0;
            var ready = expectedSeat != 0 && seat == expectedSeat && pointer != 0 && TryGetChooserPointer(window, out x, out y);
            _focusPointerReadiness = $"expected-seat=0x{expectedSeat:x}, default-seat=0x{seat:x}, pointer=0x{pointer:x}, inside={ready}, observed=({x},{y})";
            return ready;
        }

        /// <summary>Submits one bounded move and clicks only with matching GTK and private X observations.</summary>
        /// <param name="display">The private Xvfb connection.</param>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="host">The verified private RDP client.</param>
        /// <param name="bin">The verified empty list content window.</param>
        /// <param name="target">The target derived from the native bin allocation.</param>
        /// <returns>Whether the single click was submitted.</returns>
        private bool AdvanceEmptyFocusPointer(nint display, nint window, nuint host, nint bin, (int X, int Y) target)
        {
            var bounds = GetNestedHostBounds(display, host);
            if (_focusMove is null)
            {
                if (TryClickObservedEmptyList(display, window, host, bin, bounds))
                {
                    return true;
                }

                _focusExistingWaits++;
                if (_focusExistingWaits < ExistingPointerWaitLimit)
                {
                    _focusPhase = "waiting-existing-pointer";
                    return false;
                }

                SubmitEmptyFocusMove(display, window, host, bin, target, bounds);
                return false;
            }

            var mappingMatches = MatchesEmptyFocusMove(window, host, bin, target, bounds);
            _focusMoveMatches = mappingMatches;
            var gtkMatches = IsEmptyFocusTargetObserved(window, target, out _focusGtkObservation);
            var hostMatches = IsEmptyFocusHostPointerObserved(display, host);
            SetFocusWaitPhase(mappingMatches, gtkMatches);
            if (!mappingMatches || !gtkMatches || !hostMatches)
            {
                return false;
            }

            _focusPhase = "verifying-bin-and-submitting-click";
            SubmitEmptyFocusClick(display, window, bin);
            _focusPhase = "click-submitted";
            return true;
        }

        /// <summary>Clicks an already witnessed empty-list position when both displays agree.</summary>
        /// <param name="display">The private X connection.</param>
        /// <param name="window">The live GTK chooser.</param>
        /// <param name="host">The verified private RDP client.</param>
        /// <param name="bin">The verified empty list content window.</param>
        /// <param name="bounds">The private host allocation.</param>
        /// <returns>Whether a click was submitted at the observed position.</returns>
        private bool TryClickObservedEmptyList(nint display, nint window, nuint host, nint bin, (int X, int Y, int Width, int Height) bounds)
        {
            var top = NativeMethods.EscapeGdkWindow(window);
            var seat = NativeMethods.NestedPointerSeat(NativeMethods.EscapeGdkDisplay(top));
            var pointer = seat == 0 ? 0 : NativeMethods.NestedPointerDevice(seat);
            var inside = TryGetChooserPointer(window, out var gtkX, out var gtkY);
            var hostMatches = IsObservedPrivateHostPointer(display, host, checked(bounds.X + gtkX), checked(bounds.Y + gtkY), out var hostObservation);
            var under = pointer == 0 ? 0 : NativeMethods.NestedPointerAt(pointer, out _, out _);
            _focusExistingObservation = $"inside={inside}, gtk=({gtkX},{gtkY}), bounds={bounds}, pointer=0x{pointer:x}, under=0x{under:x}, bin=0x{bin:x}, {hostObservation}";
            if (!inside || !hostMatches ||
                gtkX < 0 || gtkY < 0 || gtkX >= bounds.Width || gtkY >= bounds.Height ||
                under != bin)
            {
                return false;
            }

            _focusPhase = "submitting-observed-empty-list-click";
            SubmitEmptyFocusClick(display, window, bin);
            _focusPhase = "observed-empty-list-click-submitted";
            return true;
        }

        /// <summary>Records the first unmet wait predicate without inspecting native state.</summary>
        /// <param name="mappingMatches">Whether the submitted move remains valid.</param>
        /// <param name="gtkMatches">Whether GTK reports the exact target.</param>
        private void SetFocusWaitPhase(bool mappingMatches, bool gtkMatches)
        {
            _focusPhase = "waiting-private-x-pointer";
            if (!mappingMatches)
            {
                _focusPhase = "waiting-move-mapping";
                return;
            }

            if (gtkMatches)
            {
                return;
            }

            _focusPhase = "waiting-gtk-target";
        }

        /// <summary>Validates the native target and submits the only permitted pointer move.</summary>
        /// <param name="display">The private Xvfb connection.</param>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="host">The verified private RDP client.</param>
        /// <param name="bin">The verified empty list content window.</param>
        /// <param name="target">The target derived from the native bin allocation.</param>
        /// <param name="bounds">The current private host allocation.</param>
        private void SubmitEmptyFocusMove(nint display, nint window, nuint host, nint bin, (int X, int Y) target, (int X, int Y, int Width, int Height) bounds)
        {
            _focusPhase = "checking-move-bounds";
            if (target.X < 0 || target.Y < 0 || target.X >= bounds.Width || target.Y >= bounds.Height)
            {
                throw new InvalidOperationException($"The native empty-list target ({target.X},{target.Y}) is outside the private host ({bounds.Width},{bounds.Height}).");
            }

            var rootX = checked(bounds.X + target.X);
            var rootY = checked(bounds.Y + target.Y);
            _focusMove = (window, bin, host, target.X, target.Y, rootX, rootY);
            _focusPhase = "submitting-single-move";
            if (NativeMethods.FileListMotion(display, -1, rootX, rootY, 0) == 0)
            {
                throw new InvalidOperationException("Cannot submit the single private empty-list pointer move.");
            }

            _ = NativeMethods.EscapeSync(display, 0);
            _focusPhase = "single-move-submitted";
        }

        /// <summary>Requires the sole submitted move to retain its identities and coordinate mapping.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="host">The verified private RDP client.</param>
        /// <param name="bin">The verified empty list content window.</param>
        /// <param name="target">The current native target.</param>
        /// <param name="bounds">The current private host allocation.</param>
        /// <returns>Whether the submitted move remains valid.</returns>
        private bool MatchesEmptyFocusMove(nint window, nuint host, nint bin, (int X, int Y) target, (int X, int Y, int Width, int Height) bounds)
        {
            var move = _focusMove.GetValueOrDefault();
            return move.Window == window && move.Bin == bin && move.Host == host &&
                move.TargetX == target.X && move.TargetY == target.Y &&
                move.RootX == checked(bounds.X + target.X) && move.RootY == checked(bounds.Y + target.Y) &&
                target.X < bounds.Width && target.Y < bounds.Height;
        }

        /// <summary>Requires the private root pointer to remain at the sole submitted position.</summary>
        /// <param name="display">The private Xvfb connection.</param>
        /// <param name="host">The verified private RDP client.</param>
        /// <returns>Whether the root coordinates, client identity, and input mask match.</returns>
        private bool IsEmptyFocusHostPointerObserved(nint display, nuint host)
        {
            var move = _focusMove.GetValueOrDefault();
            var root = NativeMethods.EscapeRootWindow(display);
            var queried = NativeMethods.SeatFocusQueryPointer(display, root, out var pointerRoot, out var child, out var pointerX, out var pointerY, out _, out _, out var mask) != 0;
            _focusXObservation = $"queried={queried}, root=0x{pointerRoot:x}, expected-root=0x{root:x}, child=0x{child:x}, expected-host=0x{host:x}, " +
                $"observed=({pointerX},{pointerY}), submitted=({move.RootX},{move.RootY}), mask=0x{mask:x}";
            return queried &&
                pointerRoot == root && child == host && pointerX == move.RootX && pointerY == move.RootY && mask == 0;
        }

        /// <summary>Waits for a folder, then captures its native selection without changing it.</summary>
        /// <param name="window">The live chooser.</param>
        /// <param name="expectedFolder">The fixture's required current folder.</param>
        /// <returns>Whether a current folder and its selection have been captured.</returns>
        private bool CaptureFocusSelection(nint window, string expectedFolder)
        {
            if (_focusSelection is not null)
            {
                return true;
            }

            var folder = CurrentFolder(window);
            _focusExpectedFolderMatches = string.Equals(folder, expectedFolder, StringComparison.Ordinal);
            if (_focusExpectedFolderMatches != true)
            {
                _focusPhase = "waiting-expected-folder";
                _focusSelectionStable = false;
                _focusPendingSelection = null;
                return false;
            }

            _focusPhase = "checking-readiness-empty-mapped-list";
            _ = GetEmptyFocusTree(window);
            var selection = SelectedNames(window);
            _focusSelectionStable = _focusPendingSelection is not null && selection.SequenceEqual(_focusPendingSelection, StringComparer.Ordinal);
            if (_focusSelectionStable != true)
            {
                _focusPhase = "waiting-stable-selection";
                _focusPendingSelection = selection;
                return false;
            }

            _focusFolder = folder;
            _focusSelection = selection;
            _focusPhase = "readiness-captured";
            return true;
        }
    }
}
