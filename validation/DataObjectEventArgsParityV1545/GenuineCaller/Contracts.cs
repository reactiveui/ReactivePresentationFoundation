using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Windows;

public static class DataObjectEventArgsReferenceCaller
{
    private static readonly ConstructorInfo Constructor = typeof(DataObjectEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(RoutedEvent), typeof(bool) }, null)!;
    private static readonly Type ProbeType = MakeProbeType();
    private static readonly Action<DataObjectEventArgs, RoutedEvent, bool> Initialize = MakeInitializer();

    private static Type MakeProbeType()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("DataObjectEventArgsProbe"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("Probe").DefineType("Probe", TypeAttributes.Sealed | TypeAttributes.NotPublic, typeof(DataObjectEventArgs));
        // This constructor is never invoked. Initialization uses a visibility-skipping dynamic method below.
        var constructor = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, new[] { typeof(RoutedEvent), typeof(bool) });
        var il = constructor.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Call, Constructor); il.Emit(OpCodes.Ret);
        return type.CreateType()!;
    }

    private static Action<DataObjectEventArgs, RoutedEvent, bool> MakeInitializer()
    {
        var method = new DynamicMethod("InitializeProbe", typeof(void), new[] { typeof(DataObjectEventArgs), typeof(RoutedEvent), typeof(bool) }, typeof(DataObjectEventArgs), true);
        var il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Call, Constructor); il.Emit(OpCodes.Ret);
        return method.CreateDelegate<Action<DataObjectEventArgs, RoutedEvent, bool>>();
    }

    private static DataObjectEventArgs New(RoutedEvent routedEvent, bool drag)
    {
        var value = (DataObjectEventArgs)RuntimeHelpers.GetUninitializedObject(ProbeType);
        Initialize(value, routedEvent, drag);
        return value;
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    public static void Verify() { Construction(); InvalidEvents(); Cancellation(); InheritedDispatch(); }

    public static void Construction()
    {
        Check(typeof(DataObjectEventArgs).IsAbstract && typeof(DataObjectEventArgs).BaseType == typeof(RoutedEventArgs), "abstract routed base");
        Check(Constructor.IsAssembly && typeof(DataObjectEventArgs).GetConstructors().Length == 0, "internal constructor only");
        Check(Constructor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "routedEvent", "isDragDrop" }), "constructor parameter names");
        Check(new NullabilityInfoContext().Create(Constructor.GetParameters()[0]).ReadState == NullabilityState.Unknown, "oblivious constructor event");
        foreach (var name in new[] { "IsDragDrop", "CommandCancelled" })
        {
            var property = typeof(DataObjectEventArgs).GetProperty(name)!;
            Check(property.PropertyType == typeof(bool) && property.GetMethod!.IsPublic && property.SetMethod is null, "read-only bool property");
        }
        foreach (var routedEvent in new[] { DataObject.CopyingEvent, DataObject.PastingEvent, DataObject.SettingDataEvent })
        foreach (var drag in new[] { false, true })
        {
            var value = New(routedEvent, drag);
            Check(ReferenceEquals(value.RoutedEvent, routedEvent) && value.IsDragDrop == drag && !value.CommandCancelled, "initial operation state");
            Check(value.Source is null && value.OriginalSource is null && !value.Handled, "initial inherited state");
        }
    }

    public static void InvalidEvents()
    {
        var unrelated = EventManager.RegisterRoutedEvent("UnrelatedDataObjectBaseProbe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(DataObjectEventArgsReferenceCaller));
        foreach (var routedEvent in new RoutedEvent[] { null!, unrelated })
        foreach (var drag in new[] { false, true })
        {
            try { New(routedEvent, drag); throw new InvalidOperationException("missing invalid event failure"); }
            catch (ArgumentOutOfRangeException ex)
            {
                Check(ex.ParamName == "routedEvent" && ex.ActualValue is null, "canonical invalid event exception");
                Check(ex.Message == new ArgumentOutOfRangeException("routedEvent").Message, "canonical invalid event message");
            }
        }
    }

    public static void Cancellation()
    {
        foreach (var routedEvent in new[] { DataObject.CopyingEvent, DataObject.PastingEvent, DataObject.SettingDataEvent })
        foreach (var drag in new[] { false, true })
        {
            var value = New(routedEvent, drag);
            value.CancelCommand(); value.CancelCommand();
            Check(value.CommandCancelled && value.IsDragDrop == drag && !value.Handled, "sticky independent cancellation");
            value.Handled = true; value.Handled = false;
            Check(value.CommandCancelled && ReferenceEquals(value.RoutedEvent, routedEvent), "cancellation survives inherited state changes");
        }
    }

    public static void InheritedDispatch()
    {
        var method = typeof(DataObjectEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Check(method.DeclaringType == typeof(RoutedEventArgs), "no specialized base dispatch override");
        var dispatch = method.CreateDelegate<Action<RoutedEventArgs, Delegate, object>>();
        var value = New(DataObject.CopyingEvent, true); var sender = new object(); var calls = 0;
        RoutedEventHandler first = (s, e) => { Check(ReferenceEquals(s, sender) && ReferenceEquals(e, value), "inherited handler identities"); calls++; value.CancelCommand(); };
        RoutedEventHandler second = (_, e) => { Check(calls == 1 && ((DataObjectEventArgs)e).CommandCancelled, "inherited multicast order"); calls++; };
        dispatch(value, first + second, sender);
        Check(calls == 2 && value.CommandCancelled, "inherited typed handler dispatch");
    }
}
