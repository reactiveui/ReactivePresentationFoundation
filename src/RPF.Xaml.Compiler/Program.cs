// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Runs project compilation and reports build diagnostics.</summary>
internal static class Program
{
    /// <summary>Requires project and output directories and returns the compiler exit code.</summary>
    /// <param name="args">The project directory followed by the generated source directory.</param>
    /// <returns>Zero on success; one on invalid arguments or compilation failure.</returns>
    private static int Main(string[] args)
    {
        const int RequiredArguments = 2;
        var diagnostics = Console.Error;
        try
        {
            if (args.Length is < RequiredArguments or > RequiredArguments + 1)
            {
                diagnostics.WriteLine("Usage: RPF.Xaml.Compiler <project-directory> <output-directory> [assembly-name]");
                return 1;
            }

            Compiler.Compile(args[0], args[1], args.Length > RequiredArguments ? args[RequiredArguments] : null);
            return 0;
        }
        catch (Exception exception) when (exception is IOException or XmlException or InvalidDataException or ArgumentException)
        {
            diagnostics.WriteLine(exception.Message);
            return 1;
        }
    }
}
