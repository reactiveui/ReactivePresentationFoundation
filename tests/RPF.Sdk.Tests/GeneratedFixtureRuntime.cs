// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Reflection;

namespace RPF.Sdk.Tests;

/// <summary>Composes generated fixture launches with the owning test application's resolved dependency graph.</summary>
internal static class GeneratedFixtureRuntime
{
    /// <summary>Adds the host arguments required to execute a generated assembly with the portable dependency manifest.</summary>
    /// <param name="arguments">The child process argument collection.</param>
    /// <param name="ownerAssembly">The test assembly whose dependency graph owns the portable binaries.</param>
    /// <param name="fixtureAssembly">The generated executable assembly.</param>
    internal static void AddHostArguments(Collection<string> arguments, Assembly ownerAssembly, string fixtureAssembly)
    {
        var ownerPath = ownerAssembly.Location;
        arguments.Add("exec");
        arguments.Add("--depsfile");
        arguments.Add(Path.ChangeExtension(ownerPath, ".deps.json"));
        arguments.Add("--runtimeconfig");
        arguments.Add(Path.ChangeExtension(ownerPath, ".runtimeconfig.json"));
        arguments.Add(fixtureAssembly);
    }
}
