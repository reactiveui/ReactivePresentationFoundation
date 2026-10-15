using System.Text.Json;

internal sealed class Comparison
{
    private readonly Dictionary<string, TypeShape[]> candidates;
    private readonly Dictionary<string, TypeShape[]> references;
    internal List<Finding> Findings { get; } = [];
    internal List<object> Matched { get; } = [];
    internal List<TypeShape> Extensions { get; } = [];
    internal List<object> Ambiguities { get; } = [];
    internal List<object> MethodDifferences { get; } = [];
    internal List<object> MissingDeclarations { get; } = [];
    internal List<object> MissingHooks { get; } = [];
    internal List<object> CandidateOnlyMemberDeclarations { get; } = [];
    internal List<object> RestrictiveSealing { get; } = [];
    internal List<string> MatchedNames { get; } = [];

    internal Comparison(IEnumerable<TypeShape> candidateTypes, IEnumerable<TypeShape> referenceTypes)
    {
        candidates = Index(candidateTypes);
        references = Index(referenceTypes);
    }

    internal void Run()
    {
        foreach (var pair in candidates.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (!references.TryGetValue(pair.Key, out var matches)) { Extensions.AddRange(pair.Value); continue; }
            if (pair.Value.Length != 1 || matches.Length != 1)
            {
                var detail = new { name = pair.Key, candidates = pair.Value.Select(t => t.Owner), references = matches.Select(t => t.Owner) };
                Ambiguities.Add(detail);
                Add("ambiguousType", pair.Key, "", detail);
                continue;
            }
            CompareType(pair.Value[0], matches[0]);
        }
    }

    private void CompareType(TypeShape c, TypeShape r)
    {
        MatchedNames.Add(c.Name);
        var differences = new List<string>();
        TypeField("sealed", c.Sealed, r.Sealed);
        TypeField("abstract", c.Abstract, r.Abstract);
        TypeField("static", c.Static, r.Static);
        TypeField("visibility", c.Visibility, r.Visibility);
        TypeField("base", c.BaseType, r.BaseType);
        TypeField("declaredInterfaces", JsonSerializer.Serialize(c.Interfaces), JsonSerializer.Serialize(r.Interfaces));
        TypeField("genericConstraints", JsonSerializer.Serialize(c.GenericParameters), JsonSerializer.Serialize(r.GenericParameters));
        if (c.Sealed && !r.Sealed)
            RestrictiveSealing.Add(new { type = c.Name, candidateOwner = c.Owner, referenceOwner = r.Owner, referenceAbstract = r.Abstract, referenceAccessibleConstructors = r.Methods.Where(m => m.Name == ".ctor").ToArray(), candidateAccessibleConstructors = c.Methods.Where(m => m.Name == ".ctor").ToArray() });
        var lookup = c.Methods.ToLookup(m => m.Signature, StringComparer.Ordinal);
        foreach (var method in r.Methods) CompareMethod(c, r, method, lookup[method.Signature].ToArray());
        var referenceSignatures = r.Methods.Select(m => m.Signature).ToHashSet(StringComparer.Ordinal);
        foreach (var method in c.Methods.Where(m => !referenceSignatures.Contains(m.Signature)))
            CandidateOnlyMemberDeclarations.Add(new { type = c.Name, candidateOwner = c.Owner, referenceOwner = r.Owner, candidateDeclaration = method, classification = "candidateOnlyDeclarationNotProofOfMissingReferenceInheritedMember" });
        Matched.Add(new { name = c.Name, candidateOwner = c.Owner, referenceOwner = r.Owner, differences, candidate = TypeContract(c), reference = TypeContract(r) });
        return;

        void TypeField<T>(string field, T candidateValue, T referenceValue)
        {
            if (EqualityComparer<T>.Default.Equals(candidateValue, referenceValue)) return;
            differences.Add(field);
            Add("typeStructure", c.Name, field, new { candidate = candidateValue, reference = referenceValue });
        }
    }

    private void CompareMethod(TypeShape c, TypeShape r, MethodShape reference, MethodShape[] methods)
    {
        if (methods.Length > 1)
        {
            var detail = new { type = c.Name, signature = reference.Signature, reason = "Duplicate candidate normalized signatures." };
            Ambiguities.Add(detail);
            Add("ambiguousMethod", c.Name, reference.Signature, detail);
            return;
        }
        if (methods.Length == 1)
        {
            CompareAvailable(c, r, methods[0], reference, false);
            return;
        }
        var inherited = reference.Name == ".ctor" ? new HierarchyResult("constructorsNotInherited", "", null) : FindInherited(c, reference.Signature);
        var detailMissing = new { type = c.Name, candidateOwner = c.Owner, referenceOwner = r.Owner, declaration = reference, inherited, classification = inherited.Method is not null ? "declarationAbsentButAvailableThroughBase" : inherited.Status == "noMatchInResolvedHierarchy" || reference.Name == ".ctor" ? "accessibleMemberAbsent" : "availabilityUnresolved" };
        MissingDeclarations.Add(detailMissing);
        if (reference.Virtual && !reference.Final && reference.Access is "Family" or "FamORAssem") MissingHooks.Add(detailMissing);
        if (inherited.Method is not null) CompareAvailable(c, r, inherited.Method, reference, true);
        else Add(reference.Name == ".ctor" ? "missingAccessibleConstructor" : "memberAvailabilityUnresolvedOrAbsent", c.Name, reference.Signature, new { reference = MemberContract(reference, false), inherited.Status, inherited.BaseType, candidateSameNameDeclarations = c.Methods.Where(m => m.Name == reference.Name).ToArray() });
    }

    private void CompareAvailable(TypeShape c, TypeShape r, MethodShape candidate, MethodShape reference, bool inherited)
    {
        var left = MemberContract(candidate, inherited);
        var right = MemberContract(reference, inherited);
        if (JsonSerializer.Serialize(left) == JsonSerializer.Serialize(right)) return;
        MethodDifferences.Add(new { type = c.Name, candidateOwner = c.Owner, referenceOwner = r.Owner, inherited, candidate, reference, candidateEffectivelyOverridable = !c.Sealed && candidate.Virtual && !candidate.Final && !candidate.Static, referenceEffectivelyOverridable = !r.Sealed && reference.Virtual && !reference.Final && !reference.Static });
        Add("memberContract", c.Name, reference.Signature, new { candidate = left, reference = right });
    }

    private HierarchyResult FindInherited(TypeShape type, string signature)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var name = type.BaseType;
        while (name.Length != 0 && seen.Add(name))
        {
            if (name.Contains('<', StringComparison.Ordinal)) return new("unresolvedGenericBase", name, null);
            if (!candidates.TryGetValue(name, out var entries) || entries.Length != 1) return new("unresolvedExternalOrAmbiguousBase", name, null);
            var methods = entries[0].Methods.Where(m => m.Signature == signature).ToArray();
            if (methods.Length > 1) return new("ambiguousInheritedSignature", name, null);
            if (methods.Length == 1) return new("found", name, methods[0]);
            name = entries[0].BaseType;
        }
        return new("noMatchInResolvedHierarchy", name, null);
    }

    internal object[] ResolveForwarders(IEnumerable<AssemblyShape> assemblies)
    {
        var array = assemblies.ToArray();
        return array.SelectMany(a => a.Forwarders).Select(f =>
        {
            var owners = array.SelectMany(a => a.Types).Where(t => t.Name == f.Name).Select(t => t.Owner).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            return (object)new { forwarder = f, physicalDefinitionOwners = owners, resolution = owners.Length == 1 ? "uniqueDefinitionByFullName" : owners.Length == 0 ? "definitionOutsideClassAuditInputs" : "ambiguousDefinitions", destinationPresent = owners.Contains(f.DestinationAssembly, StringComparer.Ordinal) };
        }).ToArray();
    }

    private void Add(string category, string type, string member, object detail)
    {
        var fingerprint = AuditFiles.Fingerprint(detail);
        Findings.Add(new(AuditFiles.Fingerprint(new { category, type, member, fingerprint }), category, type, member, fingerprint));
    }

    private static Dictionary<string, TypeShape[]> Index(IEnumerable<TypeShape> types) => types.GroupBy(t => t.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
    private static object TypeContract(TypeShape t) => new { t.Sealed, t.Abstract, t.Static, t.Visibility, t.BaseType, t.Interfaces, t.GenericParameters };
    private static object MemberContract(MethodShape m, bool inherited) => new { m.Access, m.Virtual, m.Final, newSlot = inherited ? (bool?)null : m.NewSlot, m.Abstract, m.Static, m.Parameters, m.GenericParameters };
}
