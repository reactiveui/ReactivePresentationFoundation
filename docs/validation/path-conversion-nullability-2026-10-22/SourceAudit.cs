// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.Json;

var framework = Directory.GetFiles(args[0], "*.dll");
var candidate = Compile(File.ReadAllLines(args[1]).Concat(framework));
var reference = Compile(File.ReadAllLines(args[2]).Concat(framework));
const string caller = """
#nullable enable
using System.Windows.Media;
public static class NullableConversionCaller
{
    public static PathGeometry? FromNull() => PathGeometry.CreateFromGeometry(null);
    public static PathGeometry? FromNullableGeometry(Geometry? geometry) => PathGeometry.CreateFromGeometry(geometry);
}
""";
var results = new { candidate = Check(candidate, caller), reference = Check(reference, caller) };
Console.WriteLine(JsonSerializer.Serialize(new { scope = "CreateFromGeometry top-level parameter/return nullable annotations and nullable-enabled caller compilation with warnings as errors; excludes raw attribute byte identity and unrelated members", results }, new JsonSerializerOptions { WriteIndented = true }));

static CSharpCompilation Compile(IEnumerable<string> files) => CSharpCompilation.Create("NullableCaller", references: files.Distinct().Select(file => MetadataReference.CreateFromFile(file)), options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, generalDiagnosticOption: ReportDiagnostic.Error));

static object Check(CSharpCompilation compilation, string caller)
{
    var method = (IMethodSymbol)compilation.GetTypeByMetadataName("System.Windows.Media.PathGeometry")!.GetMembers("CreateFromGeometry")[0];
    var result = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(caller)).Emit(Stream.Null);
    return new { parameter = method.Parameters[0].NullableAnnotation.ToString(), returned = method.ReturnNullableAnnotation.ToString(), callerSuccess = result.Success, diagnostics = result.Diagnostics.Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).ToArray() };
}
