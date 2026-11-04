// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks common-dialog thread, owner and legacy subclass contracts.</summary>
[NotInParallel]
public sealed class FileDialogOwnerTests
{
    /// <summary>Owner input is restored on success and failure; hidden owners and reentrancy are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommonDialogOwnersAndHooksAreCorrect()
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new HostFactory();
        var owner = new Window();
        try
        {
            var dialog = new ProbeDialog();
            await Assert.That(() => dialog.ShowDialog(owner)).Throws<InvalidOperationException>();
            await Assert.That(dialog.Hook(0)).IsEqualTo(IntPtr.Zero);
            await Assert.That(dialog.Hook(ProbeDialog.InitializeMessage)).IsEqualTo(new(1));
            owner.Show();
            dialog.Operation = () => !owner.IsEnabled;
            await Assert.That(dialog.ShowDialog(owner)).IsTrue();
            await Assert.That(owner.IsEnabled).IsTrue();
            owner.IsEnabled = false;
            await Assert.That(dialog.ShowDialog(owner)).IsTrue();
            await Assert.That(owner.IsEnabled).IsFalse();
            owner.IsEnabled = true;
            dialog.Operation = static () => throw new IOException("dialog callback failed");
            await Assert.That(() => dialog.ShowDialog(owner)).Throws<IOException>();
            await Assert.That(owner.IsEnabled).IsTrue();
            dialog.Operation = () =>
            {
                try
                {
                    _ = dialog.ShowDialog();
                }
                catch (InvalidOperationException)
                {
                    return true;
                }

                return false;
            };
            await Assert.That(dialog.ShowDialog()).IsTrue();
            dialog.Operation = static () => false;
            await Assert.That(dialog.ShowDialog(null)).IsFalse();
            dialog.Tag = "tag";
            dialog.Reset();
            await Assert.That(dialog.Tag).IsNull();
        }
        finally
        {
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>A common dialog cannot be presented from a thread that did not construct it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CrossThreadPresentationIsRejected()
    {
        var dialog = new ProbeDialog();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = dialog.ShowDialog();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>The inherited item hook preserves cancellation without raising FileDialog's override.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BaseItemHookHasNoSideEffects()
    {
        var hook = typeof(CommonItemDialog).GetMethod("OnItemOk", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var method = new DynamicMethod("BaseItemHook", typeof(void), [typeof(CommonItemDialog), typeof(CancelEventArgs)], typeof(CommonItemDialog), skipVisibility: true);
        var il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, hook);
        il.Emit(OpCodes.Ret);
        var invoke = method.CreateDelegate<Action<CommonItemDialog, CancelEventArgs>>();
        var dialog = new OpenFileDialog();
        var fired = false;
        dialog.FileOk += (_, _) => fired = true;
        var args = new CancelEventArgs(cancel: true);
        invoke(dialog, args);
        await Assert.That(args.Cancel).IsTrue();
        await Assert.That(fired).IsFalse();
    }

    /// <summary>Restoration reevaluates an owner binding changed while the modal operation was active.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerBindingUpdatesArePreserved()
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new HostFactory();
        var owner = new Window();
        var source = new Button();
        var expression = BindingOperations.SetBinding(owner, UIElement.IsEnabledProperty, new Binding(nameof(UIElement.IsEnabled)) { Source = source });
        try
        {
            owner.Show();
            var dialog = new ProbeDialog
            {
                Operation = () =>
                {
                    source.IsEnabled = false;
                    return true;
                },
            };
            await Assert.That(dialog.ShowDialog(owner)).IsTrue();
            await Assert.That(owner.IsEnabled).IsFalse();
            await Assert.That(BindingOperations.GetBindingExpressionBase(owner, UIElement.IsEnabledProperty)).IsSameReferenceAs(expression);
        }
        finally
        {
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Runs an operation with a live application and shown managed owner on the current UI thread.</summary>
    /// <param name="operation">The operation using the owner.</param>
    internal static void WithApplicationOwner(Action<Window> operation)
    {
        var previous = PresentationRuntime.HostFactory;
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = current.GetValue(null);
        current.SetValue(null, null);
        PresentationRuntime.HostFactory = new HostFactory();
        var owner = new Window();
        try
        {
            var app = new Application { MainWindow = owner, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            _ = new ProbeDialog().ShowDialog();
            _ = session.Pump();
            operation(owner);
            session.Shutdown(0);
        }
        finally
        {
            PresentationRuntime.HostFactory = previous;
            current.SetValue(null, previousApplication);
        }
    }

    /// <summary>Publishes an application on a different thread while the calling GTK thread remains independent.</summary>
    /// <param name="operation">The native operation on the calling thread.</param>
    internal static void WithForeignApplication(Action operation)
    {
        using var ready = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                WithApplicationOwner(_ =>
                {
                    ready.Set();
                    finished.Wait();
                });
            }
            catch (Exception exception)
            {
                failure = exception;
                ready.Set();
            }
        });
        thread.Start();
        ready.Wait();
        try
        {
            if (failure is not null)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }

            operation();
        }
        finally
        {
            finished.Set();
            thread.Join();
        }

        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>A legal external CommonDialog subclass using the protected hook surface.</summary>
    private sealed class ProbeDialog : CommonDialog
    {
        /// <summary>The legacy initialization message.</summary>
        internal const int InitializeMessage = 0x0110;

        /// <summary>Gets or sets the synchronous presentation operation.</summary>
        internal Func<bool> Operation { get; set; } = static () => true;

        /// <inheritdoc/>
        public override void Reset() => Tag = null;

        /// <summary>Calls the inherited legacy hook.</summary>
        /// <param name="message">The message identifier.</param>
        /// <returns>The hook result.</returns>
        internal IntPtr Hook(int message) => HookProc(IntPtr.Zero, message, IntPtr.Zero, IntPtr.Zero);

        /// <inheritdoc/>
        protected override bool RunDialog(IntPtr hwndOwner) => Operation();
    }

    /// <summary>Supplies a managed owner host without asserting native window-manager parenting.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new Host();
    }

    /// <summary>A lifecycle-correct owner host for input and dispatcher tests.</summary>
    private sealed class Host : IWin32WindowHost
    {
        /// <inheritdoc/>
        IntPtr IWin32WindowHost.WindowHandle => OperatingSystem.IsWindows() && IsOpen ? new IntPtr(1) : IntPtr.Zero;

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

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
    }
}
