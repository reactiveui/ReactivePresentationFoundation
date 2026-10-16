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

string?[] inputs = [null, string.Empty, " ", "urn:example", "a.b", "\0", "😀"];

foreach (var name in new[] { "XmlnsDefinitionAttribute", "XmlnsPrefixAttribute", "XmlnsCompatibleWithAttribute" })
{
    var type = assembly.GetType($"System.Windows.Markup.{name}", true)!;
    var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
    Array.Sort(properties, static (left, right) => string.CompareOrdinal(left.Name, right.Name));
    foreach (var first in inputs)
    {
        foreach (var second in inputs)
        {
            try
            {
                var attribute = Activator.CreateInstance(type, [first, second])!;
                var values = new Dictionary<string, object?>();
                var repeats = true;
                foreach (var property in properties)
                {
                    values.Add(property.Name, property.GetValue(attribute));
                    repeats &= ReferenceEquals(property.GetValue(attribute), property.GetValue(attribute));
                }

                var assigned = new List<object>();
                var assemblyName = type.GetProperty(nameof(AssemblyName));
                if (assemblyName is not null)
                {
                    foreach (var input in inputs)
                    {
                        assemblyName.SetValue(attribute, input);
                        assigned.Add(new { input, value = assemblyName.GetValue(attribute), sameReference = ReferenceEquals(input, assemblyName.GetValue(attribute)) });
                    }
                }

                rows.Add(new { name, first, second, values, repeats, assigned });
            }
            catch (TargetInvocationException error)
            {
                rows.Add(new { name, first, second, error = error.InnerException!.GetType().FullName, parameter = (error.InnerException as ArgumentException)?.ParamName });
            }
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
