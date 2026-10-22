// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var directory = Path.GetFullPath(args[0]);
var contextLoader = new RpfLoadContext(directory);
var library = contextLoader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var factory = library.GetType("OrdinaryEmbeddedCaller", throwOnError: true)!;
var embedded = factory.GetMethod("Create")!.Invoke(null, null)!;
var metrics = factory.GetMethod("Measure")!.Invoke(null, [embedded])!;
var assembly = embedded.GetType().BaseType!.Assembly;
var expectedIdentity = library.GetReferencedAssemblies().Single(name => name.Name == "PresentationCore").FullName;
var actualIdentity = assembly.FullName;
var expectedWindowsBase = library.GetReferencedAssemblies().Single(name => name.Name == "WindowsBase").FullName;
var actualWindowsBase = contextLoader.LoadFromAssemblyName(new AssemblyName(expectedWindowsBase!)).FullName;
var visual = Activator.CreateInstance(assembly.GetType("System.Windows.Media.DrawingVisual", throwOnError: true)!)!;
var context = visual.GetType().GetMethod("RenderOpen")!.Invoke(visual, null)!;
try
{
    factory.GetMethod("Paint")!.Invoke(null, [embedded, context]);
}
finally
{
    ((IDisposable)context).Dispose();
}
var drawing = Read(visual, "Drawing")!;
var bounds = Read(drawing, "Bounds")!;
var measured = (double)Read(metrics, "Width")! == 17 && (double)Read(metrics, "Height")! == 4 && (double)Read(metrics, "Baseline")! == 2;
var painted = (double)Read(bounds, "X")! == 5 && (double)Read(bounds, "Y")! == 6 && (double)Read(bounds, "Width")! == 3 && (double)Read(bounds, "Height")! == 4;
var breaks = Read(embedded, "BreakBefore")!.ToString() == "BreakDesired" && Read(embedded, "BreakAfter")!.ToString() == "BreakAlways" && (bool)Read(embedded, "HasFixedSize")!;
if(!measured || !painted || !breaks || actualIdentity != expectedIdentity || actualWindowsBase != expectedWindowsBase)
{
    throw new InvalidOperationException("The unchanged WPF-reference embedded object failed RPF callback or drawing checks.");
}
Console.WriteLine(JsonSerializer.Serialize(new { success = true, libraryCompiledAgainst = "Microsoft.WindowsDesktop.App.Ref 10.0.13", unchangedBinary = true, runtime = Environment.Version.ToString(), expectedIdentity, actualIdentity, expectedWindowsBase, actualWindowsBase, dependencyLoading = "isolated context prioritizing RPF outputs over the framework WindowsBase shim", measured, painted, breaks }, new JsonSerializerOptions { WriteIndented = true }));

static object? Read(object value, string property) => value.GetType().GetProperty(property)!.GetValue(value);

sealed class RpfLoadContext(string directory) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
