using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Text.Json;
using DurationValueParity.Validation;
using RPF.Media;

namespace DurationValueParity.Contracts;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void RuntimeUsesFrozenActorDependenciesAndUnchangedCanonicalCaller()
    {
        var records = Environment.GetEnvironmentVariable("DURATION_VALUE_RECORDS") ?? throw new InvalidOperationException("DURATION_VALUE_RECORDS required.");
        var manifest = ExecutionManifest.Read(Path.Combine(records, "prelaunch-manifest.json"));
        manifest.VerifyOriginalsDuringCollection();
        var assemblies = new[] { typeof(Duration).Assembly, typeof(Genuine.Calls).Assembly, System.Reflection.Assembly.Load("RPF.WindowsBase"), System.Reflection.Assembly.Load("System.Xaml"), System.Reflection.Assembly.Load("RPF.Core") };
        foreach (var assembly in assemblies) manifest.VerifyLoaded(assembly);
        File.WriteAllText(Path.Combine(records, "runtime-inputs.json"), JsonSerializer.Serialize(assemblies.Select(assembly => new { assembly.FullName, assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, originalSha256 = manifest.Find("runner/" + Path.GetFileName(assembly.Location)).Sha256 }), new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public void ArithmeticAndOrderingCoverAllKindsAndFiniteBoundaries()
    {
        var values = new[] { Duration.Automatic, new Duration(TimeSpan.Zero), new Duration(TimeSpan.FromTicks(1)), new Duration(TimeSpan.FromTicks(7)), new Duration(TimeSpan.MaxValue), Duration.Forever };
        for (var i = 0; i < values.Length; i++)
        {
            var left = values[i];
            Require(Duration.Plus(left) == left && +left == left);
            Require(left.Equals((object)left) && !left.Equals(null) && !left.Equals("wrong"));
            Require(left.HasTimeSpan == (i > 0 && i < 5));
            Require(left.GetHashCode() == (left.HasTimeSpan ? left.TimeSpan.GetHashCode() : i == 0 ? 17 : 19));
            for (var j = 0; j < values.Length; j++)
            {
                var right = values[j];
                var equal = i == j;
                var known = i != 0 && j != 0;
                Require(left.Equals(right) == equal && Duration.Equals(left, right) == equal && (left == right) == equal && (left != right) == !equal);
                Require(Duration.Compare(left, right) == i.CompareTo(j));
                Require((left < right) == (known && i < j) && (left > right) == (known && i > j));
                Require((left <= right) == (equal || (known && i < j)) && (left >= right) == (equal || (known && i > j)));
                if (i == 0 || j == 0) CheckSum(Duration.Automatic);
                else if (i == 5 || j == 5) CheckSum(Duration.Forever);
                else if (left.TimeSpan.Ticks > long.MaxValue - right.TimeSpan.Ticks)
                {
                    Exact<OverflowException>(() => _ = left + right);
                    Exact<OverflowException>(() => left.Add(right));
                }
                else CheckSum(new Duration(TimeSpan.FromTicks(left.TimeSpan.Ticks + right.TimeSpan.Ticks)));
                if (i == 0 || j == 0 || j == 5) CheckDifference(Duration.Automatic);
                else if (i == 5) CheckDifference(Duration.Forever);
                else if (i < j)
                {
                    Require(Exact<ArgumentException>(() => _ = left - right).ParamName == "timeSpan");
                    Exact<ArgumentException>(() => left.Subtract(right));
                }
                else CheckDifference(new Duration(TimeSpan.FromTicks(left.TimeSpan.Ticks - right.TimeSpan.Ticks)));
                void CheckSum(Duration expected) => Require(left + right == expected && left.Add(right) == expected);
                void CheckDifference(Duration expected) => Require(left - right == expected && left.Subtract(right) == expected);
            }
        }
        Require(default(Duration) == Duration.Automatic && Duration.Automatic != new Duration(TimeSpan.Zero));
        foreach (var ticks in new[] { -1L, long.MinValue })
        {
            var error = Exact<ArgumentException>(() => _ = new Duration(TimeSpan.FromTicks(ticks)));
            Require(error.ParamName == "timeSpan" && error.Message.StartsWith("Property value must be greater than or equal to zero or indefinite.", StringComparison.Ordinal));
            Exact<ArgumentException>(() => { Duration value = TimeSpan.FromTicks(ticks); _ = value; });
        }
        foreach (var symbolic in new[] { Duration.Automatic, Duration.Forever })
        {
            var error = Exact<InvalidOperationException>(() => _ = symbolic.TimeSpan);
            Require(error.Message == $"Unable to return a TimeSpan property value for a Duration value of '{symbolic}'. Check the HasTimeSpan property before requesting the TimeSpan property value from a Duration.");
        }
        Require(Unsafe.SizeOf<Duration>() >= sizeof(long) + sizeof(byte));
    }

    [Test]
    public void ConverterCapabilitiesBaseFallbackAndErrorsRemainDistinct()
    {
        var converter = new DurationConverter();
        foreach (var type in new Type?[] { null, typeof(string), typeof(InstanceDescriptor), typeof(TimeSpan), typeof(Duration), typeof(int), typeof(object) })
        {
            Require(converter.CanConvertFrom(null, type!) == (type == typeof(string)));
            Require(converter.CanConvertTo(null, type) == (type == typeof(string) || type == typeof(InstanceDescriptor)));
        }
        foreach (var value in new object?[] { null, 1, TimeSpan.Zero, new object() })
        {
            Exact<NotSupportedException>(() => converter.ConvertFrom(null, null, value!));
            Require(Equals(converter.ConvertTo(null, null, value, typeof(string)), value?.ToString() ?? ""));
            Exact<NotSupportedException>(() => converter.ConvertTo(null, null, value, typeof(InstanceDescriptor)));
        }
        foreach (var value in new object?[] { null, Duration.Automatic, Duration.Forever, new Duration(TimeSpan.Zero), "wrong" })
        {
            Require(Exact<ArgumentNullException>(() => converter.ConvertTo(null, null, value, null!)).ParamName == "destinationType");
            Exact<NotSupportedException>(() => converter.ConvertTo(null, null, value, typeof(int)));
        }
        foreach (var text in new[] { "", "automatic", "forever", "bad", "  bad \n" })
        {
            var error = Exact<FormatException>(() => converter.ConvertFromInvariantString(text));
            Require(error.InnerException?.GetType() == typeof(FormatException) && error.Message == $"{text.Trim()} is not a valid value for TimeSpan.");
        }
        Exact<OverflowException>(() => converter.ConvertFromInvariantString("999999999999999999999999999"));
        Exact<OverflowException>(() => converter.ConvertFromInvariantString("1:99:00"));
        Require(Exact<ArgumentException>(() => converter.ConvertFromInvariantString("-00:00:00.0000001")).ParamName == "timeSpan");
        var descriptor = new InstanceDescriptor(typeof(Duration).GetConstructor([typeof(TimeSpan)]), new object[] { TimeSpan.FromTicks(23) });
        Require((Duration)converter.ConvertFrom(null, null, descriptor)! == new Duration(TimeSpan.FromTicks(23)));
    }

    [Test]
    public void TextAndDescriptorsRoundTripAcrossCultures()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var converter = new DurationConverter();
        try
        {
            foreach (var cultureName in new[] { "", "en-US", "fr-FR", "de-DE", "ar-SA" })
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                foreach (var duration in new[] { Duration.Automatic, Duration.Forever, new Duration(TimeSpan.Zero), new Duration(TimeSpan.FromTicks(123456789)), new Duration(TimeSpan.MaxValue) })
                {
                    var expected = duration.HasTimeSpan ? duration.TimeSpan.ToString() : duration == Duration.Automatic ? "Automatic" : "Forever";
                    Require(duration.ToString() == expected);
                    Require((string)converter.ConvertTo(null, culture, duration, typeof(string))! == expected);
                    Require((Duration)converter.ConvertFrom(null, culture, " \t" + expected + "\n")! == duration);
                    var descriptor = (InstanceDescriptor)converter.ConvertTo(null, culture, duration, typeof(InstanceDescriptor))!;
                    Require(descriptor.IsComplete && (Duration)descriptor.Invoke()! == duration);
                    Require(descriptor.MemberInfo is ConstructorInfo == duration.HasTimeSpan);
                    Require(descriptor.Arguments.Count == (duration.HasTimeSpan ? 1 : 0));
                    Require(descriptor.MemberInfo!.Name == (duration.HasTimeSpan ? ".ctor" : expected));
                    if (duration.HasTimeSpan)
                    {
                        var localized = duration.TimeSpan.ToString("G", culture);
                        Require((Duration)converter.ConvertFrom(null, culture, localized)! == duration);
                    }
                }
                Require((Duration)converter.ConvertFrom(null, null, "00:00:01")! == new Duration(TimeSpan.FromSeconds(1)));
            }
        }
        finally { CultureInfo.CurrentCulture = originalCulture; }
    }

    [Test]
    public void DurationFormattingHonorsTimeSpanTypeDescriptorWhileConverterStaysInvariant()
    {
        var converter = new DurationConverter();
        var value = new Duration(TimeSpan.FromTicks(37));
        var provider = new CustomTimeSpanProvider(TypeDescriptor.GetProvider(typeof(TimeSpan)));
        TypeDescriptor.AddProvider(provider, typeof(TimeSpan));
        try
        {
            Require(value.ToString() == "custom-span");
            Require((string)converter.ConvertTo(null, CultureInfo.GetCultureInfo("fr-FR"), value, typeof(string))! == "00:00:00.0000037");
            Require(Duration.Automatic.ToString() == "Automatic" && Duration.Forever.ToString() == "Forever");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(TimeSpan));
            TypeDescriptor.Refresh(typeof(TimeSpan));
        }
        Require(value.ToString() == "00:00:00.0000037");
    }

    [Test]
    public void CanonicalCallerAndExistingAnimationMediaConsumersUseTheSameValues()
    {
        Genuine.Calls.Execute();
        var converter = TypeDescriptor.GetConverter(typeof(Duration));
        Require(converter is DurationConverter);
        foreach (var duration in new[] { Duration.Automatic, Duration.Forever, new Duration(TimeSpan.FromSeconds(2)) })
        {
            var timeline = new DoubleAnimation { Duration = duration };
            Require(timeline.Duration == duration && ((DoubleAnimation)timeline.Clone()).Duration == duration);
            var clock = timeline.CreateClock();
            Require(clock.Timeline.Duration == duration);
            var metadata = new MediaMetadata(duration, 0, 0, true, false, true, true);
            metadata.Validate();
            Require(metadata.Duration == duration && (metadata with { CanSeek = false }).Duration == duration);
        }
        Require(MediaMetadata.Empty.Duration == Duration.Automatic);
        var player = new MediaPlayer();
        Require(player.NaturalDuration == Duration.Automatic);
        player.Close();
    }

    public sealed class CustomTimeSpanConverter : TypeConverter
    {
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => destinationType == typeof(string) ? "custom-span" : base.ConvertTo(context, culture, value, destinationType);
    }

    private sealed class CustomTimeSpanProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new CustomTimeSpanDescriptor(base.GetTypeDescriptor(objectType, instance));
    }

    private sealed class CustomTimeSpanDescriptor(ICustomTypeDescriptor? parent) : CustomTypeDescriptor(parent)
    {
        public override TypeConverter GetConverter() => new CustomTimeSpanConverter();
    }

    private static T Exact<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (Exception error) { if (error.GetType() == typeof(T)) return (T)error; throw new InvalidOperationException($"Expected exact {typeof(T)}, received {error.GetType()}.", error); }
        throw new InvalidOperationException($"Expected {typeof(T)}.");
    }
    private static void Require(bool condition, [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition) throw new InvalidOperationException(expression);
    }
}
