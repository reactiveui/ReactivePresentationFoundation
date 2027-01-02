// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Sdk.Tests;

/// <summary>Checks the source file that the SDK compiles into every portable application.</summary>
public sealed class BootstrapSourceTests
{
    /// <summary>The global usings a project gets from ImplicitUsings.</summary>
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    /// <summary>The bootstrap compiles the same whether or not the project enables implicit usings and nullable annotations.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task BootstrapDoesNotNeedProjectSettings()
    {
        var source = await File.ReadAllTextAsync(BootstrapPath());
        var plain = Compile(NullableContextOptions.Disable, source);
        var configured = Compile(NullableContextOptions.Enable, source, ImplicitUsings);

        await Assert.That(plain).IsEquivalentTo(configured);
    }

    /// <summary>Compiles sources against the running framework and lists the problems.</summary>
    /// <param name="nullable">The nullable setting of the project.</param>
    /// <param name="sources">The sources; the first one is the bootstrap.</param>
    /// <returns>The errors and warnings of the bootstrap. Both calls report the RPF packages, which are not referenced here.</returns>
    private static List<string> Compile(NullableContextOptions nullable, params string[] sources)
    {
        List<MetadataReference> references = [];
        foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var trees = new SyntaxTree[sources.Length];
        for (var index = 0; index < sources.Length; index++)
        {
            trees[index] = CSharpSyntaxTree.ParseText(sources[index]);
        }

        var compilation = CSharpCompilation.Create("Bootstrap", trees, references, new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: nullable));
        List<string> problems = [];
        foreach (var diagnostic in compilation.GetDiagnostics())
        {
            if (diagnostic.Severity >= DiagnosticSeverity.Warning && diagnostic.Location.SourceTree == trees[0])
            {
                problems.Add(diagnostic.ToString());
            }
        }

        return problems;
    }

    /// <summary>Finds the bootstrap beside this test in the repository.</summary>
    /// <param name="testPath">The path of this file, supplied by the compiler.</param>
    /// <returns>The path of the bootstrap source.</returns>
    private static string BootstrapPath([CallerFilePath] string testPath = "") =>
        Path.Combine(Path.GetDirectoryName(testPath)!, "..", "..", "src", "RPF.Sdk", "Sdk", "WpfBootstrap.cs");
}
