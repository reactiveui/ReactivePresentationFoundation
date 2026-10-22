// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var loader = new RpfLoadContext(Path.GetFullPath(args[0]));
var library = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var run = Activator.CreateInstance(library.GetType("OrdinaryTextRun", throwOnError: true)!)!;
var core = run.GetType().BaseType!.Assembly;
var windowsBaseName = library.GetReferencedAssemblies().Single(name => name.Name == "WindowsBase");
var windowsBase = loader.LoadFromAssemblyName(windowsBaseName);
var rectangle = Activator.CreateInstance(windowsBase.GetType("System.Windows.Rect", throwOnError: true)!, [1d, 2d, 3d, 4d])!;
var runBoundsType = core.GetType("System.Windows.Media.TextFormatting.TextRunBounds", throwOnError: true)!;
var boundsType = core.GetType("System.Windows.Media.TextFormatting.TextBounds", throwOnError: true)!;
var runBounds = runBoundsType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0].Invoke([rectangle, 2, 7, run]);
var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(runBoundsType))!;
list.Add(runBounds);
var directionType = boundsType.GetProperty("FlowDirection")!.PropertyType;
var bounds = boundsType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0].Invoke([rectangle, Enum.Parse(directionType, "RightToLeft"), list]);
var result = (bool)library.GetType("OrdinaryBoundsCaller", throwOnError: true)!.GetMethod("Check")!.Invoke(null, [bounds, runBounds])!;
var expectedIdentity = library.GetReferencedAssemblies().Single(name => name.Name == "PresentationCore").FullName;
if(!result || expectedIdentity != core.FullName || windowsBaseName.FullName != windowsBase.FullName)
{
    throw new InvalidOperationException("The unchanged WPF-reference consumer failed bounds data or identity checks.");
}
Console.WriteLine(JsonSerializer.Serialize(new { success = true, unchangedBinary = true, libraryCompiledAgainst = "Microsoft.WindowsDesktop.App.Ref 10.0.13", runtime = Environment.Version.ToString(), expectedIdentity, actualIdentity = core.FullName, windowsBaseIdentity = windowsBase.FullName, internalCarrierConstruction = "RPF host reflection; WPF-reference library consumes only public getters", dependencyLoading = "isolated context prioritizing RPF outputs over the framework WindowsBase shim", result }, new JsonSerializerOptions { WriteIndented = true }));

sealed class RpfLoadContext(string directory) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
