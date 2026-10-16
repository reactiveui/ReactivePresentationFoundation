// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);

var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);

var rows = new List<object>();

foreach (var name in new[] { "RuntimeNamePropertyAttribute", "UidPropertyAttribute", "DictionaryKeyPropertyAttribute" })
{
    var type = assembly.GetType($"System.Windows.Markup.{name}", true)!;
    var property = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)[0];

    foreach (var input in new string?[] { null, string.Empty, " ", "Name", "a.b", "\0", "😀" })
    {
        try
        {
            var value = Activator.CreateInstance(type, [input])!;
            rows.Add(new
            {
                name,
                input,
                output = property.GetValue(value),
                sameReference = ReferenceEquals(input, property.GetValue(value)),
                repeat = Equals(property.GetValue(value), property.GetValue(value)),
            });
        }
        catch (TargetInvocationException error)
        {
            rows.Add(new { name, input, error = error.InnerException!.GetType().FullName, parameter = (error.InnerException as ArgumentException)?.ParamName });
        }
    }
}

var result = new
{
    assembly = assembly.FullName,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))),
    rows,
};

File.WriteAllText(args[1], JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
