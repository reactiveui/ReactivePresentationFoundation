// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Runs scenarios on an isolated dispatcher with windows whose native host carries child windows, and provides the fake host and the hosting elements.</summary>
internal static class HwndHostFixtures
{
    /// <summary>The seconds a scenario may take.</summary>
    private const int ScenarioTimeoutSeconds = 60;

    /// <summary>Runs a scenario that does not need the window host factory.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous scenario.</param>
    /// <returns>The result of the scenario.</returns>
    internal static Task<T> OnUiThread<T>(Func<T> scenario) => OnUiThread(_ => scenario());

    /// <summary>Runs a scenario on a new thread with the fake window hosts installed, and restores the runtime state afterwards.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous scenario.</param>
    /// <returns>The result of the scenario.</returns>
    internal static async Task<T> OnUiThread<T>(Func<ChildHostFactory, T> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var applicationField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application publication field is missing.");
        var previousApplication = applicationField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                applicationField.SetValue(null, null);
                var factory = new ChildHostFactory();
                PresentationRuntime.HostFactory = factory;
                completion.SetResult(scenario(factory));
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            applicationField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Creates the fake hosts of the windows.</summary>
    internal sealed class ChildHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the hosts created so far.</summary>
        internal List<ChildHost> Hosts { get; } = [];

        /// <summary>Gets or sets the attach result that hosts created from now on report.</summary>
        internal NativeChildAttachResult NextAttachResult { get; set; }

        /// <summary>Creates a fake host for a window.</summary>
        /// <param name="window">The window.</param>
        /// <returns>The host.</returns>
        public IWindowHost Create(Window window)
        {
            var host = new ChildHost { ParentHandle = (nint)(Hosts.Count + 1) * ChildHost.ParentStep, AttachResult = NextAttachResult };
            Hosts.Add(host);
            return host;
        }
    }

    /// <summary>A window host that records what a hosted element asks of the native window.</summary>
    internal sealed class ChildHost : IWindowHost, INativeChildWindowHost
    {
        /// <summary>The distance between the parent handles of two windows.</summary>
        internal const int ParentStep = 1000;

        /// <summary>The size of the window a fake child is created with, in device pixels.</summary>
        internal const int NativeSize = 200;

        /// <summary>The handles of the children that are attached.</summary>
        private readonly HashSet<nint> _attached = [];

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets or sets the handle of the native window of this host.</summary>
        internal nint ParentHandle { get; set; }

        /// <summary>Gets or sets the result of the next attach.</summary>
        internal NativeChildAttachResult AttachResult { get; set; }

        /// <summary>Gets the calls in the order they were made, as text.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets the last hook that was attached.</summary>
        internal HwndSourceHook? Hook { get; private set; }

        /// <summary>Gets the last bounds sent.</summary>
        internal Rect LastBounds { get; private set; }

        /// <summary>Gets the last clip sent, or empty when the clip was cleared.</summary>
        internal Rect LastClip { get; private set; } = Rect.Empty;

        /// <summary>Gets the last visibility sent.</summary>
        internal bool LastVisible { get; private set; }

        /// <summary>Gets whether a child has focus.</summary>
        internal bool Focused { get; private set; }

        /// <inheritdoc/>
        bool INativeChildWindowHost.SupportsNativeChildWindows => IsOpen;

        /// <inheritdoc/>
        IntPtr INativeChildWindowHost.ChildParentHandle => ParentHandle;

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;

        /// <inheritdoc/>
        NativeChildAttachResult INativeChildWindowHost.AttachChildWindow(IntPtr child, HwndSourceHook? messageHook)
        {
            Calls.Add($"attach:{child}:{ParentHandle}");
            if (AttachResult != NativeChildAttachResult.Attached)
            {
                return AttachResult;
            }

            _ = _attached.Add(child);
            Hook = messageHook;
            return NativeChildAttachResult.Attached;
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.DetachChildWindow(IntPtr child)
        {
            Calls.Add($"detach:{child}");
            _ = _attached.Remove(child);
        }

        /// <inheritdoc/>
        bool INativeChildWindowHost.IsChildWindow(IntPtr child) => child != 0;

        /// <inheritdoc/>
        bool INativeChildWindowHost.TryGetChildSize(IntPtr child, out int width, out int height)
        {
            width = NativeSize;
            height = NativeSize;
            return true;
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildBounds(IntPtr child, int x, int y, int width, int height)
        {
            LastBounds = new(x, y, width, height);
            Calls.Add($"bounds:{x},{y},{width},{height}");
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildClip(IntPtr child, int x, int y, int width, int height)
        {
            LastClip = new(x, y, width, height);
            Calls.Add($"clip:{x},{y},{width},{height}");
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.ClearChildClip(IntPtr child)
        {
            LastClip = Rect.Empty;
            Calls.Add("clip:none");
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildVisible(IntPtr child, bool visible)
        {
            LastVisible = visible;
            Calls.Add($"visible:{visible}");
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildEnabled(IntPtr child, bool enabled) => Calls.Add($"enabled:{enabled}");

        /// <inheritdoc/>
        bool INativeChildWindowHost.FocusChild(IntPtr child)
        {
            Focused = true;
            Calls.Add("focus");
            return true;
        }

        /// <inheritdoc/>
        bool INativeChildWindowHost.ChildHasFocus(IntPtr child) => Focused;
    }

    /// <summary>A host that builds a window with a fixed handle and records what the framework asks of it.</summary>
    internal sealed class FakeHwndHost : HwndHost
    {
        /// <summary>The handle of the window this host builds.</summary>
        internal const int ChildHandle = 42;

        /// <summary>Gets the parents the window was built for.</summary>
        internal List<nint> BuiltFor { get; } = [];

        /// <summary>Gets the handles that were destroyed.</summary>
        internal List<nint> Destroyed { get; } = [];

        /// <summary>Gets or sets the handle the next build returns.</summary>
        internal nint NextHandle { get; set; } = ChildHandle;

        /// <summary>Calls the protected window procedure.</summary>
        /// <param name="msg">The message.</param>
        /// <param name="longParameter">The second parameter.</param>
        /// <returns>The result.</returns>
        internal IntPtr CallWndProc(int msg, IntPtr longParameter)
        {
            var handled = false;
            return WndProc(ChildHandle, msg, 0, longParameter, ref handled);
        }

        /// <inheritdoc/>
        protected override HandleRef BuildWindowCore(HandleRef hwndParent)
        {
            BuiltFor.Add(hwndParent.Handle);
            return new(this, NextHandle);
        }

        /// <inheritdoc/>
        protected override void DestroyWindowCore(HandleRef hwnd) => Destroyed.Add(hwnd.Handle);
    }
}
