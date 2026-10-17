#if WITH_XAML
extern alias canonical;
#endif
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Controls.Ribbon;
#if WITH_XAML
using XamlAccessLevel = canonical::System.Xaml.Permissions.XamlAccessLevel;
#endif

Require(args.Length == 3, "expected selected package DLL SHA256, MVID and output receipt path");
var assembly = typeof(RibbonControlLength).Assembly;
Require(assembly.FullName == "System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "canonical Ribbon identity");
Require(assembly.Location == Path.Combine(AppContext.BaseDirectory, "System.Windows.Controls.Ribbon.dll"), "one app-local Ribbon load");
Require(Hash(assembly.Location) == args[0], "loaded Ribbon bytes equal the selected actual package entry");
Require(assembly.ManifestModule.ModuleVersionId == Guid.Parse(args[1]), "loaded Ribbon MVID equals package MVID");
Require(typeof(RibbonControlLengthConverter).Assembly == assembly && typeof(RibbonControlLengthUnitType).Assembly == assembly, "all three public types have canonical Ribbon owner");
Require(AssemblyLoadContext.GetLoadContext(assembly) == AssemblyLoadContext.Default, "default load context");
var pixel = new RibbonControlLength(24);
Require(pixel.Value == 24 && pixel.IsAbsolute && !pixel.IsStar && !pixel.IsAuto && pixel.RibbonControlLengthUnitType == RibbonControlLengthUnitType.Pixel, "pixel constructor and properties");
var star = new RibbonControlLength(2.5, RibbonControlLengthUnitType.Star);
Require(star.Value == 2.5 && star.IsStar && !star.IsAbsolute && star.ToString() == "2.5*", "star constructor and invariant format");
Require(RibbonControlLength.Auto.IsAuto && RibbonControlLength.Auto.Value == 1, "automatic length");
Require(pixel == new RibbonControlLength(24) && pixel != star && pixel.Equals(new RibbonControlLength(24)), "public equality");
var converter = new RibbonControlLengthConverter();
Require(TypeDescriptor.GetConverter(typeof(RibbonControlLength)).GetType() == typeof(RibbonControlLengthConverter), "public converter attribute");
var french = CultureInfo.GetCultureInfo("fr-FR");
var parsed = (RibbonControlLength)converter.ConvertFrom(null, french, "2,5*")!;
Require(parsed == star && (string)converter.ConvertTo(null, french, parsed, typeof(string))! == "2,5*", "culture-aware parse and format");
var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, star, typeof(InstanceDescriptor))!;
Require(descriptor.IsComplete && descriptor.MemberInfo is ConstructorInfo && descriptor.Invoke() is RibbonControlLength reconstructed && reconstructed == star, "public InstanceDescriptor round trip");
object? extensions = null;
object? compatibility = null;
#if WITH_XAML
#pragma warning disable CA1416
var owner = typeof(XamlAccessLevel).Assembly;
var major = int.Parse(AppContext.TargetFrameworkName!.Split('=')[1].TrimStart('v').Split('.')[0], CultureInfo.InvariantCulture);
var approved = major switch
{
    8 => "234216d125b119d4b83c8fedf76b9b766c74fc4f185beeb0a7de1d49dc54acce",
    9 => "17afa41d3fde99f68302fca083d26f37c072892a93f885a5165c912a27c5dcce",
    10 or 11 => "54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9",
    _ => throw new InvalidDataException("unapproved target framework")
};
Require(owner.FullName == "System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51", "genuine Extensions identity");
Require(owner.Location == Path.Combine(AppContext.BaseDirectory, "System.Windows.Extensions.dll") && Hash(owner.Location) == approved, "full genuine approved per-TFM Extensions DLL");
var xaml = Assembly.Load(new AssemblyName("System.Xaml"));
Require(xaml.GetType("System.Xaml.Permissions.XamlAccessLevel", true) == typeof(XamlAccessLevel), "actual System.Xaml forwarding owner");
var access = XamlAccessLevel.AssemblyAccessTo(typeof(Program).Assembly);
Require(access.AssemblyAccessToAssemblyName.FullName == typeof(Program).Assembly.FullName, "managed AccessLevel factory/property");
Require(XamlAccessLevel.PrivateAccessTo(typeof(Program)).PrivateAccessToTypeName == typeof(Program).FullName, "managed private AccessLevel factory/property");
Require(!AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "System.Drawing.Common"), "no Drawing native dependency loaded");
extensions = new { Owner = owner.FullName, owner.Location, Sha256 = Hash(owner.Location), Mvid = owner.ManifestModule.ModuleVersionId, Forwarder = xaml.Location };
var compatibilityOwner = typeof(RPF.Wpf.Compatibility.WpfCompatibilityHost).Assembly;
Require(compatibilityOwner.Location == Path.Combine(AppContext.BaseDirectory, "RPF.Wpf.Compatibility.dll") && AssemblyLoadContext.GetLoadContext(compatibilityOwner) == AssemblyLoadContext.Default, "actual integrated Compatibility public type owner");
compatibility = new { Identity = compatibilityOwner.FullName, compatibilityOwner.Location, Sha256 = Hash(compatibilityOwner.Location), Mvid = compatibilityOwner.ManifestModule.ModuleVersionId };
#pragma warning restore CA1416
#endif
var receipt = new
{
    Status = "PASS", Target = AppContext.TargetFrameworkName, Runtime = RuntimeInformation.FrameworkDescription,
    OS = RuntimeInformation.OSDescription, Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    Identity = assembly.FullName, assembly.Location, Sha256 = Hash(assembly.Location), Mvid = assembly.ManifestModule.ModuleVersionId,
    ALC = AssemblyLoadContext.GetLoadContext(assembly)!.Name, Extensions = extensions, Compatibility = compatibility,
    Scope = "Actual package public Ribbon calls and optional managed AccessLevel calls; no native Windows, rendering or whole SDK suite claim"
};
File.WriteAllText(args[2], JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(receipt));
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
static void Require(bool value, string message) { if (!value) throw new InvalidDataException("V350 consumer: " + message); }
