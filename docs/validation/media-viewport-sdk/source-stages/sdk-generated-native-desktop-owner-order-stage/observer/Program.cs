// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>Observes the real generated Main after it returns or throws, without implementing application startup.</summary>
internal static class Program
{
    /// <summary>Invokes only the actual compiler-generated fixture entry point in a fresh process.</summary>
    /// <param name="args">The actual fixture assembly and absolute fixture-input JSON.</param>
    /// <returns>Zero only after the actual fixture independently validates its post-entry-point receipt.</returns>
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 2)
            {
                throw new ArgumentException("Supply FIXTURE.dll INPUT.json.", nameof(args));
            }

            var path = Path.GetFullPath(args[0]);
            Environment.SetEnvironmentVariable("RPF_SDK_NATIVE_FIXTURE_INPUT", Path.GetFullPath(args[1]));
            var resolver = new AssemblyDependencyResolver(path);
            AssemblyLoadContext.Default.Resolving += (context, name) => resolver.ResolveAssemblyToPath(name) is { } dependency ? context.LoadFromAssemblyPath(dependency) : null;
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
            var entry = assembly.EntryPoint ?? throw new InvalidOperationException("Actual fixture has no generated entry point.");
            if (entry.Name != "Main" || entry.DeclaringType?.FullName != "SdkNativeDesktopFixture.RpfApplicationLauncher" || entry.GetParameters().Length != 0)
            {
                throw new InvalidOperationException("Fixture entry point differs from the actual compiler application launcher.");
            }

            Exception? observed = null;
            var exitCode = -1;
            try
            {
                exitCode = (int)(entry.Invoke(null, null) ?? throw new InvalidOperationException("Generated Main did not return an actual exit code."));
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                observed = exception.InnerException;
            }

            AppDomain.CurrentDomain.SetData("RPF.SDK.NativeFixture.EntryPointExitCode", exitCode);
            var complete = AppDomain.CurrentDomain.GetData("RPF.SDK.NativeFixture.Finalize") as Func<Exception?, bool>
                ?? throw new InvalidOperationException("Genuine application construction did not register its observation boundary.");
            return complete(observed) ? 0 : 1;
        }
        catch (Exception exception)
        {
            using var error = Console.OpenStandardError();
            using var writer = new Utf8JsonWriter(error);
            new JsonObject { ["error"] = exception.ToString() }.WriteTo(writer);
            writer.Flush();
            return 1;
        }
    }
}
