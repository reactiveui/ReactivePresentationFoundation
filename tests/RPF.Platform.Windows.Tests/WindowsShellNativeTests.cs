// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Shell;
using RPF.Platform.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs the taskbar item and the jump list against the real Windows shell: <c>ITaskbarList3</c> on a shown window and <c>ICustomDestinationList</c> with a committed list.</summary>
[NotInParallel]
public sealed partial class WindowsShellNativeTests
{
    /// <summary>The slot of <c>SetProgressValue</c> in <c>ITaskbarList3</c>.</summary>
    private const int SetProgressValueSlot = 9;

    /// <summary>The slot of <c>SetProgressState</c> in <c>ITaskbarList3</c>.</summary>
    private const int SetProgressStateSlot = 10;

    /// <summary>The slot of <c>SetThumbnailTooltip</c> in <c>ITaskbarList3</c>.</summary>
    private const int SetThumbnailTooltipSlot = 19;

    /// <summary>The slot of <c>DeleteList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int DeleteListSlot = 10;

    /// <summary>The slot of <c>SetAppID</c> in <c>ICustomDestinationList</c>.</summary>
    private const int SetAppIdSlot = 3;

    /// <summary>The slot of <c>BeginList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int BeginListSlot = 4;

    /// <summary>The slot of <c>AbortList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int AbortListSlot = 11;

    /// <summary>The slot of <c>GetCount</c> in <c>IObjectArray</c>.</summary>
    private const int GetCountSlot = 3;

    /// <summary>The slot of <c>HrInit</c> in <c>ITaskbarList</c>.</summary>
    private const int HrInitSlot = 3;

    /// <summary>The <c>TBPF_NORMAL</c> flag.</summary>
    private const uint ProgressNormal = 2;

    /// <summary>The total of the progress of the checks.</summary>
    private const ulong ProgressTotal = 1000;

    /// <summary>The completed part of the progress of the checks.</summary>
    private const ulong ProgressDone = 250;

    /// <summary>Half of the progress.</summary>
    private const double Half = 0.5;

    /// <summary>The side of the thumbnail clip of the checks.</summary>
    private const double ClipSize = 50;

    /// <summary>The width of the window of the checks.</summary>
    private const double WindowSize = 300;

    /// <summary>A real taskbar list initializes and accepts the calls of the progress and the thumbnail text for a real window.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TaskbarListAcceptsProgressAndTooltipForRealWindow()
    {
        SkipOffWindows();

        var result = await Task.Run(ObserveTaskbarList);
        await Assert.That(result.Created).IsTrue();
        await Assert.That(result.Initialized).IsEqualTo(0);
        await Assert.That(result.State).IsEqualTo(0);
        await Assert.That(result.Value).IsEqualTo(0);
        await Assert.That(result.Tooltip).IsEqualTo(0);
    }

    /// <summary>The session the application uses applies every part of a taskbar item to a real window and is released without a failure.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TaskbarSessionAppliesItemToRealWindow()
    {
        SkipOffWindows();

        var result = await Task.Run(ObserveTaskbarSession);
        await Assert.That(result.Opened).IsTrue();
        await Assert.That(result.Failure).IsNull();
    }

    /// <summary>A destination list begins, takes a category of tasks and commits against the real shell, and then reads back as an empty list of removed items.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task JumpListCommitsCategoryAgainstRealShell()
    {
        SkipOffWindows();

        var result = await Task.Run(ObserveJumpList);
        await Assert.That(result.Began).IsTrue();
        await Assert.That(result.Failure).IsNull();
        await Assert.That(result.Rejected).IsEqualTo(0);
        await Assert.That(result.Removed).IsEqualTo(0);
        await Assert.That(result.Deleted).IsEqualTo(0);
    }

    /// <summary>Stops a check that needs Windows when the host is another system.</summary>
    private static void SkipOffWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The shell runs only on Windows.");
        }
    }

    /// <summary>Calls the progress methods of a real taskbar list.</summary>
    /// <returns>The results of the calls.</returns>
    private static TaskbarListObservation ObserveTaskbarList()
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            var window = new Window { Width = WindowSize, Height = WindowSize };
            window.Show();
            try
            {
                var handle = new WindowInteropHelper(window).Handle;
                var list = ShellCom.Create(ShellCom.TaskbarListClass, ShellCom.TaskbarList3Interface);
                if (list.IsNull)
                {
                    return default;
                }

                try
                {
                    var (initialized, state, value, tooltip) = ShellNativeCalls.Progress(list, handle, ProgressNormal, ProgressDone, ProgressTotal, "RPF taskbar check");
                    return new(true, initialized, state, value, tooltip);
                }
                finally
                {
                    list.Release();
                }
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Applies a taskbar item to a real window through the session of the application.</summary>
    /// <returns>Whether a session opened and the failure, if any.</returns>
    private static SessionObservation ObserveTaskbarSession()
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            var window = new Window { Width = WindowSize, Height = WindowSize };
            window.Show();
            try
            {
                using var session = new WindowsTaskbarBackend().Open(window);
                if (session is null)
                {
                    return default;
                }

                try
                {
                    session.SetProgress(TaskbarItemProgressState.Normal, Half);
                    session.SetProgress(TaskbarItemProgressState.Indeterminate, 0);
                    session.SetProgress(TaskbarItemProgressState.None, 0);
                    session.SetDescription("RPF taskbar check");
                    session.SetThumbnailClip(new Rect(0, 0, ClipSize, ClipSize));
                    session.SetThumbnailClip(null);
                    session.SetOverlay(null);
                    session.SetThumbButtons([new ThumbButtonInfo { Description = "check", IsEnabled = true }]);
                    session.SetThumbButtons([]);
                    return new(true, null);
                }
                catch (Exception exception)
                {
                    return new(true, exception.ToString());
                }
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Builds, commits and deletes a destination list for a private application ID.</summary>
    /// <returns>The observations.</returns>
    private static JumpListObservation ObserveJumpList()
    {
        var applicationId = $"RPF.Tests.JumpList.{Guid.NewGuid():N}";
        if (SetCurrentProcessExplicitAppUserModelID(applicationId) < 0)
        {
            return new(false, "The application ID was not accepted.", 0, 0, 0);
        }

        try
        {
            var session = new WindowsJumpListBackend().Begin();
            if (session is null)
            {
                return default;
            }

            var rejected = 0;
            var removed = session.RemovedItems.Count;
            try
            {
                List<JumpItem> rejectedItems = [];
                List<JumpItemRejectionReason> reasons = [];
                var task = new JumpTask
                {
                    Title = "RPF jump list check",
                    ApplicationPath = Environment.ProcessPath,
                    Arguments = "--check",
                    Description = "A task from the checks",
                    IconResourcePath = Environment.ProcessPath,
                };
                session.AddCategory(null, [task], rejectedItems, reasons);
                session.AppendKnownCategories(false, false);
                session.Commit();
                rejected = rejectedItems.Count;
            }
            catch (Exception exception)
            {
                return new(true, exception.ToString(), rejected, removed, 0);
            }
            finally
            {
                session.Dispose();
            }

            return new(true, null, rejected, removed, DeleteList(applicationId));
        }
        finally
        {
            _ = SetCurrentProcessExplicitAppUserModelID(null);
        }
    }

    /// <summary>Deletes the committed destination list of an application ID.</summary>
    /// <param name="applicationId">The application ID.</param>
    /// <returns>The HRESULT.</returns>
    private static int DeleteList(string applicationId)
    {
        var list = ShellCom.Create(ShellCom.DestinationListClass, ShellCom.DestinationListInterface);
        if (list.IsNull)
        {
            return -1;
        }

        try
        {
            return ShellNativeCalls.DeleteList(list, applicationId);
        }
        finally
        {
            list.Release();
        }
    }

    /// <summary>Sets the explicit application user model ID of the process.</summary>
    /// <param name="applicationId">The ID, or null to clear it.</param>
    /// <returns>The HRESULT.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32.dll", EntryPoint = "SetCurrentProcessExplicitAppUserModelID", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SetCurrentProcessExplicitAppUserModelID(string? applicationId);

    /// <summary>The results of the calls of a real taskbar list.</summary>
    /// <param name="Created">Whether the list was created.</param>
    /// <param name="Initialized">The HRESULT of <c>HrInit</c>.</param>
    /// <param name="State">The HRESULT of <c>SetProgressState</c>.</param>
    /// <param name="Value">The HRESULT of <c>SetProgressValue</c>.</param>
    /// <param name="Tooltip">The HRESULT of <c>SetThumbnailTooltip</c>.</param>
    private readonly record struct TaskbarListObservation(bool Created, int Initialized, int State, int Value, int Tooltip);

    /// <summary>The result of applying an item through a session.</summary>
    /// <param name="Opened">Whether a session opened.</param>
    /// <param name="Failure">The failure, or null.</param>
    private readonly record struct SessionObservation(bool Opened, string? Failure);

    /// <summary>The result of the jump list checks.</summary>
    /// <param name="Began">Whether a list began.</param>
    /// <param name="Failure">The failure, or null.</param>
    /// <param name="Rejected">The number of rejected items.</param>
    /// <param name="Removed">The number of items the user removed.</param>
    /// <param name="Deleted">The HRESULT of deleting the list.</param>
    private readonly record struct JumpListObservation(bool Began, string? Failure, int Rejected, int Removed, int Deleted);
}
