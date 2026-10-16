using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows;
using FontStyleConverterValidation;

public sealed class Contracts
{
    [Before(Test)]
    public void VerifyFrozenExecutionInputs()
    {
        var manifestPath = Environment.GetEnvironmentVariable("FONT_STYLE_PRELAUNCH_MANIFEST")
            ?? throw new InvalidOperationException("FONT_STYLE_PRELAUNCH_MANIFEST must identify a C# prelaunch manifest written before the collector starts.");
        var manifest = ExecutionManifest.Read(manifestPath);
        if (manifest.CreatedUtc >= System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime())
            throw new InvalidOperationException("Execution manifest was not written before this test process started.");
        manifest.VerifyOriginalsDuringCollection();
        manifest.VerifyLoaded("loaded-dll", typeof(FontStyleConverter).Assembly);
        manifest.VerifyLoaded("loaded-caller", typeof(Calls).Assembly);
        if (typeof(FontStyleConverter).Assembly.ManifestModule.ModuleVersionId != manifest.Find("actor-dll").Mvid)
            throw new InvalidOperationException("Loaded PresentationCore MVID differs from the frozen actor.");
    }

    [Test]
    public void CapabilityMatrixUsesCanonicalCaller()
    {
        var context = new UntouchedContext();
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(FontStyle), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), Calls.CanRead(context, type));
            Equal(type == typeof(string) || type == typeof(InstanceDescriptor), Calls.CanWrite(context, type));
        }
    }

    [Test]
    public void KnownNamesAreCaseInsensitiveAcrossCultures()
    {
        var context = new UntouchedContext();
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR") })
        {
            foreach (var (text, expected) in new[] { ("Normal", Calls.Normal()), ("normal", Calls.Normal()), ("NORMAL", Calls.Normal()), ("Italic", Calls.Italic()), ("italic", Calls.Italic()), ("ITALIC", Calls.Italic()), ("Oblique", Calls.Oblique()), ("oblique", Calls.Oblique()), ("OBLIQUE", Calls.Oblique()) })
            {
                Equal(expected, Calls.Read(context, culture, text));
            }
        }
    }

    [Test]
    public void UnsupportedSourcesRaiseNotSupported()
    {
        Throws<NotSupportedException>(() => Calls.Read(new UntouchedContext(), null, null));
        foreach (var value in new object[] { 1, true, new object(), Calls.Normal(), new InstanceDescriptor(typeof(FontStyles).GetProperty("Normal"), null) })
        {
            var error = Throws<ArgumentException>(() => Calls.Read(new UntouchedContext(), null, value));
            Equal("value", error.ParamName);
            Equal("The object passed to 'ConvertFrom' is not a valid type. (Parameter 'value')", error.Message);
        }
        foreach (var text in new[] { "", " ", " Normal ", "Italic\n", "1", "2", "Bold", "Regular", "Italıc", "İtalic", "Normal\0" })
        {
            Equal("Token is not valid.", Throws<FormatException>(() => Calls.Read(new UntouchedContext(), null, text)).Message);
        }
    }

    [Test]
    public void CanonicalStylesRoundTripThroughTextAndPreserveConstructorDescriptorShape()
    {
        foreach (var (name, value) in new[] { ("Normal", Calls.Normal()), ("Italic", Calls.Italic()), ("Oblique", Calls.Oblique()) })
        {
            foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("tr-TR") })
            {
                Equal(name, Calls.Write(new UntouchedContext(), culture, value, typeof(string)));
                var descriptor = (InstanceDescriptor)Calls.Write(new UntouchedContext(), culture, value, typeof(InstanceDescriptor))!;
                // The canonical FontStyle int constructor is nonpublic. The public lookup
                // used upstream therefore yields a descriptor with a null member.
                Equal(null, descriptor.MemberInfo);
                Equal(true, descriptor.IsComplete);
                Equal(1, descriptor.Arguments.Count);
                Equal(name == "Italic" ? 2 : name == "Oblique" ? 1 : 0, descriptor.Arguments.Cast<object>().Single());
                Equal(null, descriptor.Invoke());
            }
            Equal(value, Calls.Read(null, null, Calls.Text(value)));
            Equal(null, Calls.Descriptor(value)!.Invoke());
        }
    }

    [Test]
    public void UnsupportedDestinationsAndWrongValuesRaiseNotSupported()
    {
        foreach (var destination in new[] { typeof(int), typeof(object), typeof(FontStyle) })
        {
            Throws<NotSupportedException>(() => Calls.Write(new UntouchedContext(), null, Calls.Italic(), destination));
        }
        foreach (var value in new object?[] { null, 1, "Italic", new object() })
        {
            foreach (var destination in new[] { typeof(InstanceDescriptor), typeof(object) })
            {
                Throws<NotSupportedException>(() => Calls.Write(new UntouchedContext(), null, value, destination));
            }

            Equal(value?.ToString() ?? string.Empty, Calls.Write(new UntouchedContext(), null, value, typeof(string)));
        }
    }

    [Test]
    public void NullDestinationIsValidatedBeforeValue()
    {
        foreach (var value in new object?[] { null, "Italic", Calls.Italic() })
        {
            Equal("destinationType", Throws<ArgumentNullException>(() => Calls.Write(null, null, value, null)).ParamName);
        }
    }

    [Test]
    public void TypeDescriptorFindsTheConverterAndConvertsPublicValues()
    {
        var converter = Calls.Discover();
        Equal(typeof(FontStyleConverter), converter.GetType());
        Equal(Calls.Italic(), converter.ConvertFromInvariantString("italic"));
        Equal("Oblique", converter.ConvertToInvariantString(Calls.Oblique()));
        Equal(typeof(FontStyleConverter), Calls.Create().GetType());
        Equal(true, typeof(FontStyleConverter).IsSealed);
        var attribute = typeof(FontStyle).GetCustomAttribute<TypeConverterAttribute>()!;
        Equal("System.Windows.FontStyleConverter", attribute.ConverterTypeName);
    }

    [Test]
    public void NullableObliviousDeclarationPreservesCanonicalParameterNames()
    {
        var expected = new Dictionary<string, string[]> { ["CanConvertFrom"] = ["td", "t"], ["CanConvertTo"] = ["context", "destinationType"], ["ConvertFrom"] = ["td", "ci", "value"], ["ConvertTo"] = ["context", "culture", "value", "destinationType"] };
        var nullability = new NullabilityInfoContext();
        foreach (var (name, parameterNames) in expected)
        {
            var method = typeof(FontStyleConverter).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single(m => m.Name == name);
            Equal(string.Join(",", parameterNames), string.Join(",", method.GetParameters().Select(p => p.Name)));
            foreach (var parameter in method.GetParameters()) Equal(NullabilityState.Unknown, nullability.Create(parameter).ReadState);
        }
    }

    private static void Equal(object? expected, object? actual)
    {
        if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}.");
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T error) { return error; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    private sealed class UntouchedContext : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
        public object? Instance => throw new InvalidOperationException("Unexpected context access");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
        public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
        public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
    }
}
