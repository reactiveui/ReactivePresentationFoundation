using System.Text.Json;
using System.Windows.Markup.Localizer;

public static class Caller
{
    public static string Observe()
    {
        var rows = new List<object>();
        string?[] values = [null, "", " ", "uid", "UID", "x,y", "x, y", "x,y,z", "Type, Assembly", "Type, Assembly, Version=1.0.0.0", ",", ",a", "a,", "a,  b  ", "a\0b", "😀"];
        foreach (var uid in values)
        foreach (var name in values)
        foreach (var property in new string?[] { null, "", "Property", "property" })
        {
            try
            {
                var key = new BamlLocalizableResourceKey(uid!, name!, property!);
                rows.Add(new { kind = "construct", inputUid = uid, inputClass = name, inputProperty = property, key.Uid, key.ClassName, key.AssemblyName, key.PropertyName, hash = key.GetHashCode(), uidHash = key.Uid.GetHashCode(), classHash = key.ClassName.GetHashCode(), assemblyHash = key.AssemblyName?.GetHashCode(), propertyHash = key.PropertyName.GetHashCode(), stable = key.GetHashCode() == key.GetHashCode() });
            }
            catch (Exception e) { rows.Add(new { kind = "construct", inputUid = uid, inputClass = name, inputProperty = property, exception = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, e.Message }); }
        }
        BamlLocalizableResourceKey[] keys = [new("u", "C", "P"), new("u", "C", "P"), new("U", "C", "P"), new("u", "c", "P"), new("u", "C", "p"), new("u", "C, A", "P"), new("u", "C,A", "P"), new("u", "C, B", "P"), new("u", "C, A, Version=1.0.0.0", "P"), new("", "", ""), new("a", "b", "c"), new("b", "a", "c"), new Derived("u", "C", "P"), new Derived("u", "C, A", "P")];
        for (var i = 0; i < keys.Length; i++)
        {
            var key = keys[i];
            rows.Add(new { kind = "special", i, nullTyped = key.Equals((BamlLocalizableResourceKey)null!), nullObject = key.Equals((object)null!), wrongObject = key!.Equals(new object()), hash = key.GetHashCode() });
            for (var j = 0; j < keys.Length; j++) rows.Add(new { kind = "equal", i, j, typed = key.Equals(keys[j]), boxed = key.Equals((object)keys[j]), reverse = keys[j].Equals(key), hashEqual = key.GetHashCode() == keys[j].GetHashCode() });
        }
        var dictionary = new Dictionary<BamlLocalizableResourceKey, string> { [keys[0]] = "first", [keys[5]] = "assembly" };
        rows.Add(new { kind = "consumer", dictionary.Count, value = dictionary[keys[1]], subclass = dictionary[keys[12]], assemblyFound = dictionary.TryGetValue(keys[6], out var found), assemblyValue = found });
        return JsonSerializer.Serialize(rows);
    }
    private sealed class Derived(string uid, string className, string propertyName) : BamlLocalizableResourceKey(uid, className, propertyName);
}
