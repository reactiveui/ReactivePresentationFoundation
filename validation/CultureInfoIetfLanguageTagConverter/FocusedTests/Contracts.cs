using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using CultureInfoIetfValidation;

public sealed class Contracts
{
    [Test]
    public void ActorAndCanonicalCallerArePinnedBeforeLaunch()
    {
        var actor = typeof(CultureInfoIetfLanguageTagConverter).Assembly;
        using var pinned = JsonDocument.Parse(Environment.GetEnvironmentVariable("CULTURE_IETF_PRELAUNCH_IDENTITY")!);
        Equal(pinned.RootElement.GetProperty("actorPath").GetString(), actor.Location);
        Equal(pinned.RootElement.GetProperty("actorMvid").GetGuid(), actor.ManifestModule.ModuleVersionId);
        Equal(Environment.GetEnvironmentVariable("CULTURE_IETF_EXPECTED_ACTOR_PATH"), actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("CULTURE_IETF_EXPECTED_MVID")!), actor.ManifestModule.ModuleVersionId);
        var caller = typeof(Calls).Assembly;
        Equal(pinned.RootElement.GetProperty("callerPath").GetString(), caller.Location);
        Equal(pinned.RootElement.GetProperty("callerMvid").GetGuid(), caller.ManifestModule.ModuleVersionId);
        Equal(pinned.RootElement.GetProperty("originalActorSha256").GetString(), Hash(pinned.RootElement.GetProperty("actorOriginalPath").GetString()!));
        Equal(pinned.RootElement.GetProperty("originalCallerSha256").GetString(), Hash(pinned.RootElement.GetProperty("callerOriginalPath").GetString()!));
        Equal(Environment.GetEnvironmentVariable("CULTURE_IETF_EXPECTED_CALLER_PATH"), caller.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("CULTURE_IETF_EXPECTED_CALLER_MVID")!), caller.ManifestModule.ModuleVersionId);
        Equal(actor.GetName().FullName, caller.GetReferencedAssemblies().Single(x => x.Name == "PresentationCore").FullName);
        if (Environment.GetEnvironmentVariable("CULTURE_IETF_COVERAGE") != "1")
        {
            Equal(Environment.GetEnvironmentVariable("CULTURE_IETF_ORIGINAL_SHA256"), Hash(actor.Location));
            Equal(Environment.GetEnvironmentVariable("CULTURE_IETF_ORIGINAL_CALLER_SHA256"), Hash(caller.Location));
        }
        File.WriteAllText(Environment.GetEnvironmentVariable("CULTURE_IETF_OBSERVATION")!, JsonSerializer.Serialize(new { actor.Location, mvid = actor.ManifestModule.ModuleVersionId, caller = caller.Location, callerMvid = caller.ManifestModule.ModuleVersionId }));
    }

    [Test]
    public void CapabilitiesAcceptOnlyStringsAndSerializationDescriptors()
    {
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(CultureInfo), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), Calls.CanRead(new UntouchedContext(), type));
            Equal(type == typeof(string) || type == typeof(InstanceDescriptor), Calls.CanWrite(new UntouchedContext(), type));
        }
    }

    [Test]
    public void ParsingUsesBclIetfRulesAndReturnsReadOnlyCulturesWithoutUserOverrides()
    {
        foreach (var provider in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR") })
        foreach (var tag in new[] { "", "EN-us", "fr", "fr-CA", "tr-TR", "zh-Hans", "zh-Hant", "zh-CHS", "zh-CHT", "und", "qaa", "zz", "en_US", " en", "en ", "invalid!", "en--us", new string('x', 100) })
        {
            CultureInfo expected;
            try { expected = CultureInfo.GetCultureInfoByIetfLanguageTag(tag); }
            catch (ArgumentException error)
            {
                var actual = Throws<Exception>(() => Calls.Read(new UntouchedContext(), provider, tag));
                Equal(error.GetType(), actual.GetType());
                Equal(error.Message, actual.Message);
                Equal(error.ParamName, ((ArgumentException)actual).ParamName);
                continue;
            }
            var result = (CultureInfo)Calls.Read(new UntouchedContext(), provider, tag)!;
            Equal(expected, result);
            Equal(expected.Name, result.Name);
            Equal(expected.IetfLanguageTag, result.IetfLanguageTag);
            Equal(expected.LCID, result.LCID);
            Equal(expected.IsNeutralCulture, result.IsNeutralCulture);
            Equal(true, result.IsReadOnly);
            Equal(false, result.UseUserOverride);
            Equal(expected.IetfLanguageTag, Calls.Write(new UntouchedContext(), provider, result, typeof(string)));
        }
    }

    [Test]
    public void SerializationDescriptorsPreserveCultureNameAndRecreateReadOnlyCulture()
    {
        foreach (var culture in new[] { CultureInfo.InvariantCulture, new CultureInfo("en-US", true), CultureInfo.GetCultureInfo("fr"), CultureInfo.GetCultureInfo("zh-CHS"), CultureInfo.GetCultureInfo("zh-CHT"), new CustomCulture() })
        {
            Equal(culture.IetfLanguageTag, Calls.Write(new UntouchedContext(), null, culture, typeof(string)));
            var descriptor = (InstanceDescriptor)Calls.Write(new UntouchedContext(), null, culture, typeof(InstanceDescriptor))!;
            Equal(typeof(CultureInfo).GetMethod(nameof(CultureInfo.GetCultureInfo), [typeof(string)]), descriptor.MemberInfo);
            Equal(culture.Name, descriptor.Arguments.Cast<object>().Single());
            Equal(true, descriptor.IsComplete);
            Same(CultureInfo.GetCultureInfo(culture.Name), descriptor.Invoke());
        }
    }

    [Test]
    public void NullAndUnsupportedConversionsPreserveTypeConverterFailures()
    {
        foreach (var value in new object?[] { null, 123, new object(), CultureInfo.GetCultureInfo("en-US"), new InstanceDescriptor(typeof(object).GetConstructor(Type.EmptyTypes), Array.Empty<object>()) })
            Throws<NotSupportedException>(() => Calls.Read(new UntouchedContext(), null, value));
        foreach (var value in new object?[] { null, 123, "en", new object(), CultureInfo.InvariantCulture })
        {
            Equal("destinationType", Throws<ArgumentNullException>(() => Calls.Write(new UntouchedContext(), null, value, null)).ParamName);
            foreach (var destination in new[] { typeof(int), typeof(CultureInfo), typeof(object) })
                Throws<NotSupportedException>(() => Calls.Write(new UntouchedContext(), null, value, destination));
        }
        foreach (var value in new object?[] { null, 123, "en", new object() })
        foreach (var destination in new[] { typeof(string), typeof(InstanceDescriptor) })
            Throws<NotSupportedException>(() => Calls.Write(null, null, value, destination));
    }

    [Test]
    public void PropertyTypeDescriptorUsesExplicitConverterForDocumentCultures()
    {
        var property = TypeDescriptor.GetProperties(typeof(DocumentSettings))[nameof(DocumentSettings.Culture)]!;
        var converter = property.Converter;
        Equal(Calls.ConverterType, converter.GetType());
        var attribute = property.Attributes.Cast<Attribute>().OfType<TypeConverterAttribute>().Single();
        Equal(typeof(CultureInfoIetfLanguageTagConverter).AssemblyQualifiedName, attribute.ConverterTypeName);
        using var reader = System.Xml.XmlReader.Create(new StringReader("<document xml:lang='FR-ca'/>"));
        reader.MoveToContent();
        var settings = new DocumentSettings();
        property.SetValue(settings, converter.ConvertFromInvariantString(reader.GetAttribute("lang", "http://www.w3.org/XML/1998/namespace")!));
        Same(CultureInfo.GetCultureInfoByIetfLanguageTag("FR-ca"), settings.Culture);
        Equal("fr-CA", converter.ConvertToInvariantString(property.GetValue(settings)));
        Equal("fr-CA", ((CultureInfo)((InstanceDescriptor)converter.ConvertTo(settings.Culture, typeof(InstanceDescriptor))!).Invoke()!).Name);
        var canonicalAttribute = typeof(DocumentSettings).GetProperty(nameof(DocumentSettings.Culture))!.CustomAttributes.Single(x => x.AttributeType == typeof(TypeConverterAttribute));
        Equal(typeof(Type), canonicalAttribute.Constructor.GetParameters().Single().ParameterType);
    }

    [Test]
    public void PublicSurfaceIsNonSealedAndObliviousLikeCanonicalMetadata()
    {
        Equal(false, Calls.ConverterType.IsSealed);
        Equal(typeof(TypeConverter), Calls.ConverterType.BaseType);
        Equal(1, Calls.ConverterType.GetConstructors().Length);
        Equal(0, Calls.ConverterType.GetConstructors().Single().GetParameters().Length);
        Equal(5, Calls.ConverterType.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        var nrt = new NullabilityInfoContext();
        foreach (var method in Calls.ConverterType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        foreach (var parameter in method.GetParameters().Where(p => !p.ParameterType.IsValueType))
            Equal(NullabilityState.Unknown, nrt.Create(parameter).ReadState);
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected}; actual {actual}."); }
    private static void Same(object? expected, object? actual) { if (!ReferenceEquals(expected, actual)) throw new InvalidOperationException("Expected reference identity."); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    public sealed class DocumentSettings
    {
        [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
        public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;
    }
    private sealed class CustomCulture : CultureInfo
    {
        public CustomCulture() : base("en-US") { }
        public override string Name => "fr-CA";
    }
    private sealed class UntouchedContext : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("Context accessed.");
        public object? Instance => throw new InvalidOperationException("Context accessed.");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Context accessed.");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Context accessed.");
        public void OnComponentChanged() => throw new InvalidOperationException("Context accessed.");
        public bool OnComponentChanging() => throw new InvalidOperationException("Context accessed.");
    }
}
