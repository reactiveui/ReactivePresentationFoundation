using System.Reflection;
using System.Windows.Data;

public static class Caller
{
    public static object[] Observe()
    {
        var rows = new List<object>();
        Type?[] types = [null, typeof(string), typeof(int), typeof(object), typeof(int?), typeof(List<>), typeof(int).MakeArrayType(), typeof(int).MakeByRefType(), typeof(int).MakePointerType()];
        foreach (var source in types)
        foreach (var target in types)
        {
            try
            {
                var first = new ValueConversionAttribute(source!, target!);
                var equal = new ValueConversionAttribute(source!, target!);
                var changed = new ValueConversionAttribute(source!, target!);
                changed.ParameterType = typeof(decimal);
                var id = first.TypeId;
                rows.Add(new { kind = "pair", source = Name(source), target = Name(target), sourceRetained = ReferenceEquals(source, first.SourceType), targetRetained = ReferenceEquals(target, first.TargetType), parameterInitiallyNull = first.ParameterType is null,
                    typeIdSelf = ReferenceEquals(first, id), typeIdStable = ReferenceEquals(id, first.TypeId), typeIdType = id.GetType().FullName, typeIdEqual = id.Equals(equal.TypeId), typeIdChangedEqual = id.Equals(changed.TypeId),
                    equal = first.Equals(equal), differentParameterEqual = first.Equals(changed), swappedEqual = first.Equals(new ValueConversionAttribute(target!, source!)), differentSourceEqual = first.Equals(new ValueConversionAttribute(typeof(Guid), target!)), differentTargetEqual = first.Equals(new ValueConversionAttribute(source!, typeof(Guid))), matches = first.Match(equal), differentParameterMatches = first.Match(changed), nullEqual = first.Equals(null), wrongTypeEqual = first!.Equals(new object()), defaultAttribute = first.IsDefaultAttribute(), hash = Hash(first, source, target) });
                foreach (var parameter in types)
                {
                    first.ParameterType = parameter!;
                    rows.Add(new { kind = "parameter", source = Name(source), target = Name(target), parameter = Name(parameter), retained = ReferenceEquals(parameter, first.ParameterType), typeIdStable = ReferenceEquals(id, first.TypeId), hash = Hash(first, source, target) });
                }
            }
            catch (Exception ex)
            {
                rows.Add(new { kind = "exception", source = Name(source), target = Name(target), type = ex.GetType().FullName, parameter = (ex as ArgumentException)?.ParamName, ex.Message });
            }
        }
        var reflected = typeof(ValueConversionAttribute);
        foreach (var sourceHash in new[] { 0, 1, 2, -1, 17, int.MaxValue, int.MinValue })
        foreach (var targetHash in new[] { 0, 1, 2, -1, 31, int.MaxValue, int.MinValue })
        {
            var source = new HashedType(sourceHash);
            var target = new HashedType(targetHash);
            var value = new ValueConversionAttribute(source, target);
            rows.Add(new { kind = "fixedHash", sourceHash, targetHash, actual = value.GetHashCode() });
        }
        var usage = reflected.GetCustomAttribute<AttributeUsageAttribute>()!;
        var nrt = new NullabilityInfoContext();
        rows.Add(new { kind = "declaration", reflected.IsSealed, baseType = reflected.BaseType!.FullName, usage.ValidOn, usage.AllowMultiple, usage.Inherited,
            properties = reflected.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(p => p.Name).Select(p => new { p.Name, type = p.PropertyType.FullName, getter = p.GetMethod?.IsPublic, setter = p.SetMethod?.IsPublic, nrt = nrt.Create(p).ReadState.ToString(), writeNrt = nrt.Create(p).WriteState.ToString() }).ToArray(),
            parameters = reflected.GetConstructors().Single().GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName, nrt = nrt.Create(p).ReadState.ToString() }).ToArray(),
            inherited = typeof(Derived).GetCustomAttributes<ValueConversionAttribute>(true).Select(a => new { source = Name(a.SourceType), target = Name(a.TargetType), parameter = Name(a.ParameterType) }).ToArray() });
        return rows.ToArray();
    }

    private static object Hash(ValueConversionAttribute value, Type? source, Type? target)
    {
        try
        {
            var actual = value.GetHashCode();
            return new { sameAsUncheckedSum = actual == unchecked(source!.GetHashCode() + target!.GetHashCode()), sameAsId = actual == value.TypeId.GetHashCode(), stable = actual == value.GetHashCode() };
        }
        catch (Exception ex) { return new { exception = ex.GetType().FullName, ex.Message }; }
    }

    private static string? Name(Type? type) => type?.ToString();
    private sealed class HashedType(int hash) : TypeDelegator(typeof(string))
    {
        public override int GetHashCode() => hash;
    }
    [ValueConversion(typeof(string), typeof(int)), ValueConversion(typeof(int), typeof(string), ParameterType = typeof(bool))]
    private class Base { }
    [ValueConversion(typeof(decimal), typeof(string))]
    private sealed class Derived : Base { }
}
