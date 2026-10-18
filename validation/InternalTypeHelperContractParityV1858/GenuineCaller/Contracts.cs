// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Reflection;
using System.Windows.Markup;

// Consumer-owned overrides record abstract dispatch only. They do not implement a markup engine.
public static class InternalTypeHelperContractReferenceCallerV1858
{
    public static void VerifyAll()
    {
        var consumer = new Consumer(); // Executes the actual SDK base constructor at runtime.
        Require(consumer is InternalTypeHelper, "base assignment");
        var target = new object();
        var value = new object();
        var culture = CultureInfo.InvariantCulture;
        var property = typeof(string).GetProperty(nameof(string.Length))!;
        var eventInfo = typeof(AppDomain).GetEvent(nameof(AppDomain.ProcessExit))!;
        Action callback = static () => { };
        var handler = nameof(VerifyAll);

        consumer.Expected = [typeof(object), culture];
        Require(ReferenceEquals(consumer.CallCreateInstance(typeof(object), culture), consumer.Result), "CreateInstance result");
        ExpectSameException(consumer, () => consumer.CallCreateInstance(typeof(object), culture));

        consumer.Expected = [property, target, culture];
        Require(ReferenceEquals(consumer.CallGetPropertyValue(property, target, culture), consumer.Result), "GetPropertyValue result");
        ExpectSameException(consumer, () => consumer.CallGetPropertyValue(property, target, culture));

        consumer.Expected = [property, target, value, culture];
        consumer.CallSetPropertyValue(property, target, value, culture);
        ExpectSameException(consumer, () => consumer.CallSetPropertyValue(property, target, value, culture));

        consumer.DelegateResult = callback;
        consumer.Expected = [typeof(Action), target, handler];
        Require(ReferenceEquals(consumer.CallCreateDelegate(typeof(Action), target, handler), callback), "CreateDelegate result");
        ExpectSameException(consumer, () => consumer.CallCreateDelegate(typeof(Action), target, handler));

        consumer.Expected = [eventInfo, target, callback];
        consumer.CallAddEventHandler(eventInfo, target, callback);
        ExpectSameException(consumer, () => consumer.CallAddEventHandler(eventInfo, target, callback));
        Require(consumer.Calls == 10, "all five abstract slots entered for success and exception");

        // Oblivious signatures must carry nulls unchanged to the consumer, without invented guards.
        consumer.Expected = [null, null];
        Require(ReferenceEquals(consumer.CallCreateInstance(null!, null!), consumer.Result), "null CreateInstance arguments");
        consumer.Expected = [null, null, null];
        Require(ReferenceEquals(consumer.CallGetPropertyValue(null!, null!, null!), consumer.Result), "null GetPropertyValue arguments");
        consumer.Expected = [null, null, null, null];
        consumer.CallSetPropertyValue(null!, null!, null!, null!);
        consumer.Expected = [null, null, null];
        Require(ReferenceEquals(consumer.CallCreateDelegate(null!, null!, null!), callback), "null CreateDelegate arguments");
        consumer.CallAddEventHandler(null!, null!, null!);
        Require(consumer.Calls == 15, "null argument dispatch");

#if CALL_PROTECTED_FROM_UNRELATED_TYPE
        ((InternalTypeHelper)consumer).CreateInstance(typeof(object), culture);
#endif
        Console.WriteLine("InternalTypeHelper: SDK-derived base constructor and five protected abstract slots; 15 consumer dispatches verified.");
    }

    private static void ExpectSameException(Consumer consumer, Action action)
    {
        consumer.Throw = true;
        try
        {
            action();
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception, consumer.Failure))
        {
            return;
        }
        finally
        {
            consumer.Throw = false;
        }

        throw new InvalidOperationException("The consumer's original exception did not propagate.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Consumer : InternalTypeHelper
    {
        internal object?[] Expected { get; set; } = [];

        internal object Result { get; } = new();

        internal Delegate DelegateResult { get; set; } = null!;

        internal InvalidOperationException Failure { get; } = new("consumer exception sentinel");

        internal bool Throw { get; set; }

        internal int Calls { get; private set; }

        internal object CallCreateInstance(Type type, CultureInfo culture) => CreateInstance(type, culture);

        internal object CallGetPropertyValue(PropertyInfo propertyInfo, object target, CultureInfo culture) => GetPropertyValue(propertyInfo, target, culture);

        internal void CallSetPropertyValue(PropertyInfo propertyInfo, object target, object value, CultureInfo culture) => SetPropertyValue(propertyInfo, target, value, culture);

        internal Delegate CallCreateDelegate(Type delegateType, object target, string handler) => CreateDelegate(delegateType, target, handler);

        internal void CallAddEventHandler(EventInfo eventInfo, object target, Delegate handler) => AddEventHandler(eventInfo, target, handler);

#if WIDEN_OVERRIDE_ACCESSIBILITY
        protected internal override object CreateInstance(Type type, CultureInfo culture)
#else
        protected override object CreateInstance(Type type, CultureInfo culture)
#endif
        {
            Record(type, culture);
            return Result;
        }

        protected override object GetPropertyValue(PropertyInfo propertyInfo, object target, CultureInfo culture)
        {
            Record(propertyInfo, target, culture);
            return Result;
        }

        protected override void SetPropertyValue(PropertyInfo propertyInfo, object target, object value, CultureInfo culture) => Record(propertyInfo, target, value, culture);

        protected override Delegate CreateDelegate(Type delegateType, object target, string handler)
        {
            Record(delegateType, target, handler);
            return DelegateResult;
        }

#if !OMIT_ADD_EVENT_HANDLER
        protected override void AddEventHandler(EventInfo eventInfo, object target, Delegate handler) => Record(eventInfo, target, handler);
#endif

        private void Record(params object?[] arguments)
        {
            Require(Expected.Length == arguments.Length, "argument cardinality");
            for (var index = 0; index < arguments.Length; index++)
                Require(ReferenceEquals(Expected[index], arguments[index]), "argument identity at " + index);
            Calls++;
            if (Throw) throw Failure;
        }
    }
}
