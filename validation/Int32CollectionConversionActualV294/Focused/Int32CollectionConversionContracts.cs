using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Converters;

// These are source-guided public API invariants, not genuine runtime goldens.
// Malformed-separator and Unicode-whitespace collection parser behavior is out of scope.
[NotInParallel]
public sealed class Int32CollectionConversionContracts
{
    [Test]
    public void AllTenSourceGuidedCasesAgainstActualPresentationCore()
    {
        string manifest = Environment.GetEnvironmentVariable("INT32CONVERSION_V294_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("INT32CONVERSION_V294_OUTPUT") ?? throw new InvalidOperationException("External receipt required.");
        string hash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest));
        var root = document.RootElement;
        string candidate = typeof(Int32CollectionConversionContracts).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "Int32CollectionCandidateDirectory").Value!;
        Require(candidate == root.GetProperty("actor").GetString(), "Compiled independent candidate directory must equal the parent actor tree.");
        Require(root.GetProperty("runnerManaged").TryGetProperty(typeof(Int32CollectionConversionContracts).Assembly.Location, out _), "Actual test assembly must be bound in the parent runner manifest.");
        var cases = new List<object>();
        bool passed = false; string? failure = null;
        void Audit()
        {
            Require(Guard.Hash(manifest) == hash, "Immutable parent manifest changed.");
            foreach (var source in root.GetProperty("sourceFiles").EnumerateObject())
                Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable source changed: " + source.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                Require(Guard.Hash(binding.GetProperty("source").GetString()!) == binding.GetProperty("sha256").GetString(), "Immutable independent actor changed.");
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                CheckLoaded(binding.GetProperty("runtime").GetString()!, binding.GetProperty("mvid").GetString()!);
            }
            foreach (var assembly in root.GetProperty("runnerManaged").EnumerateObject()) CheckLoaded(assembly.Name, assembly.Value.GetString()!);
            foreach (string name in Guard.Actors)
                Require(AppDomain.CurrentDomain.GetAssemblies().Count(a => a.GetName().Name == name && Path.GetFullPath(a.Location) == Path.Combine(root.GetProperty("runner").GetString()!, name + ".dll")) == 1, "Actual colocated loaded actor required: " + name);
        }
        static void CheckLoaded(string runtime, string mvid)
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
            Require(loaded.Length == 0 || loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == mvid, "Manifest-bound loaded path/MVID mismatch: " + runtime);
        }
        Action[] actions = [ActualActorIdentity, CollectionMetadataEnablesPublicConverterAndSerializerDiscovery,
            CapabilitiesPreserveBaseSupportAndIgnoreContext, ValidInputParsesAsInvariantIntegersWithFreshMutableResults,
            InvalidIntegersPropagateFormatAndOverflowFailures, FormattingRespectsConverterCultureAndSerializerEnglishCulture,
            ConverterUnsupportedPathsRetainFrameworkDelegation, NullDestinationValidationPrecedesApplicationFormatting,
            InstanceDescriptorsReturnTheirDirectValueAndPreserveInvocationErrors, SerializerUnsupportedPathsAvoidApplicationCallbacks];
        try
        {
            foreach (string name in Guard.Actors) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            Audit();
            for (int i = 0; i < actions.Length; i++)
            {
                try { actions[i](); Audit(); cases.Add(new { name = Guard.Cases[i], passed = true, error = (string?)null }); }
                catch (Exception error) { cases.Add(new { name = Guard.Cases[i], passed = false, error = error.ToString() }); throw; }
            }
            passed = true;
        }
        catch (Exception error) { failure = error.ToString(); throw; }
        finally
        {
            try { Audit(); }
            catch (Exception error) { passed = false; failure = error.ToString(); throw; }
            finally
            {
                string stat = File.ReadAllText($"/proc/{Environment.ProcessId}/stat");
                long startTicks = long.Parse(stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)[19], CultureInfo.InvariantCulture);
                Guard.Save(output, new { passed, processId = Environment.ProcessId, processStartTicks = startTicks, manifestSha256 = hash, evidence = "source-guided invariants; genuine behavior unavailable", cases, failure,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }) });
            }
        }
    }

    private void ActualActorIdentity()
    {
        var candidate = typeof(Int32CollectionConversionContracts).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "Int32CollectionCandidateDirectory").Value!;
        Require(Path.IsPathFullyQualified(candidate), "Candidate directory must be absolute.");
        foreach (var assembly in new[] { typeof(Int32CollectionConverter).Assembly, typeof(ValueSerializer).Assembly, typeof(Freezable).Assembly }.Distinct())
        {
            var expected = Path.Combine(candidate, Path.GetFileName(assembly.Location));
            Require(File.Exists(expected), "Missing candidate assembly: " + expected);
            Require(Path.GetFullPath(assembly.Location) == Path.Combine(AppContext.BaseDirectory, Path.GetFileName(expected)), "Actual actor must load from the colocated runner path.");
        }

        Require(typeof(Int32CollectionConverter).Assembly == typeof(Int32CollectionValueSerializer).Assembly, "Both new types must be owned by PresentationCore.");
        Require(typeof(Int32CollectionConverter).Assembly.GetName().Name == "PresentationCore", "Canonical assembly owner required.");
        Require(typeof(Int32CollectionConverter).IsSealed, "The converter is sealed.");
        Require(!typeof(Int32CollectionValueSerializer).IsSealed, "The serializer remains inheritable.");
    }

    private void CollectionMetadataEnablesPublicConverterAndSerializerDiscovery()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Int32Collection));
        var serializer = ValueSerializer.GetSerializerFor(typeof(Int32Collection));
        Require(converter.GetType() == typeof(Int32CollectionConverter), "Collection TypeConverter metadata must discover the actual converter.");
        Require(serializer?.GetType() == typeof(Int32CollectionValueSerializer), "Collection ValueSerializer metadata must discover the actual serializer.");
        var converted = (Int32Collection)converter.ConvertFromInvariantString("1 -2 3")!;
        Require(converted.SequenceEqual(new[] { 1, -2, 3 }), "Discovered converter must perform real parsing.");
        Require(serializer!.ConvertToString(converted, null) == "1 -2 3", "Discovered serializer must format the parsed collection.");
    }

    private void CapabilitiesPreserveBaseSupportAndIgnoreContext()
    {
        var converter = new Int32CollectionConverter();
        var serializer = new Int32CollectionValueSerializer();
        var ordinary = new TypeConverter();
        var context = new ForbiddenContext();
        Type?[] types = [null, typeof(string), typeof(InstanceDescriptor), typeof(Int32Collection), typeof(object), typeof(int), typeof(int[]), typeof(bool)];
        foreach (var type in types)
        {
            Require(converter.CanConvertFrom(context: context, sourceType: type!) == (type == typeof(string) || ordinary.CanConvertFrom(context, type!)), "Unexpected source capability: " + type);
            Require(converter.CanConvertTo(context: context, destinationType: type!) == (type == typeof(string) || ordinary.CanConvertTo(context, type)), "Unexpected destination capability: " + type);
        }

        Require(converter.CanConvertFrom(null, typeof(InstanceDescriptor)), "InstanceDescriptor support must survive base delegation.");
        foreach (var text in new string?[] { null, "", "1 -2", "malformed", "2147483648" })
        {
            Require(serializer.CanConvertFromString(value: text!, context: context), "Serializer capability must not pre-parse input.");
        }

        var collection = new Int32Collection([1, -2]);
        Require(serializer.CanConvertToString(value: collection, context: context), "Collection is serializable.");
        collection.Freeze();
        Require(serializer.CanConvertToString(collection, null), "Frozen collection is serializable.");
        foreach (var value in new object?[] { null, "1 -2", 1, new[] { 1, -2 }, new List<int> { 1 }, new object() })
        {
            Require(!serializer.CanConvertToString(value!, context), "Wrong value type must not be serializable.");
        }

        Require(context.Calls == 0, "Capabilities must not invoke application context callbacks.");
    }

    private void ValidInputParsesAsInvariantIntegersWithFreshMutableResults()
    {
        (string Text, int[] Expected)[] cases =
        [
            ("", []), (" \t\r\n", []), ("0", [0]), ("001 -002 +03", [1, -2, 3]),
            ("1, -2, 3", [1, -2, 3]), ("1\t2\r\n3", [1, 2, 3]),
            ("2147483647 -2147483648", [int.MaxValue, int.MinValue]), ("1 1 -1 -1", [1, 1, -1, -1]),
        ];
        var converter = new Int32CollectionConverter();
        var serializer = new Int32CollectionValueSerializer();
        var context = new ForbiddenContext();
        var custom = CustomCulture();
        using var scope = new CultureScope(custom);
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("ar-SA"), custom })
        {
            foreach (var (text, expected) in cases)
            {
                var converted = (Int32Collection)converter.ConvertFrom(context: context, culture: culture!, value: text);
                var serialized = (Int32Collection)serializer.ConvertFromString(value: text, context: context);
                Require(converted.SequenceEqual(expected) && serialized.SequenceEqual(expected), "Incorrect parsed integers: " + text);
                Require(!ReferenceEquals(converted, serialized) && !converted.IsFrozen && !serialized.IsFrozen, "Conversions must create independent mutable collections.");
                converted.Add(7);
                Require(serialized.SequenceEqual(expected), "Mutating one result must not affect a separate parse.");
            }
        }

        Require(context.Calls == 0, "Successful parsing must not inspect context services.");
    }

    private void InvalidIntegersPropagateFormatAndOverflowFailures()
    {
        var converter = new Int32CollectionConverter();
        var serializer = new Int32CollectionValueSerializer();
        var context = new ForbiddenContext();
        using var scope = new CultureScope(CustomCulture());
        foreach (var text in new[] { "bad", "1.5", "1e2", "0x10", "~1", "!1" })
        {
            Require(Capture(() => converter.ConvertFrom(context, CustomCulture(), text)).GetType() == typeof(FormatException), "Converter must reject invalid invariant integer syntax: " + text);
            Require(Capture(() => serializer.ConvertFromString(text, context)).GetType() == typeof(FormatException), "Serializer must reject invalid invariant integer syntax: " + text);
        }

        foreach (var text in new[] { "2147483648", "-2147483649", "999999999999999999999999999" })
        {
            Require(Capture(() => converter.ConvertFrom(context, null, text)).GetType() == typeof(OverflowException), "Converter must preserve integer overflow.");
            Require(Capture(() => serializer.ConvertFromString(text, context)).GetType() == typeof(OverflowException), "Serializer must preserve integer overflow.");
        }

        Require(context.Calls == 0, "Parse errors must not invoke context callbacks.");
    }

    private void FormattingRespectsConverterCultureAndSerializerEnglishCulture()
    {
        var converter = new Int32CollectionConverter();
        var serializer = new Int32CollectionValueSerializer();
        var context = new ForbiddenContext();
        var collection = new Int32Collection([0, -1, 2, int.MinValue, int.MaxValue]);
        var custom = CustomCulture();
        using var scope = new CultureScope(custom);
        const string english = "0 -1 2 -2147483648 2147483647";
        const string customSigns = "0 ~1 2 ~2147483648 2147483647";
        Require((string)converter.ConvertTo(context: context, culture: custom, value: collection, destinationType: typeof(string)) == customSigns, "Explicit converter culture must control integer signs.");
        Require((string)converter.ConvertTo(context, null, collection, typeof(string)) == customSigns, "Null converter culture must honor the current culture.");
        Require((string)converter.ConvertTo(context, CultureInfo.InvariantCulture, collection, typeof(string)) == english, "Explicit invariant converter culture must override the current culture.");
        Require(serializer.ConvertToString(value: collection, context: context) == english, "Serializer must use English signs independently of current culture.");
        Require((string)converter.ConvertTo(context, custom, new Int32Collection(), typeof(string)) == "", "Empty collection converter output.");
        Require(serializer.ConvertToString(new Int32Collection(), context) == "", "Empty collection serializer output.");
        collection.Freeze();
        Require((string)converter.ConvertTo(context, custom, collection, typeof(string)) == customSigns, "Frozen values must format identically.");
        Require(serializer.ConvertToString(collection, context) == english && collection.IsFrozen, "Serialization must preserve frozen state.");
        Require(collection.SequenceEqual(new[] { 0, -1, 2, int.MinValue, int.MaxValue }), "Formatting must not mutate values.");
        var roundTrip = (Int32Collection)serializer.ConvertFromString(serializer.ConvertToString(collection, context), context);
        Require(roundTrip.SequenceEqual(collection) && !roundTrip.IsFrozen, "Serialization must round trip all integer bounds into a fresh mutable collection.");
        var converterRoundTrip = (Int32Collection)converter.ConvertFrom(context, custom, converter.ConvertTo(context, CultureInfo.InvariantCulture, collection, typeof(string)));
        Require(converterRoundTrip.SequenceEqual(collection), "Invariant converter text must parse even when a custom culture is supplied.");
        Require(context.Calls == 0, "Formatting must not invoke context callbacks.");
    }

    private void ConverterUnsupportedPathsRetainFrameworkDelegation()
    {
        var converter = new Int32CollectionConverter();
        var ordinary = new TypeConverter();
        var context = new ForbiddenContext();
        foreach (var value in new object?[] { null, 7, false, new object(), new[] { 1, 2 } })
        {
            var actual = Capture(() => converter.ConvertFrom(context, CultureInfo.InvariantCulture, value!));
            var baseline = Capture(() => ordinary.ConvertFrom(context, CultureInfo.InvariantCulture, value!));
            SameFailureShape(baseline, actual);
        }

        var collection = new Int32Collection([1, -2]);
        foreach (var value in new object?[] { null, 7, "already text", new object(), collection })
        {
            foreach (var destination in new Type?[] { null, typeof(int), typeof(object), typeof(InstanceDescriptor), typeof(Int32Collection) })
            {
                var actual = Capture(() => converter.ConvertTo(context, CultureInfo.InvariantCulture, value, destination!));
                var baseline = Capture(() => ordinary.ConvertTo(context, CultureInfo.InvariantCulture, value, destination!));
                SameFailureShape(baseline, actual);
            }
        }

        foreach (var value in new object?[] { null, 7, false, "already text" })
        {
            Require(Equals(converter.ConvertTo(context, CultureInfo.InvariantCulture, value, typeof(string)), ordinary.ConvertTo(context, CultureInfo.InvariantCulture, value, typeof(string))), "Wrong-source string destinations must retain TypeConverter formatting.");
        }

        Require(context.Calls == 0, "Framework fallback must not inspect these context services.");
    }

    private void NullDestinationValidationPrecedesApplicationFormatting()
    {
        var converter = new Int32CollectionConverter();
        var context = new ForbiddenContext();
        var trap = new FormattingTrap();
        foreach (var value in new object?[] { null, trap, new Int32Collection([1, -2]) })
        {
            var error = Capture(() => converter.ConvertTo(context: context, culture: null, value: value, destinationType: null!));
            Require(error is ArgumentNullException { ParamName: "destinationType" }, "Null destination must retain the canonical argument name for every source value.");
        }

        Require(trap.Calls == 0 && context.Calls == 0, "Null destination validation must precede value formatting and context callbacks.");
    }

    private void InstanceDescriptorsReturnTheirDirectValueAndPreserveInvocationErrors()
    {
        var converter = new Int32CollectionConverter();
        var ordinary = new TypeConverter();
        var context = new ForbiddenContext();
        foreach (var complete in new[] { false, true })
        {
            foreach (var method in new[] { nameof(DescriptorText), nameof(DescriptorInteger), nameof(DescriptorNull) })
            {
                var descriptor = new InstanceDescriptor(typeof(Int32CollectionConversionContracts).GetMethod(method)!, Array.Empty<object>(), complete);
                Require(Equals(converter.ConvertFrom(context, CustomCulture(), descriptor), ordinary.ConvertFrom(context, CustomCulture(), descriptor)), "Inherited descriptor conversion must return the direct factory value: " + method);
            }

            var throwing = new InstanceDescriptor(typeof(Int32CollectionConversionContracts).GetMethod(nameof(DescriptorThrows))!, Array.Empty<object>(), complete);
            var error = Capture(() => converter.ConvertFrom(context, null, throwing));
            Require(error is TargetInvocationException { InnerException: InvalidOperationException { Message: "descriptor-failure" } }, "Factory invocation failure must propagate through InstanceDescriptor.");
        }

        Require(context.Calls == 0, "Descriptor delegation must not invoke context callbacks.");
    }

    private void SerializerUnsupportedPathsAvoidApplicationCallbacks()
    {
        var serializer = new Int32CollectionValueSerializer();
        var context = new ForbiddenContext();
        var trap = new FormattingTrap();
        var from = Capture(() => serializer.ConvertFromString(value: null!, context: context));
        Require(from.GetType() == typeof(NotSupportedException), "Null serializer source must reach the unsupported base path.");
        foreach (var value in new object?[] { null, new object(), 7, "1 -2", new[] { 1, -2 }, trap })
        {
            Require(!serializer.CanConvertToString(value!, context), "Unsupported values must fail the capability check.");
            var error = Capture(() => serializer.ConvertToString(value: value!, context: context));
            Require(error.GetType() == typeof(NotSupportedException), "Unsupported serializer values must preserve the base exception type.");
        }

        Require(trap.Calls == 0 && context.Calls == 0, "Unsupported serializer diagnostics must not execute user callbacks.");
    }

    public static string DescriptorText() => "1, 2";
    public static int DescriptorInteger() => 42;
    public static object? DescriptorNull() => null;
    public static object DescriptorThrows() => throw new InvalidOperationException("descriptor-failure");

    private static CultureInfo CustomCulture()
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        culture.NumberFormat.NegativeSign = "~";
        culture.NumberFormat.PositiveSign = "!";
        return culture;
    }

    private static void SameFailureShape(Exception expected, Exception actual)
    {
        Require(actual.GetType() == expected.GetType() && actual.HResult == expected.HResult, "Framework failure type/HResult changed.");
        if (expected is ArgumentException expectedArgument)
        {
            Require(actual is ArgumentException actualArgument && actualArgument.ParamName == expectedArgument.ParamName, "Framework argument name changed.");
        }
    }

    private static Exception Capture(Action action)
    {
        try { action(); }
        catch (Exception error) { return error; }
        throw new InvalidOperationException("Expected a conversion failure.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
        private readonly CultureInfo _uiCulture = CultureInfo.CurrentUICulture;

        internal CultureScope(CultureInfo culture)
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _uiCulture;
        }
    }

    private sealed class FormattingTrap
    {
        internal int Calls { get; private set; }

        public override string ToString()
        {
            Calls++;
            throw new InvalidOperationException("unexpected value formatting");
        }
    }

    private sealed class ForbiddenContext : IValueSerializerContext
    {
        internal int Calls { get; private set; }
        public IContainer? Container => Fail<IContainer?>();
        public object? Instance => Fail<object?>();
        public PropertyDescriptor? PropertyDescriptor => Fail<PropertyDescriptor?>();
        public object? GetService(Type serviceType) => Fail<object?>();
        public bool OnComponentChanging() => Fail<bool>();
        public void OnComponentChanged() => Fail<object?>();
        public ValueSerializer GetValueSerializerFor(Type type) => Fail<ValueSerializer>();
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => Fail<ValueSerializer>();

        private T Fail<T>()
        {
            Calls++;
            throw new InvalidOperationException("unexpected context callback");
        }
    }
}
