using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Input.Manipulations;

Require(args.Length == 3, "expected selected package DLL SHA256, MVID and output receipt path");
var type = typeof(Manipulator2D); var assembly = type.Assembly;
Require(assembly.FullName == "System.Windows.Input.Manipulations, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "canonical identity");
Require(Convert.ToHexString(assembly.GetName().GetPublicKey()!) == "00000000000000000400000000000000", "complete canonical ECMA key");
Require(assembly.Location == Path.Combine(AppContext.BaseDirectory, "System.Windows.Input.Manipulations.dll") && Hash(assembly.Location) == args[0], "exact app-local selected package DLL bytes");
Require(assembly.ManifestModule.ModuleVersionId == Guid.Parse(args[1]), "exact selected package MVID");
Require(AssemblyLoadContext.GetLoadContext(assembly) == AssemblyLoadContext.Default, "default load context");
Require(assembly.GetExportedTypes().Select(value => value.FullName).Order(StringComparer.Ordinal).SequenceEqual(new string[] { "System.Windows.Input.Manipulations.InertiaExpansionBehavior2D", "System.Windows.Input.Manipulations.InertiaParameters2D", "System.Windows.Input.Manipulations.InertiaProcessor2D", "System.Windows.Input.Manipulations.InertiaRotationBehavior2D", "System.Windows.Input.Manipulations.InertiaTranslationBehavior2D", "System.Windows.Input.Manipulations.Manipulation2DCompletedEventArgs", "System.Windows.Input.Manipulations.Manipulation2DDeltaEventArgs", "System.Windows.Input.Manipulations.Manipulation2DStartedEventArgs", "System.Windows.Input.Manipulations.ManipulationDelta2D", "System.Windows.Input.Manipulations.ManipulationParameters2D", "System.Windows.Input.Manipulations.ManipulationPivot2D", "System.Windows.Input.Manipulations.ManipulationProcessor2D", "System.Windows.Input.Manipulations.ManipulationVelocities2D", "System.Windows.Input.Manipulations.Manipulations2D", "System.Windows.Input.Manipulations.Manipulator2D" }.Order(StringComparer.Ordinal)), "complete fifteen-type owner");
Require(type.IsValueType && type.IsSealed && !type.IsEnum && type.GetInterfaces().Length == 0, "canonical mutable value-type metadata");
var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
Require(constructors.Length == 1 && constructors[0].GetParameters().Select(value => value.ParameterType).SequenceEqual(new[] { typeof(int), typeof(float), typeof(float) }) && constructors[0].GetParameters().Select(value => value.Name).SequenceEqual(new[] { "id", "x", "y" }), "exact public constructor signature");
var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
string[] signatures = ["instance System.Boolean Equals(System.Object)", "instance System.Int32 GetHashCode()", "instance System.Int32 get_Id()", "instance System.Single get_X()", "instance System.Single get_Y()", "instance System.Void set_Id(System.Int32)", "instance System.Void set_X(System.Single)", "instance System.Void set_Y(System.Single)", "static System.Boolean op_Equality(System.Windows.Input.Manipulations.Manipulator2D,System.Windows.Input.Manipulations.Manipulator2D)", "static System.Boolean op_Inequality(System.Windows.Input.Manipulations.Manipulator2D,System.Windows.Input.Manipulations.Manipulator2D)"];
Require(methods.Select(value => (value.IsStatic ? "static " : "instance ") + value.ReturnType.FullName + " " + value.Name + "(" + string.Join(",", value.GetParameters().Select(parameter => parameter.ParameterType.FullName)) + ")").Order(StringComparer.Ordinal).SequenceEqual(signatures.Order(StringComparer.Ordinal)), "exact ten declared public methods including accessors");
var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
Require(properties.Select(value => value.Name).Order(StringComparer.Ordinal).SequenceEqual(new[] { "Id", "X", "Y" }) && properties.All(value => value.GetMethod is { IsPublic: true } && value.SetMethod is { IsPublic: true } && value.GetIndexParameters().Length == 0), "exact three read/write public properties");
Require(properties.Single(value => value.Name == "Id").PropertyType == typeof(int) && properties.Where(value => value.Name != "Id").All(value => value.PropertyType == typeof(float)), "exact property types");
Require(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0 && type.GetEvents().Length == 0, "no extra public fields/events");

var value = new Manipulator2D(7, 1.25f, -2.5f);
Require(value.Id == 7 && value.X == 1.25f && value.Y == -2.5f, "constructor/properties");
value.Id = int.MinValue; value.X = float.MaxValue; value.Y = -float.Epsilon;
var equal = new Manipulator2D(int.MinValue, float.MaxValue, -float.Epsilon);
Require(value == equal && !(value != equal) && value.Equals((object)equal) && !value.Equals(null) && !value.Equals("different"), "mutation, operators and object equality");
Require(value.GetHashCode() == (value.Id.GetHashCode() ^ value.X.GetHashCode() ^ value.Y.GetHashCode()), "canonical XOR hash");
var different = equal; different.Id++;
Require(value != different && !value.Equals((object)different), "identifier participates in equality");
Require(new Manipulator2D(1, -0f, 0f) == new Manipulator2D(1, 0f, -0f) && new Manipulator2D(1, -0f, 0f).GetHashCode() == new Manipulator2D(1, 0f, -0f).GetHashCode(), "signed zero equality/hash");
Require(default(Manipulator2D) == new Manipulator2D(0, 0, 0), "default value");
foreach (var invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
    Reject(() => _ = new Manipulator2D(7, invalid, 0), "x", invalid);
    Reject(() => _ = new Manipulator2D(7, 0, invalid), "y", invalid);
    var before = value;
    Reject(() => value.X = invalid, "value", invalid);
    Require(value == before, "invalid X setter retains the complete prior state");
    Reject(() => value.Y = invalid, "value", invalid);
    Require(value == before, "invalid Y setter retains the complete prior state");
}
Require(!AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name is "PresentationCore" or "PresentationFramework" or "System.Xaml" or "RPF.Native" or "RPF.Platform.Rust"), "no presentation, Xaml, UI or native assembly loaded");
var target = assembly.GetCustomAttributes<TargetFrameworkAttribute>().Single().FrameworkName;
Require(target == AppContext.TargetFrameworkName, "actual product target equals compiled consumer target");
var cohort = CohortChecks.Run();
var receipt = new
{
    Status = "PASS", Cohort = cohort, Target = target, Runtime = RuntimeInformation.FrameworkDescription,
    OS = RuntimeInformation.OSDescription, Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    Identity = assembly.FullName, assembly.Location, Sha256 = Hash(assembly.Location), Mvid = assembly.ManifestModule.ModuleVersionId,
    PublicKey = Convert.ToHexString(assembly.GetName().GetPublicKey()!), ALC = AssemblyLoadContext.GetLoadContext(assembly)!.Name,
    PublicType = type.FullName, ConstructorCount = constructors.Length, DeclaredPublicMethodCount = methods.Length, PublicPropertyCount = properties.Length,
    Scope = "Actual package public construction/mutation/equality/hash and invalid setter retention smoke checks; the separate genuine 17,088-case comparison is not repeated or claimed by this consumer. No native or whole SDK runtime claim."
};
File.WriteAllText(args[2], JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(receipt));
static void Reject(Action action, string parameter, float expected)
{
    try { action(); }
    catch (ArgumentOutOfRangeException error)
    {
        Require(error.GetType() == typeof(ArgumentOutOfRangeException) && error.ParamName == parameter && error.ActualValue is float actual && actual.Equals(expected), "canonical finite validation exception"); return;
    }
    throw new InvalidDataException("V389 consumer: expected finite validation exception");
}
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
static void Require(bool value, string message) { if (!value) throw new InvalidDataException("V389 consumer: " + message); }

internal static class CohortChecks
{
    internal static object Run()
    {
        static void Check(bool condition, string message)
        { if (!condition) throw new InvalidDataException("V651 typed public cohort: " + message); }
        static float[] Delta(ManipulationDelta2D d) => [d.TranslationX, d.TranslationY, d.Rotation, d.ScaleX, d.ScaleY, d.ExpansionX, d.ExpansionY];
        static float[] Velocity(ManipulationVelocities2D v) => [v.LinearVelocityX, v.LinearVelocityY, v.AngularVelocity, v.ExpansionVelocityX, v.ExpansionVelocityY];
        Check(Velocity(ManipulationVelocities2D.Zero).All(v => v == 0), "shared Zero velocities");
        var pivot = new ManipulationPivot2D { X = 1, Y = 2, Radius = 3 };
        ManipulationParameters2D parameters = pivot;
        var m = new ManipulationProcessor2D(Manipulations2D.All);
        m.SetParameters(parameters);
        Check(ReferenceEquals(m.Pivot, pivot) && m.Pivot.X == 1 && m.Pivot.Y == 2 && m.Pivot.Radius == 3, "live pivot parameter object");
        m.MinimumScaleRotateRadius = 4;
        Check(m.MinimumScaleRotateRadius == 4 && m.SupportedManipulations == Manipulations2D.All, "processor settings roundtrip");
        var events = new List<object>(); int started = 0, completed = 0;
        EventHandler<Manipulation2DStartedEventArgs> start = (sender, e) => { Check(ReferenceEquals(sender, m), "Started sender"); started++; events.Add(new { Kind = "Started", e.OriginX, e.OriginY }); };
        EventHandler<Manipulation2DDeltaEventArgs> change = (sender, e) => { Check(ReferenceEquals(sender, m), "Delta sender"); events.Add(new { Kind = "Delta", e.OriginX, e.OriginY, Delta = Delta(e.Delta), Cumulative = Delta(e.Cumulative), Velocity = Velocity(e.Velocities) }); };
        EventHandler<Manipulation2DCompletedEventArgs> finish = (sender, e) => { Check(ReferenceEquals(sender, m), "Completed sender"); completed++; events.Add(new { Kind = "Completed", e.OriginX, e.OriginY, Total = Delta(e.Total), Velocity = Velocity(e.Velocities) }); };
        m.Started += start; m.Delta += change; m.Completed += finish;
        m.ProcessManipulators(0, new[] { new Manipulator2D(1, 0, 0) });
        m.ProcessManipulators(10000, new[] { new Manipulator2D(1, 3, 4) });
        m.CompleteManipulation(20000);
        Check(started == 1 && completed == 1, "single manipulation lifecycle");
        m.Started -= start; m.Delta -= change; m.Completed -= finish;
        var count = events.Count;
        m.ProcessManipulators(30000, new[] { new Manipulator2D(2, 0, 0) });
        m.CompleteManipulation(40000);
        Check(events.Count == count, "removed handlers stay removed");
        var translation = new InertiaTranslationBehavior2D { InitialVelocityX = 1, InitialVelocityY = 0, DesiredDeceleration = 0.001f };
        var rotation = new InertiaRotationBehavior2D { InitialVelocity = 0, DesiredDeceleration = 0.001f };
        var expansion = new InertiaExpansionBehavior2D { InitialRadius = 1, InitialVelocityX = 0, InitialVelocityY = 0, DesiredDeceleration = 0.001f };
        var inertia = new InertiaProcessor2D { InitialOriginX = 2, InitialOriginY = 3 };
        InertiaParameters2D inertiaParameters = translation;
        inertia.SetParameters(inertiaParameters); inertia.SetParameters(rotation); inertia.SetParameters(expansion);
        Check(ReferenceEquals(inertia.TranslationBehavior, translation) && ReferenceEquals(inertia.RotationBehavior, rotation) && ReferenceEquals(inertia.ExpansionBehavior, expansion), "live inertia parameter objects");
        Check(translation.InitialVelocityX == 1 && translation.DesiredDeceleration == 0.001f && rotation.InitialVelocity == 0 && expansion.InitialRadius == 1 && inertia.InitialOriginX == 2 && inertia.InitialOriginY == 3 && !inertia.IsRunning, "inertia settings and initial state");
        int inertiaCompleted = 0; var inertiaEvents = new List<object>();
        inertia.Delta += (sender, e) => { Check(ReferenceEquals(sender, inertia), "inertia Delta sender"); inertiaEvents.Add(new { Delta = Delta(e.Delta), Cumulative = Delta(e.Cumulative), Velocity = Velocity(e.Velocities) }); };
        inertia.Completed += (sender, e) => { Check(ReferenceEquals(sender, inertia), "inertia Completed sender"); inertiaCompleted++; inertiaEvents.Add(new { Total = Delta(e.Total), Velocity = Velocity(e.Velocities) }); };
        var active = inertia.Process(0);
        Check(active && inertia.IsRunning, "inertia starts");
        inertia.Complete(10000);
        Check(!inertia.IsRunning && inertiaCompleted == 1, "inertia completes once");
        return new { Manipulation = events, Inertia = inertiaEvents, Scope = "Typed public package lifecycle and settings checks; numeric callback observations are retained, not genuine-oracle parity goldens." };
    }
}
