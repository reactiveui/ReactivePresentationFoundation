using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Media.Animation;
using RepeatBehaviorValueParityValidation;

public sealed class Tests
{
    [Test]
    public void ExecutionUsesFrozenActorAndUnchangedCanonicalCaller()
    {
        var actor = Environment.GetEnvironmentVariable("REPEAT_BEHAVIOR_ACTOR_ROOT") ?? throw new InvalidOperationException("REPEAT_BEHAVIOR_ACTOR_ROOT is required.");
        var records = Environment.GetEnvironmentVariable("REPEAT_BEHAVIOR_RECORDS") ?? throw new InvalidOperationException("REPEAT_BEHAVIOR_RECORDS is required.");
        var manifest = ExecutionManifest.Read(Path.Combine(records, "prelaunch-manifest.json"));
        manifest.VerifyOriginalsDuringCollection();
        manifest.VerifyLoaded("loaded-dll", typeof(RepeatBehavior).Assembly);
        manifest.VerifyLoaded("loaded-caller", typeof(Calls).Assembly);
        var callerHash = File.ReadAllLines(Path.Combine(records, "frozen-caller.sha256"))[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        Require(callerHash == manifest.Find("canonical-caller").Sha256, "canonical caller unchanged");
        File.WriteAllText(Path.Combine(records, "execution-inputs.json"), JsonSerializer.Serialize(new
        {
            actor,
            loadedProduct = typeof(RepeatBehavior).Assembly.Location,
            productMvid = typeof(RepeatBehavior).Assembly.ManifestModule.ModuleVersionId,
            callerMvid = typeof(Calls).Assembly.ManifestModule.ModuleVersionId,
            callerHash,
            runtimeOracleClaim = false,
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public void StatesEqualityAndCanonicalHashesAgreeAcrossTheFullValueMatrix()
    {
        RepeatBehavior[] values = [Calls.Default(), Calls.Count(0), Calls.Count(-0.0), Calls.Count(0.5), Calls.Count(2.5), Calls.Count(double.MaxValue), Calls.Duration(TimeSpan.Zero), Calls.Duration(TimeSpan.FromTicks(1)), Calls.Duration(TimeSpan.MaxValue), Calls.Forever(), Calls.Forever()];
        for (var left = 0; left < values.Length; left++)
        {
            var value = values[left];
            var count = left < 6;
            var duration = left is >= 6 and <= 8;
            Require(Calls.HasCount(value) == count, "count state");
            Require(Calls.HasDuration(value) == duration, "duration state");
            var hash = count ? Calls.ReadCount(value).GetHashCode() : duration ? Calls.ReadDuration(value).GetHashCode() : int.MaxValue - 42;
            Require(Calls.Hash(value) == hash, "canonical deterministic hash");
            for (var right = 0; right < values.Length; right++)
            {
                var expected = left < 3 && right < 3 || left == right || left >= 9 && right >= 9;
                Require(Calls.Equal(value, values[right]) == expected, "operator equality");
                Require(Calls.Unequal(value, values[right]) != expected, "operator inequality");
                Require(Calls.StaticEqual(value, values[right]) == expected, "static equality");
                Require(Calls.TypedEqual(value, values[right]) == expected, "typed equality");
                Require(Calls.BoxedEqual(value, values[right]) == expected, "boxed equality");
            }
            Require(!Calls.BoxedEqual(value, null) && !Calls.BoxedEqual(value, "Forever") && !Calls.BoxedEqual(value, hash), "other boxed types differ");
            if (!count) Require(Throws<InvalidOperationException>(() => Calls.ReadCount(value)).Message == $"'{value}' RepeatBehavior does not represent an iteration count and does not have an IterationCount value.", "count accessor resource");
            if (!duration) Require(Throws<InvalidOperationException>(() => Calls.ReadDuration(value)).Message == $"'{value}' RepeatBehavior does not represent a repeat duration and does not have a RepeatDuration value.", "duration accessor resource");
        }
    }

    [Test]
    public void InvalidConstructorValuesHaveCanonicalParameterActualValueAndResourceText()
    {
        foreach (var value in new[] { -1.0, double.MinValue, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            var error = Throws<ArgumentOutOfRangeException>(() => Calls.Count(value));
            var expected = new ArgumentOutOfRangeException("count", $"'{value}' is not a valid IterationCount value for a RepeatBehavior structure. An IterationCount value must represent a number that is greater than or equal to zero but not infinite.");
            Require(error.ParamName == "count" && error.ActualValue is null && error.Message == expected.Message, "invalid count details");
        }
        foreach (var value in new[] { TimeSpan.MinValue, TimeSpan.FromTicks(-1) })
        {
            var error = Throws<ArgumentOutOfRangeException>(() => Calls.Duration(value));
            var expected = new ArgumentOutOfRangeException("duration", $"'{value}' is not a valid RepeatDuration value for a RepeatBehavior structure. A RepeatDuration value must be a TimeSpan value greater than or equal to zero ticks.");
            Require(error.ParamName == "duration" && error.ActualValue is null && error.Message == expected.Message, "invalid duration details");
        }
    }

    [Test]
    public void ResourceFormattingHonorsCustomCurrentCultureFormatterCallbacks()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CustomCulture();
            var count = Throws<ArgumentOutOfRangeException>(() => Calls.Count(-1));
            Require(count.Message.StartsWith("'resource-value' is not a valid IterationCount", StringComparison.Ordinal), "count resource custom formatter");
            var duration = Throws<ArgumentOutOfRangeException>(() => Calls.Duration(TimeSpan.FromTicks(-1)));
            Require(duration.Message.StartsWith("'resource-value' is not a valid RepeatDuration", StringComparison.Ordinal), "duration resource custom formatter");
            Require(Throws<InvalidOperationException>(() => Calls.ReadCount(Calls.Forever())).Message.StartsWith("'resource-value' RepeatBehavior", StringComparison.Ordinal), "count accessor custom formatter");
            Require(Throws<InvalidOperationException>(() => Calls.ReadDuration(Calls.Count(2))).Message.StartsWith("'resource-value' RepeatBehavior", StringComparison.Ordinal), "duration accessor custom formatter");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Test]
    public void FormattingUsesCompositeCountFormattingAndIgnoresDurationFormats()
    {
        var value = Calls.Count(2.5);
        Require(Calls.Text(value) == 2.5.ToString(CultureInfo.CurrentCulture) + "x", "current culture");
        Require(Calls.ProviderText(value, CultureInfo.InvariantCulture) == "2.5x", "provider overload");
        Require(Calls.Formatted(value, "F2", CultureInfo.GetCultureInfo("fr-FR")) == "2,50x", "numeric format culture");
        Require(Calls.Formatted(value, "F3", new CustomProvider()) == "custom:F3:2.5x", "composite custom formatter");
        Throws<FormatException>(() => Calls.Formatted(value, "{", CultureInfo.InvariantCulture));
        foreach (var duration in new[] { TimeSpan.Zero, TimeSpan.FromTicks(1), new TimeSpan(2, 3, 4, 5, 6), TimeSpan.MaxValue })
        {
            Require(Calls.Text(Calls.Duration(duration)) == duration.ToString(), "duration text");
            Require(Calls.ProviderText(Calls.Duration(duration), new ThrowingProvider()) == duration.ToString(), "duration provider ignored");
            Require(Calls.Formatted(Calls.Duration(duration), "invalid {format}", new ThrowingProvider()) == duration.ToString(), "duration format ignored");
        }
        Require(Calls.Text(Calls.Forever()) == "Forever", "forever text");
        Require(Calls.ProviderText(Calls.Forever(), new ThrowingProvider()) == "Forever", "forever provider ignored");
        Require(Calls.Formatted(Calls.Forever(), "invalid {format}", new ThrowingProvider()) == "Forever", "forever format ignored");
    }

    [Test]
    public void ConverterDiscoveryCapabilitiesAndObliviousPublicContractMatchCanonical()
    {
        Require(Calls.DiscoveredConverter().GetType() == typeof(RepeatBehaviorConverter), "TypeDescriptor converter discovery");
        var attribute = typeof(RepeatBehavior).CustomAttributes.Single(a => a.AttributeType == typeof(TypeConverterAttribute));
        Require(attribute.Constructor.GetParameters().Single().ParameterType == typeof(Type), "TypeConverter constructor uses Type");
        Require((Type)attribute.ConstructorArguments.Single().Value! == typeof(RepeatBehaviorConverter), "converter attribute value");
        Require(typeof(RepeatBehavior).IsLayoutSequential && Calls.ManagedSize() == 24 && Calls.NativeSize() == 24, "runtime storage guided by public source; reference size one is a stub");
        Require(typeof(RepeatBehavior).GetInterfaces().SequenceEqual([typeof(IFormattable)]), "sole canonical interface");
        Require(typeof(RepeatBehavior).IsDefined(typeof(IsReadOnlyAttribute), false), "readonly struct");
        Require(typeof(RepeatBehaviorConverter).IsSealed, "sealed converter");
        var converter = Calls.Converter();
        foreach (var type in new Type?[] { null, typeof(string), typeof(double), typeof(TimeSpan), typeof(RepeatBehavior), typeof(object), typeof(InstanceDescriptor) })
        {
            Require(converter.CanConvertFrom(null, type!) == (type == typeof(string)), "from capability");
            Require(converter.CanConvertTo(null, type) == (type == typeof(string) || type == typeof(InstanceDescriptor)), "to capability");
        }
    }

    [Test]
    public void ConverterParsesExactTokensRepeatedSuffixAndCultureAndDelegatesErrors()
    {
        foreach (var text in new[] { "Forever", " Forever ", "\tForever\r\n" }) Require(Calls.Equal((RepeatBehavior)Calls.ConvertFrom(text)!, Calls.Forever()), "forever parsing");
        foreach (var text in new[] { "0x", "-0x", "0xx", " 2.5x ", "2.5xxx", " 2.5 x" })
        {
            var expected = text.Contains("2.5", StringComparison.Ordinal) ? 2.5 : 0;
            Require(Calls.ReadCount((RepeatBehavior)Calls.ConvertFrom(text, CultureInfo.InvariantCulture)!) == expected, "count parsing");
        }
        Require(Calls.ReadCount((RepeatBehavior)Calls.ConvertFrom("2,5x", CultureInfo.GetCultureInfo("fr-FR"))!) == 2.5, "culture numeric parsing");
        foreach (var text in new[] { "00:00:00", " 00:00:01.0000001 ", "2.03:04:05.006", "1" })
            Require(Calls.ReadDuration((RepeatBehavior)Calls.ConvertFrom(text, CultureInfo.InvariantCulture)!) == (TimeSpan)TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFrom(null, CultureInfo.InvariantCulture, text.Trim())!, "duration parsing");
        foreach (var text in new[] { "", " ", "forever", "FOREVER", "2X", "no", "2.5" })
        {
            var expected = Throws<FormatException>(() => TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFrom(null, CultureInfo.InvariantCulture, text.Trim()));
            Require(Throws<FormatException>(() => Calls.ConvertFrom(text, CultureInfo.InvariantCulture)).Message == expected.Message, "delegated duration parse exception");
        }
        foreach (var text in new[] { "x", "xx", "invalidx" })
        {
            var expected = Throws<ArgumentException>(() => TypeDescriptor.GetConverter(typeof(double)).ConvertFrom(null, CultureInfo.InvariantCulture, text.TrimEnd('x')));
            var actual = Throws<ArgumentException>(() => Calls.ConvertFrom(text, CultureInfo.InvariantCulture));
            Require(actual.Message == expected.Message && actual.InnerException?.GetType() == expected.InnerException?.GetType(), "delegated count parse exception");
        }
        var nullException = Throws<NotSupportedException>(() => TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFrom(null, CultureInfo.InvariantCulture, null!));
        foreach (var value in new object?[] { null, 3, TimeSpan.Zero, Calls.Forever(), new object() })
            Require(Throws<NotSupportedException>(() => Calls.ConvertFrom(value, CultureInfo.InvariantCulture)).Message == nullException.Message, "nonstring input delegates null to TimeSpanConverter");
        Throws<ArgumentOutOfRangeException>(() => Calls.ConvertFrom("-1x", CultureInfo.InvariantCulture));
        Throws<ArgumentOutOfRangeException>(() => Calls.ConvertFrom("-00:00:00.0000001", CultureInfo.InvariantCulture));
        Throws<ArgumentOutOfRangeException>(() => Calls.ConvertFrom("NaNx", CultureInfo.InvariantCulture));
    }

    [Test]
    public void ConverterFormatsRoundTripsDescriptorsAndDelegatesUnsupportedTargets()
    {
        foreach (var value in new[] { Calls.Default(), Calls.Count(2.5), Calls.Duration(TimeSpan.Zero), Calls.Duration(TimeSpan.FromTicks(123456789)), Calls.Forever() })
        {
            Require((string)Calls.ConvertTo(value, typeof(string), CultureInfo.GetCultureInfo("fr-FR"))! == Calls.ProviderText(value, CultureInfo.GetCultureInfo("fr-FR")), "converter formatting");
            var descriptor = (InstanceDescriptor)Calls.ConvertTo(value, typeof(InstanceDescriptor))!;
            Require(descriptor.IsComplete && Calls.BoxedEqual(value, descriptor.Invoke()) && Calls.BoxedEqual(value, Calls.InvokeDescriptor(value)), "instance descriptor round trip");
            Require(descriptor.MemberInfo!.Name == (value == Calls.Forever() ? "Forever" : ".ctor"), "correct descriptor member");
            Throws<NotSupportedException>(() => Calls.ConvertTo(value, typeof(int)));
            Throws<ArgumentNullException>(() => Calls.ConvertTo(value, null));
        }
        Require((string)Calls.ConvertTo(null, typeof(string))! == string.Empty, "base null string");
        Require((string)Calls.ConvertTo(42, typeof(string), CultureInfo.InvariantCulture)! == "42", "base other value string");
        Throws<NotSupportedException>(() => Calls.ConvertTo("bad", typeof(InstanceDescriptor)));
        Throws<NotSupportedException>(() => Calls.ConvertTo(null, typeof(InstanceDescriptor)));
        Throws<ArgumentNullException>(() => Calls.ConvertTo(null, null));
    }

    [Test]
    public void DefensiveInvalidStorageMatchesRetainedSourceBranches()
    {
        // These cannot be constructed through the public API. They exercise defensive source
        // branches only and make no claim about genuine WPF runtime observations.
        var invalid = Raw(7, TimeSpan.FromTicks(8), 99);
        Require(!Calls.HasCount(invalid) && !Calls.HasDuration(invalid), "invalid storage flags");
        Require(!Calls.TypedEqual(invalid, invalid), "source default equality branch");
        Require(!Calls.TypedEqual(invalid, Calls.Count(7)), "invalid differing mode");
        Require(Calls.Text(invalid) is null, "source default formatting branch");
        _ = Calls.Hash(invalid);
        Throws<NotSupportedException>(() => Calls.ConvertTo(invalid, typeof(InstanceDescriptor)));
        Require(Calls.ConvertTo(invalid, typeof(string)) is null, "invalid converter string");
        Require(Calls.TypedEqual(Raw(7, TimeSpan.FromTicks(8), 2), Calls.Forever()), "forever equality ignores inactive storage");
        Require(Calls.TypedEqual(Raw(7, TimeSpan.FromTicks(8), 0), Calls.Count(7)), "count equality ignores inactive duration");
        Require(Calls.TypedEqual(Raw(7, TimeSpan.FromTicks(8), 1), Calls.Duration(TimeSpan.FromTicks(8))), "duration equality ignores inactive count");
    }

    private static RepeatBehavior Raw(double count, TimeSpan duration, int kind) => Unsafe.BitCast<RawStorage, RepeatBehavior>(new RawStorage { Count = count, Duration = duration, Kind = kind });
    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T exception) { return exception; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    [StructLayout(LayoutKind.Sequential)]
    private struct RawStorage { public double Count; public TimeSpan Duration; public int Kind; }
    private sealed class ThrowingProvider : IFormatProvider
    {
        public object GetFormat(Type? formatType) => throw new InvalidOperationException("Provider must not be consulted.");
    }
    private sealed class CustomProvider : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;
        public string Format(string? format, object? arg, IFormatProvider? provider) => "custom:" + format + ":" + Convert.ToDouble(arg, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
    }
    private sealed class CustomCulture : CultureInfo, ICustomFormatter
    {
        public CustomCulture() : base("en-US") { }
        public override object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : base.GetFormat(formatType);
        public string Format(string? format, object? arg, IFormatProvider? provider) => "resource-value";
    }
}
