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
var names = new[] { "Timeline", "ByteAnimationBase", "ByteAnimation", "ByteKeyFrame", "DiscreteByteKeyFrame", "LinearByteKeyFrame", "SplineByteKeyFrame", "EasingByteKeyFrame", "ByteKeyFrameCollection", "ByteAnimationUsingKeyFrames", "Int16AnimationBase", "Int16Animation", "Int16KeyFrame", "DiscreteInt16KeyFrame", "LinearInt16KeyFrame", "SplineInt16KeyFrame", "EasingInt16KeyFrame", "Int16KeyFrameCollection", "Int16AnimationUsingKeyFrames", "Int32AnimationBase", "Int32Animation", "Int32KeyFrame", "DiscreteInt32KeyFrame", "LinearInt32KeyFrame", "SplineInt32KeyFrame", "EasingInt32KeyFrame", "Int32KeyFrameCollection", "Int32AnimationUsingKeyFrames", "Int64AnimationBase", "Int64Animation", "Int64KeyFrame", "DiscreteInt64KeyFrame", "LinearInt64KeyFrame", "SplineInt64KeyFrame", "EasingInt64KeyFrame", "Int64KeyFrameCollection", "Int64AnimationUsingKeyFrames", "Point3DAnimationBase", "Point3DAnimation", "Point3DKeyFrame", "DiscretePoint3DKeyFrame", "LinearPoint3DKeyFrame", "SplinePoint3DKeyFrame", "EasingPoint3DKeyFrame", "Point3DKeyFrameCollection", "Point3DAnimationUsingKeyFrames", "Vector3DAnimationBase", "Vector3DAnimation", "Vector3DKeyFrame", "DiscreteVector3DKeyFrame", "LinearVector3DKeyFrame", "SplineVector3DKeyFrame", "EasingVector3DKeyFrame", "Vector3DKeyFrameCollection", "Vector3DAnimationUsingKeyFrames", "QuaternionAnimationBase", "QuaternionAnimation", "QuaternionKeyFrame", "DiscreteQuaternionKeyFrame", "LinearQuaternionKeyFrame", "SplineQuaternionKeyFrame", "EasingQuaternionKeyFrame", "QuaternionKeyFrameCollection", "QuaternionAnimationUsingKeyFrames", "Rotation3DAnimationBase", "Rotation3DAnimation", "Rotation3DKeyFrame", "DiscreteRotation3DKeyFrame", "LinearRotation3DKeyFrame", "SplineRotation3DKeyFrame", "EasingRotation3DKeyFrame", "Rotation3DKeyFrameCollection", "Rotation3DAnimationUsingKeyFrames", "ThicknessAnimationBase", "ThicknessAnimation", "ThicknessKeyFrame", "DiscreteThicknessKeyFrame", "LinearThicknessKeyFrame", "SplineThicknessKeyFrame", "EasingThicknessKeyFrame", "ThicknessKeyFrameCollection", "ThicknessAnimationUsingKeyFrames", "BooleanAnimationUsingKeyFrames", "CharAnimationUsingKeyFrames", "ColorAnimationUsingKeyFrames", "DecimalAnimationUsingKeyFrames", "DoubleAnimationUsingKeyFrames", "MatrixAnimationUsingKeyFrames", "ObjectAnimationUsingKeyFrames", "PointAnimationUsingKeyFrames", "RectAnimationUsingKeyFrames", "SingleAnimationUsingKeyFrames", "SizeAnimationUsingKeyFrames", "StringAnimationUsingKeyFrames", "VectorAnimationUsingKeyFrames" }.Select(n => "System.Windows.Media.Animation." + n);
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
