// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var loader = new RpfLoadContext(Path.GetFullPath(args[0]));
var library = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var factory = library.GetType("OrdinaryParagraphCaller", throwOnError: true)!;
var parameters = factory.GetMethod("Create")!.Invoke(null, null)!;
var result = (bool)factory.GetMethod("Check")!.Invoke(null, [parameters])!;
var core = parameters.GetType().BaseType!.Assembly;
var expectedIdentity = library.GetReferencedAssemblies().Single(name => name.Name == "PresentationCore").FullName;
if(!result || expectedIdentity != core.FullName)
{
    throw new InvalidOperationException("The unchanged WPF-reference caller failed paragraph contract or identity checks.");
}
Console.WriteLine(JsonSerializer.Serialize(new { success = true, unchangedBinary = true, libraryCompiledAgainst = "Microsoft.WindowsDesktop.App.Ref 10.0.13", runtime = Environment.Version.ToString(), expectedIdentity, actualIdentity = core.FullName, dependencyLoading = "isolated context prioritizing RPF outputs over framework shims; caller has no direct WindowsBase reference", paragraphContractChecks = result }, new JsonSerializerOptions { WriteIndented = true }));

sealed class RpfLoadContext(string directory) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
