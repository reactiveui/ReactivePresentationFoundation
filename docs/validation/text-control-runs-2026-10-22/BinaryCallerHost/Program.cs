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
var runs = ((Array)library.GetType("OrdinaryControlCaller")!.GetMethod("Create")!.Invoke(null, null)!).Cast<object>().ToArray();
int[] expectedLengths = [1, 2, 1, 2, 1, 1];
var results = runs.Select((run, index) => new
{
    type = run.GetType().FullName,
    length = (int)Read(run, "Length")!,
    empty = Read(run, "CharacterBufferReference")!.Equals(Activator.CreateInstance(Read(run, "CharacterBufferReference")!.GetType())),
    propertiesPresent = Read(run, "Properties") is not null,
    expectedLength = expectedLengths[index],
    expectedProperties = index is 1 or 3,
}).ToArray();
var sameProperties = ReferenceEquals(Read(runs[1], "Properties"), Read(runs[3], "Properties"));
var expectedIdentity = library.GetReferencedAssemblies().Single(name => name.Name == "PresentationCore").FullName;
var actualIdentity = runs[0].GetType().Assembly.FullName;
if(runs.Length != 6 || results.Any(run => !run.empty || run.length != run.expectedLength || run.propertiesPresent != run.expectedProperties) || !sameProperties || expectedIdentity != actualIdentity)
{
    throw new InvalidOperationException("The unchanged WPF control-run caller failed its RPF runtime checks.");
}
Console.WriteLine(JsonSerializer.Serialize(new { success = true, unchangedBinary = true, libraryCompiledAgainst = "Microsoft.WindowsDesktop.App.Ref 10.0.13", expectedIdentity, actualIdentity, sameProperties, results }, new JsonSerializerOptions { WriteIndented = true }));

static object? Read(object value, string property) => value.GetType().GetProperty(property)!.GetValue(value);
