using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Expression = System.Linq.Expressions.Expression;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Use <immutable-runtime-directory> <normal|reentry|throw>-<fe|fce|object>.");
        var runtime = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(runtime, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        return Run(args[1]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(string name)
    {
        var parts = name.Split('-');
        if (parts.Length != 2 || parts[0] is not ("normal" or "reentry" or "throw") || parts[1] is not ("fe" or "fce" or "object"))
            throw new ArgumentException("Unknown lifetime case: " + name);
        var hook = typeof(ContentControl).GetMethod("OnContentChanged", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(object), typeof(object)]);
        if (parts[0] != "normal" && hook is null)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, reason = "Protected OnContentChanged hook is absent in this closure." }));
            return 0;
        }
        var factory = parts[0] == "normal" ? static () => new ContentControl() : CreateFactory(hook!);
        var ownerThread = Environment.CurrentManagedThreadId;
        var targets = RetireContent(parts[0], parts[1], factory, hook is not null);
        CollectBounded();
        var retiredContentReleased = !targets.Content.IsAlive;
        var replacementReleased = targets.Replacement is null || !targets.Replacement.IsAlive;
        var ownerKeptAlive = targets.OwnerWeak.IsAlive && targets.Owner is not null;
        var ownerUsable = CheckFurtherMutation(targets);
        GC.KeepAlive(targets.Owner);
        ReleaseOwner(targets);
        CollectBounded();
        var ownerReleased = !targets.OwnerWeak.IsAlive;
        var coherent = targets.Coherent && retiredContentReleased && replacementReleased && ownerKeptAlive && ownerUsable && ownerReleased
            && ownerThread == Environment.CurrentManagedThreadId && ContentCallbacks.Armed == false && ContentCallbacks.Trigger is null && ContentCallbacks.Replacement is null && ContentCallbacks.Failure is null;
        Console.WriteLine(JsonSerializer.Serialize(new { name, measured = true, hookAvailable = hook is not null, targets.HookCalls, targets.HookFailureIdentity, targets.LogicalOwnershipChecked, retiredContentReleased, replacementReleased, ownerKeptAlive, ownerUsable, ownerReleased, ownerThread, collectionRoundsPerPhase = 3, coherent, result = coherent ? 31 : 0 }));
        return coherent ? 0 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Targets RetireContent(string mode, string kind, Func<ContentControl> factory, bool logicalOwnershipAvailable)
    {
        var owner = factory();
        object content = kind switch { "fe" => new FrameworkElement(), "fce" => new Run("retired inline"), _ => new object() };
        object? replacement = mode == "reentry" ? new FrameworkElement() : null;
        var marker = new InvalidOperationException("Observed content hook failure.");
        var contentWeak = new WeakReference(content);
        var replacementWeak = replacement is null ? null : new WeakReference(replacement);
        var coherent = true;
        var hookFailureIdentity = false;
        ContentCallbacks.Mode = mode;
        ContentCallbacks.Trigger = content;
        ContentCallbacks.Replacement = replacement;
        ContentCallbacks.Failure = marker;
        ContentCallbacks.Armed = mode != "normal";
        Interlocked.Exchange(ref ContentCallbacks.Calls, 0);
        try
        {
            try { owner.Content = content; }
            catch (Exception error)
            {
                hookFailureIdentity = ReferenceEquals(error, marker);
                coherent &= mode == "throw" && hookFailureIdentity;
            }
            var expected = mode == "reentry" ? replacement : content;
            coherent &= ReferenceEquals(owner.Content, expected) && (mode != "throw" || hookFailureIdentity);
            if (logicalOwnershipAvailable)
            {
                coherent &= ParentMatches(expected, owner);
                if (mode == "reentry") coherent &= ParentMatches(content, null);
            }
        }
        finally
        {
            ContentCallbacks.Armed = false;
            ContentCallbacks.Trigger = null;
            ContentCallbacks.Replacement = null;
            ContentCallbacks.Failure = null;
        }
        owner.Content = null;
        coherent &= owner.Content is null;
        if (logicalOwnershipAvailable) coherent &= ParentMatches(content, null) && ParentMatches(replacement, null);
        var calls = Volatile.Read(ref ContentCallbacks.Calls);
        if (mode == "reentry") coherent &= calls == 3;
        if (mode == "throw") coherent &= calls == 2;
        return new Targets { Owner = owner, OwnerWeak = new WeakReference(owner), Content = contentWeak, Replacement = replacementWeak, Coherent = coherent, HookCalls = calls, HookFailureIdentity = hookFailureIdentity, LogicalOwnershipChecked = logicalOwnershipAvailable };
    }

    private static bool ParentMatches(object? content, ContentControl? owner) => content switch
    {
        FrameworkElement element => ReferenceEquals(element.Parent, owner),
        FrameworkContentElement element => ReferenceEquals(element.Parent, owner),
        _ => true
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CheckFurtherMutation(Targets targets)
    {
        var owner = targets.Owner!;
        var next = new object();
        owner.Content = next;
        var coherent = ReferenceEquals(owner.Content, next);
        owner.Content = null;
        return coherent && owner.Content is null;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseOwner(Targets targets) => targets.Owner = null;

    private static void CollectBounded()
    {
        for (var round = 0; round < 3; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    private static Func<ContentControl> CreateFactory(MethodInfo hook)
    {
        if (!hook.IsFamily || !hook.IsVirtual || hook.IsFinal || hook.ReturnType != typeof(void))
            throw new InvalidOperationException("OnContentChanged does not expose the expected protected virtual slot.");
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new("ObservedContentLifetime"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("ObservedContentLifetime").DefineType("ObservedContentLifetimeOwner", TypeAttributes.Public | TypeAttributes.Sealed, typeof(ContentControl));
        _ = type.DefineDefaultConstructor(MethodAttributes.Public);
        var method = type.DefineMethod(hook.Name, MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig, typeof(void), [typeof(object), typeof(object)]);
        var il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Call, hook);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Call, typeof(ContentCallbacks).GetMethod(nameof(ContentCallbacks.After))!);
        il.Emit(OpCodes.Ret);
        type.DefineMethodOverride(method, hook);
        var generated = type.CreateType()!;
        return Expression.Lambda<Func<ContentControl>>(Expression.Convert(Expression.New(generated), typeof(ContentControl))).Compile();
    }

    private sealed class Targets
    {
        internal ContentControl? Owner;
        internal required WeakReference OwnerWeak;
        internal required WeakReference Content;
        internal WeakReference? Replacement;
        internal bool Coherent;
        internal int HookCalls;
        internal bool HookFailureIdentity;
        internal bool LogicalOwnershipChecked;
    }
}

public static class ContentCallbacks
{
    public static string Mode = "normal";
    public static object? Trigger;
    public static object? Replacement;
    public static Exception? Failure;
    public static bool Armed;
    public static int Calls;

    public static void After(ContentControl owner, object? oldContent, object? newContent)
    {
        Interlocked.Increment(ref Calls);
        if (!Armed || !ReferenceEquals(newContent, Trigger)) return;
        Armed = false;
        if (Mode == "reentry") owner.Content = Replacement;
        else if (Mode == "throw") throw Failure!;
        GC.KeepAlive(oldContent);
    }
}
