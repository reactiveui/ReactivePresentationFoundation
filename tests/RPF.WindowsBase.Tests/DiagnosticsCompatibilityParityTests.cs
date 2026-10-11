// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using HandleOptions = System.Windows.BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailureOptions;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the PresentationTraceSources and BaseCompatibilityPreferences contracts against WPF.</summary>
[NotInParallel]
public sealed class DiagnosticsCompatibilityParityTests
{
    /// <summary>The number of Refresh calls that the notification test makes.</summary>
    private const int RefreshCallCount = 2;

    /// <summary>The number of Boolean compatibility preferences in WPF.</summary>
    private const int BooleanPropertyCount = 3;

    /// <summary>The numeric value WPF gives the Continue failure option.</summary>
    private const int ContinueValue = 0;

    /// <summary>The numeric value WPF gives the Throw failure option.</summary>
    private const int ThrowValue = 1;

    /// <summary>The numeric value WPF gives the Reset failure option.</summary>
    private const int ResetValue = 2;

    /// <summary>A failure option value outside the defined set, which WPF stores unchanged.</summary>
    private const int UndefinedOptionValue = 99;

    /// <summary>The numeric value WPF gives the Medium trace level.</summary>
    private const int MediumLevelValue = 2;

    /// <summary>The numeric value WPF gives the High trace level.</summary>
    private const int HighLevelValue = 3;

    /// <summary>Selects the public static members declared directly on a static type.</summary>
    private const BindingFlags PublicStaticDeclared = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The trace source properties of WPF.</summary>
    private static readonly string[] TraceSourcePropertyNames =
    [
        "AnimationSource",
        "DataBindingSource",
        "DependencyPropertySource",
        "DocumentsSource",
        "FreezableSource",
        "HwndHostSource",
        "MarkupSource",
        "NameScopeSource",
        "ResourceDictionarySource",
        "RoutedEventSource",
        "ShellSource",
    ];

    /// <summary>The public methods of WPF PresentationTraceSources.</summary>
    private static readonly string[] TraceSourceMethodNames = ["GetTraceLevel", "Refresh", "SetTraceLevel"];

    /// <summary>The public properties of WPF BaseCompatibilityPreferences.</summary>
    private static readonly string[] CompatibilityPropertyNames =
    [
        "FlowDispatcherSynchronizationContextPriority",
        "HandleDispatcherRequestProcessingFailure",
        "InlineDispatcherSynchronizationContextSend",
        "ReuseDispatcherSynchronizationContextInstance",
    ];

    /// <summary>The failure option names of WPF.</summary>
    private static readonly string[] FailureOptionNames = ["Continue", "Reset", "Throw"];

    /// <summary>The trace level names of WPF.</summary>
    private static readonly string[] TraceLevelNames = ["None", "Low", "Medium", "High"];

    /// <summary>Pairs each trace source with the name that WPF gives it.</summary>
    private static readonly (Func<TraceSource> Source, string Name)[] TraceSourceNames =
    [
        (static () => PresentationTraceSources.DependencyPropertySource, "System.Windows.DependencyProperty"),
        (static () => PresentationTraceSources.FreezableSource, "System.Windows.Freezable"),
        (static () => PresentationTraceSources.NameScopeSource, "System.Windows.NameScope"),
        (static () => PresentationTraceSources.RoutedEventSource, "System.Windows.RoutedEvent"),
        (static () => PresentationTraceSources.AnimationSource, "System.Windows.Media.Animation"),
        (static () => PresentationTraceSources.DataBindingSource, "System.Windows.Data"),
        (static () => PresentationTraceSources.DocumentsSource, "System.Windows.Documents"),
        (static () => PresentationTraceSources.ResourceDictionarySource, "System.Windows.ResourceDictionary"),
        (static () => PresentationTraceSources.MarkupSource, "System.Windows.Markup"),
        (static () => PresentationTraceSources.HwndHostSource, "System.Windows.Interop.HwndHost"),
        (static () => PresentationTraceSources.ShellSource, "System.Windows.Shell"),
    ];

    /// <summary>The public surface of PresentationTraceSources is a static class with exactly these members.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationTraceSourcesSurfaceMatchesWpfMetadata()
    {
        Type type = typeof(PresentationTraceSources);
        await Assert.That(type.IsAbstract && type.IsSealed).IsTrue();
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Length).IsEqualTo(0);

        PropertyInfo[] properties = type.GetProperties(PublicStaticDeclared);
        await Assert.That(NamesOf(properties)).IsEquivalentTo(TraceSourcePropertyNames);
        await Assert.That(AllTraceSourcesAreReadOnly(properties)).IsTrue();

        MethodInfo[] methods = PublicMethods(type);
        await Assert.That(NamesOf(methods)).IsEquivalentTo(TraceSourceMethodNames);
        await Assert.That(Signature(type.GetMethod("GetTraceLevel", PublicStaticDeclared)!))
            .IsEqualTo("System.Diagnostics.PresentationTraceLevel GetTraceLevel(System.Object)");
        await Assert.That(Signature(type.GetMethod("SetTraceLevel", PublicStaticDeclared)!))
            .IsEqualTo("System.Void SetTraceLevel(System.Object, System.Diagnostics.PresentationTraceLevel)");
        await Assert.That(Signature(type.GetMethod("Refresh", PublicStaticDeclared)!)).IsEqualTo("System.Void Refresh()");

        FieldInfo[] fields = type.GetFields(PublicStaticDeclared);
        await Assert.That(fields.Length).IsEqualTo(1);
        await Assert.That(fields[0].Name).IsEqualTo("TraceLevelProperty");
        await Assert.That(fields[0].IsInitOnly && fields[0].FieldType == typeof(DependencyProperty)).IsTrue();
    }

    /// <summary>The public surface of BaseCompatibilityPreferences is a static class with four read-write members and one nested enum.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseCompatibilityPreferencesSurfaceMatchesWpfMetadata()
    {
        Type type = typeof(BaseCompatibilityPreferences);
        await Assert.That(type.IsAbstract && type.IsSealed).IsTrue();

        PropertyInfo[] properties = type.GetProperties(PublicStaticDeclared);
        await Assert.That(NamesOf(properties)).IsEquivalentTo(CompatibilityPropertyNames);
        await Assert.That(AllReadWrite(properties)).IsTrue();
        await Assert.That(type.GetProperty("HandleDispatcherRequestProcessingFailure", PublicStaticDeclared)!.PropertyType).IsEqualTo(typeof(HandleOptions));
        await Assert.That(CountOfPropertyType(properties, typeof(bool))).IsEqualTo(BooleanPropertyCount);

        Type[] nested = type.GetNestedTypes(BindingFlags.Public);
        await Assert.That(nested.Length).IsEqualTo(1);
        await Assert.That(nested[0]).IsEqualTo(typeof(HandleOptions));
        await Assert.That(Enum.GetUnderlyingType(typeof(HandleOptions))).IsEqualTo(typeof(int));
        await Assert.That(Enum.GetNames<HandleOptions>()).IsEquivalentTo(FailureOptionNames);
        await Assert.That(ValueOf(HandleOptions.Continue)).IsEqualTo(ContinueValue);
        await Assert.That(ValueOf(HandleOptions.Throw)).IsEqualTo(ThrowValue);
        await Assert.That(ValueOf(HandleOptions.Reset)).IsEqualTo(ResetValue);
    }

    /// <summary>PresentationTraceLevel keeps the WPF names and values None through High.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresentationTraceLevelMatchesWpfEnumValues()
    {
        await Assert.That(Enum.GetUnderlyingType(typeof(PresentationTraceLevel))).IsEqualTo(typeof(int));
        await Assert.That(Enum.GetNames<PresentationTraceLevel>()).IsEquivalentTo(TraceLevelNames);
        await Assert.That(ValueOf(PresentationTraceLevel.None)).IsEqualTo(0);
        await Assert.That(ValueOf(PresentationTraceLevel.Low)).IsEqualTo(1);
        await Assert.That(ValueOf(PresentationTraceLevel.Medium)).IsEqualTo(MediumLevelValue);
        await Assert.That(ValueOf(PresentationTraceLevel.High)).IsEqualTo(HighLevelValue);
    }

    /// <summary>The TraceLevel dependency property is a read-write attached property owned by PresentationTraceSources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraceLevelPropertyIsAttachedToPresentationTraceSources()
    {
        DependencyProperty property = PresentationTraceSources.TraceLevelProperty;
        await Assert.That(property.Name).IsEqualTo("TraceLevel");
        await Assert.That(property.OwnerType).IsEqualTo(typeof(PresentationTraceSources));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(PresentationTraceLevel));
        await Assert.That(property.ReadOnly).IsFalse();
    }

    /// <summary>Elements without a level read None, and a null element is ignored by both accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraceLevelDefaultsToNoneAndIgnoresNullElements()
    {
        object element = new();
        await Assert.That(PresentationTraceSources.GetTraceLevel(element)).IsEqualTo(PresentationTraceLevel.None);
        await Assert.That(PresentationTraceSources.GetTraceLevel(null)).IsEqualTo(PresentationTraceLevel.None);

        Exception? captured = Capture(static () => PresentationTraceSources.SetTraceLevel(null, PresentationTraceLevel.High));
        await Assert.That(captured).IsNull();
        await Assert.That(PresentationTraceSources.GetTraceLevel(null)).IsEqualTo(PresentationTraceLevel.None);
    }

    /// <summary>Each element keeps its own level, replacing a value overwrites it, and a level of None or below removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraceLevelRoundTripsPerElementAndNoneRemovesTheValue()
    {
        object first = new();
        object second = new();
        object unset = new();

        PresentationTraceSources.SetTraceLevel(first, PresentationTraceLevel.Low);
        PresentationTraceSources.SetTraceLevel(second, PresentationTraceLevel.High);
        await Assert.That(PresentationTraceSources.GetTraceLevel(first)).IsEqualTo(PresentationTraceLevel.Low);
        await Assert.That(PresentationTraceSources.GetTraceLevel(second)).IsEqualTo(PresentationTraceLevel.High);
        await Assert.That(PresentationTraceSources.GetTraceLevel(unset)).IsEqualTo(PresentationTraceLevel.None);

        PresentationTraceSources.SetTraceLevel(first, PresentationTraceLevel.None);
        await Assert.That(PresentationTraceSources.GetTraceLevel(first)).IsEqualTo(PresentationTraceLevel.None);
        await Assert.That(PresentationTraceSources.GetTraceLevel(second)).IsEqualTo(PresentationTraceLevel.High);

        // WPF removes the value for any level that is not greater than None.
        PresentationTraceSources.SetTraceLevel(second, (PresentationTraceLevel)(-1));
        await Assert.That(PresentationTraceSources.GetTraceLevel(second)).IsEqualTo(PresentationTraceLevel.None);

        PresentationTraceSources.SetTraceLevel(unset, PresentationTraceLevel.Low);
        PresentationTraceSources.SetTraceLevel(unset, PresentationTraceLevel.Medium);
        await Assert.That(PresentationTraceSources.GetTraceLevel(unset)).IsEqualTo(PresentationTraceLevel.Medium);
    }

    /// <summary>The accessors use their own store, so the dependency property value and the stored level do not affect each other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraceLevelIsStoredSeparatelyFromTheDependencyPropertyValue()
    {
        DependencyObject element = new();
        PresentationTraceSources.SetTraceLevel(element, PresentationTraceLevel.High);
        await Assert.That(element.GetValue(PresentationTraceSources.TraceLevelProperty)).IsEqualTo(PresentationTraceLevel.None);

        element.SetValue(PresentationTraceSources.TraceLevelProperty, PresentationTraceLevel.Medium);
        await Assert.That(PresentationTraceSources.GetTraceLevel(element)).IsEqualTo(PresentationTraceLevel.High);
        await Assert.That(element.GetValue(PresentationTraceSources.TraceLevelProperty)).IsEqualTo(PresentationTraceLevel.Medium);
    }

    /// <summary>Each trace source carries the WPF name and is created once, then returned from its cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraceSourcesUseWpfNamesAndAreCreatedOnce()
    {
        foreach ((Func<TraceSource> source, string name) in TraceSourceNames)
        {
            TraceSource first = source();
            await Assert.That(first.Name).IsEqualTo(name);
            await Assert.That(source()).IsSameReferenceAs(first);
        }
    }

    /// <summary>Refresh notifies each subscriber once per call and succeeds without subscribers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshNotifiesInitializersAndAcceptsNoSubscribers()
    {
        Exception? withoutSubscribers = Capture(PresentationTraceSources.Refresh);
        await Assert.That(withoutSubscribers).IsNull();

        int notifications = 0;
        EventHandler handler = (_, _) => notifications++;
        PresentationTraceSources.TraceRefresh += handler;
        try
        {
            for (int call = 0; call < RefreshCallCount; call++)
            {
                PresentationTraceSources.Refresh();
            }
        }
        finally
        {
            PresentationTraceSources.TraceRefresh -= handler;
        }

        await Assert.That(notifications).IsEqualTo(RefreshCallCount);
    }

    /// <summary>Before any change, the compatibility preferences hold the .NET Core WPF defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibilityDefaultsMatchNetCoreWpf()
    {
        // Every test in this class restores the defaults in a finally block, so this reads the initial state.
        await Assert.That(BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance).IsFalse();
        await Assert.That(BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority).IsTrue();
        await Assert.That(BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend).IsTrue();
        await Assert.That(BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure).IsEqualTo(HandleOptions.Continue);
    }

    /// <summary>The three synchronization-context preferences read back the values written to them before sealing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SynchronizationContextPreferencesRoundTripBeforeSealing()
    {
        ResetCompatibilityPreferences();
        try
        {
            BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = true;
            BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority = false;
            BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend = false;

            await Assert.That(BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance).IsTrue();
            await Assert.That(BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority).IsFalse();
            await Assert.That(BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend).IsFalse();
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>The failure-handling preference is not sealed and stores any value without validation, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandleDispatcherRequestProcessingFailureAcceptsAnyValueWithoutSealing()
    {
        ResetCompatibilityPreferences();
        try
        {
            BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Throw;
            await Assert.That(BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure).IsEqualTo(HandleOptions.Throw);

            BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Reset;
            await Assert.That(BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure).IsEqualTo(HandleOptions.Reset);

            const HandleOptions undefined = (HandleOptions)UndefinedOptionValue;
            BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = undefined;
            await Assert.That(BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure).IsEqualTo(undefined);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>Reading any sealable preference seals all of them, and a later change is rejected with the WPF message while the value is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkReadsSealEverySealablePreferenceAndRejectChanges()
    {
        ResetCompatibilityPreferences();
        try
        {
            BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = true;
            await Assert.That(BaseCompatibilityPreferences.GetInlineDispatcherSynchronizationContextSend()).IsTrue();

            Exception? reuse = Capture(static () => BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = false);
            Exception? flow = Capture(static () => BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority = false);
            Exception? inline = Capture(static () => BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend = false);
            await Assert.That(IsSealedError(reuse, "ReuseDispatcherSynchronizationContextInstance")).IsTrue();
            await Assert.That(IsSealedError(flow, "FlowDispatcherSynchronizationContextPriority")).IsTrue();
            await Assert.That(IsSealedError(inline, "InlineDispatcherSynchronizationContextSend")).IsTrue();

            await Assert.That(BaseCompatibilityPreferences.GetReuseDispatcherSynchronizationContextInstance()).IsTrue();
            await Assert.That(BaseCompatibilityPreferences.GetFlowDispatcherSynchronizationContextPriority()).IsTrue();

            BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Throw;
            await Assert.That(BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure).IsEqualTo(HandleOptions.Throw);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>Returns the process-wide compatibility preferences to their defaults and clears the seal, so tests stay independent.</summary>
    private static void ResetCompatibilityPreferences()
    {
        // The seal is a process-wide private flag, so tests clear it directly before restoring the public values.
        typeof(BaseCompatibilityPreferences).GetField("_isSealed", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, false);
        BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = false;
        BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority = true;
        BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend = true;
        BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Continue;
    }

    /// <summary>Reports whether an exception is the WPF sealed-preference error for the named property.</summary>
    /// <param name="exception">The captured exception, or null.</param>
    /// <param name="propertyName">The preference that was changed.</param>
    /// <returns>true when the exception is an InvalidOperationException with the WPF message.</returns>
    private static bool IsSealedError(Exception? exception, string propertyName) =>
        exception is InvalidOperationException error
        && error.Message == $"The property '{propertyName}' cannot be changed. The 'BaseCompatibilityPreferences' class has been sealed.";

    /// <summary>Runs an action and returns the exception it throws, or null.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception thrown by the action, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Returns the numeric value of a failure option.</summary>
    /// <param name="option">The failure option.</param>
    /// <returns>The underlying integer.</returns>
    private static int ValueOf(HandleOptions option) => (int)option;

    /// <summary>Returns the numeric value of a trace level.</summary>
    /// <param name="level">The trace level.</param>
    /// <returns>The underlying integer.</returns>
    private static int ValueOf(PresentationTraceLevel level) => (int)level;

    /// <summary>Returns the names of the given members, in declaration order.</summary>
    /// <typeparam name="TMember">The member kind.</typeparam>
    /// <param name="members">The members to name.</param>
    /// <returns>The member names.</returns>
    private static string[] NamesOf<TMember>(TMember[] members)
        where TMember : MemberInfo
    {
        string[] names = new string[members.Length];
        for (int i = 0; i < members.Length; i++)
        {
            names[i] = members[i].Name;
        }

        return names;
    }

    /// <summary>Returns the public methods of a type that are not property accessors.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The public declared static methods.</returns>
    private static MethodInfo[] PublicMethods(Type type)
    {
        MethodInfo[] candidates = type.GetMethods(PublicStaticDeclared);
        MethodInfo[] methods = new MethodInfo[candidates.Length];
        int count = 0;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (!candidates[i].IsSpecialName)
            {
                methods[count] = candidates[i];
                count++;
            }
        }

        Array.Resize(ref methods, count);
        return methods;
    }

    /// <summary>Describes a method by its return type, name and parameter types.</summary>
    /// <param name="method">The method to describe.</param>
    /// <returns>The description.</returns>
    private static string Signature(MethodInfo method)
    {
        ParameterInfo[] parameters = method.GetParameters();
        string[] parameterTypes = new string[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            parameterTypes[i] = parameters[i].ParameterType.FullName!;
        }

        return $"{method.ReturnType.FullName} {method.Name}({string.Join(", ", parameterTypes)})";
    }

    /// <summary>Reports whether every trace source property is a read-only TraceSource.</summary>
    /// <param name="properties">The properties to check.</param>
    /// <returns>true when each property is a readable TraceSource without a setter.</returns>
    private static bool AllTraceSourcesAreReadOnly(PropertyInfo[] properties)
    {
        for (int i = 0; i < properties.Length; i++)
        {
            if (properties[i].PropertyType != typeof(TraceSource) || !properties[i].CanRead || properties[i].CanWrite)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reports whether every property has a public getter and setter.</summary>
    /// <param name="properties">The properties to check.</param>
    /// <returns>true when each property is readable and writable through public accessors.</returns>
    private static bool AllReadWrite(PropertyInfo[] properties)
    {
        for (int i = 0; i < properties.Length; i++)
        {
            if (!properties[i].CanRead || !properties[i].CanWrite || !properties[i].SetMethod!.IsPublic)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Counts the properties of a given type.</summary>
    /// <param name="properties">The properties to count.</param>
    /// <param name="propertyType">The property type to match.</param>
    /// <returns>The number of matching properties.</returns>
    private static int CountOfPropertyType(PropertyInfo[] properties, Type propertyType)
    {
        int count = 0;
        for (int i = 0; i < properties.Length; i++)
        {
            if (properties[i].PropertyType == propertyType)
            {
                count++;
            }
        }

        return count;
    }
}
