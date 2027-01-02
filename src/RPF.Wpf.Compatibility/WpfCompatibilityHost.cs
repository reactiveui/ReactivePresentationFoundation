// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Wpf.Compatibility;

/// <summary>Launches portable applications with unchanged Microsoft WPF assembly references.</summary>
public static class WpfCompatibilityHost
{
    /// <summary>Explains why trimming and Native AOT cannot run an application through the host.</summary>
    private const string LoadReason =
        "The host loads the application assembly by path and finds its entry method by name, so the application and its dependencies " +
        "must keep every type and member the entry method uses. Native AOT cannot load an assembly at run time.";

    /// <summary>Explains why a single-file or Native AOT application cannot run through the host.</summary>
    private const string FileReason =
        "The host loads the application assembly from a file on disk, which an application that is published as a single file " +
        "or with Native AOT does not have.";

    /// <summary>Launches an entry method in an isolated WPF compatibility context.</summary>
    /// <param name="application">The application assembly.</param>
    /// <param name="entryType">The entry type name.</param>
    /// <param name="method">The entry method name.</param>
    /// <returns>The application exit code.</returns>
    [RequiresUnreferencedCode(LoadReason)]
    [RequiresAssemblyFiles(FileReason)]
    public static int Launch(Assembly application, string entryType, string method)
    {
        ArgumentNullException.ThrowIfNull(application);
        return Run(application.Location, entryType, method);
    }

    /// <summary>Asynchronously launches an entry method in an isolated WPF compatibility context.</summary>
    /// <param name="application">The application assembly.</param>
    /// <param name="entryType">The entry type name.</param>
    /// <param name="method">The entry method name.</param>
    /// <returns>The application exit code.</returns>
    [RequiresUnreferencedCode(LoadReason)]
    [RequiresAssemblyFiles(FileReason)]
    public static Task<int> LaunchAsync(Assembly application, string entryType, string method)
    {
        ArgumentNullException.ThrowIfNull(application);
        return RunAsync(application.Location, entryType, method);
    }

    /// <summary>Runs a static parameterless entry method and returns its exit code.</summary>
    /// <param name="applicationPath">The application assembly path.</param>
    /// <param name="entryType">The entry type name.</param>
    /// <param name="method">The entry method name.</param>
    /// <returns>The application exit code.</returns>
    [RequiresUnreferencedCode(LoadReason)]
    [RequiresAssemblyFiles(FileReason)]
    public static int Run(string applicationPath, string entryType, string method)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryType);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        var fullPath = Path.GetFullPath(applicationPath);
        var context = CreateContext(fullPath);
        using var reflectionScope = context.EnterContextualReflection();
        var application = context.LoadFromAssemblyPath(fullPath);
        var type = application.GetType(entryType, throwOnError: true) ?? throw new TypeLoadException(entryType);
        var entry = type.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes)
            ?? throw new MissingMethodException(entryType, method);
        if (entry.ReturnType != typeof(void) && entry.ReturnType != typeof(int))
        {
            throw new InvalidOperationException("The compatibility entry method must return void or int.");
        }

        try
        {
            return entry.Invoke(null, null) is int exitCode ? exitCode : 0;
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Runs a static parameterless entry method without blocking an asynchronous result.</summary>
    /// <param name="applicationPath">The application assembly path.</param>
    /// <param name="entryType">The entry type name.</param>
    /// <param name="method">The entry method name.</param>
    /// <returns>The application exit code.</returns>
    [RequiresUnreferencedCode(LoadReason)]
    [RequiresAssemblyFiles(FileReason)]
    public static async Task<int> RunAsync(string applicationPath, string entryType, string method)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryType);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        var fullPath = Path.GetFullPath(applicationPath);
        var context = CreateContext(fullPath);
        using var reflectionScope = context.EnterContextualReflection();
        var application = context.LoadFromAssemblyPath(fullPath);
        var type = application.GetType(entryType, throwOnError: true) ?? throw new TypeLoadException(entryType);
        var entry = type.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes)
            ?? throw new MissingMethodException(entryType, method);
        if (entry.ReturnType != typeof(void) && entry.ReturnType != typeof(int) &&
            entry.ReturnType != typeof(Task) && entry.ReturnType != typeof(Task<int>) &&
            entry.ReturnType != typeof(ValueTask) && entry.ReturnType != typeof(ValueTask<int>))
        {
            throw new InvalidOperationException("The compatibility entry method must return void, int, Task, Task<int>, ValueTask, or ValueTask<int>.");
        }

        object? invocation;
        try
        {
            invocation = entry.Invoke(null, null);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }

        return invocation switch
        {
            Task<int> exitCode => await exitCode.ConfigureAwait(false),
            Task completion => await CompleteAsync(completion).ConfigureAwait(false),
            ValueTask<int> exitCode => await exitCode.ConfigureAwait(false),
            ValueTask completion => await CompleteAsync(completion).ConfigureAwait(false),
            int exitCode => exitCode,
            null when entry.ReturnType == typeof(void) => 0,
            _ => throw new InvalidOperationException("The compatibility entry method returned an invalid result."),
        };
    }

    /// <summary>Gets the context that makes the WPF names resolve to the portable assemblies.</summary>
    /// <param name="fullPath">The full path of the application assembly.</param>
    /// <returns>An isolated context, or the default context for a macOS application bundle.</returns>
    [RequiresUnreferencedCode(LoadReason)]
    private static AssemblyLoadContext CreateContext(string fullPath) =>
        MacBundleContext.Contains(fullPath) ? MacBundleContext.Get() : new CompatibilityLoadContext(fullPath);

    /// <summary>Awaits an entry with no exit code.</summary>
    /// <param name="completion">The entry completion.</param>
    /// <returns>The successful process exit code.</returns>
    private static async Task<int> CompleteAsync(Task completion)
    {
        await completion.ConfigureAwait(false);
        return 0;
    }

    /// <summary>Awaits an entry with no exit code.</summary>
    /// <param name="completion">The entry completion.</param>
    /// <returns>The successful process exit code.</returns>
    private static async ValueTask<int> CompleteAsync(ValueTask completion)
    {
        await completion.ConfigureAwait(false);
        return 0;
    }
}
