using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

public static class GridLengthValueMatrix
{
    public static string Run(string actorPath)
    {
        var actor = Path.GetFullPath(actorPath);
        var context = new ActorContext(Path.GetDirectoryName(actor)!);
        var assembly = context.LoadFromAssemblyPath(actor);
        var grid = assembly.GetType("System.Windows.GridLength", true)!;
        var unit = assembly.GetType("System.Windows.GridUnitType", true)!;
        var ctor = grid.GetConstructor([typeof(double), unit])!;
        var rows = new List<object>();
        object Create(double value, int mode) => ctor.Invoke([value, Enum.ToObject(unit, mode)]);
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = action(), error = (object?)null }); }
            catch (Exception e) { while (e is TargetInvocationException && e.InnerException is not null) e = e.InnerException; rows.Add(new { id, result = (object?)null, error = (object)new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, message = e.Message, actualValue = (e as ArgumentOutOfRangeException)?.ActualValue } }); }
        }
        object Describe(object value) => new { value = ((double)grid.GetProperty("Value")!.GetValue(value)!).ToString("R", CultureInfo.InvariantCulture), bits = BitConverter.DoubleToInt64Bits((double)grid.GetProperty("Value")!.GetValue(value)!).ToString("X16"), unit = grid.GetProperty("GridUnitType")!.GetValue(value)!.ToString(), absolute = grid.GetProperty("IsAbsolute")!.GetValue(value), auto = grid.GetProperty("IsAuto")!.GetValue(value), star = grid.GetProperty("IsStar")!.GetValue(value), hash = value.GetHashCode(), text = value.ToString() };
        var values = new[] { 0d, -0d, 1d, -1d, 1.5d, -1.5d, double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, int.MaxValue, int.MinValue, (double)int.MaxValue + 1, (double)int.MinValue - 1, Math.BitIncrement(1d), Math.BitDecrement(1d), double.NaN, double.PositiveInfinity, double.NegativeInfinity };
        foreach (var value in values) foreach (var mode in new[] { 0, 1, 2, -1, 3, int.MinValue, int.MaxValue }) Add($"ctor/{value.ToString("R", CultureInfo.InvariantCulture)}/{mode}", () => Describe(Create(value, mode)));
        foreach (var value in values) Add("pixels/" + value.ToString("R", CultureInfo.InvariantCulture), () => Describe(Activator.CreateInstance(grid, value)!));
        Add("default", () => Describe(Activator.CreateInstance(grid)!));
        Add("auto", () => Describe(grid.GetProperty("Auto")!.GetValue(null)!));
        for (var step = -16; step <= 16; step++) { var value = 1D + step * 2.2204460492503131e-16; Add("near-one/" + step, () => Describe(Create(value, 2))); }
        var finite = values.Where(double.IsFinite).ToArray();
        foreach (var leftValue in finite) foreach (var rightValue in finite) foreach (var leftMode in new[] {0, 1, 2}) foreach (var rightMode in new[] {0, 1, 2})
        {
            var l = Create(leftValue, leftMode); var r = Create(rightValue, rightMode);
            Add($"equals/{leftValue:R}/{leftMode}/{rightValue:R}/{rightMode}", () => new { obj = l.Equals(r), typed = grid.GetMethod("Equals", [grid])!.Invoke(l,[r]), equal = grid.GetMethod("op_Equality")!.Invoke(null,[l,r]), unequal = grid.GetMethod("op_Inequality")!.Invoke(null,[l,r]) });
        }
        foreach (var other in new object?[] { null, new object(), 1d, "Auto", DayOfWeek.Monday }) Add("other/" + other?.GetType().FullName, () => Create(1,0).Equals(other));
        foreach (var culture in new[] { "", "fr-FR", "de-DE", "ar-SA" })
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            foreach (var value in finite) foreach (var mode in new[] {0,1,2}) Add($"culture/{culture}/{value:R}/{mode}", () => Create(value, mode).ToString());
        }
        return JsonSerializer.Serialize(new { actor = new { path = actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = assembly.ManifestModule.ModuleVersionId }, rows }, new JsonSerializerOptions { WriteIndented = true });
    }
    sealed class ActorContext(string directory) : AssemblyLoadContext("GridLengthValuePublicProbe", true)
    {
        protected override Assembly? Load(AssemblyName name) { var candidate = Path.Combine(directory, name.Name + ".dll"); return File.Exists(candidate) && name.Name is not ("System.Runtime" or "System.ComponentModel.TypeConverter") ? LoadFromAssemblyPath(candidate) : null; }
    }
}
