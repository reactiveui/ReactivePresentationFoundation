// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;

namespace RPF.Dashboard.Benchmarks;

/// <summary>Runs loaded application work on an isolated STA thread.</summary>
internal sealed class DashboardSession : IDisposable
{
    /// <summary>Stores the cleanup timeout in seconds.</summary>
    private const int CleanupTimeoutSeconds = 30;

    /// <summary>Stores the operation timeout in seconds.</summary>
    private const int OperationTimeoutSeconds = 60;

    /// <summary>Signals requested UI work.</summary>
    private readonly AutoResetEvent _requested = new(false);

    /// <summary>Signals completed UI work.</summary>
    private readonly AutoResetEvent _completed = new(false);

    /// <summary>Runs the STA UI workload.</summary>
    private readonly Thread _thread;

    /// <summary>Identifies the selected backend.</summary>
    private readonly string _backend;

    /// <summary>Stores the deterministic sensor count.</summary>
    private readonly int _sensorCount;

    /// <summary>Preserves UI worker errors.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Stores the requested workload index.</summary>
    private int _operation;

    /// <summary>Guards disposal.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="DashboardSession"/> class.</summary>
    /// <param name="backend">The selected implementation.</param>
    /// <param name="sensorCount">The workload sensor count.</param>
    internal DashboardSession(string backend, int sensorCount)
    {
        _backend = backend;
        _sensorCount = sensorCount;
        _thread = new(Run) { IsBackground = true, Name = "Dashboard benchmark STA" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        try
        {
            WaitForCompletion();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Closes the UI worker.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _operation = -1;
        _ = _requested.Set();
        if (!_thread.Join(TimeSpan.FromSeconds(CleanupTimeoutSeconds)))
        {
            ReportCleanupTimeout();
        }

        _requested.Dispose();
        _completed.Dispose();
        _failure?.Throw();
    }

    /// <summary>Completes one UI operation.</summary>
    /// <param name="operation">The workload index.</param>
    internal void Invoke(int operation)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        _operation = operation;
        _ = _requested.Set();
        WaitForCompletion();
    }

    /// <summary>Reports an incomplete cleanup without disposing events still used by the worker.</summary>
    private static void ReportCleanupTimeout() => throw new TimeoutException("Dashboard cleanup did not complete; terminate the benchmark process.");

    /// <summary>Resolves a workload delegate before measurement.</summary>
    /// <param name="worker">The worker type.</param>
    /// <param name="name">The method name.</param>
    /// <returns>The workload delegate.</returns>
    private static Action GetAction(Type worker, string name) => worker.GetMethod(name, BindingFlags.Public | BindingFlags.Static)?.CreateDelegate<Action>()
        ?? throw new MissingMethodException(worker.FullName, name);

    /// <summary>Waits for UI work and propagates errors.</summary>
    private void WaitForCompletion()
    {
        if (!_completed.WaitOne(TimeSpan.FromSeconds(OperationTimeoutSeconds)))
        {
            throw new TimeoutException("Dashboard UI operation did not complete.");
        }

        _failure?.Throw();
    }

    /// <summary>Loads and executes dashboard work on the STA thread.</summary>
    private void Run()
    {
        Action? cleanup = null;
        try
        {
            var variable = _backend == "Rpf" ? "RPF_DASHBOARD_ASSEMBLY" : "WPF_DASHBOARD_ASSEMBLY";
            var path = Path.GetFullPath(Environment.GetEnvironmentVariable(variable) ?? throw new InvalidOperationException($"Set {variable} to the instrumented .NET 10 dashboard assembly."));
            var context = new DashboardLoadContext(path, _backend == "Rpf");
            using var reflectionScope = context.EnterContextualReflection();
            var assembly = context.LoadFromAssemblyPath(path);
            var worker = assembly.GetType("OperationsDashboard.App.DashboardBenchmarkWorker", true)
                ?? throw new InvalidOperationException("Dashboard benchmark worker is missing.");
            var initialize = worker.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static)?.CreateDelegate<Action<int>>()
                ?? throw new MissingMethodException(worker.FullName, "Initialize");
            var export = worker.GetMethod("ExportFrames", BindingFlags.Public | BindingFlags.Static)?.CreateDelegate<Action<string>>()
                ?? throw new MissingMethodException(worker.FullName, "ExportFrames");
            var methods = new Action[]
            {
                static () => { }, GetAction(worker, "Binding"), GetAction(worker, "Layout"), GetAction(worker, "Render"),
                () => export(Path.GetFullPath(Path.Combine("artifacts", "dashboard-captures", _backend, _sensorCount.ToString(System.Globalization.CultureInfo.InvariantCulture)))),
            };
            cleanup = GetAction(worker, "Cleanup");
            initialize(_sensorCount);
            _ = _completed.Set();
            while (true)
            {
                _ = _requested.WaitOne();
                if (_operation == -1)
                {
                    return;
                }

                Execute(methods[_operation]);
                _ = _completed.Set();
            }
        }
        catch (Exception error)
        {
            _failure = ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            CompleteCleanup(cleanup);
        }
    }

    /// <summary>Cleans up partially initialized windows and reports completion.</summary>
    /// <param name="cleanup">The resolved cleanup operation, if available.</param>
    private void CompleteCleanup(Action? cleanup)
    {
        try
        {
            cleanup?.Invoke();
        }
        catch (Exception error)
        {
            _failure ??= ExceptionDispatchInfo.Capture(error);
        }

        _ = _completed.Set();
    }

    /// <summary>Executes one workload with optional allocation window markers.</summary>
    /// <param name="work">The requested workload.</param>
    private void Execute(Action work)
    {
        var tracing = DashboardWorkloadEvents.Log.IsEnabled();
        if (tracing)
        {
            DashboardWorkloadEvents.Log.OperationStart(_operation, _sensorCount);
        }

        work();
        if (!tracing)
        {
            return;
        }

        DashboardWorkloadEvents.Log.OperationStop(_operation, _sensorCount);
    }

    /// <summary>Resolves the isolated dashboard closure.</summary>
    /// <param name="path">The application assembly.</param>
    /// <param name="portable">Whether portable facades are required.</param>
    private sealed class DashboardLoadContext(string path, bool portable) : AssemblyLoadContext
    {
        /// <summary>Resolves managed and native dependencies.</summary>
        private readonly AssemblyDependencyResolver _resolver = new(path);

        /// <summary>Stores the closure directory.</summary>
        private readonly string _directory = Path.GetDirectoryName(path) ?? throw new ArgumentException("Assembly path requires a directory.", nameof(path));

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var name = assemblyName.Name ?? throw new InvalidOperationException("Unnamed assembly dependency.");
            var candidate = Path.Combine(_directory, $"{name}.dll");
            var runtime = name is "WindowsBase" or "PresentationFramework" or "PresentationCore" or "System.Xaml" || name.StartsWith("RPF.", StringComparison.Ordinal);
            if (portable && runtime)
            {
                return LoadFromAssemblyPath(File.Exists(candidate) ? candidate : throw new FileNotFoundException("Portable WPF facade must exist in the isolated application closure.", candidate));
            }

            var resolved = _resolver.ResolveAssemblyToPath(assemblyName);
            return resolved is null ? null : LoadFromAssemblyPath(resolved);
        }

        protected override nint LoadUnmanagedDll(string unmanagedDllName)
        {
            var resolved = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return resolved is null ? 0 : LoadUnmanagedDllFromPath(resolved);
        }
    }
}
