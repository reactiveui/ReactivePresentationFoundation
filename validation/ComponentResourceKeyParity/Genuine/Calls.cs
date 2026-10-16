using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;

public static class Calls
{
    public static SortedDictionary<string, string> Observe()
    {
        var rows = new SortedDictionary<string, string>(StringComparer.Ordinal);
        void Row(string name, Func<object?> action)
        {
            try { var result = action(); rows.Add(name, result is null ? "<null>" : result is bool boolean ? boolean.ToString() : Convert.ToString(result, CultureInfo.InvariantCulture)!); }
            catch (Exception error) { rows.Add(name, error.GetType().FullName + "|" + (error is ArgumentException argument ? argument.ParamName : "") + "|" + error.Message); }
        }
        var empty = new ComponentResourceKey();
        Row("empty.type", () => empty.TypeInTargetAssembly);
        Row("empty.id", () => empty.ResourceId);
        Row("empty.assembly", () => empty.Assembly);
        Row("empty.hash.zero", () => empty.GetHashCode() == 0);
        Row("empty.string", () => empty.ToString());
        Row("ctor.null.both", () => new ComponentResourceKey(null!, null!));
        Row("ctor.null.type", () => new ComponentResourceKey(null!, "id"));
        Row("ctor.null.id", () => new ComponentResourceKey(typeof(Calls), null!));
        Row("empty.type.null", () => { empty.TypeInTargetAssembly = null!; return empty.TypeInTargetAssembly; });
        Row("empty.type.after.null", () => { empty.TypeInTargetAssembly = typeof(Calls); return empty.TypeInTargetAssembly == typeof(Calls); });
        Row("empty.type.second", () => { empty.TypeInTargetAssembly = typeof(Calls); return null; });
        Row("empty.type.second.null", () => { empty.TypeInTargetAssembly = null!; return null; });
        Row("empty.id.null", () => { empty.ResourceId = null!; return empty.ResourceId; });
        Row("empty.id.after.null", () => { empty.ResourceId = "id"; return empty.ResourceId; });
        Row("empty.id.second", () => { empty.ResourceId = "id"; return null; });
        Row("empty.id.second.null", () => { empty.ResourceId = null!; return null; });
        var full = new ComponentResourceKey(typeof(Calls), "id");
        Row("full.type", () => full.TypeInTargetAssembly == typeof(Calls));
        Row("full.id", () => full.ResourceId);
        Row("full.assembly", () => full.Assembly == typeof(Calls).Assembly);
        Row("full.hash", () => full.GetHashCode() == (typeof(Calls).GetHashCode() ^ "id".GetHashCode()));
        Row("full.string", () => full.ToString());
        Row("full.type.second", () => { full.TypeInTargetAssembly = typeof(string); return null; });
        Row("full.id.second", () => { full.ResourceId = new object(); return null; });
        Row("provide.identity", () => ReferenceEquals(full.ProvideValue(null!), full) && ReferenceEquals(full.ProvideValue(new ThrowingContext()), full));
        var typeOnly = new ComponentResourceKey { TypeInTargetAssembly = typeof(Calls) };
        var idOnly = new ComponentResourceKey { ResourceId = "id" };
        Row("typeonly.string", () => typeOnly.ToString());
        Row("idonly.string", () => idOnly.ToString());
        Row("typeonly.hash", () => typeOnly.GetHashCode() == typeof(Calls).GetHashCode());
        Row("idonly.hash", () => idOnly.GetHashCode() == "id".GetHashCode());
        var keys = new[] { new ComponentResourceKey(), new ComponentResourceKey(), typeOnly, new ComponentResourceKey { TypeInTargetAssembly = typeof(Calls) }, idOnly, new ComponentResourceKey { ResourceId = "id" }, full, new ComponentResourceKey(typeof(Calls), "id"), new ComponentResourceKey(typeof(string), "id"), new ComponentResourceKey(typeof(Calls), "other"), new DerivedKey(typeof(Calls), "id") };
        for (var i = 0; i < keys.Length; i++)
        {
            int left = i;
            Row($"equals.{i}.null", () => keys[left].Equals(null));
            Row($"equals.{i}.object", () => keys[left].Equals(new object()));
            for (var j = 0; j < keys.Length; j++) { int right = j; Row($"equals.{i}.{j}", () => keys[left].Equals(keys[right])); }
        }
        var events = new List<string>();
        var leftId = new TraceId("left", events, true);
        var rightId = new TraceId("right", events, false);
        var traceKey = new ComponentResourceKey(typeof(Calls), leftId);
        Row("custom.equals", () => traceKey.Equals(new ComponentResourceKey(typeof(Calls), rightId)));
        Row("custom.equals.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.hash", () => traceKey.GetHashCode() == (typeof(Calls).GetHashCode() ^ 37));
        Row("custom.hash.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.string", () => traceKey.ToString());
        Row("custom.string.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.diff.type", () => traceKey.Equals(new ComponentResourceKey(typeof(string), rightId)));
        Row("custom.diff.type.events", () => string.Join(",", events));
        Row("custom.other.id.null", () => traceKey.Equals(new ComponentResourceKey { TypeInTargetAssembly = typeof(Calls) }));
        Row("custom.other.id.null.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.this.id.null", () => new ComponentResourceKey { TypeInTargetAssembly = typeof(Calls) }.Equals(traceKey));
        Row("custom.this.id.null.events", () => string.Join(",", events));
        events.Clear();
        var traceType = new TraceType(typeof(Calls), events);
        var typeKey = new ComponentResourceKey(traceType, "id");
        Row("custom.type.identity", () => ReferenceEquals(typeKey.TypeInTargetAssembly, traceType));
        Row("custom.type.assembly", () => typeKey.Assembly == typeof(Calls).Assembly);
        Row("custom.type.assembly.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.type.string", () => typeKey.ToString());
        Row("custom.type.string.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.type.hash", () => typeKey.GetHashCode() == (23 ^ "id".GetHashCode()));
        Row("custom.type.hash.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.type.equals.left", () => typeKey.Equals(full));
        Row("custom.type.equals.left.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.type.equals.right", () => full.Equals(typeKey));
        Row("custom.type.equals.right.events", () => string.Join(",", events));
        events.Clear();
        Row("custom.type.equals.same", () => typeKey.Equals(new ComponentResourceKey(traceType, "id")));
        Row("custom.type.equals.same.events", () => string.Join(",", events));
        Row("custom.id.nullstring", () => new ComponentResourceKey(typeof(Calls), new NullString()).ToString());
        Row("ctor.id.identity", () => ReferenceEquals(new ComponentResourceKey(typeof(Calls), leftId).ResourceId, leftId));
        var nullIdKey = new ComponentResourceKey();
        nullIdKey.ResourceId = null!;
        Row("nullid.assign.secondnull", () => { nullIdKey.ResourceId = null!; return null; });
        Row("nullid.equals.empty", () => nullIdKey.Equals(new ComponentResourceKey()));
        Row("nullid.hash", () => nullIdKey.GetHashCode() == 0);
        events.Clear();
        Row("custom.self.equals", () => traceKey.Equals(traceKey));
        Row("custom.self.equals.events", () => string.Join(",", events));
        Row("consumer.dictionary", () => { var map = new Dictionary<ComponentResourceKey, string> { [full] = "first" }; map[new DerivedKey(typeof(Calls), "id")] = "updated"; return map.Count == 1 && map[new ComponentResourceKey(typeof(Calls), "id")] == "updated"; });
        Row("consumer.typeconverter", () => { TypeConverter typedConverter = TypeDescriptor.GetConverter(typeof(ComponentResourceKey)); return typedConverter.GetType() == typeof(ComponentResourceKeyConverter) && !typedConverter.CanConvertTo(typeof(string)); });
        var converter = new ComponentResourceKeyConverter();
        var types = new Type?[] { null, typeof(string), typeof(ComponentResourceKey), typeof(object), typeof(InstanceDescriptor), typeof(int) };
        var values = new object?[] { null, "text", 42, full, new object() };
        foreach (var context in new ITypeDescriptorContext?[] { null, new ThrowingContext() })
        {
            string prefix = context is null ? "converter.nullctx" : "converter.throwctx";
            foreach (var type in types)
            {
                string name = type?.Name ?? "null";
                Row(prefix + ".canfrom." + name, () => converter.CanConvertFrom(context, type!));
                Row(prefix + ".canto." + name, () => converter.CanConvertTo(context, type));
                for (int i = 0; i < values.Length; i++) { object? value = values[i]; Row(prefix + $".to.{i}." + name, () => converter.ConvertTo(context, CultureInfo.InvariantCulture, value, type!)); }
            }
            for (int i = 0; i < values.Length; i++) { object? value = values[i]; Row(prefix + $".from.{i}", () => converter.ConvertFrom(context, CultureInfo.InvariantCulture, value!)); }
        }
        Row("typedescriptor.converter", () => TypeDescriptor.GetConverter(full).GetType().FullName);
        return rows;
    }
    public sealed class DerivedKey(Type type, object id) : ComponentResourceKey(type, id);
    private sealed class TraceId(string name, List<string> events, bool equal) : IEquatable<TraceId>
    {
        public override bool Equals(object? obj) { events.Add(nameValue + ".equals:" + (obj is TraceId other ? other.nameValue : obj is null ? "null" : obj.GetType().Name)); return equal; }
        private readonly string nameValue = name;
        public bool Equals(TraceId? other) => throw new InvalidOperationException("IEquatable called");
        public override int GetHashCode() { events.Add(nameValue + ".hash"); return 37; }
        public override string ToString() { events.Add(nameValue + ".string"); return nameValue; }
    }
    private sealed class NullString { public override string ToString() => null!; }
    private sealed class TraceType(Type type, List<string> events) : TypeDelegator(type)
    {
        public override Assembly Assembly { get { events.Add("type.assembly"); return base.Assembly; } }
        public override string? FullName { get { events.Add("type.fullname"); return "TraceFullName"; } }
        public override string ToString() { events.Add("type.string"); return "TraceString"; }
        public override bool Equals(Type? other) { events.Add("type.equals.type"); return true; }
        public override bool Equals(object? other) { events.Add("type.equals.object"); return true; }
        public override int GetHashCode() { events.Add("type.hash"); return 23; }
    }
    private sealed class ThrowingContext : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("Container touched");
        public object Instance => throw new InvalidOperationException("Instance touched");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("PropertyDescriptor touched");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Service touched");
        public void OnComponentChanged() => throw new InvalidOperationException("Changed touched");
        public bool OnComponentChanging() => throw new InvalidOperationException("Changing touched");
    }
}
