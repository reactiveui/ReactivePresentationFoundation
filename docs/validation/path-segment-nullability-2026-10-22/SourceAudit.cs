// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.Json;

var framework = Directory.GetFiles(args[0], "*.dll");
var candidate = Compile(File.ReadAllLines(args[1]).Concat(framework));
var reference = Compile(File.ReadAllLines(args[2]).Concat(framework));
var names = new[] { "PathSegment", "ArcSegment", "BezierSegment", "QuadraticBezierSegment", "LineSegment", "PolyLineSegment", "PolyBezierSegment", "PolyQuadraticBezierSegment" };
var left = names.ToDictionary(name => name, name => Describe(candidate.GetTypeByMetadataName("System.Windows.Media." + name)!));
var right = names.ToDictionary(name => name, name => Describe(reference.GetTypeByMetadataName("System.Windows.Media." + name)!));
const string caller = """
#nullable enable
using System.Windows.Media;
public static class NullableSegmentCaller
{
    public static void ClearPoints()
    {
        new PolyLineSegment().Points = null;
        new PolyBezierSegment().Points = null;
        new PolyQuadraticBezierSegment().Points = null;
    }
}
""";
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Declared accessible reference-typed fields/properties, method returns and parameters: top-level nullable annotations; excludes raw attribute bytes, recursive annotations and unrelated members", candidate = left, reference = right, differences = names.ToDictionary(name => name, name => new { missing = right[name].Except(left[name]).ToArray(), extra = left[name].Except(right[name]).ToArray() }), candidateCaller = Check(candidate, caller), referenceCaller = Check(reference, caller) }, new JsonSerializerOptions { WriteIndented = true }));

static CSharpCompilation Compile(IEnumerable<string> files) => CSharpCompilation.Create("NullableGroupCaller", references: files.Distinct().Select(file => MetadataReference.CreateFromFile(file)), options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, generalDiagnosticOption: ReportDiagnostic.Error));

static object Check(CSharpCompilation compilation, string caller)
{
    var result = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(caller)).Emit(Stream.Null);
    return new { success = result.Success, diagnostics = result.Diagnostics.Where(d => d.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error).Select(d => d.ToString()).ToArray() };
}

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
