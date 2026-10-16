using System.Globalization;
using System.Reflection;
using System.Xaml;

namespace IdentifierFocused;

public sealed class Contracts
{
    [Test]
    public Task ComponentsTextAndHashes()
    {
        Type?[] owners = [null, typeof(string), typeof(int), typeof(List<>), typeof(List<string>), typeof(Contracts), typeof(int[]), new CustomType(0), new CustomType(17), new CustomType(int.MaxValue), new CustomType(int.MinValue)];
        string?[] names = [null, "", "Name", "name", "A.B", " white space ", "\0", "😀"];
        foreach (var owner in owners)
        foreach (var name in names)
        {
            var identifier = new AttachableMemberIdentifier(owner, name);
            Require(ReferenceEquals(identifier.DeclaringType, owner) && ReferenceEquals(identifier.MemberName, name));
            Require(identifier.ToString() == (owner is null ? name : (owner is IFormattable formattable ? formattable.ToString(null, null) : owner.ToString()) + "." + name));
            Require(identifier.GetHashCode() == unchecked(((owner?.GetHashCode() ?? 0) * 33) ^ (name?.GetHashCode() ?? 0)));
        }
        return Task.CompletedTask;
    }

    [Test]
    public Task EqualityMatrixAndCollections()
    {
        var shared = new AttachableMemberIdentifier(typeof(string), "Name");
        AttachableMemberIdentifier?[] values = [null, new(null,null), new(null,null), new(typeof(string),null), new(null,"Name"), shared, shared, new(typeof(string),new string("Name".ToCharArray())), new(typeof(int),"Name"), new(typeof(string),"name"), new(new CustomType(11),"Name"), new(new CustomType(11),"Name"), new Derived(typeof(string),"Other"), new Hidden(typeof(string),"Name")];
        foreach (var left in values)
        foreach (var right in values)
        {
            var expected = left is null ? right is null : right is not null && left.DeclaringType == right.DeclaringType && left.MemberName == right.MemberName;
            Require((left == right) == expected && (left != right) != expected);
            if (left is null) continue;
            Require(left.Equals(right) == expected && ((IEquatable<AttachableMemberIdentifier>)left).Equals(right) == expected);
            if (left is not Derived) Require(left.Equals((object?)right) == expected);
            if (right is not null && expected && left.DeclaringType?.GetHashCode() == right.DeclaringType?.GetHashCode()) Require(left.GetHashCode() == right.GetHashCode());
        }
        Require(!shared.Equals((object?)null) && !shared.Equals((object)"Name") && !shared.Equals(new object()));
        Require(new Derived(typeof(int),"Other").Equals((object)shared!));
        var map = new Dictionary<AttachableMemberIdentifier, object>();
        var payload = new object();
        map[shared!] = payload;
        Require(ReferenceEquals(map[new AttachableMemberIdentifier(typeof(string),"Name")], payload));
        Require(!map.ContainsKey(new AttachableMemberIdentifier(typeof(string),"name")));
        Require(map.Remove(new AttachableMemberIdentifier(typeof(string),"Name")) && map.Count == 0);
        var set = new HashSet<AttachableMemberIdentifier> { new(null,null), new(null,null), shared!, new(typeof(string),"Name") };
        Require(set.Count == 2);
        return Task.CompletedTask;
    }

    [Test]
    public Task PublicShapeAndNullability()
    {
        var type = typeof(AttachableMemberIdentifier);
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed && type.BaseType == typeof(object));
        Require(type.GetInterfaces().SequenceEqual(new[] { typeof(IEquatable<AttachableMemberIdentifier>) }));
        Require(type.GetCustomAttributesData().Count == 0);
        var ctor = type.GetConstructor([typeof(Type),typeof(string)])!;
        Require(type.GetConstructors().Length == 1 && ctor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "declaringType", "memberName" }));
        var nullable = new NullabilityInfoContext();
        foreach (var parameter in ctor.GetParameters()) Require(nullable.Create(parameter).ReadState == NullabilityState.Unknown);
        foreach (var property in type.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly))
        {
            Require(property.SetMethod is null && property.GetMethod is { IsVirtual:false, IsPublic:true } && property.GetIndexParameters().Length == 0);
            Require(property.GetCustomAttributesData().Count == 0 && property.GetMethod!.GetCustomAttributesData().Count == 0);
            Require(nullable.Create(property).ReadState == NullabilityState.Unknown);
        }
        Require(type.GetProperties().Length == 2);
        Require(type.GetMethod("Equals",[type]) is { IsVirtual:true, IsFinal:true });
        Require(type.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Length == 8);
        return Task.CompletedTask;
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Attachable identifier contract failed.");
    }

    private sealed class CustomType(int hash) : TypeDelegator(typeof(string)), IFormattable
    {
        public override int GetHashCode() => hash;
        public override string? FullName => null;
        public override string ToString() => "CustomTypeText";
        public string ToString(string? format, IFormatProvider? provider) => "FormattedAlternative";
    }

    private sealed class Derived(Type? owner, string? name) : AttachableMemberIdentifier(owner,name)
    {
        public override bool Equals(object? obj) => true;
        public override int GetHashCode() => base.GetHashCode();
    }

    private sealed class Hidden(Type owner, string name) : AttachableMemberIdentifier(owner,name)
    {
        public new Type DeclaringType => typeof(int);
        public new string MemberName => "Hidden";
    }
}
