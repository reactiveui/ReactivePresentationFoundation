// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 2)
            {
                throw new ArgumentException("Supply the actual packaged SDKConsumer.dll and validation input JSON.", nameof(args));
            }

            var path = Path.GetFullPath(args[0]);
            Environment.SetEnvironmentVariable("RPF_PROGRESS_SDK_INPUT", Path.GetFullPath(args[1]));
            var resolver = new AssemblyDependencyResolver(path);
            AssemblyLoadContext.Default.Resolving += (context, name) => resolver.ResolveAssemblyToPath(name) is { } dependency ? context.LoadFromAssemblyPath(dependency) : null;
            AssemblyLoadContext.Default.ResolvingUnmanagedDll += (_, name) => resolver.ResolveUnmanagedDllToPath(name) is { } dependency ? System.Runtime.InteropServices.NativeLibrary.Load(dependency) : 0;
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
            var entry = assembly.EntryPoint ?? throw new InvalidOperationException("The actual packaged consumer lacks its generated entry point.");
            if (entry.DeclaringType?.FullName != "SDKConsumer.RpfApplicationLauncher" || entry.Name != "Main" || entry.GetParameters().Length != 0)
            {
                throw new InvalidOperationException("Entry point differs from the actual compiler-generated SDK application launcher.");
            }

            Exception? failure = null;
            var exitCode = -1;
            try
            {
                exitCode = (int)(entry.Invoke(null, null) ?? throw new InvalidOperationException("Generated Main returned no exit code."));
            }
            catch (TargetInvocationException error) when (error.InnerException is not null)
            {
                failure = error.InnerException;
            }

            var complete = AppDomain.CurrentDomain.GetData("RPF.ProgressSdk.Complete") as Func<Exception?, int, bool>;
            if (complete is null)
            {
                if (failure is not null)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
                }

                throw new InvalidOperationException("Actual consumer construction did not register its observation boundary.");
            }

            return complete(failure, exitCode) ? 0 : 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new { error = error.ToString() }));
            return 1;
        }
    }
}
