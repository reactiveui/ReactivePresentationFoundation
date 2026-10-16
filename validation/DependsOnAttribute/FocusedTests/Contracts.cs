using DependsOnAttribute = System.Windows.Markup.DependsOnAttribute;
using System.Reflection;
using System.Windows.Markup;

public sealed class Contracts
{
    [Test]
    public void NamesAndIdentityHaveCanonicalSemantics()
    {
        string?[] names = [null, "", " ", "Name", "bad\0name", "日本語", new string('n', 4096)];
        foreach (var name in names)
        {
            var first = new DependsOnAttribute(name);
            var equal = new DependsOnAttribute(name is null ? null : new string(name.ToCharArray()));
            Require(ReferenceEquals(name, first.Name));
            Require(ReferenceEquals(first.TypeId, first));
            Require(ReferenceEquals(first.TypeId, first.TypeId));
            Require(!ReferenceEquals(first.TypeId, equal.TypeId));
            Require(Equals(first.TypeId, equal.TypeId));
            Require(first.Equals(equal) && first.Match(equal));
            Require(first.GetHashCode() == equal.GetHashCode());
            Require(!first.Equals(new DependsOnAttribute("different")));
            Require(!first.Equals(null));
            Require(!first!.Equals(name));
            Require(!first.IsDefaultAttribute());
        }
    }

    [Test]
    public void DeclarationAndRepeatedMemberMetadataMatch()
    {
        var type = typeof(DependsOnAttribute);
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
        Require(type.IsSealed && type.BaseType == typeof(Attribute));
        Require(usage.ValidOn == (AttributeTargets.Method | AttributeTargets.Property) && usage.Inherited && usage.AllowMultiple);
        Require(type.GetConstructors().Length == 1 && type.GetConstructor([typeof(string)])!.GetParameters()[0].Name == "name");
        Require(type.GetProperty("Name")!.SetMethod is null && type.GetProperty("TypeId")!.SetMethod is null);
        Require(type.GetProperty("TypeId")!.GetMethod!.GetBaseDefinition().DeclaringType == typeof(Attribute));
        var nrt = new NullabilityInfoContext();
        Require(nrt.Create(type.GetProperty("Name")!).ReadState == NullabilityState.Unknown);
        Require(nrt.Create(type.GetProperty("TypeId")!).ReadState == NullabilityState.Unknown);
        Require(nrt.Create(type.GetConstructor([typeof(string)])!.GetParameters()[0]).ReadState == NullabilityState.Unknown);
        Require(typeof(Derived).GetProperty("Value")!.GetCustomAttributes<DependsOnAttribute>(true).Select(a => a.Name).SequenceEqual(["C", "A", "B", "A"]));
        Require(typeof(Base).GetMethod("Method")!.GetCustomAttributes<DependsOnAttribute>().Select(a => a.Name).SequenceEqual(["Value", null]));
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("DependsOnAttribute contract mismatch.");
    }

    private class Base
    {
        [System.Windows.Markup.DependsOn("A"), System.Windows.Markup.DependsOn("B"), System.Windows.Markup.DependsOn("A")]
        public virtual string Value => "";
        [System.Windows.Markup.DependsOn("Value"), System.Windows.Markup.DependsOn(null)]
        public void Method() { }
    }

    private sealed class Derived : Base
    {
        [System.Windows.Markup.DependsOn("C")]
        public override string Value => "";
    }
}
