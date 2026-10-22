// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.Json;
var framework=Directory.GetFiles(args[0],"*.dll");
CSharpCompilation Compile(string file)=>CSharpCompilation.Create("NullableAudit", references:File.ReadAllLines(file).Concat(framework).Distinct().Select(p=>MetadataReference.CreateFromFile(p)), options:new(OutputKind.DynamicallyLinkedLibrary,nullableContextOptions:NullableContextOptions.Enable));
var candidate=Compile(args[1]);var reference=Compile(args[2]);
var types=File.ReadAllLines(args[3]).Select(name=>{
var left=Describe(candidate.GetTypeByMetadataName(name)!);var right=Describe(reference.GetTypeByMetadataName(name)!);
return new{name,candidate=left,reference=right,missing=right.Except(left).ToArray(),extra=left.Except(right).ToArray()};
}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new {scope="Declared accessible top-level reference annotations; excludes raw attributes, recursive/inherited annotations and runtime behavior",types},new JsonSerializerOptions{WriteIndented=true}));
static string[] Describe(INamedTypeSymbol type)
{
    var rows = new List<string>();
    foreach(var member in type.GetMembers().Where(m => m.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
    {
        if(member is IFieldSymbol field && field.Type.IsReferenceType)rows.Add("field:" + field.Name + ":" + field.NullableAnnotation);
        if(member is IPropertySymbol property && property.Type.IsReferenceType)rows.Add("property:" + property.Name + ":" + property.NullableAnnotation);
        if(member is not IMethodSymbol method)continue;
        if(method.ReturnType.IsReferenceType)rows.Add("return:" + method.MetadataName + ":" + method.ReturnNullableAnnotation);
        foreach(var parameter in method.Parameters.Where(p => p.Type.IsReferenceType))rows.Add("parameter:" + method.MetadataName + ":" + parameter.Name + ":" + parameter.NullableAnnotation);
    }
    return rows.Order(StringComparer.Ordinal).ToArray();
}
