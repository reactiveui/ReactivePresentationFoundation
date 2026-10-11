using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Expression = System.Linq.Expressions.Expression;

internal static class Program
{
    private const int Warmup = 128;
    private const int Iterations = 4096;
    private static object? _sink;

    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ArgumentException("Use <immutable-runtime-directory> <case-name>.");
        }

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
        if (name == "foreign-thread")
        {
            return CheckForeignThread();
        }

        ContentControl owner = name.StartsWith("user-", StringComparison.Ordinal) ? new UserControl() : new ContentControl();
        var payload = new object();
        var other = new object();
        const string Text = "content observer text";
        Action operation;
        Func<bool> coherent;
        var virtualDispatch = name is "virtual-child-object-add-clear" or "virtual-text-add-clear";
        var textDispatch = name.EndsWith("text-add-clear", StringComparison.Ordinal);
        if (name is "markup-child-object-add-clear" or "markup-text-add-clear" || virtualDispatch)
        {
            if (owner is not IAddChild)
            {
                Console.WriteLine(JsonSerializer.Serialize(new { name, measured = false, reason = "ContentControl does not implement IAddChild in this closure." }));
                return 0;
            }

            if (virtualDispatch)
            {
                owner = CreateVirtualOwner();
            }

            var markup = (IAddChild)owner;
            object expected = textDispatch ? Text : payload;
            operation = textDispatch
                ? () => { markup.AddText(Text); _sink = owner.Content; markup.AddChild(null!); }
                : () => { markup.AddChild(payload); _sink = owner.Content; markup.AddChild(null!); };
            coherent = () => ReferenceEquals(_sink, expected) && owner.Content is null;
        }
        else
        {
            switch (name)
            {
                case "content-construction":
                    operation = static () => _sink = new ContentControl();
                    coherent = static () => _sink is ContentControl;
                    break;
                case "user-construction":
                    operation = static () => _sink = new UserControl();
                    coherent = static () => _sink is UserControl;
                    break;
                case "content-object-set-clear":
                case "user-object-set-clear":
                    operation = () => { owner.Content = payload; _sink = owner.Content; owner.Content = null; };
                    coherent = () => ReferenceEquals(_sink, payload) && owner.Content is null;
                    break;
                case "content-string-set-clear":
                case "user-string-set-clear":
                    operation = () => { owner.Content = Text; _sink = owner.Content; owner.Content = null; };
                    coherent = () => ReferenceEquals(_sink, Text) && owner.Content is null;
                    break;
                case "content-object-replacement":
                case "user-object-replacement":
                    owner.Content = payload;
                    operation = () => { owner.Content = other; owner.Content = payload; _sink = owner.Content; };
                    coherent = () => ReferenceEquals(_sink, payload) && ReferenceEquals(owner.Content, payload);
                    break;
                case "content-warm-read":
                case "user-warm-read":
                    owner.Content = payload;
                    operation = () => _sink = owner.Content;
                    coherent = () => ReferenceEquals(_sink, payload) && ReferenceEquals(owner.Content, payload);
                    break;
                case "allocation-gc-positive-control":
                    operation = static () => _sink = new byte[65536];
                    coherent = static () => _sink is byte[] { Length: 65536 };
                    break;
                default:
                    throw new ArgumentException("Unknown case: " + name);
            }
        }

        for (var index = 0; index < Warmup; index++)
        {
            operation();
        }

        if (!coherent())
        {
            throw new InvalidOperationException("Warmup content coherence failed.");
        }

        var thread = Environment.CurrentManagedThreadId;
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++)
        {
            operation();
        }

        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var collections0 = GC.CollectionCount(0) - gen0;
        var valid = coherent() && thread == Environment.CurrentManagedThreadId;
        if (virtualDispatch)
        {
            valid &= DispatchCounts.ChildCalls == 2 * (Warmup + Iterations)
                && DispatchCounts.TextCalls == (textDispatch ? Warmup + Iterations : 0);
        }

        if (name == "allocation-gc-positive-control")
        {
            valid &= allocated >= (long)Iterations * 65536 && collections0 > 0;
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            name, measured = true, ownerType = owner.GetType().FullName, warmup = Warmup, iterations = Iterations,
            allocatedBytes = allocated, bytesPerOperation = (double)allocated / Iterations,
            gen0 = collections0, gen1 = GC.CollectionCount(1) - gen1, gen2 = GC.CollectionCount(2) - gen2,
            elapsedTicks = elapsed, stopwatchFrequency = Stopwatch.Frequency, thread,
            childOverrideCalls = DispatchCounts.ChildCalls, textOverrideCalls = DispatchCounts.TextCalls,
            coherent = valid, result = valid ? 31 : 0
        }));
        GC.KeepAlive(owner);
        return valid ? 0 : 1;
    }

    private static ContentControl CreateVirtualOwner()
    {
        var child = typeof(ContentControl).GetMethod("AddChild", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(object)]);
        var text = typeof(ContentControl).GetMethod("AddText", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(string)]);
        if (child is null || text is null || !child.IsFamily || !text.IsFamily || !child.IsVirtual || !text.IsVirtual
            || child.IsFinal || text.IsFinal || child.ReturnType != typeof(void) || text.ReturnType != typeof(void))
        {
            throw new InvalidOperationException("IAddChild is present without the required protected virtual hooks.");
        }

        var assembly = AssemblyBuilder.DefineDynamicAssembly(new("ObservedContentDispatch"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("ObservedContentDispatch").DefineType(
            "ObservedContentControl", TypeAttributes.Public | TypeAttributes.Sealed, typeof(ContentControl));
        _ = type.DefineDefaultConstructor(MethodAttributes.Public);
        DefineOverride(type, child, nameof(DispatchCounts.ChildCalls));
        DefineOverride(type, text, nameof(DispatchCounts.TextCalls));
        var generated = type.CreateType() ?? throw new InvalidOperationException("The dispatch probe type could not be created.");
        var factory = Expression.Lambda<Func<ContentControl>>(Expression.Convert(Expression.New(generated), typeof(ContentControl))).Compile();
        DispatchCounts.ChildCalls = 0;
        DispatchCounts.TextCalls = 0;
        return factory();
    }

    private static void DefineOverride(TypeBuilder type, MethodInfo method, string counterName)
    {
        var counter = typeof(DispatchCounts).GetField(counterName) ?? throw new InvalidOperationException("A dispatch counter is unavailable.");
        var implementation = type.DefineMethod(method.Name, MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig,
            typeof(void), [method.GetParameters()[0].ParameterType]);
        var il = implementation.GetILGenerator();
        il.Emit(OpCodes.Ldsfld, counter);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Add);
        il.Emit(OpCodes.Stsfld, counter);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, method);
        il.Emit(OpCodes.Ret);
        type.DefineMethodOverride(implementation, method);
    }

    private static int CheckForeignThread()
    {
        var observations = new List<object>();
        var valid = true;
        var owner = new ContentControl();
        var sentinel = new object();
        owner.Content = sentinel;
        valid &= Check("property", owner, () => owner.Content = new object(), sentinel, observations);
        if (owner is IAddChild markup)
        {
            valid &= Check("interface-child", owner, () => markup.AddChild(new object()), sentinel, observations);
            valid &= Check("interface-text", owner, () => markup.AddText("foreign"), sentinel, observations);
            var derived = CreateVirtualOwner();
            derived.Content = sentinel;
            var overridden = (IAddChild)derived;
            valid &= Check("virtual-child", derived, () => overridden.AddChild(new object()), sentinel, observations);
            valid &= Check("virtual-text", derived, () => overridden.AddText("foreign"), sentinel, observations);
            valid &= DispatchCounts.ChildCalls == 0 && DispatchCounts.TextCalls == 0;
        }
        else
        {
            observations.Add(new { name = "interface-and-virtual", measured = false, reason = "ContentControl does not implement IAddChild." });
        }

        Console.WriteLine(JsonSerializer.Serialize(new { name = "foreign-thread", observations, childOverrideCalls = DispatchCounts.ChildCalls,
            textOverrideCalls = DispatchCounts.TextCalls, coherent = valid, result = valid ? 31 : 0 }));
        return valid ? 0 : 1;
    }

    private static bool Check(string name, ContentControl owner, Action mutation, object sentinel, List<object> observations)
    {
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try { mutation(); }
            catch (Exception error) { failure = error; }
        }) { IsBackground = true };
        worker.Start();
        var completed = worker.Join(TimeSpan.FromSeconds(10));
        var valid = completed && failure is InvalidOperationException && ReferenceEquals(owner.Content, sentinel);
        observations.Add(new { name, completed, error = failure?.GetType().FullName, coherent = valid });
        return valid;
    }
}

public static class DispatchCounts
{
    public static int ChildCalls;
    public static int TextCalls;
}
