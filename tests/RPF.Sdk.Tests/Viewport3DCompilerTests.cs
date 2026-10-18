// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Compiles declarative scenes against real portable contracts and executes typed ownership, sharing and transform checks.</summary>
public sealed partial class Viewport3DCompilerTests
{
    /// <summary>The presentation XML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The source filename for scene diagnostics and project compilation.</summary>
    private const string ScenePage = "Scene.xaml";

    /// <summary>The bounded compilation wait in seconds.</summary>
    private const int CompilerTimeoutSeconds = 30;

    /// <summary>The bounded wait for owned compiler termination and redirected diagnostic drainage.</summary>
    private const int CompilerCleanupTimeoutSeconds = 5;

    /// <summary>The byte-preserved VisualChildOwnershipCheck fixture statement.</summary>
    private const string VisualChildOwnershipCheck =
        "if (!global::System.Object.ReferenceEquals(root.Children[0], nested) || " +
        "!global::System.Object.ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(nested), " +
        "root)) return false;";

    /// <summary>The byte-preserved ViewportBridgeOwnershipCheck fixture statement.</summary>
    private const string ViewportBridgeOwnershipCheck =
        "if (bridge is not global::System.Windows.Media.Media3D.Viewport3DVisual || " +
        "!global::System.Object.ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(bridge), " +
        "view.Scene)) return false;";

    /// <summary>The byte-preserved LocalResourceSharingCheck fixture statement.</summary>
    private const string LocalResourceSharingCheck =
        "if (!global::System.Object.ReferenceEquals(localModel.Geometry, view.Resources[\"CubeMesh\"]) || " +
        "!global::System.Object.ReferenceEquals(localModel.Material, view.Scene.Resources[\"LocalMaterial\"])) return " +
        "false;";

    /// <summary>The byte-preserved SceneResourceSharingCheck fixture statement.</summary>
    private const string SceneResourceSharingCheck =
        "if (!global::System.Object.ReferenceEquals(view.Cube.Geometry, view.Resources[\"CubeMesh\"]) || " +
        "!global::System.Object.ReferenceEquals(view.Cube.Material, view.Cube.BackMaterial)) return false;";

    /// <summary>The byte-preserved LightTypeContractCheck fixture statement.</summary>
    private const string LightTypeContractCheck =
        "if (models.Children.Count != 5 || models.Children[0] is not global::System.Windows.Media.Media3D.AmbientLight " +
        "|| models.Children[1] is not global::System.Windows.Media.Media3D.DirectionalLight) return false;";

    /// <summary>The byte-preserved MaterialTypeContractCheck fixture statement.</summary>
    private const string MaterialTypeContractCheck =
        "if (materials.Children.Count != 3 || materials.Children[0] is not " +
        "global::System.Windows.Media.Media3D.DiffuseMaterial || materials.Children[1] is not " +
        "global::System.Windows.Media.Media3D.SpecularMaterial || materials.Children[2] is not " +
        "global::System.Windows.Media.Media3D.EmissiveMaterial) return false;";

    /// <summary>The byte-preserved MeshCollectionSharingCheck fixture statement.</summary>
    private const string MeshCollectionSharingCheck =
        "if (!global::System.Object.ReferenceEquals(mesh.Positions, view.Resources[\"CubePositions\"]) || " +
        "!global::System.Object.ReferenceEquals(mesh.TriangleIndices, view.Resources[\"CubeIndices\"])) return false;";

    /// <summary>The byte-preserved perspective camera XML declaration.</summary>
    private const string PerspectiveCameraDeclaration =
        "<PerspectiveCamera x:Name=\"ViewCamera\" Position=\"0,0,5\" LookDirection=\"0,0,-1\" UpDirection=\"0,1,0\" " +
        "FieldOfView=\"60\" NearPlaneDistance=\"0.1\" FarPlaneDistance=\"Infinity\" />";

    /// <summary>The independently scoped typed scene verification code.</summary>
    private const string SceneContract = $$"""
        #nullable enable
        namespace ViewportContract
        {
            public partial class View : global::System.Windows.Controls.UserControl
            {
                public static bool Verify(string cameraType)
                {
                    var view = new View();
                    view.InitializeComponent();
                    view.InitializeComponent();
                    var root = view.Root;
                    var nested = view.Nested;
                    if (view.Scene.Camera!.GetType().Name != cameraType || !global::System.Object.ReferenceEquals(view.Scene.Camera, view.ViewCamera)) return false;
                    if (view.Scene.Children.Count != 2 || root.Children.Count != 1 || !global::System.Object.ReferenceEquals(view.Scene.Children[0], root)) return false;
                    {{VisualChildOwnershipCheck}}
                    var bridge = global::System.Windows.Media.VisualTreeHelper.GetParent(root);
                    {{ViewportBridgeOwnershipCheck}}
                    var local = (global::System.Windows.Media.Media3D.ModelVisual3D)view.Scene.Children[1];
                    if (!global::System.Object.ReferenceEquals(local.Content, view.Scene.Resources["LocalModel"])) return false;
                    var localModel = (global::System.Windows.Media.Media3D.GeometryModel3D)local.Content!;
                    {{LocalResourceSharingCheck}}
                    if (!global::System.Object.ReferenceEquals(root.Content, nested.Content) || !global::System.Object.ReferenceEquals(root.Content, view.Resources["LitCube"])) return false;
                    {{SceneResourceSharingCheck}}
                    if (!global::System.Object.ReferenceEquals(view.FindName("Cube"), view.Cube) || !global::System.Object.ReferenceEquals(view.FindName("Nested"), nested)) return false;
                    var models = (global::System.Windows.Media.Media3D.Model3DGroup)root.Content!;
                    {{LightTypeContractCheck}}
                    if (models.Children[2] is not global::System.Windows.Media.Media3D.PointLight || models.Children[3] is not global::System.Windows.Media.Media3D.SpotLight) return false;
                    var materials = (global::System.Windows.Media.Media3D.MaterialGroup)view.Cube.Material;
                    {{MaterialTypeContractCheck}}
                    return VerifyChildrenContract(view) && VerifyMeshAndMath(view);
                }
            }
        }
        """;

    /// <summary>The compiled local-value and markup ownership checks for each genuinely generated scene.</summary>
    private const string ChildrenContract = """
        namespace ViewportContract
        {
            public partial class View
            {
                private static bool VerifyChildrenContract(View view)
                {
                    var property = global::System.Windows.Controls.Viewport3D.ChildrenProperty;
                    var scene = view.Scene;
                    var children = scene.Children;
                    var bridge = (global::System.Windows.Media.Media3D.Viewport3DVisual)global::System.Windows.Media.VisualTreeHelper.GetChild(scene, 0);
                    if (!property.ReadOnly || property.PropertyType != typeof(global::System.Windows.Media.Media3D.Visual3DCollection)) return false;
                    if (!global::System.Object.ReferenceEquals(scene.GetValue(property), children)) return false;
                    if (!global::System.Object.ReferenceEquals(scene.ReadLocalValue(property), children)) return false;
                    if (!global::System.Object.ReferenceEquals(bridge.Children, children)) return false;
                    var other = new View();
                    other.InitializeComponent();
                    if (global::System.Object.ReferenceEquals(other.Scene.Children, children) || other.Scene.Children.Count != 2) return false;
                    var markup = (global::System.Windows.Markup.IAddChild)scene;
                    markup.AddText(" \t\r\n");
                    var added = new global::System.Windows.Media.Media3D.ModelVisual3D();
                    markup.AddChild(added);
                    if (children.Count != 3 || !global::System.Object.ReferenceEquals(children[2], added)) return false;
                    if (!global::System.Object.ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(added), bridge)) return false;
                    if (!children.Remove(added) || children.Count != 2) return false;
                    return global::System.Windows.Media.VisualTreeHelper.GetParent(added) is null;
                }
            }
        }
        """;

    /// <summary>The independently scoped mesh, default-value and transform verification code.</summary>
    private const string MathContract = $$"""
        namespace ViewportContract
        {
            public partial class View
            {
                private static bool VerifyMeshAndMath(View view)
                {
                    var mesh = (global::System.Windows.Media.Media3D.MeshGeometry3D)view.Cube.Geometry;
                    if (mesh.Positions.Count != 8 || mesh.TriangleIndices.Count != 36 || mesh.Normals.Count != 8 || mesh.TextureCoordinates.Count != 8) return false;
                    {{MeshCollectionSharingCheck}}
                    if (mesh.Positions[0] != new global::System.Windows.Media.Media3D.Point3D(-1, -1, -1) || mesh.TriangleIndices[35] != 5) return false;
                    var transformed = view.Cube.Transform.Transform(new global::System.Windows.Media.Media3D.Point3D(1, 0, 0));
                    if (global::System.Math.Abs(transformed.X - 3) > 1e-9 || global::System.Math.Abs(transformed.Y - 2) > 1e-9 || global::System.Math.Abs(transformed.Z) > 1e-9) return false;
                    var bounds = view.Cube.Bounds;
                    if (global::System.Math.Abs(bounds.X - 2) > 1e-9 || global::System.Math.Abs(bounds.Y + 2) > 1e-9 || global::System.Math.Abs(bounds.Z + 1) > 1e-9) return false;
                    if (global::System.Math.Abs(bounds.SizeX - 2) > 1e-9 || global::System.Math.Abs(bounds.SizeY - 4) > 1e-9 || global::System.Math.Abs(bounds.SizeZ - 2) > 1e-9) return false;
                    var emptyA = (global::System.Windows.Media.Media3D.MeshGeometry3D)view.Resources["EmptyA"];
                    var emptyB = (global::System.Windows.Media.Media3D.MeshGeometry3D)view.Resources["EmptyB"];
                    if (emptyA.Positions.Count != 0 || emptyB.Positions.Count != 0 || global::System.Object.ReferenceEquals(emptyA.Positions, emptyB.Positions)) return false;
                    if (emptyA.HasLocalValue(global::System.Windows.Media.Media3D.MeshGeometry3D.PositionsProperty)) return false;
                    if (!view.Nested.Transform.Value.IsIdentity || !view.Root.Transform.Value.IsIdentity) return false;
                    var quaternion = (global::System.Windows.Media.Media3D.QuaternionRotation3D)view.Resources["QuaternionIdentity"];
                    return quaternion.Quaternion.IsIdentity;
                }
            }
        }
        """;

    /// <summary>The shared cube resources and independently typed model, material and transform declarations.</summary>
    private const string SceneResources = """
        <UserControl.Resources>
          <Point3DCollection x:Key="CubePositions">-1,-1,-1 1,-1,-1 1,1,-1 -1,1,-1 -1,-1,1 1,-1,1 1,1,1 -1,1,1</Point3DCollection>
          <Int32Collection x:Key="CubeIndices">0 2 1 0 3 2 4 5 6 4 6 7 0 1 5 0 5 4 3 7 6 3 6 2 0 4 7 0 7 3 1 2 6 1 6 5</Int32Collection>
          <MeshGeometry3D x:Key="CubeMesh" Positions="{StaticResource CubePositions}" TriangleIndices="{StaticResource CubeIndices}"
                          Normals="0,0,-1 0,0,-1 0,0,-1 0,0,-1 0,0,1 0,0,1 0,0,1 0,0,1"
                          TextureCoordinates="0,0 1,0 1,1 0,1 0,0 1,0 1,1 0,1" />
          <MeshGeometry3D x:Key="EmptyA" />
          <MeshGeometry3D x:Key="EmptyB" />
          <QuaternionRotation3D x:Key="QuaternionIdentity" Quaternion="0,0,0,1" />
          <MaterialGroup x:Key="CubeMaterial">
            <DiffuseMaterial Brush="#336699" AmbientColor="White" />
            <SpecularMaterial SpecularPower="24"><SpecularMaterial.Brush><SolidColorBrush Color="White" /></SpecularMaterial.Brush></SpecularMaterial>
            <EmissiveMaterial Brush="#010101" />
          </MaterialGroup>
          <Model3DGroup x:Key="LitCube">
            <Model3DGroup.Children>
              <Model3DCollection>
                <AmbientLight Color="#404040" />
                <DirectionalLight Color="White" Direction="-1,-1,-2" />
                <PointLight Color="White" Position="2,3,4" Range="Infinity" ConstantAttenuation="1" LinearAttenuation="0.1" QuadraticAttenuation="0.01" />
                <SpotLight Color="White" Position="0,0,5" Direction="0,0,-1" OuterConeAngle="45" InnerConeAngle="20" />
                <GeometryModel3D x:Name="Cube" Geometry="{StaticResource CubeMesh}" Material="{StaticResource CubeMaterial}" BackMaterial="{StaticResource CubeMaterial}">
                  <GeometryModel3D.Transform>
                    <Transform3DGroup>
                      <ScaleTransform3D ScaleX="2" ScaleY="1" ScaleZ="1" />
                      <RotateTransform3D><RotateTransform3D.Rotation><AxisAngleRotation3D Axis="0,0,1" Angle="90" /></RotateTransform3D.Rotation></RotateTransform3D>
                      <TranslateTransform3D OffsetX="3" />
                    </Transform3DGroup>
                  </GeometryModel3D.Transform>
                </GeometryModel3D>
              </Model3DCollection>
            </Model3DGroup.Children>
          </Model3DGroup>
        </UserControl.Resources>
        """;

    /// <summary>The actual visual children used for both explicit and implicit typed collection forms.</summary>
    private const string SceneVisuals = """
        <ModelVisual3D x:Name="Root" Content="{StaticResource LitCube}">
          <ModelVisual3D.Children>
            <ModelVisual3D x:Name="Nested" Content="{StaticResource LitCube}">
              <ModelVisual3D.Transform><MatrixTransform3D Matrix="Identity" /></ModelVisual3D.Transform>
            </ModelVisual3D>
          </ModelVisual3D.Children>
        </ModelVisual3D>
        """;

    /// <summary>The viewport-local resources referencing both a parent mesh and a local material before visual attachment.</summary>
    private const string ViewportResources = """
        <Viewport3D.Resources>
          <DiffuseMaterial x:Key="LocalMaterial" Brush="Red" />
          <GeometryModel3D x:Key="LocalModel" Geometry="{StaticResource CubeMesh}" Material="{StaticResource LocalMaterial}" />
        </Viewport3D.Resources>
        """;

    /// <summary>Compiles real generated scene partials and executes ownership, camera, sharing, naming, defaults and math checks.</summary>
    /// <param name="camera">The actual camera type to declare.</param>
    /// <param name="explicitChildren">Whether the viewport uses its explicit Children property element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel(GeneratedFixtureConcurrency.CompilerProcess)]
    [Arguments("PerspectiveCamera", false)]
    [Arguments("OrthographicCamera", true)]
    [Arguments("MatrixCamera", false)]
    public async Task DeclarativeLitCubeCompilesAndBuildsActualTypedScene(string camera, bool explicitChildren)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        Exception? failure = null;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, ScenePage), SceneMarkup(camera, explicitChildren));
            var output = Path.Combine(directory, "generated");
            Compiler.Compile(directory, output);
            var generated = Path.Combine(output, "ViewportContract.View.g.cs");
            var codeBehind = Path.Combine(directory, "View.cs");
            await File.WriteAllTextAsync(codeBehind, string.Join(Environment.NewLine, SceneContract, ChildrenContract, MathContract, ContractEntryPoint));
            var assembly = await CompileGeneratedAsync(directory, generated, codeBehind);
            await ExecuteContractAsync(directory, assembly, camera);
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            DeleteFixtureDirectory(directory, failure);
        }
    }

    /// <summary>Rejects invalid numeric forms, wrong typed ownership and unsupported scene markup with source diagnostics.</summary>
    /// <param name="markup">The invalid presentation markup.</param>
    /// <param name="diagnostic">The expected diagnostic fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<Viewport3D><Button /></Viewport3D>", "requires a Visual3D")]
    [Arguments("<Model3DGroup><ModelVisual3D /></Model3DGroup>", "requires a Model3D")]
    [Arguments("<MaterialGroup><GeometryModel3D /></MaterialGroup>", "requires a Material")]
    [Arguments("<Transform3DGroup><AmbientLight /></Transform3DGroup>", "requires a Transform3D")]
    [Arguments("<MeshGeometry3D Positions=\"0,0\" />", "complete 3-component")]
    [Arguments("<MeshGeometry3D Normals=\"0,NaN,1\" />", "finite invariant")]
    [Arguments("<MeshGeometry3D TriangleIndices=\"0,-1,2\" />", "non-negative 32-bit")]
    [Arguments("<MeshGeometry3D TextureCoordinates=\"0,0,1\" />", "complete 2-component")]
    [Arguments("<PerspectiveCamera LookDirection=\"0,-1\" />", "complete 3-component")]
    [Arguments("<MatrixTransform3D Matrix=\"1,0,0\" />", "complete 16-component")]
    [Arguments("<PerspectiveCamera Position=\"{Binding Position}\" />", "binding and dynamic")]
    [Arguments("<Viewport3D Camera=\"{DynamicResource Camera}\" />", "binding and dynamic")]
    [Arguments("<AxisAngleRotation3D Angle=\"Infinity\" />", "finite invariant")]
    [Arguments("<GeometryModel3D Bounds=\"0,0,0,1,1,1\" />", "Unsupported scene property")]
    [Arguments("<Viewport3D><ModelVisual3D.Content><Model3DGroup /></ModelVisual3D.Content></Viewport3D>", "owner does not match")]
    [Arguments("<Viewport3D><Viewport3D.Children>ignored</Viewport3D.Children></Viewport3D>", "typed object declarations")]
    [Arguments("<Point3D X=\"1\">2,3,4</Point3D>", "cannot be mixed")]
    [Arguments("<Visual3D />", "Abstract scene types")]
    [Arguments("<UIElement3D />", "Unsupported element")]
    [Arguments("<ModelUIElement3D />", "Unsupported element")]
    [Arguments("<Storyboard />", "Unsupported element")]
    [Arguments("<TextureBrush />", "Unsupported element")]
    public async Task UnsupportedOrInvalidSceneFormsRemainSourceDiagnostics(string markup, string diagnostic)
    {
        const string Declarations = $" xmlns=\"{PresentationNamespace}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
        var position = markup.IndexOf(' ');
        if (position < 0 || position > markup.IndexOf('>'))
        {
            position = markup.IndexOf('>');
        }

        var element = XElement.Parse(markup.Insert(position, Declarations), LoadOptions.SetLineInfo);
        var emitter = new XamlEmitter(new(ScenePage));
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("Scene.xaml(1,");
        await Assert.That(error.Message).Contains(diagnostic);
    }

    /// <summary>Rejects named nonvisual template objects rather than emitting a nonexistent Name property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedSceneTemplateObjectsReportUnsupportedNameScope()
    {
        var element = XElement.Parse($"<ModelVisual3D xmlns=\"{PresentationNamespace}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Name=\"Visual\" />");
        var emitter = new XamlEmitter(new(ScenePage));
        var error = await Assert.That(() => emitter.Emit(element, null, true)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("Named scene objects in templates");
    }

    /// <summary>Accepts WPF's explicit PresentationCore CLR namespace for implemented scene types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationCoreClrNamespaceUsesTypedSceneEmitter()
    {
        const string Media3DNamespace = "clr-namespace:System.Windows.Media.Media3D;assembly=PresentationCore";
        var element = XElement.Parse(
            $$"""
            <media3d:MeshGeometry3D xmlns:media3d="{{Media3DNamespace}}"
                                        Positions="0,0,0 1,0,0 0,1,0"
                                        TriangleIndices="0 1 2" />
            """);
        var emitter = new XamlEmitter(new(ScenePage));

        _ = emitter.Emit(element, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Media.Media3D.MeshGeometry3D()");
        await Assert.That(generated).Contains(".Positions = global::System.Windows.Media.Media3D.Point3DCollection.Parse");
        await Assert.That(generated).Contains(".TriangleIndices = global::System.Windows.Media.Int32Collection.Parse");
    }

    /// <summary>Keeps an unrelated CLR type with a scene-like local name on the custom object path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameLocalNameInCustomClrNamespaceDoesNotUseSceneEmitter()
    {
        var element = XElement.Parse("<custom:ModelVisual3D xmlns:custom=\"clr-namespace:CustomScene\" />");

        await Assert.That(SceneTypes.IsScene(element)).IsFalse();
        await Assert.That(XamlTypes.IsCustomClrElement(element)).IsTrue();
    }

    /// <summary>Composes a real scene page from independently prepared resource, visual and camera declarations.</summary>
    /// <param name="camera">The actual implemented camera type.</param>
    /// <param name="explicitChildren">Whether to use explicit viewport children.</param>
    /// <returns>The authored scene XAML.</returns>
    private static string SceneMarkup(string camera, bool explicitChildren)
    {
        var declaration = camera switch
        {
            "PerspectiveCamera" => PerspectiveCameraDeclaration,
            "OrthographicCamera" => "<OrthographicCamera x:Name=\"ViewCamera\" Position=\"0,0,5\" LookDirection=\"0,0,-1\" UpDirection=\"0,1,0\" Width=\"10\" />",
            _ => "<MatrixCamera x:Name=\"ViewCamera\" ViewMatrix=\"Identity\" ProjectionMatrix=\"1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1\" />",
        };
        const string Visuals = $$"""{{SceneVisuals}}<ModelVisual3D Content="{StaticResource LocalModel}" />""";
        var children = explicitChildren ? $"<Viewport3D.Children>{Visuals}</Viewport3D.Children>" : Visuals;
        return $"""
            <UserControl xmlns="{PresentationNamespace}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="ViewportContract.View">
              {SceneResources}
              <Viewport3D x:Name="Scene" Width="320" Height="240">
                {ViewportResources}
                <Viewport3D.Camera>{declaration}</Viewport3D.Camera>
                {children}
              </Viewport3D>
            </UserControl>
            """;
    }

    /// <summary>Compiles emitted source directly, using the existing SDK fixture approach without rebuilding projects.</summary>
    /// <param name="directory">The temporary output directory.</param>
    /// <param name="sources">The compiler output and its code-behind.</param>
    /// <returns>The compiled fixture assembly path.</returns>
    private static async Task<string> CompileGeneratedAsync(string directory, params string[] sources)
    {
        var assembly = Path.Combine(directory, "ViewportContract.dll");
        using var process = new Process
        {
            StartInfo = new("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };
        process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
        process.StartInfo.ArgumentList.Add("-nologo");
        process.StartInfo.ArgumentList.Add("-target:exe");
        process.StartInfo.ArgumentList.Add("-nullable:enable");
        process.StartInfo.ArgumentList.Add($"-out:{assembly}");
        foreach (var reference in PortableReferences())
        {
            process.StartInfo.ArgumentList.Add($"-reference:{reference}");
        }

        foreach (var source in sources)
        {
            process.StartInfo.ArgumentList.Add(source);
        }

        await RunFixtureProcessAsync(process, "Generated viewport C# must compile against real portable assemblies");
        await Assert.That(File.Exists(assembly)).IsTrue();
        return assembly;
    }

    /// <summary>Deletes the owned GUID fixture without losing an earlier compilation or contract failure.</summary>
    /// <param name="directory">The fixture directory created by this test.</param>
    /// <param name="failure">The original test failure, if one occurred.</param>
    private static void DeleteFixtureDirectory(string directory, Exception? failure)
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "RPF"));
        var target = Path.GetFullPath(directory);
        if (!string.Equals(Path.GetDirectoryName(target), root, StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParseExact(Path.GetFileName(target), "N", out _))
        {
            throw new InvalidOperationException("Viewport fixture cleanup requires an owned temporary GUID directory.");
        }

        try
        {
            Directory.Delete(target, recursive: true);
        }
        catch (Exception cleanupFailure) when (failure is not null)
        {
            throw new AggregateException("The viewport contract failed and its fixture cleanup also failed.", failure, cleanupFailure);
        }
    }

    /// <summary>Finds an installed Roslyn command-line compiler using the SDK test suite's runtime-relative convention.</summary>
    /// <returns>The compiler's absolute path.</returns>
    private static string FindCSharpCompiler()
    {
        var runtime = new DirectoryInfo(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory());
        var sdk = Path.Combine(runtime.Parent?.Parent?.Parent?.FullName ?? throw new InvalidOperationException("The .NET installation root is unavailable."), "sdk");
        string? selected = null;
        var selectedVersion = new Version();
        foreach (var directory in Directory.EnumerateDirectories(sdk))
        {
            var version = Version.Parse(Path.GetFileName(directory).Split('-')[0]);
            var compiler = Path.Combine(directory, "Roslyn", "bincore", "csc.dll");
            if (version <= selectedVersion || !File.Exists(compiler))
            {
                continue;
            }

            selected = compiler;
            selectedVersion = version;
        }

        return selected ?? throw new InvalidOperationException("An installed SDK C# compiler is required.");
    }

    /// <summary>References the running framework and built portable assemblies instead of the framework's WindowsBase facade.</summary>
    /// <returns>The actual compiler metadata references.</returns>
    private static string[] PortableReferences()
    {
        var runtime = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("Runtime compiler references are unavailable.");
        var references = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in runtime.Split(Path.PathSeparator))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        _ = references.Remove("WindowsBase.dll");
        var presentationOutput = Path.GetDirectoryName(typeof(System.Windows.Controls.UserControl).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation assembly directory is unavailable.");
        foreach (var assembly in Directory.EnumerateFiles(presentationOutput, "*.dll"))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        return [.. references.Values];
    }
}
