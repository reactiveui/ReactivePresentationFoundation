using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;
using XmlLanguageValidation;

public sealed class Contracts
{
    [Test]
    public void ActorIdentityIsPinnedBeforeLaunch()
    {
        var actor = typeof(XmlLanguage).Assembly;
        Equal(Environment.GetEnvironmentVariable("XML_LANGUAGE_EXPECTED_ACTOR_PATH"), actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("XML_LANGUAGE_EXPECTED_MVID")!), actor.ManifestModule.ModuleVersionId);
        if (Environment.GetEnvironmentVariable("XML_LANGUAGE_COVERAGE") != "1") Equal(Environment.GetEnvironmentVariable("XML_LANGUAGE_ORIGINAL_SHA256"), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
        var caller = typeof(Calls).Assembly;
        Equal(Environment.GetEnvironmentVariable("XML_LANGUAGE_EXPECTED_CALLER_PATH"), caller.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("XML_LANGUAGE_EXPECTED_CALLER_MVID")!), caller.ManifestModule.ModuleVersionId);
        Equal(actor.GetName().FullName, caller.GetReferencedAssemblies().Single(x => x.Name == "PresentationCore").FullName);
        if (Environment.GetEnvironmentVariable("XML_LANGUAGE_COVERAGE") != "1") Equal(Environment.GetEnvironmentVariable("XML_LANGUAGE_ORIGINAL_CALLER_SHA256"), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(caller.Location))));
        File.WriteAllText(Environment.GetEnvironmentVariable("XML_LANGUAGE_OBSERVATION")!, JsonSerializer.Serialize(new { actor.Location, mvid = actor.ManifestModule.ModuleVersionId, referenced = typeof(Calls).Assembly.GetReferencedAssemblies().Single(x => x.Name == "PresentationCore").FullName }));
    }

    [Test]
    public void TagsNormalizeAsciiAndInternAcrossThreads()
    {
        foreach (var tag in new[] { "", "EN-us", "und", "a", "abcdefgh", "en-12345678", "x-private", "i-klingon", "ZH-hant-TW", "en-a0", "en-0a" })
        {
            var language = Calls.Get(tag);
            Equal(tag.ToLowerInvariant(), Calls.Tag(language));
            Equal(tag.ToLowerInvariant(), Calls.Text(language));
            Same(language, Calls.Get(tag.ToUpperInvariant()));
            Parallel.For(0, 64, _ => Same(language, Calls.Get(tag)));
        }
        Same(Calls.Empty(), Calls.Get(""));
        Equal(false, Calls.Empty().Equals(Calls.Get("und")));
        Equal(true, Calls.Empty().Equals(Calls.Get("")));
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR"); Equal("i", Calls.Get("I").IetfLanguageTag); }
        finally { CultureInfo.CurrentCulture = previous; }
        Equal(false, ReferenceEquals(Calls.Get("en"), Calls.Get("en-us")));
    }

    [Test]
    public void GrammarRejectsMalformedInputsWithoutTrimming()
    {
        Equal("ietfLanguageTag", Throws<ArgumentNullException>(() => Calls.Get(null)).ParamName);
        foreach (var tag in new[] { "-en", "en-", "en--us", "abcdefghi", "en-123456789", "1en", "en1", "a1", "en_Us", " EN", "en ", "en-!", "en-\0", "\u007f", "EN-\u0080", "Fr-É", "İ", "日本語", "en-١" })
        {
            var error = Throws<ArgumentException>(() => Calls.Get(tag));
            Equal("ietfLanguageTag", error.ParamName);
            var inMessage = tag.Any(c => c > 127) ? tag : tag.ToLowerInvariant();
            Equal($"'{inMessage}' language tag must be empty or must conform to grammar defined in IETF RFC 3066. (Parameter 'ietfLanguageTag')", error.Message);
        }
    }

    [Test]
    public void CultureResolutionUsesPlatformBclAndCachesReadOnlyResults()
    {
        foreach (var tag in new[] { "", "und", "en", "en-US", "fr", "tr-TR", "zh-hant", "qaa", "i-klingon", "zz", "zh-chs" })
        {
            var language = Calls.Get(tag);
            var equivalent = CultureInfo.GetCultureInfoByIetfLanguageTag(tag == "und" ? "" : tag.ToLowerInvariant());
            Equal(equivalent.Name, Calls.Equivalent(language).Name);
            Same(Calls.Equivalent(language), Calls.Equivalent(language));
            var expected = tag is "" or "und" ? equivalent : equivalent.IsNeutralCulture ? CultureInfo.GetCultureInfoByIetfLanguageTag(CultureInfo.CreateSpecificCulture(equivalent.Name).IetfLanguageTag) : equivalent;
            Equal(expected.Name, Calls.Specific(language).Name);
            Same(Calls.Specific(language), Calls.Specific(language));
            Equal(true, Calls.Specific(language).IsReadOnly);
        }
    }

    [Test]
    public void UnregisteredCulturesKeepInnerFailuresAndFallbackToPrefixes()
    {
        foreach (var tag in new[] { "a", "x", "i", string.Join('-', Enumerable.Repeat("abcdefgh", 15)) })
        {
            var language = Calls.Get(tag);
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var error = Throws<InvalidOperationException>(() => Calls.Equivalent(language));
                Equal($"There is no registered CultureInfo with the IetfLanguageTag '{tag}'.", error.Message);
                Equal(true, error.InnerException is CultureNotFoundException);
            }
            try { var specific = Calls.Specific(language); Same(specific, Calls.Specific(language)); }
            catch (InvalidOperationException error) { Equal($"Cannot find non-neutral culture related to '{tag}'.", error.Message); }
        }
        var privateLanguage = Calls.Get("x-private");
        var missing = Throws<InvalidOperationException>(() => Calls.Specific(privateLanguage));
        Equal("Cannot find non-neutral culture related to 'x-private'.", missing.Message);
        Equal(null, missing.InnerException);
        Throws<InvalidOperationException>(() => Calls.Specific(privateLanguage));
    }

    [Test]
    public void ConverterCapabilitiesAndCultureInputsMatchCanonicalContract()
    {
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(XmlLanguage), typeof(CultureInfo), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), Calls.CanRead(new UntouchedContext(), type));
            Equal(type == typeof(string) || type == typeof(InstanceDescriptor), Calls.CanWrite(new UntouchedContext(), type));
        }
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR") })
        {
            var language = Calls.Get("EN-us");
            Same(language, Calls.Read(new UntouchedContext(), culture, "EN-us"));
            Equal("en-us", Calls.Write(new UntouchedContext(), culture, language, typeof(string)));
            var descriptor = (InstanceDescriptor)Calls.Write(new UntouchedContext(), culture, language, typeof(InstanceDescriptor))!;
            Equal(typeof(XmlLanguage).GetMethod("GetLanguage", [typeof(string)]), descriptor.MemberInfo);
            Equal("en-us", descriptor.Arguments.Cast<object>().Single());
            Equal(true, descriptor.IsComplete);
            Same(language, descriptor.Invoke());
        }
    }

    [Test]
    public void UnsupportedConversionsAndNullDestinationPreserveCategories()
    {
        foreach (var value in new object?[] { null, 123, new object(), CultureInfo.GetCultureInfo("en-US"), Calls.Get("en") }) Throws<NotSupportedException>(() => Calls.Read(new UntouchedContext(), null, value));
        Throws<ArgumentException>(() => Calls.Read(null, null, "en_US"));
        foreach (var value in new object?[] { null, 123, "en", CultureInfo.InvariantCulture, Calls.Get("en") })
        {
            Equal("destinationType", Throws<ArgumentNullException>(() => Calls.Write(new UntouchedContext(), null, value, null)).ParamName);
            foreach (var destination in new[] { typeof(int), typeof(CultureInfo), typeof(object), typeof(XmlLanguage) }) Throws<NotSupportedException>(() => Calls.Write(new UntouchedContext(), null, value, destination));
        }
        foreach (var value in new object?[] { null, 123, "en", CultureInfo.InvariantCulture })
        {
            Throws<NotSupportedException>(() => Calls.Write(null, null, value, typeof(string)));
            Throws<NotSupportedException>(() => Calls.Write(null, null, value, typeof(InstanceDescriptor)));
        }
    }

    [Test]
    public void CultureErrorFormattingIsLazyAndUsesCurrentCultureProvider()
    {
        var previous = CultureInfo.CurrentCulture;
        var culture = new FormattingCulture();
        try
        {
            CultureInfo.CurrentCulture = culture;
            Equal("de-AT", Calls.Equivalent(Calls.Get("de-at")).Name);
            Equal("de-DE", Calls.Specific(Calls.Get("de")).Name);
            Equal(0, culture.FormatCalls);
            var malformed = Throws<ArgumentException>(() => Calls.Get("en_qq"));
            Equal(true, malformed.Message.StartsWith("'[en_qq]' language tag", StringComparison.Ordinal));
            var equivalent = Throws<InvalidOperationException>(() => Calls.Equivalent(Calls.Get("i")));
            Equal("There is no registered CultureInfo with the IetfLanguageTag '[i]'.", equivalent.Message);
            Equal(true, equivalent.InnerException is CultureNotFoundException);
            var specific = Throws<InvalidOperationException>(() => Calls.Specific(Calls.Get("x-private")));
            Equal("Cannot find non-neutral culture related to '[x-private]'.", specific.Message);
            Throws<InvalidOperationException>(() => Calls.Equivalent(Calls.Get("b")));
            var beforeSpecific = culture.FormatCalls;
            var previouslyFailed = Throws<InvalidOperationException>(() => Calls.Specific(Calls.Get("b")));
            Equal("Cannot find non-neutral culture related to '[b]'.", previouslyFailed.Message);
            Equal(1, culture.FormatCalls - beforeSpecific);
            var specificOnly = Throws<InvalidOperationException>(() => Calls.Specific(Calls.Get("d")));
            Equal("Cannot find non-neutral culture related to '[d]'.", specificOnly.Message);
            Equal(null, specificOnly.InnerException);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public void XmlLangAttributeFlowsThroughTypeDescriptorAndSerialization()
    {
        using var reader = System.Xml.XmlReader.Create(new StringReader("<label xml:lang='FR-ca'>Bonjour</label>"));
        reader.MoveToContent();
        var tag = reader.GetAttribute("lang", "http://www.w3.org/XML/1998/namespace")!;
        var converter = TypeDescriptor.GetConverter(typeof(XmlLanguage));
        var language = (XmlLanguage)converter.ConvertFromInvariantString(tag)!;
        Same(Calls.Get("fr-ca"), language);
        Equal("fr-ca", converter.ConvertToInvariantString(language));
        Equal("fr-CA", Calls.Equivalent(language).Name);
        var descriptor = (InstanceDescriptor)converter.ConvertTo(language, typeof(InstanceDescriptor))!;
        Same(language, descriptor.Invoke());
    }

    [Test]
    public void PublicMetadataUsesTypeConstructorAndObliviousSignatures()
    {
        var attribute = typeof(XmlLanguage).CustomAttributes.Single(x => x.AttributeType == typeof(TypeConverterAttribute));
        Equal(typeof(Type), attribute.Constructor.GetParameters().Single().ParameterType);
        Equal(typeof(XmlLanguageConverter), attribute.ConstructorArguments.Single().Value);
        Equal(false, typeof(XmlLanguage).IsSealed);
        Equal(false, typeof(XmlLanguageConverter).IsSealed);
        Equal(0, typeof(XmlLanguage).GetConstructors().Length);
        Equal(typeof(XmlLanguageConverter), TypeDescriptor.GetConverter(typeof(XmlLanguage)).GetType());
        Equal(NullabilityState.Unknown, new NullabilityInfoContext().Create(typeof(XmlLanguage).GetProperty("IetfLanguageTag")!).ReadState);
        Equal(NullabilityState.Unknown, new NullabilityInfoContext().Create(typeof(XmlLanguage).GetMethod("GetLanguage")!.GetParameters()[0]).ReadState);
    }

    private static void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected}; actual {actual}."); }
    private static void Same(object? expected, object? actual) { if (!ReferenceEquals(expected, actual)) throw new InvalidOperationException("Expected reference identity."); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) when (error.GetType() == typeof(T)) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class FormattingCulture : CultureInfo, ICustomFormatter
    {
        public FormattingCulture() : base("en-US") { }
        public int FormatCalls { get; private set; }
        public override object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : base.GetFormat(formatType);
        public string Format(string? format, object? arg, IFormatProvider? formatProvider) { FormatCalls++; return "[" + arg + "]"; }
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
