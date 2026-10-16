// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var context = new RuntimeContext(Path.GetFullPath(args[0]));
try
{
    using var scope = context.EnterContextualReflection();
    var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
    var type = assembly.GetType("RefreshAuthorityCalls", throwOnError: true) ?? throw new InvalidOperationException();
    var method = type.GetMethod(args[2]) ?? throw new InvalidOperationException();
    var result = method.Invoke(null, args.Length == 4 ? [args[3]] : null);
    Console.WriteLine(JsonSerializer.Serialize(new { method = args[2], contextualReflection = true, fixtureContext = AssemblyLoadContext.GetLoadContext(assembly)?.Name, result }));
    return 0;
}
catch (Exception failure)
{
    var error = failure is TargetInvocationException { InnerException: { } inner } ? inner : failure;
    Console.WriteLine(JsonSerializer.Serialize(new { exception = error.GetType().FullName, error.Message }));
    return 1;
}
finally
{
    context.Unload();
}

internal sealed class RuntimeContext(string directory) : AssemblyLoadContext("serializer-measurement", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
