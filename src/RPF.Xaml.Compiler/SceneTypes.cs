// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Describes implemented scene types, inheritance and their actual writable property contracts.</summary>
internal static class SceneTypes
{
    /// <summary>The presentation XML namespace.</summary>
    internal const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The qualified three-dimensional namespace.</summary>
    internal const string NamespacePrefix = "global::System.Windows.Media.Media3D.";

    /// <summary>The viewport control's name.</summary>
    internal const string ViewportType = "Viewport3D";

    /// <summary>The scalar number descriptor.</summary>
    internal const string NumberType = "double";

    /// <summary>The model base type's name.</summary>
    private const string ModelType = "Model3D";

    /// <summary>The material base type's name.</summary>
    private const string MaterialType = "Material";

    /// <summary>The transform base type's name.</summary>
    private const string TransformType = "Transform3D";

    /// <summary>The projection camera base type's name.</summary>
    private const string ProjectionType = "ProjectionCamera";

    /// <summary>The point light base type's name.</summary>
    private const string PointLightType = "PointLightBase";

    /// <summary>The Light runtime descriptor.</summary>
    private const string LightType = "Light";

    /// <summary>The Geometry3D runtime descriptor.</summary>
    private const string GeometryType = "Geometry3D";

    /// <summary>The Camera runtime descriptor.</summary>
    private const string CameraType = "Camera";

    /// <summary>The Rotation3D runtime descriptor.</summary>
    private const string RotationType = "Rotation3D";

    /// <summary>The Point3DCollection runtime descriptor.</summary>
    private const string PointsType = "Point3DCollection";

    /// <summary>The Point3D runtime descriptor.</summary>
    private const string PointType = "Point3D";

    /// <summary>The Vector3DCollection runtime descriptor.</summary>
    private const string VectorsType = "Vector3DCollection";

    /// <summary>The Vector3D runtime descriptor.</summary>
    private const string VectorType = "Vector3D";

    /// <summary>The PointCollection runtime descriptor.</summary>
    private const string TexturePointsType = "PointCollection";

    /// <summary>The Int32Collection runtime descriptor.</summary>
    private const string IndicesType = "Int32Collection";

    /// <summary>The Matrix3D runtime descriptor.</summary>
    private const string MatrixType = "Matrix3D";

    /// <summary>The Color runtime descriptor.</summary>
    private const string ColorType = "Color";

    /// <summary>The Brush runtime descriptor.</summary>
    private const string BrushType = "Brush";

    /// <summary>The implemented inheritance edges used to validate scene attachments.</summary>
    private static readonly Dictionary<string, string> Parents = new(StringComparer.Ordinal)
    {
        ["ModelVisual3D"] = "Visual3D",
        ["GeometryModel3D"] = ModelType,
        ["Model3DGroup"] = ModelType,
        ["AmbientLight"] = LightType,
        ["DirectionalLight"] = LightType,
        [LightType] = ModelType,
        [PointLightType] = LightType,
        ["PointLight"] = PointLightType,
        ["SpotLight"] = PointLightType,
        ["MeshGeometry3D"] = GeometryType,
        ["DiffuseMaterial"] = MaterialType,
        ["EmissiveMaterial"] = MaterialType,
        ["SpecularMaterial"] = MaterialType,
        ["MaterialGroup"] = MaterialType,
        [ProjectionType] = CameraType,
        ["PerspectiveCamera"] = ProjectionType,
        ["OrthographicCamera"] = ProjectionType,
        ["MatrixCamera"] = CameraType,
        ["TranslateTransform3D"] = TransformType,
        ["ScaleTransform3D"] = TransformType,
        ["RotateTransform3D"] = TransformType,
        ["MatrixTransform3D"] = TransformType,
        ["Transform3DGroup"] = TransformType,
        ["AxisAngleRotation3D"] = RotationType,
        ["QuaternionRotation3D"] = RotationType,
    };

    /// <summary>The abstract public reference types that cannot be constructed from markup.</summary>
    private static readonly HashSet<string> AbstractTypes =
    [
        with(comparer: StringComparer.Ordinal),
        "Visual3D", ModelType, LightType, PointLightType, GeometryType, MaterialType,
        CameraType, ProjectionType, TransformType, RotationType,
    ];

    /// <summary>The typed child element for each concrete collection.</summary>
    private static readonly Dictionary<string, string> Collections = new(StringComparer.Ordinal)
    {
        ["Model3DCollection"] = ModelType,
        ["MaterialCollection"] = MaterialType,
        ["Transform3DCollection"] = TransformType,
        [PointsType] = PointType,
        [VectorsType] = VectorType,
        [TexturePointsType] = "Point",
        [IndicesType] = "Int32",
    };

    /// <summary>The types that accept finite numeric text as well as object-form values.</summary>
    private static readonly HashSet<string> TextTypes =
    [
        with(comparer: StringComparer.Ordinal),
        PointType, VectorType, "Quaternion", MatrixType, PointsType, VectorsType, TexturePointsType, IndicesType,
    ];

    /// <summary>The CLR value type of each implemented writable scene property.</summary>
    private static readonly Dictionary<string, string> Properties = new(StringComparer.Ordinal)
    {
        ["Viewport3D.Camera"] = CameraType,
        ["ModelVisual3D.Content"] = ModelType,
        ["Visual3D.Transform"] = TransformType,
        ["Model3D.Transform"] = TransformType,
        ["Camera.Transform"] = TransformType,
        ["Model3DGroup.Children"] = "Model3DCollection",
        ["MaterialGroup.Children"] = "MaterialCollection",
        ["Transform3DGroup.Children"] = "Transform3DCollection",
        ["GeometryModel3D.Geometry"] = GeometryType,
        ["GeometryModel3D.Material"] = MaterialType,
        ["GeometryModel3D.BackMaterial"] = MaterialType,
        ["MeshGeometry3D.Positions"] = PointsType,
        ["MeshGeometry3D.Normals"] = VectorsType,
        ["MeshGeometry3D.TextureCoordinates"] = TexturePointsType,
        ["MeshGeometry3D.TriangleIndices"] = IndicesType,
        ["ProjectionCamera.Position"] = PointType,
        ["ProjectionCamera.LookDirection"] = VectorType,
        ["ProjectionCamera.UpDirection"] = VectorType,
        ["ProjectionCamera.NearPlaneDistance"] = NumberType,
        ["ProjectionCamera.FarPlaneDistance"] = NumberType,
        ["PerspectiveCamera.FieldOfView"] = NumberType,
        ["OrthographicCamera.Width"] = NumberType,
        ["MatrixCamera.ViewMatrix"] = MatrixType,
        ["MatrixCamera.ProjectionMatrix"] = MatrixType,
        ["Light.Color"] = ColorType,
        ["DirectionalLight.Direction"] = VectorType,
        ["PointLightBase.Position"] = PointType,
        ["PointLightBase.Range"] = NumberType,
        ["PointLightBase.ConstantAttenuation"] = NumberType,
        ["PointLightBase.LinearAttenuation"] = NumberType,
        ["PointLightBase.QuadraticAttenuation"] = NumberType,
        ["SpotLight.Direction"] = VectorType,
        ["SpotLight.OuterConeAngle"] = NumberType,
        ["SpotLight.InnerConeAngle"] = NumberType,
        ["DiffuseMaterial.Brush"] = BrushType,
        ["DiffuseMaterial.Color"] = ColorType,
        ["DiffuseMaterial.AmbientColor"] = ColorType,
        ["EmissiveMaterial.Brush"] = BrushType,
        ["EmissiveMaterial.Color"] = ColorType,
        ["SpecularMaterial.Brush"] = BrushType,
        ["SpecularMaterial.Color"] = ColorType,
        ["SpecularMaterial.SpecularPower"] = NumberType,
        ["TranslateTransform3D.OffsetX"] = NumberType,
        ["TranslateTransform3D.OffsetY"] = NumberType,
        ["TranslateTransform3D.OffsetZ"] = NumberType,
        ["ScaleTransform3D.ScaleX"] = NumberType,
        ["ScaleTransform3D.ScaleY"] = NumberType,
        ["ScaleTransform3D.ScaleZ"] = NumberType,
        ["ScaleTransform3D.CenterX"] = NumberType,
        ["ScaleTransform3D.CenterY"] = NumberType,
        ["ScaleTransform3D.CenterZ"] = NumberType,
        ["RotateTransform3D.Rotation"] = RotationType,
        ["RotateTransform3D.CenterX"] = NumberType,
        ["RotateTransform3D.CenterY"] = NumberType,
        ["RotateTransform3D.CenterZ"] = NumberType,
        ["MatrixTransform3D.Matrix"] = MatrixType,
        ["AxisAngleRotation3D.Axis"] = VectorType,
        ["AxisAngleRotation3D.Angle"] = NumberType,
        ["QuaternionRotation3D.Quaternion"] = "Quaternion",
        ["Point3D.X"] = NumberType,
        ["Point3D.Y"] = NumberType,
        ["Point3D.Z"] = NumberType,
        ["Vector3D.X"] = NumberType,
        ["Vector3D.Y"] = NumberType,
        ["Vector3D.Z"] = NumberType,
        ["Quaternion.X"] = NumberType,
        ["Quaternion.Y"] = NumberType,
        ["Quaternion.Z"] = NumberType,
        ["Quaternion.W"] = NumberType,
    };

    /// <summary>Checks whether an element uses the actual presentation scene contracts.</summary>
    /// <param name="element">The source declaration.</param>
    /// <returns>Whether it is a supported scene node or viewport.</returns>
    internal static bool IsScene(XamlElement element)
    {
        var name = element.Name.LocalName;
        if (name != ViewportType && !Contains(name))
        {
            return false;
        }

        if (element.Name.NamespaceName == PresentationNamespace)
        {
            return true;
        }

        if (!element.Name.NamespaceName.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            return false;
        }

        var expected = name == ViewportType
            ? "global::System.Windows.Controls.Viewport3D"
            : Qualify(name);
        return XamlTypes.Resolve(element) == expected;
    }

    /// <summary>Checks whether a scene type exists in the implemented runtime.</summary>
    /// <param name="name">The unqualified public type.</param>
    /// <returns>Whether it is known.</returns>
    internal static bool Contains(string name) => Parents.ContainsKey(name) || AbstractTypes.Contains(name) || Collections.ContainsKey(name) || TextTypes.Contains(name);

    /// <summary>Checks whether a scene descriptor is a supported typed collection without exposing its shared metadata.</summary>
    /// <param name="name">The public collection type.</param>
    /// <returns>Whether it is an implemented collection.</returns>
    internal static bool IsCollection(string name) => Collections.ContainsKey(name);

    /// <summary>Retrieves a collection's actual item contract without exposing mutable global metadata.</summary>
    /// <param name="name">The public collection type.</param>
    /// <param name="item">The matching item descriptor, or null when the type is not a collection.</param>
    /// <returns>Whether an item contract was found.</returns>
    internal static bool TryCollectionItem(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? item) => Collections.TryGetValue(name, out item);

    /// <summary>Checks whether the implemented value type accepts numeric text.</summary>
    /// <param name="name">The public value type.</param>
    /// <returns>Whether text conversion is supported.</returns>
    internal static bool AllowsText(string name) => TextTypes.Contains(name);

    /// <summary>Checks whether the type is an abstract scene contract.</summary>
    /// <param name="name">The public type.</param>
    /// <returns>Whether construction must be rejected.</returns>
    internal static bool IsAbstract(string name) => AbstractTypes.Contains(name);

    /// <summary>Qualifies an actual scene or media collection type.</summary>
    /// <param name="name">The public value type.</param>
    /// <returns>The emitted C# type.</returns>
    internal static string Qualify(string name) => name switch
    {
        NumberType => NumberType,
        BrushType or ColorType or TexturePointsType or IndicesType => $"global::System.Windows.Media.{name}",
        _ => $"{NamespacePrefix}{name}",
    };

    /// <summary>Looks up inherited writable properties without accepting unknown members.</summary>
    /// <param name="owner">The concrete owning type.</param>
    /// <param name="property">The source property name.</param>
    /// <returns>The property value descriptor or null.</returns>
    internal static string? PropertyType(string owner, string property)
    {
        do
        {
            if (Properties.TryGetValue($"{owner}.{property}", out var type))
            {
                return type;
            }
        }
        while (Parents.TryGetValue(owner, out owner!));

        return null;
    }

    /// <summary>Checks real scene inheritance for typed child and property attachment.</summary>
    /// <param name="actual">The concrete declaration type.</param>
    /// <param name="expected">The required collection or property type.</param>
    /// <returns>Whether assignment is valid.</returns>
    internal static bool IsAssignable(string actual, string expected)
    {
        do
        {
            if (actual == expected)
            {
                return true;
            }
        }
        while (Parents.TryGetValue(actual, out actual!));

        return false;
    }
}
