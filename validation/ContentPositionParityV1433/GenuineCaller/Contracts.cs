using System.Reflection;
using System.Windows.Documents;

public static class ContentPositionReferenceCaller
{
    public static void Verify()
    {
        Singleton();
        SentinelShape();
        Inheritance();
        ObjectSemantics();
        ConcurrentReads();
    }

    public static void Singleton()
    {
        ContentPosition missing = ContentPosition.Missing;
        Require(missing is not null, "Missing is non-null");
        for (var i = 0; i < 100; i++)
            Require(ReferenceEquals(missing, ContentPosition.Missing), "Repeated reads retain singleton identity");
        Require(typeof(ContentPosition).Assembly.GetName().Name == "PresentationCore", "Physical PresentationCore owner");
        Require(missing!.GetType().Assembly == typeof(ContentPosition).Assembly, "Sentinel physical owner");
        var field = typeof(ContentPosition).GetField("Missing")!;
        Require(field.IsPublic && field.IsStatic && field.IsInitOnly && field.FieldType == typeof(ContentPosition), "Public static readonly field");
    }

    public static void SentinelShape()
    {
        var type = ContentPosition.Missing.GetType();
        Require(type != typeof(ContentPosition) && type.BaseType == typeof(ContentPosition), "Sentinel derives from ContentPosition");
        Require(type.IsNestedPrivate && type.DeclaringType == typeof(ContentPosition), "Sentinel implementation is private");
        Require(typeof(ContentPosition).IsPublic && typeof(ContentPosition).IsAbstract, "Public abstract base");
        var constructors = typeof(ContentPosition).GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Require(constructors.Length == 1 && constructors[0].IsFamily && constructors[0].GetParameters().Length == 0, "Protected parameterless construction");
    }

    public static void Inheritance()
    {
        var first = new Position();
        var second = new Position();
        Require(first.GetType().BaseType == typeof(ContentPosition), "External derived position calls protected constructor");
        Require(!ReferenceEquals(first, second), "Derived positions retain independent identity");
        Require(!ReferenceEquals(first, ContentPosition.Missing), "Ordinary derived position differs from sentinel");
        Require(ReferenceEquals(first.Self, first), "Subclass retains its own state");
    }

    public static void ObjectSemantics()
    {
        object missing = ContentPosition.Missing;
        Require(missing.Equals(ContentPosition.Missing), "Sentinel object equality is reflexive");
        Require(!missing.Equals(new Position()) && !missing.Equals(null), "Sentinel has ordinary reference equality");
        Require(missing.GetHashCode() == ContentPosition.Missing.GetHashCode(), "Stable hash for singleton");
        Require(missing.ToString() == missing.GetType().ToString(), "Inherited Object.ToString");
    }

    public static void ConcurrentReads()
    {
        var expected = ContentPosition.Missing;
        Parallel.For(0, 128, _ => Require(ReferenceEquals(expected, ContentPosition.Missing), "Concurrent reads retain singleton identity"));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Position : ContentPosition
    {
        public Position() : base() { Self = this; }
        public ContentPosition Self { get; }
    }
}
