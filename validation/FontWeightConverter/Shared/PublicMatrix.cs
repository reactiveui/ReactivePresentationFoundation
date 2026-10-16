using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

public static class FontWeightPublicMatrix
{
    public static string Run(string actorPath)
    {
        var actor = Path.GetFullPath(actorPath);
        var context = new ActorContext(Path.GetDirectoryName(actor)!);
        var assembly = context.LoadFromAssemblyPath(actor);
        var expectedPath = Environment.GetEnvironmentVariable("FONT_WEIGHT_EXPECTED_ACTOR_PATH");
        if (expectedPath is not null)
        {
            var expectedMvid = Guid.Parse(Environment.GetEnvironmentVariable("FONT_WEIGHT_EXPECTED_MVID")!);
            var originalHash = Environment.GetEnvironmentVariable("FONT_WEIGHT_ORIGINAL_SHA256");
            var runtimeHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor)));
            using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("FONT_WEIGHT_EXECUTION_RECEIPT")!));
            var coverage = Environment.GetEnvironmentVariable("FONT_WEIGHT_COVERAGE") == "1";
            if (assembly.Location != expectedPath || assembly.ManifestModule.ModuleVersionId != expectedMvid || receipt.RootElement.GetProperty("files").GetProperty(actor).GetString() != originalHash || receipt.RootElement.GetProperty("coverage").GetBoolean() != coverage || (!coverage && runtimeHash != originalHash)) throw new InvalidOperationException("Loaded actor differs from independent prelaunch receipt.");
        }
        using var reflectionScope = context.EnterContextualReflection();
        var converterType = assembly.GetType("System.Windows.FontWeightConverter", true)!;
        var weightType = assembly.GetType("System.Windows.FontWeight", true)!;
        var converter = (TypeConverter)Activator.CreateInstance(converterType)!;
        var fromWeight = weightType.GetMethod("FromOpenTypeWeight")!;
        object Weight(int value) => fromWeight.Invoke(null, [value])!;
        var rows = new List<object>();
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = Normalize(action()), error = (object?)null }); }
            catch (Exception e) { while (e is TargetInvocationException && e.InnerException is not null) e = e.InnerException; rows.Add(new { id, result = (object?)null, error = (object)new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, message = e.Message } }); }
        }
        object? Normalize(object? value)
        {
            if (value is null || value is bool || value is string || value is int) return value;
            if (value.GetType() == weightType) return new { type = weightType.FullName, weight = weightType.GetMethod("ToOpenTypeWeight")!.Invoke(value, null) };
            if (value is InstanceDescriptor descriptor) return new { type = "InstanceDescriptor", member = descriptor.MemberInfo?.ToString(), declaringType = descriptor.MemberInfo?.DeclaringType?.FullName, complete = descriptor.IsComplete, arguments = descriptor.Arguments.Cast<object?>().Select(Normalize).ToArray(), invoked = Normalize(descriptor.Invoke()) };
            return new { type = value.GetType().FullName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
        }
        var unused = new UnusedContext();
        Type?[] types = [null, typeof(string), typeof(int), typeof(uint), typeof(short), typeof(byte), typeof(long), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(object), typeof(DateTime), typeof(InstanceDescriptor), weightType];
        foreach (var type in types)
        {
            Add("can-from/" + type?.FullName, () => converter.CanConvertFrom(unused, type!));
            Add("can-to/" + type?.FullName, () => converter.CanConvertTo(unused, type));
        }
        Add("discovery", () => TypeDescriptor.GetConverter(weightType).GetType().FullName);
        var descriptor = new InstanceDescriptor(fromWeight, new object[] { 350 });
        var values = new (string, object?)[] { ("null", null), ("object", new object()), ("int", 400), ("uint", 700u), ("short", (short)300), ("byte", (byte)100), ("long", 900L), ("double", 400d), ("decimal", 400m), ("bool", false), ("char", '4'), ("date", new DateTime(2000, 1, 1)), ("dbnull", DBNull.Value), ("weight", Weight(400)), ("descriptor", descriptor) };
        foreach (var (name, value) in values) Add("from/" + name, () => converter.ConvertFrom(unused, CultureInfo.InvariantCulture, value!));
        string[] strings = ["", " ", "Thin", "thin", "THIN", "ExtraLight", "UltraLight", "Light", "Normal", "Regular", "Medium", "DemiBold", "SemiBold", "Bold", "ExtraBold", "UltraBold", "Black", "Heavy", "ExtraBlack", "UltraBlack", "extra light", "Semi-Bold", "Roman", "Oblique", "\tBold\r\n", " Bold ", "BOLD", "normal", "medium", "demibold", "semibold", "extralight", "ultralight", "extrabold", "ultrabold", "heavy", "extrablack", "ultrablack", "0", "1", "99", "100", "200", "300", "350", "400", "500", "600", "700", "800", "900", "950", "999", "1000", "-1", "+400", "0400", "400.0", "400,0", "4e2", "1,000", "1.000", "NaN", "Infinity", "2147483648", "-2147483649", "0x190", "٤٠٠", "４００", "\u00a0Bold\u00a0", "400\0", "Bold\0", "400\n", "1_00"];
        var customCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        customCulture.NumberFormat.PositiveSign = "plus";
        customCulture.NumberFormat.NegativeSign = "minus";
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR"), customCulture, null })
        {
            var cultureId = ReferenceEquals(culture, customCulture) ? "custom" : culture?.Name ?? "null";
            foreach (var text in strings.Concat(["plus400", "minus1"])) Add("string/" + cultureId + "/" + text, () => converter.ConvertFrom(unused, culture, text));
            foreach (var (name, value) in values) foreach (var destination in types) Add("to/" + cultureId + "/" + name + "/" + destination?.FullName, () => converter.ConvertTo(unused, culture, value, destination!));
            foreach (var number in new[] { 1, 100, 200, 300, 350, 400, 500, 600, 700, 800, 900, 950, 999 })
            {
                Add("weight-to-string/" + cultureId + "/" + number, () => converter.ConvertTo(unused, culture, Weight(number), typeof(string)));
                Add("weight-to-descriptor/" + cultureId + "/" + number, () => converter.ConvertTo(unused, culture, Weight(number), typeof(InstanceDescriptor)));
            }
        }
        // Each OpenType value must survive text serialization, including unnamed weights between standards.
        for (var number = 1; number <= 999; number++)
        {
            var weight = number;
            Add("roundtrip/" + weight, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, converter.ConvertTo(null, CultureInfo.InvariantCulture, Weight(weight), typeof(string))!));
        }
        // A near miss at any character position is still an invalid named weight.
        foreach (var name in new[] { "Thin", "ExtraLight", "UltraLight", "Light", "Normal", "Regular", "Medium", "DemiBold", "SemiBold", "Bold", "ExtraBold", "UltraBold", "Black", "Heavy", "ExtraBlack", "UltraBlack" })
        {
            for (var index = 0; index < name.Length; index++)
            {
                var malformed = name[..index] + "?" + name[(index + 1)..];
                Add("malformed/" + name + "/" + index, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, malformed));
            }
        }
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = customCulture; Add("current-culture-numeric", () => converter.ConvertFrom(null, null, "plus400")); Add("current-culture-name", () => converter.ConvertFrom(null, null, "BOLD")); }
        finally { CultureInfo.CurrentCulture = previous; }
        return JsonSerializer.Serialize(new { actor = new { path = actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = assembly.ManifestModule.ModuleVersionId }, rows }, new JsonSerializerOptions { WriteIndented = true });
    }
    sealed class ActorContext(string directory) : AssemblyLoadContext("FontWeightPublicProbe", true)
    {
        protected override Assembly? Load(AssemblyName name) { var candidate = Path.Combine(directory, name.Name + ".dll"); return File.Exists(candidate) && name.Name is not ("System.ComponentModel.TypeConverter" or "System.Runtime") ? LoadFromAssemblyPath(candidate) : null; }
    }
}
sealed class UnusedContext : ITypeDescriptorContext
{
    public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
    public object? Instance => throw new InvalidOperationException("Unexpected context access");
    public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
    public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
    public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
}
