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
var factory = library.GetType("OrdinaryModifierCaller");
var run = factory is null
    ? Activator.CreateInstance(library.GetType("OrdinaryTextRun", throwOnError: true)!)!
    : factory.GetMethod("Create")!.Invoke(null, null)!;
var length = (int)Read(run, "Length")!;
var buffer = Read(run, "CharacterBufferReference")!;
var properties = Read(run, "Properties")!;
var pixelsPerDip = (double)Read(properties, "PixelsPerDip")!;
var typeface = Read(properties, "Typeface")!;
var family = Read(Read(typeface, "FontFamily")!, "Source")!;
var baseline = Read(properties, "BaselineAlignment")!.ToString();
var expectedIdentity = library.GetReferencedAssemblies().Single(name => name.Name == "PresentationCore").FullName;
var actualIdentity = run.GetType().BaseType!.Assembly.FullName;
var defaults = baseline == "Baseline" && Read(properties, "TypographyProperties") is null && Read(properties, "NumberSubstitution") is null;
var modified = factory!.GetMethod("Apply")!.Invoke(null, [run, properties]);
var dispatch = ReferenceEquals(properties, modified) && (bool)Read(run, "HasDirectionalEmbedding")! && Read(run, "FlowDirection")!.ToString() == "RightToLeft";
var emptyBuffer = buffer.Equals(Activator.CreateInstance(buffer.GetType()));
if(length != 3 || pixelsPerDip != 1.5 || !Equals(family, "Example") || !defaults || !dispatch || !emptyBuffer || expectedIdentity != actualIdentity)
{
    throw new InvalidOperationException("The unchanged WPF-reference caller failed its RPF runtime checks.");
}
Console.WriteLine(JsonSerializer.Serialize(new
{
    success = true,
    libraryCompiledAgainst = "Microsoft.WindowsDesktop.App.Ref 10.0.13",
    unchangedBinary = true,
    runtime = Environment.Version.ToString(),
    expectedIdentity,
    actualIdentity,
    length,
    pixelsPerDip,
    family,
    defaults,
    bufferType = buffer.GetType().FullName,
    runType = run.GetType().FullName,
    dispatch,
    emptyBuffer,
}, new JsonSerializerOptions { WriteIndented = true }));

static object? Read(object value, string property) => value.GetType().GetProperty(property)!.GetValue(value);
