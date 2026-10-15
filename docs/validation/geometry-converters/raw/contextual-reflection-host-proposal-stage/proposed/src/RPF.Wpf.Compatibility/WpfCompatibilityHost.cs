// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Compatibility;

/// <summary>Launches portable applications with unchanged Microsoft WPF assembly references.</summary>
public static class WpfCompatibilityHost
{
    /// <summary>Launches an entry method in an isolated WPF compatibility context.</summary>
    /// <param name="application">The application assembly.</param>
    /// <param name="entryType">The entry type name.</param>
    /// <param name="method">The entry method name.</param>
    /// <returns>The application exit code.</returns>
    public static int Launch(Assembly application, string entryType, string method)
    {
        ArgumentNullException.ThrowIfNull(application);
        return Run(application.Location, entryType, method);
    }

    /// <summary>Runs a static parameterless entry method and returns its exit code.</summary>
    /// <param name="applicationPath">The application assembly path.</param>
    /// <param name="entryType">The entry type name.</param>
    /// <param name="method">The entry method name.</param>
    /// <returns>The application exit code.</returns>
    public static int Run(string applicationPath, string entryType, string method)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryType);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        var context = new CompatibilityLoadContext(Path.GetFullPath(applicationPath));
        using var reflectionScope = context.EnterContextualReflection();
        var application = context.LoadFromAssemblyPath(Path.GetFullPath(applicationPath));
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
}
