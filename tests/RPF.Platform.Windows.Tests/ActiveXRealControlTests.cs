// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using RPF.Platform.Windows.Interop;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives a real ActiveX control of Windows, the Web Browser control, through the OLE container of the host.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed partial class ActiveXRealControlTests
{
    /// <summary>Selects the internal members of the host.</summary>
    private const BindingFlags NonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>The verb <c>OLEIVERB_INPLACEACTIVATE</c>.</summary>
    private const int InPlaceActivate = -5;

    /// <summary>The width of the control.</summary>
    private const int ControlWidth = 300;

    /// <summary>The height of the control.</summary>
    private const int ControlHeight = 200;

    /// <summary>The factor by which the area of the control is shrunk.</summary>
    private const int Shrink = 2;

    /// <summary>The style <c>WS_POPUP</c>.</summary>
    private const uint PopupStyle = 0x80000000;

    /// <summary>The characters that are read of a class name.</summary>
    private const int ClassNameLength = 64;

    /// <summary>The integers in a rectangle.</summary>
    private const int RectangleFields = 4;

    /// <summary>The index of the right edge in a rectangle.</summary>
    private const int RightField = 2;

    /// <summary>The class of the window of the Web Browser control.</summary>
    private const string EmbeddingClass = "Shell Embedding";

    /// <summary>The class of the Web Browser control, <c>Shell.Explorer.2</c>.</summary>
    private static readonly Guid WebBrowserClass = new("8856F961-340A-11D0-A96B-00C04FD705A2");

    /// <summary>The Web Browser control is created, activated in place under a real window, resized and released.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WebBrowserControlRunsInPlaceUnderARealWindow()
    {
        var observation = await Task.Run(static () => OnApartment(Observe));
        await Assert.That(observation.Created).IsTrue();
        await Assert.That(observation.Window).IsNotEqualTo(0L);
        await Assert.That(observation.ClassName).IsEqualTo(EmbeddingClass);
        await Assert.That(observation.IsChild).IsTrue();
        await Assert.That(observation.Activation).IsEqualTo(0);
        await Assert.That(observation.Width).IsEqualTo(ControlWidth / Shrink);
        await Assert.That(observation.Deactivation).IsEqualTo(0);
        await Assert.That(observation.ExistsAfter).IsFalse();
    }

    /// <summary>A host in a real window activates the Web Browser control in place, and disposing the host destroys the window of the control.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task HostActivatesWebBrowserControlInARealWindow()
    {
        var observation = await Task.Run(static () => OnApartment(ObserveHost));
        await Assert.That(observation.Created).IsTrue();
        await Assert.That(observation.State).IsEqualTo(ActiveXHostState.InPlaceActive);
        await Assert.That(observation.ClassName).IsEqualTo(EmbeddingClass);
        await Assert.That(observation.IsChild).IsTrue();
        await Assert.That(observation.Width).IsGreaterThan(0);
        await Assert.That(observation.ExistsAfter).IsFalse();
    }

    /// <summary>Runs a function on an apartment thread that has initialized OLE.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="function">The function.</param>
    /// <returns>The result.</returns>
    private static T OnApartment<T>(Func<T> function)
    {
        T? result = default;
        Exception? failure = null;
        Thread thread = new(() =>
        {
            _ = UnsafeNativeMethods.OleInitialize(0);
            try
            {
                result = function();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                UnsafeNativeMethods.OleUninitialize();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return failure is null ? result! : throw new InvalidOperationException("The control failed.", failure);
    }

    /// <summary>Runs the control through its life.</summary>
    /// <returns>What was observed.</returns>
    private static Observation Observe()
    {
        var host = NativeMethods.CreateWindow(0, "STATIC", string.Empty, PopupStyle, 0, 0, ControlWidth, ControlHeight, 0, 0, 0, 0);
        FakeActiveXOwner owner = new() { Parent = host };
        ActiveXNativeControl control;
        try
        {
            control = new(Win32ActiveXOleApi.Instance, WebBrowserClass, owner);
        }
        catch (COMException)
        {
            _ = NativeMethods.DestroyWindow(host);
            return new();
        }

        try
        {
            if (control.NeedsClientSiteFirst)
            {
                control.SetClientSite(true);
            }

            control.Run();
            if (!control.NeedsClientSiteFirst)
            {
                control.SetClientSite(true);
            }

            var activation = control.DoVerb(InPlaceActivate, host, new(0, 0, ControlWidth, ControlHeight));
            _ = control.GetWindow(out var window);
            var isChild = NativeMethods.GetParent(window) == host;
            var name = ClassOf(window);
            control.SetObjectRects(new(0, 0, ControlWidth / Shrink, ControlHeight / Shrink));
            var shrunk = ClientWidth(window);
            var deactivation = control.UIDeactivate();
            control.InPlaceDeactivate();
            control.SetClientSite(false);
            control.Dispose();
            return new()
            {
                Created = true,
                Window = window,
                ClassName = name,
                IsChild = isChild,
                Activation = activation,
                Width = shrunk,
                Deactivation = deactivation,
                ExistsAfter = NativeMethods.IsWindow(window) != 0,
            };
        }
        finally
        {
            control.Dispose();
            _ = NativeMethods.DestroyWindow(host);
        }
    }

    /// <summary>Hosts the control in a shown window.</summary>
    /// <returns>What was observed.</returns>
    private static Observation ObserveHost()
    {
        using var backend = new WindowsNativeWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        var previousProvider = ActiveXControls.Provider;
        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            ActiveXControls.Provider = new WindowsActiveXProvider(Win32ActiveXOleApi.Instance);
            var host = (ActiveXHost)Activator.CreateInstance(typeof(ActiveXHost), NonPublic, null, [WebBrowserClass], null)!;
            host.Width = ControlWidth;
            host.Height = ControlHeight;
            var window = new Window { Content = host, Width = ControlWidth * Shrink, Height = ControlHeight * Shrink };
            window.Show();
            var control = (nint)Read(host, "ControlHandle");
            var parent = (nint)Read(host, "ParentHandle");
            var state = (ActiveXHostState)Read(host, "ActiveXState");
            var isChild = parent != 0 && NativeMethods.GetParent(control) == parent;
            var name = ClassOf(control);
            var width = ClientWidth(control);
            window.Close();
            host.Dispose();
            return new()
            {
                Created = true,
                Window = control,
                ClassName = name,
                IsChild = isChild,
                State = state,
                Width = width,
                ExistsAfter = NativeMethods.IsWindow(control) != 0,
            };
        }
        catch (COMException)
        {
            return new();
        }
        finally
        {
            ActiveXControls.Provider = previousProvider;
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Reads an internal property of the host.</summary>
    /// <param name="host">The host.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object Read(ActiveXHost host, string name) => typeof(ActiveXHost).GetProperty(name, NonPublic)!.GetValue(host)!;

    /// <summary>Gets the class name of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The name.</returns>
    private static string ClassOf(nint window)
    {
        Span<byte> name = stackalloc byte[ClassNameLength * sizeof(char)];
        var length = NativeMethods.GetClassName(window, ref MemoryMarshal.GetReference(name), ClassNameLength);
        return Encoding.Unicode.GetString(name[..(length * sizeof(char))]);
    }

    /// <summary>Gets the width of the client area of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The width.</returns>
    private static int ClientWidth(nint window)
    {
        Span<int> rectangle = stackalloc int[RectangleFields];
        _ = NativeMethods.GetClientRect(window, ref MemoryMarshal.GetReference(rectangle));
        return rectangle[RightField] - rectangle[0];
    }

    /// <summary>The functions of Windows that the test calls.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a window.</summary>
        /// <param name="exStyle">The extended style.</param>
        /// <param name="className">The class.</param>
        /// <param name="title">The title.</param>
        /// <param name="style">The style.</param>
        /// <param name="x">The left edge.</param>
        /// <param name="y">The top edge.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <param name="parent">The parent.</param>
        /// <param name="menu">The menu.</param>
        /// <param name="instance">The module.</param>
        /// <param name="parameter">The creation parameter.</param>
        /// <returns>The window.</returns>
        [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateWindow(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

        /// <summary>Destroys a window.</summary>
        /// <param name="window">The window.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DestroyWindow(nint window);

        /// <summary>Tests whether a window exists.</summary>
        /// <param name="window">The window.</param>
        /// <returns>Nonzero when it exists.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int IsWindow(nint window);

        /// <summary>Gets the parent of a window.</summary>
        /// <param name="window">The window.</param>
        /// <returns>The parent.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetParent(nint window);

        /// <summary>Gets the client area of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="rectangle">The first of the four integers that receive the area.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetClientRect(nint window, ref int rectangle);

        /// <summary>Gets the class of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="name">The first character of the buffer that receives the name.</param>
        /// <param name="count">The size of the buffer.</param>
        /// <returns>The number of characters.</returns>
        [LibraryImport("user32.dll", EntryPoint = "GetClassNameW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetClassName(nint window, ref byte name, int count);
    }

    /// <summary>What was observed of a control.</summary>
    private sealed record Observation
    {
        /// <summary>Gets a value indicating whether the control could be created.</summary>
        internal bool Created { get; init; }

        /// <summary>Gets the window of the control.</summary>
        internal long Window { get; init; }

        /// <summary>Gets the class of the window.</summary>
        internal string ClassName { get; init; } = string.Empty;

        /// <summary>Gets a value indicating whether the window is a child of the window of the host.</summary>
        internal bool IsChild { get; init; }

        /// <summary>Gets the result of the activation.</summary>
        internal int Activation { get; init; }

        /// <summary>Gets the state of the host as it was observed.</summary>
        internal ActiveXHostState State { get; init; }

        /// <summary>Gets the width of the client area of the control.</summary>
        internal int Width { get; init; }

        /// <summary>Gets the result of the user interface deactivation.</summary>
        internal int Deactivation { get; init; }

        /// <summary>Gets a value indicating whether the window of the control still exists after it was released.</summary>
        internal bool ExistsAfter { get; init; }
    }
}
