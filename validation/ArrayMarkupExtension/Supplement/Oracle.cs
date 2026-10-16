using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace ArraySupplementAdmission;

// SOURCE ONLY. Public TypeDelegator overrides and public ArrayExtension calls; no private-member inspection.
public static class Oracle
{
    private static readonly object Second = new();
    private static readonly Exception NameError = new MarkerException("array-name-marker");
    private static readonly List<object> Trace = new();
    private static string Phase = "setup";

    public static object Run(string kind, string name, string expectedPath, string expectedSha)
    {
        var owner = typeof(ArrayExtension).Assembly;
        var path = Path.GetFullPath(owner.Location);
        var sha = System.Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (kind != "array-extra" || path != Path.GetFullPath(expectedPath) || sha != expectedSha
            || AssemblyLoadContext.CurrentContextualReflectionContext != AssemblyLoadContext.GetLoadContext(owner))
        {
            throw new GuardException("Require exact implementation and actual owning contextual scope.");
        }

        var extension = new ArrayExtension();
        var mismatch = name.StartsWith("mismatch-", StringComparison.Ordinal)
            || name.StartsWith("underlying-", StringComparison.Ordinal);
        var type = new CallbackType(mismatch ? typeof(int) : typeof(object));
        extension.Type = type;
        System.Collections.IList? observedItems = null;
        if (mismatch)
        {
            extension.AddChild("not-an-int");
        }

        switch (name)
        {
            case "mismatch-selected-name":
                break;
            case "mismatch-name-mutates-type":
                type.NameCallback = () => extension.Type = typeof(string);
                break;
            case "mismatch-name-throws":
                type.NameCallback = () => throw NameError;
                break;
            case "underlying-changes-type-mismatch":
                type.UnderlyingCallback = () => extension.Type = typeof(string);
                break;
            case "underlying-clears-type-mismatch":
                type.UnderlyingCallback = () => extension.Type = null!;
                break;
            case "cold-items-add":
                type.UnderlyingCallback = () => extension.AddChild(Second);
                break;
            case "cold-items-read":
                type.UnderlyingCallback = () => observedItems = extension.Items;
                break;
            case "cold-type-change":
                type.UnderlyingCallback = () => extension.Type = typeof(string);
                break;
            default:
                throw new GuardException("Unreviewed supplemental case.");
        }

        Phase = "provide";
        object outcome;
        try
        {
            outcome = new { success = true, result = Describe(extension.ProvideValue(null!)) };
        }
        catch (Exception error)
        {
            outcome = new { success = false, error = Error(error) };
        }

        Phase = "post";
        // No Items read occurred before ProvideValue for any cold-* case. Public state serialization occurs afterward.
        var currentType = extension.Type;
        var items = extension.Items;
        var state = new { type = currentType?.AssemblyQualifiedName, typeIsSelected = ReferenceEquals(currentType, type),
            typeIsString = currentType == typeof(string), typeIsNull = currentType is null,
            items.Count, observedItemsSame = observedItems is not null && ReferenceEquals(observedItems, items),
            items = items.Cast<object?>().Select(Describe).ToArray(), type.NameCalls, type.UnderlyingCalls };
        return new { kind, caseName = name, assembly = new { path, sha256 = sha, identity = owner.FullName },
            context = AssemblyLoadContext.CurrentContextualReflectionContext?.Name, thread = Environment.CurrentManagedThreadId,
            outcome, state, trace = Trace.ToArray() };
    }

    private static object Error(Exception error) => new { type = error.GetType().AssemblyQualifiedName,
        guardFailure = error is GuardException, error.HResult, parameter = (error as ArgumentException)?.ParamName,
        error.Message, originalNameError = ReferenceEquals(error, NameError),
        inner = error.InnerException is null ? null : Error(error.InnerException) };

    private static object Describe(object? value)
    {
        if (value is null) return new { kind = "null" };
        if (ReferenceEquals(value, Second)) return new { kind = "second-sentinel" };
        if (value is string text) return new { kind = "string", value = text };
        if (value is Array array) return new { kind = "array", type = array.GetType().AssemblyQualifiedName,
            array.Rank, lengths = Enumerable.Range(0, array.Rank).Select(array.GetLength).ToArray(),
            lowerBounds = Enumerable.Range(0, array.Rank).Select(array.GetLowerBound).ToArray(),
            items = array.Cast<object?>().Select(Describe).ToArray() };
        return new { kind = "other-public-type", type = value.GetType().AssemblyQualifiedName };
    }

    private sealed class CallbackType(Type type) : TypeDelegator(type)
    {
        public Action? NameCallback { get; set; }
        public Action? UnderlyingCallback { get; set; }
        public int NameCalls { get; private set; }
        public int UnderlyingCalls { get; private set; }

        public override string Name
        {
            get
            {
                NameCalls++;
                var callback = NameCallback;
                NameCallback = null;
                Trace.Add(new { point = "name", phase = Phase, call = NameCalls, thread = Environment.CurrentManagedThreadId });
                callback?.Invoke();
                return "WrappedInt32";
            }
        }

        public override Type UnderlyingSystemType
        {
            get
            {
                UnderlyingCalls++;
                var callback = UnderlyingCallback;
                UnderlyingCallback = null;
                Trace.Add(new { point = "underlying-system-type", phase = Phase, call = UnderlyingCalls,
                    thread = Environment.CurrentManagedThreadId });
                callback?.Invoke();
                return base.UnderlyingSystemType;
            }
        }
    }

    private sealed class MarkerException(string message) : Exception(message);
    public sealed class GuardException(string message) : Exception(message);
}
