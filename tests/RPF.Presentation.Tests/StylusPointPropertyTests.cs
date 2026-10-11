// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks genuine stylus metadata independently of a stylus device or native stack.</summary>
[NotInParallel]
public sealed class StylusPointPropertyTests
{
    /// <summary>The number of genuine public and protected constructors.</summary>
    private const int ConstructorCount = 2;

    /// <summary>The number of parameters in the public constructor.</summary>
    private const int PublicConstructorParameterCount = 2;

    /// <summary>The number of genuine public properties.</summary>
    private const int PropertyCount = 2;

    /// <summary>The two getters and canonical ToString override.</summary>
    private const int DeclaredPublicMethodCount = 3;

    /// <summary>Expected values independently transcribed from pinned WPF GUID definitions.</summary>
    private static readonly (string Name, string Id, bool Button)[] Known =
    [
        ("X", "598a6a8f-52c0-4ba0-93af-af357411a561", false),
        ("Y", "b53f9f75-04e0-4498-a7ee-c30dbb5a9011", false),
        ("Z", "735adb30-0ebb-4788-a0e4-0f316490055d", false),
        ("Width", "baabe94d-2712-48f5-be9d-8f8b5ea0711a", false),
        ("Height", "e61858d2-e447-4218-9d3f-18865c203df4", false),
        ("SystemTouch", "e706c804-57f0-4f00-8a0c-853d57789be9", false),
        ("PacketStatus", "6e0e07bf-afe7-4cf7-87d1-af6446208418", false),
        ("SerialNumber", "78a81b56-0935-4493-baae-00541a8a16c4", false),
        ("NormalPressure", "7307502d-f9f4-4e18-b3f2-2ce1b1a3610c", false),
        ("TangentPressure", "6da4488b-5244-41ec-905b-32d89ab80809", false),
        ("ButtonPressure", "8b7fefc4-96aa-4bfe-ac26-8a5f0be07bf5", false),
        ("XTiltOrientation", "a8d07b3a-8bf0-40b0-95a9-b80a6bb787bf", false),
        ("YTiltOrientation", "0e932389-1d77-43af-ac00-5b950d6d4b2d", false),
        ("AzimuthOrientation", "029123b4-8828-410b-b250-a0536595e5dc", false),
        ("AltitudeOrientation", "82dec5c7-f6ba-4906-894f-66d68dfc456c", false),
        ("TwistOrientation", "0d324960-13b2-41e4-ace6-7ae9d43d2d3b", false),
        ("PitchRotation", "7f7e57b7-be37-4be1-a356-7a84160e1893", false),
        ("RollRotation", "5d5d5e56-6ba9-4c5b-9fb0-851c91714e56", false),
        ("YawRotation", "6a849980-7c3a-45b7-aa82-90a262950e89", false),
        ("TipButton", "039143d3-78cb-449c-a8e7-67d18864c332", true),
        ("BarrelButton", "f0720328-663b-418f-85a6-9531ae3ecdfa", true),
        ("SecondaryTipButton", "67743782-0ee5-419a-a12b-273a9ec08f3d", true),
    ];

    /// <summary>Gets the source-grounded internal property helper.</summary>
    private static Type Ids => typeof(StylusPointProperty).Assembly.GetType("System.Windows.Input.StylusPointPropertyIds", throwOnError: true)!;

    /// <summary>Checks all known identifiers, diagnostic labels and valid button declarations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KnownIdentifiersRetainTheirMeaning()
    {
        foreach (var item in Known)
        {
            var id = Guid.Parse(item.Id);
            var property = new StylusPointProperty(id, item.Button);
            await Assert.That(property.Id == id && property.IsButton == item.Button).IsTrue();
            Check(property.ToString() == $"{{Id={item.Name}, IsButton={item.Button.ToString(CultureInfo.InvariantCulture)}}}", item.Name);
            Check((Guid)Ids.GetField(item.Name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)! == id, item.Name);
            Check((bool)InvokeIds("IsKnownId", id), item.Name);
            Check((bool)InvokeIds("IsKnownButton", id) == item.Button, item.Name);
            Check((string)InvokeIds("GetStringRepresentation", id) == item.Name, item.Name);
        }
    }

    /// <summary>Rejects the opposite button flag for every known identifier.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KnownIdentifiersRejectIncorrectButtonFlags()
    {
        foreach (var item in Known)
        {
            var exception = Capture<ArgumentException>(() => _ = new StylusPointProperty(Guid.Parse(item.Id), !item.Button));
            await Assert.That(exception.ParamName).IsEqualTo("isButton");
            var message = item.Button
                ? "The specified GUID represents a button, so isButton must be true."
                : "The specified GUID does not represent a button, so isButton must be false.";
            Check(exception.Message.StartsWith(message, StringComparison.Ordinal), item.Name);
        }
    }

    /// <summary>Custom and empty identifiers support both classifications without normalization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownIdentifiersRetainCallerClassification()
    {
        foreach (var id in new[] { Guid.Empty, Guid.Parse("01234567-89ab-cdef-0123-456789abcdef") })
        {
            foreach (var button in new[] { false, true })
            {
                var property = new StylusPointProperty(id, button);
                await Assert.That(property.Id == id && property.IsButton == button).IsTrue();
                Check(property.ToString() == $"{{Id=Unknown, IsButton={button.ToString(CultureInfo.InvariantCulture)}}}", "Custom diagnostic");
            }

            Check(!(bool)InvokeIds("IsKnownId", id), "Custom identifier");
            Check(!(bool)InvokeIds("IsKnownButton", id), "Custom button");
        }
    }

    /// <summary>The genuine protected copy constructor copies metadata and validates null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProtectedConstructorCopiesAndRejectsNull()
    {
        foreach (var item in Known)
        {
            var source = new StylusPointProperty(Guid.Parse(item.Id), item.Button);
            var copy = new CopyProperty(source);
            await Assert.That(copy.Id == source.Id && copy.IsButton == source.IsButton).IsTrue();
            Check(!ReferenceEquals(source, copy), "Independent copied object");
        }

        foreach (var button in new[] { false, true })
        {
            var source = new StylusPointProperty(Guid.Empty, button);
            var copy = new CopyProperty(source);
            Check(copy.Id == Guid.Empty && copy.IsButton == button, "Custom copied metadata");
            Check(copy.ToString() == source.ToString(), "Copied diagnostic");
        }

        var exception = Capture<ArgumentNullException>(static () => _ = new CopyProperty(null!));
        Check(exception.ParamName == "stylusPointProperty", "Null copy argument");
    }

    /// <summary>Diagnostics use invariant boolean text under a non-English current culture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DiagnosticTextIsCultureIndependent()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            await Assert.That(new StylusPointProperty(Guid.Empty, true).ToString()).IsEqualTo("{Id=Unknown, IsButton=True}");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Preserves the genuine assembly, namespace and inheritable class shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalOwnershipAndTypeShapeRemainGenuine()
    {
        var type = typeof(StylusPointProperty);
        await Assert.That(type.IsPublic && type.Namespace == "System.Windows.Input" && type.Assembly.GetName().Name == "PresentationCore").IsTrue();
        Check(type.BaseType == typeof(object) && !type.IsSealed && !type.IsAbstract, "Public inheritable class");
        Check(type.GetInterfaces().Length == 0 && !type.IsGenericType, "Canonical type shape");
        Check(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0, "No invented public fields");
        Check(type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0, "No invented public events");
        foreach (var attribute in type.GetCustomAttributesData())
        {
            Check(!attribute.AttributeType.FullName!.StartsWith("System.Runtime.CompilerServices.Nullable", StringComparison.Ordinal), "No nullable context metadata");
        }
    }

    /// <summary>Preserves constructor signatures, names, visibility and oblivious references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalConstructorsRemainGenuine()
    {
        var type = typeof(StylusPointProperty);
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(ConstructorCount);
        ConstructorInfo? constructor = null;
        ConstructorInfo? copy = null;
        var publicCount = 0;
        var protectedCount = 0;
        foreach (var candidate in constructors)
        {
            if (candidate.IsPublic)
            {
                constructor = candidate;
                publicCount++;
            }

            if (candidate.IsFamily)
            {
                copy = candidate;
                protectedCount++;
            }

            foreach (var parameter in candidate.GetParameters())
            {
                Check(!parameter.IsOptional && !parameter.IsOut, "Canonical constructor modifiers");
            }
        }

        Check(publicCount == 1 && protectedCount == 1, "Canonical constructor visibility");
        var parameters = constructor!.GetParameters();
        Check(parameters.Length == PublicConstructorParameterCount, "Public constructor parameter count");
        Check(parameters[0].Name == "identifier" && parameters[1].Name == "isButton", "Public constructor parameter names");
        Check(parameters[0].ParameterType == typeof(Guid) && parameters[1].ParameterType == typeof(bool), "Public constructor parameter types");
        var copyParameters = copy!.GetParameters();
        Check(copyParameters.Length == 1, "Protected constructor parameter count");
        Check(copyParameters[0].Name == "stylusPointProperty", "Protected constructor parameter name");
        Check(copyParameters[0].ParameterType == type, "Protected constructor parameter type");
        var nullability = new NullabilityInfoContext();
        Check(nullability.Create(copyParameters[0]).ReadState == NullabilityState.Unknown, "Oblivious copy argument");
    }

    /// <summary>Preserves the two immutable getters and canonical ToString override slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalAccessorsAndOverrideRemainGenuine()
    {
        var type = typeof(StylusPointProperty);
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(properties.Length).IsEqualTo(PropertyCount);
        Check(type.GetProperty(nameof(StylusPointProperty.Id))!.PropertyType == typeof(Guid) && type.GetProperty(nameof(StylusPointProperty.IsButton))!.PropertyType == typeof(bool), "Property types");
        foreach (var property in properties)
        {
            Check(!property.CanWrite, "Immutable public property");
            Check(property.GetMethod is { IsPublic: true, IsVirtual: false } && property.SetMethod is null, "Canonical getter metadata");
        }

        var toString = type.GetMethod(nameof(StylusPointProperty.ToString), Type.EmptyTypes)!;
        Check(toString.IsVirtual && toString.DeclaringType == type, "Genuine ToString override");
        Check(toString.GetBaseDefinition().DeclaringType == typeof(object) && !toString.IsFinal && toString.ReturnType == typeof(string), "Canonical override slot");
        Check(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == DeclaredPublicMethodCount, "Only genuine public methods");
        var nullability = new NullabilityInfoContext();
        Check(nullability.Create(toString.ReturnParameter).ReadState == NullabilityState.Unknown, "Oblivious ToString return");
    }

    /// <summary>Invokes genuine internal classification and diagnostic methods.</summary>
    /// <param name="name">The pinned helper method name.</param>
    /// <param name="id">The identifier to inspect.</param>
    /// <returns>The helper result.</returns>
    private static object InvokeIds(string name, Guid id) =>
        Ids.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [id])!;

    /// <summary>Captures an exception while checking its exact runtime type.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The operation expected to fail.</param>
    /// <returns>The captured exception.</returns>
    private static T Capture<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            Check(exception.GetType() == typeof(T), "Exact exception type");
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    /// <summary>Checks an independently specified expected condition.</summary>
    /// <param name="condition">The condition to require.</param>
    /// <param name="message">The diagnostic context.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exposes the genuine protected constructor to tests.</summary>
    /// <param name="source">The metadata to copy.</param>
    private sealed class CopyProperty(StylusPointProperty source) : StylusPointProperty(source);
}
