using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Animation;

internal static class Program
{
    static readonly List<object> Results = [];
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Case("loaded-identity", () => new[] { typeof(KeyTime).Assembly, typeof(ValueSerializer).Assembly, typeof(System.Windows.Threading.Dispatcher).Assembly, typeof(Program).Assembly }.Distinct().Select(Identity).ToArray());
        Case("enum", () => Enum.GetValues<KeyTimeType>().Select(v => new { name = v.ToString(), value = (int)v }).ToArray());
        Case("discovery.converter", () => TypeDescriptor.GetConverter(typeof(KeyTime)).GetType().AssemblyQualifiedName);
        Case("discovery.serializer", () => ValueSerializer.GetSerializerFor(typeof(KeyTime))?.GetType().AssemblyQualifiedName);
        foreach (var pair in new (string, Func<object>)[] { ("default", () => (KeyTime)default), ("uniform", () => KeyTime.Uniform), ("paced", () => KeyTime.Paced), ("time.zero", () => KeyTime.FromTimeSpan(TimeSpan.Zero)), ("time.tick", () => KeyTime.FromTimeSpan(TimeSpan.FromTicks(1))), ("time.max", () => KeyTime.FromTimeSpan(TimeSpan.MaxValue)), ("implicit", () => (KeyTime)TimeSpan.FromTicks(7)) })
            Value(pair.Item1,pair.Item2);
        foreach (double percent in new[] { -1d, -double.Epsilon, -0d, 0d, double.Epsilon, 0.125d, 0.5d, 1d, Math.BitIncrement(1d), double.NaN, double.NegativeInfinity, double.PositiveInfinity, double.MaxValue })
            Value("percent." + percent.ToString("R", CultureInfo.InvariantCulture), () => KeyTime.FromPercent(percent));
        foreach (long ticks in new[] { -1L, long.MinValue }) Value("time." + ticks, () => KeyTime.FromTimeSpan(TimeSpan.FromTicks(ticks)));
        Case("equality.matrix", () => { KeyTime[] values = [default, KeyTime.Uniform, KeyTime.Paced, KeyTime.FromTimeSpan(TimeSpan.Zero), KeyTime.FromTimeSpan(TimeSpan.FromTicks(1)), KeyTime.FromPercent(0), KeyTime.FromPercent(-0d), KeyTime.FromPercent(0.5), KeyTime.FromPercent(1)]; return values.SelectMany((x,i) => values.Select((y,j) => new { i,j, typed = x.Equals(y), boxed = x.Equals((object)y), stat = KeyTime.Equals(x,y), eq = x == y, ne = x != y })).ToArray(); });
        Case("equality.foreign", () => new { nullValue = KeyTime.Uniform.Equals(null), foreign = KeyTime.Uniform.Equals("Uniform"), enumValue = KeyTime.Uniform.Equals(KeyTimeType.Uniform) });
        foreach (string culture in new[] { "", "en-US", "fr-FR", "de-DE", "ar-SA" })
        {
            var ci = CultureInfo.GetCultureInfo(culture);
            foreach (string input in new[] { "Uniform", "Paced", "uniform", "paced", " Uniform ", "", " ", "0%", "12.5%", "12,5%", "100%", "-1%", "100.00000000000001%", "NaN%", "Infinity%", "1e2%", "50 %", "50%%", "00:00:01.5", "00:00:01,5", "-00:00:01", "10675199.02:48:05.4775807", "10675199.02:48:05.4775808", "garbage" })
                Case("parse." + culture + "." + input, () => Snapshot((KeyTime)new KeyTimeConverter().ConvertFrom(null,ci,input)!));
            foreach (var pair in new (string,Func<object>)[] { ("uniform", () => KeyTime.Uniform), ("paced", () => KeyTime.Paced), ("percent", () => KeyTime.FromPercent(0.125)), ("timespan", () => KeyTime.FromTimeSpan(TimeSpan.FromTicks(123456789))) })
                Case("format." + culture + "." + pair.Item1, () => { var old = CultureInfo.CurrentCulture; try { CultureInfo.CurrentCulture = ci; var value = pair.Item2(); return new { direct = value.ToString(), converted = new KeyTimeConverter().ConvertTo(null,ci,value,typeof(string)) }; } finally { CultureInfo.CurrentCulture = old; } });
        }
        foreach (Type? type in new Type?[] { null, typeof(string), typeof(InstanceDescriptor), typeof(TimeSpan), typeof(double), typeof(object), typeof(int) })
        {
            Case("canfrom." + type?.FullName, () => new KeyTimeConverter().CanConvertFrom(null,type!));
            Case("canto." + type?.FullName, () => new KeyTimeConverter().CanConvertTo(null,type));
        }
        foreach (object? input in new object?[] { null, 17, 0.5d, TimeSpan.Zero, new object() })
            Case("fromnonstring." + (input?.GetType().FullName ?? "null"), () => new KeyTimeConverter().ConvertFrom(null,CultureInfo.InvariantCulture,input!));
        foreach (Type? destination in new Type?[] { null, typeof(int), typeof(TimeSpan), typeof(object), typeof(string), typeof(InstanceDescriptor) })
        {
            Case("to.invalidvalue." + destination?.FullName, () => new KeyTimeConverter().ConvertTo(null,CultureInfo.InvariantCulture,17,destination!));
            Case("to.nullvalue." + destination?.FullName, () => new KeyTimeConverter().ConvertTo(null,CultureInfo.InvariantCulture,null,destination!));
            Case("to.validvalue." + destination?.FullName, () => new KeyTimeConverter().ConvertTo(null,CultureInfo.InvariantCulture,KeyTime.Uniform,destination!));
        }
        foreach (var pair in new (string,Func<object>)[] { ("default", () => (KeyTime)default), ("uniform", () => KeyTime.Uniform), ("paced", () => KeyTime.Paced), ("percent", () => KeyTime.FromPercent(0.125)), ("time", () => KeyTime.FromTimeSpan(TimeSpan.FromTicks(7))) })
            Case("descriptor." + pair.Item1, () => { var value = pair.Item2(); var descriptor = (InstanceDescriptor)new KeyTimeConverter().ConvertTo(null,CultureInfo.InvariantCulture,value,typeof(InstanceDescriptor))!; return new { member = descriptor.MemberInfo?.ToString(), declaring = descriptor.MemberInfo?.DeclaringType?.AssemblyQualifiedName, descriptor.IsComplete, arguments = descriptor.Arguments.Cast<object?>().Select(Scalar).ToArray(), invoked = Snapshot((KeyTime)descriptor.Invoke()!) }; });
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Canonical-compiled public API only; COMPlus_ReadyToRun=0; each failure retains full recursive raw exception", readyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"), results = Results }, new JsonSerializerOptions { WriteIndented = true }));
    }
    static void Value(string name, Func<object> factory)
    {
        Case(name + ".value", () => Snapshot((KeyTime)factory()));
        Case(name + ".percent", () => Scalar(((KeyTime)factory()).Percent));
        Case(name + ".timespan", () => Scalar(((KeyTime)factory()).TimeSpan));
    }
    static object Snapshot(KeyTime value) => new { type = value.Type.ToString(), typeValue = (int)value.Type, text = value.ToString(), hash = value.GetHashCode() };
    static object? Scalar(object? value) => value switch { double d => new { type = typeof(double).FullName, raw = d.ToString("R",CultureInfo.InvariantCulture), bits = BitConverter.DoubleToInt64Bits(d).ToString("x16") }, TimeSpan t => new { type = typeof(TimeSpan).FullName, ticks = t.Ticks, text = t.ToString() }, KeyTime k => Snapshot(k), null => null, _ => new { type = value.GetType().AssemblyQualifiedName, text = value.ToString() } };
    static object Identity(Assembly assembly) => new { assembly = assembly.FullName, path = assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))), mvid = assembly.ManifestModule.ModuleVersionId };
    static void Case(string name, Func<object?> call) { try { Results.Add(new { name, status = "observed", value = call() }); } catch (Exception e) { Results.Add(new { name, status = "error", error = Error(e) }); } }
    static object Error(Exception e) => new { type = e.GetType().AssemblyQualifiedName, e.Message, e.HResult, paramName = (e as ArgumentException)?.ParamName, actualValue = e is ArgumentOutOfRangeException range ? Scalar(range.ActualValue) : null, raw = e.ToString(), inner = e.InnerException is {} inner ? Error(inner) : null };
}
