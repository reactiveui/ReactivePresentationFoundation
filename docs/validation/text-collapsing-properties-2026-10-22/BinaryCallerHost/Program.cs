// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var directory = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
var library = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var runs = (Array)library.GetType("OrdinaryCollapseCaller", throwOnError: true)!.GetMethod("Create")!.Invoke(null, null)!;
var expectedIdentity = library.GetReferencedAssemblies().Single(name => name.Name == "PresentationCore").FullName;
var checks = new List<object>();
object? sharedProperties = null;
foreach (var run in runs)
{
    var width = (double)Read(run!, "Width")!;
    var style = Read(run!, "Style")!.ToString();
    var symbol = Read(run!, "Symbol")!;
    var length = (int)Read(symbol, "Length")!;
    var properties = Read(symbol, "Properties")!;
    sharedProperties ??= properties;
    var actualIdentity = run!.GetType().Assembly.FullName;
    var retainedSymbol = ReferenceEquals(symbol, Read(run, "Symbol"));
    var expectedStyle = checks.Count == 0 ? "TrailingCharacter" : "TrailingWord";
    if(width != 17.25 || style != expectedStyle || length != 1 || !ReferenceEquals(sharedProperties, properties) || !retainedSymbol || actualIdentity != expectedIdentity)
    {
        throw new InvalidOperationException("The unchanged WPF-reference caller failed its RPF collapsing checks.");
    }
    checks.Add(new { width, style, length, actualIdentity, retainedSymbol });
}
if(checks.Count != 2)throw new InvalidOperationException("Both ellipsis forms must execute.");
Console.WriteLine(JsonSerializer.Serialize(new { success = true, libraryCompiledAgainst = "Microsoft.WindowsDesktop.App.Ref 10.0.13", unchangedBinary = true, runtime = Environment.Version.ToString(), expectedIdentity, checks }, new JsonSerializerOptions { WriteIndented = true }));

static object? Read(object value, string property) => value.GetType().GetProperty(property)!.GetValue(value);
