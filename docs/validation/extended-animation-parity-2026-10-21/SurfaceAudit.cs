// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Metadata-only evidence probe; no candidate or WPF methods are executed.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.Json;

if (args.Length != 3) throw new ArgumentException("Expected framework-ref directory, candidate-paths file, reference-paths file.");
var framework = Directory.GetFiles(args[0], "*.dll");
var candidates = File.ReadAllLines(args[1]);
var references = File.ReadAllLines(args[2]);
var left = Compile(candidates.Concat(framework));
var right = Compile(references.Concat(framework));
var names = new[] { "DoubleAnimation", "PointAnimation", "DoubleAnimationUsingKeyFrames", "PointAnimationUsingKeyFrames", "ColorAnimationUsingKeyFrames", "ObjectAnimationUsingKeyFrames", "StringAnimationUsingKeyFrames", "BooleanAnimationUsingKeyFrames", "CharAnimationUsingKeyFrames", "MatrixAnimationBase", "MatrixKeyFrame", "DiscreteMatrixKeyFrame", "MatrixKeyFrameCollection", "MatrixAnimationUsingKeyFrames", "MatrixAnimationUsingPath", "VectorAnimationBase", "VectorAnimation", "VectorKeyFrame", "DiscreteVectorKeyFrame", "LinearVectorKeyFrame", "SplineVectorKeyFrame", "EasingVectorKeyFrame", "VectorKeyFrameCollection", "VectorAnimationUsingKeyFrames", "SizeAnimationBase", "SizeAnimation", "SizeKeyFrame", "DiscreteSizeKeyFrame", "LinearSizeKeyFrame", "SplineSizeKeyFrame", "EasingSizeKeyFrame", "SizeKeyFrameCollection", "SizeAnimationUsingKeyFrames", "RectAnimationBase", "RectAnimation", "RectKeyFrame", "DiscreteRectKeyFrame", "LinearRectKeyFrame", "SplineRectKeyFrame", "EasingRectKeyFrame", "RectKeyFrameCollection", "RectAnimationUsingKeyFrames", "SingleAnimationBase", "SingleAnimation", "SingleKeyFrame", "DiscreteSingleKeyFrame", "LinearSingleKeyFrame", "SplineSingleKeyFrame", "EasingSingleKeyFrame", "SingleKeyFrameCollection", "SingleAnimationUsingKeyFrames", "DecimalAnimationBase", "DecimalAnimation", "DecimalKeyFrame", "DiscreteDecimalKeyFrame", "LinearDecimalKeyFrame", "SplineDecimalKeyFrame", "EasingDecimalKeyFrame", "DecimalKeyFrameCollection", "DecimalAnimationUsingKeyFrames" }.Select(n => "System.Windows.Media.Animation." + n);
var report = names.Select(name =>
{
    var actual = Describe(left.GetTypeByMetadataName(name));
    var expected = Describe(right.GetTypeByMetadataName(name));
    return new { name, missing = expected.Except(actual).ToArray(), extra = actual.Except(expected).ToArray(), candidatePresent = left.GetTypeByMetadataName(name) is not null };
}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Declared accessible fields, properties and events, excluding annotations and custom attributes; method contracts audited separately", types = report }, new JsonSerializerOptions { WriteIndented = true }));

static CSharpCompilation Compile(IEnumerable<string> paths) => CSharpCompilation.Create("Audit", references: paths.Distinct().Select(p => MetadataReference.CreateFromFile(p)), options: new(OutputKind.DynamicallyLinkedLibrary));
static string Type(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
static bool Visible(ISymbol symbol) => symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal;
static string Access(IMethodSymbol? method) => method is null ? "none" : method.DeclaredAccessibility.ToString();
static string[] Describe(INamedTypeSymbol? type)
{
    if (type is null) return [];
    return type.GetMembers().Where(Visible).Select(member => member switch
    {
        IFieldSymbol f => $"field:{f.DeclaredAccessibility}:{f.IsStatic}:{f.IsReadOnly}:{f.IsConst}:{Type(f.Type)}:{f.Name}:{f.ConstantValue}",
        IPropertySymbol p => $"property:{p.DeclaredAccessibility}:{p.IsStatic}:{p.IsAbstract}:{p.IsVirtual}:{p.IsOverride}:{p.IsSealed}:{Type(p.Type)}:{p.MetadataName}({string.Join(",", p.Parameters.Select(x => Type(x.Type)))}):get={Access(p.GetMethod)}:set={Access(p.SetMethod)}",
        IEventSymbol e => $"event:{e.DeclaredAccessibility}:{e.IsStatic}:{e.IsAbstract}:{e.IsVirtual}:{e.IsOverride}:{e.IsSealed}:{Type(e.Type)}:{e.Name}",
        _ => null,
    }).Where(x => x is not null).Select(x => x!).Order().ToArray();
}
