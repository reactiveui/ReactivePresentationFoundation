#pragma warning disable CA1508, CA1812 // Null and reflection-only boundary probes are intentional.
#nullable disable
using System.ComponentModel;
using System.Reflection;
using System.Text.Json;

public static class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        int[] values = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 15, 16, 31, -1, -2, int.MinValue, int.MaxValue];
        rows.Add(new { id = "enum-contract", names = Enum.GetNames<PropertyFilterOptions>(), values = Enum.GetValues<PropertyFilterOptions>().Select(value => (int)value).ToArray(), flags = typeof(PropertyFilterOptions).IsDefined(typeof(FlagsAttribute), false) });
        var usage = typeof(PropertyFilterAttribute).GetCustomAttribute<AttributeUsageAttribute>();
        rows.Add(new { id = "usage", targets = (int)usage.ValidOn, usage.AllowMultiple, usage.Inherited, sealedType = typeof(PropertyFilterAttribute).IsSealed });
        rows.Add(new { id = "default-field", filter = (int)PropertyFilterAttribute.Default.Filter, stable = ReferenceEquals(PropertyFilterAttribute.Default, PropertyFilterAttribute.Default), readOnly = typeof(PropertyFilterAttribute).GetField("Default").IsInitOnly, defaultAttribute = PropertyFilterAttribute.Default.IsDefaultAttribute() });
        foreach (int input in values)
        {
            var left = new PropertyFilterAttribute((PropertyFilterOptions)input);
            rows.Add(new { id = "single", input, stored = (int)left.Filter, hash = left.GetHashCode(), sameHash = left.GetHashCode() == new PropertyFilterAttribute((PropertyFilterOptions)input).GetHashCode(), equalSelf = left.Equals(left), matchSelf = left.Match(left), nullEquals = left.Equals(null), nullMatch = left.Match(null), objectEquals = left.Equals(new object()), objectMatch = left.Match(new object()), enumEquals = left.Equals((PropertyFilterOptions)input), enumMatch = left.Match((PropertyFilterOptions)input), defaultAttribute = left.IsDefaultAttribute(), defaultEqual = left.Equals(PropertyFilterAttribute.Default), defaultMatch = left.Match(PropertyFilterAttribute.Default), typeId = ReferenceEquals(left.TypeId, typeof(PropertyFilterAttribute)) });
            foreach (int other in values)
            {
                var right = new PropertyFilterAttribute((PropertyFilterOptions)other);
                rows.Add(new { id = "pair", input, other, equal = left.Equals(right), reverseEqual = right.Equals(left), match = left.Match(right), reverseMatch = right.Match(left), attributeCollection = new AttributeCollection(left).Matches(right), collectionContains = new AttributeCollection(left).Contains(right) });
            }
        }
        // AttributeCollection's normal consumer path retrieves the declared attribute.
        var selected = TypeDescriptor.GetProperties(typeof(Filtered))["Value"].Attributes[typeof(PropertyFilterAttribute)] as PropertyFilterAttribute;
        rows.Add(new { id = "consumer", filter = (int)selected.Filter, inherited = TypeDescriptor.GetProperties(typeof(Derived))["Value"].Attributes[typeof(PropertyFilterAttribute)] is PropertyFilterAttribute inherited ? (int)inherited.Filter : int.MinValue });
        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true });
    }
    
    private class Filtered { [PropertyFilter(PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues)] public int Value { get; set; } }
    private sealed class Derived : Filtered { }
}
