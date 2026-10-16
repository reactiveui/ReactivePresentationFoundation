using System.Reflection;
using System.Xaml;

var owner = typeof(Program);
var first = new AttachableMemberIdentifier(owner, "Annotation");
var equal = new AttachableMemberIdentifier(owner, new string("Annotation".ToCharArray()));
var other = new AttachableMemberIdentifier(owner, "annotation");
var empty = new AttachableMemberIdentifier(null, null);
Require(first.DeclaringType == owner && first.MemberName == "Annotation");
Require(first.Equals((object)equal) && first.Equals(equal) && first == equal && first != other);
Require(((IEquatable<AttachableMemberIdentifier>)first).Equals(equal));
Require(first.GetHashCode() == equal.GetHashCode());
Require(first.ToString() == owner + ".Annotation" && empty.ToString() is null);
AttachableMemberIdentifier? missing = null;
Require(missing == null && missing != empty && !empty.Equals(missing));
Require(!first.Equals((object)"Annotation"));
var annotations = new Dictionary<AttachableMemberIdentifier, object> { [first] = "payload" };
Require((string)annotations[equal] == "payload" && !annotations.ContainsKey(other));
Require(annotations.Remove(equal) && annotations.Count == 0);
var constructor = typeof(AttachableMemberIdentifier).GetConstructor([typeof(Type), typeof(string)])!;
Require(new NullabilityInfoContext().Create(constructor.GetParameters()[0]).ReadState == NullabilityState.Unknown);
Console.WriteLine("PASS: unchanged canonical-reference caller constructor/properties/equality/operators/hash/text/null/NRT/dictionary usage.");
Console.WriteLine(typeof(AttachableMemberIdentifier).Assembly.FullName);
Console.WriteLine(typeof(AttachableMemberIdentifier).Assembly.Location);
Console.WriteLine(typeof(AttachableMemberIdentifier).Assembly.ManifestModule.ModuleVersionId);
static void Require(bool condition)
{
    if (!condition) throw new InvalidOperationException("Canonical-reference caller contract failed.");
}
