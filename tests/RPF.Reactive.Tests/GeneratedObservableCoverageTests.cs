// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;

namespace RPF.Reactive.Tests;

/// <summary>
/// Checks that every public dependency property, routed event and CLR event of the WPF assemblies RPF ships, the ribbon and the themes
/// included, has a generated observable.
/// </summary>
public sealed class GeneratedObservableCoverageTests
{
    /// <summary>The prefix of every observable member.</summary>
    private const string Prefix = "Observe";

    /// <summary>The suffix of a dependency property field.</summary>
    private const string PropertySuffix = "Property";

    /// <summary>The suffix of a routed event field.</summary>
    private const string EventSuffix = "Event";

    /// <summary>The suffix of the class that holds the observables of a type.</summary>
    private const string ClassSuffix = "Observables";

    /// <summary>The root namespace of RPF's own additions, which are not part of the WPF API.</summary>
    private const string ExcludedNamespace = "RPF";

    /// <summary>The binding flags of the public static members of a type.</summary>
    private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Fewer dependency properties than this means the scan did not find the WPF types.</summary>
    private const int MinimumProperties = 2000;

    /// <summary>Fewer events than this means the scan did not find the WPF types.</summary>
    private const int MinimumEvents = 600;

    /// <summary>Fewer routed events than this means the scan did not find the WPF types.</summary>
    private const int MinimumRoutedEvents = 400;

    /// <summary>The WPF assemblies whose public API is observed, by assembly name.</summary>
    private static readonly string[] ObservedAssemblies =
    [
        "WindowsBase",
        "PresentationCore",
        "PresentationFramework",
        "System.Xaml",
        "ReachFramework",
        "System.Printing",
        "System.Windows.Input.Manipulations",
        "System.Windows.Controls.Ribbon",
        "PresentationFramework.Aero",
        "PresentationFramework.Aero2",
        "PresentationFramework.AeroLite",
        "PresentationFramework.Classic",
        "PresentationFramework.Luna",
        "PresentationFramework.Royale",
    ];

    /// <summary>The assemblies that hold the generated observables.</summary>
    private static readonly string[] ObservableAssemblies =
    [
        "RPF.Reactive",
        "RPF.Reactive.Ribbon",
        "RPF.Reactive.Themes.Aero",
        "RPF.Reactive.Themes.Aero2",
        "RPF.Reactive.Themes.AeroLite",
        "RPF.Reactive.Themes.Classic",
        "RPF.Reactive.Themes.Luna",
        "RPF.Reactive.Themes.Royale",
    ];

    /// <summary>Every public dependency property field has an observable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EveryDependencyPropertyIsObservable()
    {
        var observables = ObservableMethods();
        List<string> missing = [];
        var checkedCount = 0;
        foreach (var type in WpfTypes())
        {
            foreach (var field in type.GetFields(PublicStatic))
            {
                if (field.FieldType == typeof(DependencyProperty) && field.IsInitOnly && field.Name.EndsWith(PropertySuffix, StringComparison.Ordinal) && !IsObsoleteError(field))
                {
                    checkedCount++;
                    AddIfMissing(missing, observables, type, Prefix + field.Name[..^PropertySuffix.Length]);
                }
            }
        }

        await Assert.That(missing).IsEmpty();
        await Assert.That(checkedCount).IsGreaterThan(MinimumProperties);
    }

    /// <summary>Every public event, instance, static or declared by an interface, has an observable whatever its handler shape.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EveryEventIsObservable()
    {
        var observables = ObservableMethods();
        List<string> missing = [];
        var checkedCount = 0;
        foreach (var type in WpfTypes())
        {
            foreach (var item in type.GetEvents(PublicStatic | BindingFlags.Instance))
            {
                if (IsObsoleteError(item) || (type.IsValueType && !item.AddMethod!.IsStatic))
                {
                    continue;
                }

                checkedCount++;
                if (!IsEventCovered(observables, type, item))
                {
                    missing.Add($"{type.FullName}.{item.Name}");
                }
            }
        }

        await Assert.That(missing).IsEmpty();
        await Assert.That(checkedCount).IsGreaterThan(MinimumEvents);
    }

    /// <summary>Every public routed event field is observable through its CLR event or its attached add and remove methods.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EveryRoutedEventIsObservable()
    {
        var observables = ObservableMethods();
        List<string> missing = [];
        var checkedCount = 0;
        foreach (var type in WpfTypes())
        {
            foreach (var field in type.GetFields(PublicStatic))
            {
                if (field.FieldType != typeof(RoutedEvent) || !field.Name.EndsWith(EventSuffix, StringComparison.Ordinal) || IsObsoleteError(field))
                {
                    continue;
                }

                checkedCount++;
                var name = field.Name[..^EventSuffix.Length];
                if (!IsCoveredOnTypeOrBase(observables, type, name))
                {
                    missing.Add($"{type.FullName}.{field.Name}");
                }
            }
        }

        await Assert.That(missing).IsEmpty();
        await Assert.That(checkedCount).IsGreaterThan(MinimumRoutedEvents);
    }

    /// <summary>Lists the public classes, structs and interfaces of the observed assemblies outside RPF's own namespaces.</summary>
    /// <returns>The types.</returns>
    private static IEnumerable<Type> WpfTypes()
    {
        foreach (var name in ObservedAssemblies)
        {
            foreach (var type in System.Reflection.Assembly.Load(name).GetExportedTypes())
            {
                if (IsWpfType(type))
                {
                    yield return type;
                }
            }
        }
    }

    /// <summary>Gets whether a type is a class, struct or interface of the WPF API, outside RPF's own namespaces.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether its members are checked.</returns>
    private static bool IsWpfType(Type type) =>
        (type.IsClass || type.IsValueType || type.IsInterface) && !type.IsEnum && !typeof(Delegate).IsAssignableFrom(type)
        && type.Namespace is { } space && space != ExcludedNamespace && !space.StartsWith($"{ExcludedNamespace}.", StringComparison.Ordinal);

    /// <summary>Lists the observable methods of every generated class by the namespace-qualified class name.</summary>
    /// <returns>The method names by class.</returns>
    private static Dictionary<string, HashSet<string>> ObservableMethods()
    {
        Dictionary<string, HashSet<string>> methods = [];
        foreach (var name in ObservableAssemblies)
        {
            foreach (var type in System.Reflection.Assembly.Load(name).GetExportedTypes())
            {
                if (!type.Name.EndsWith(ClassSuffix, StringComparison.Ordinal))
                {
                    continue;
                }

                ref var names = ref CollectionsMarshal.GetValueRefOrAddDefault(methods, type.FullName!, out _);
                names ??= [];
                foreach (var method in type.GetMethods(PublicStatic))
                {
                    _ = names.Add(method.Name);
                }
            }
        }

        return methods;
    }

    /// <summary>Gets whether an event has an observable on its type, through an RPF member of the same name, or through the base event it overrides.</summary>
    /// <param name="observables">The observable methods by class.</param>
    /// <param name="type">The owner type.</param>
    /// <param name="item">The event.</param>
    /// <returns>Whether the event is observable.</returns>
    private static bool IsEventCovered(Dictionary<string, HashSet<string>> observables, Type type, EventInfo item)
    {
        if (HasMember(observables, type, Prefix + item.Name) || HasMember(observables, type, $"{Prefix}{item.Name}{EventSuffix}") || HasOwnMember(type, Prefix + item.Name))
        {
            return true;
        }

        var add = item.AddMethod!;
        var declaring = add.GetBaseDefinition().DeclaringType;
        return declaring is not null && declaring != type && IsCoveredOnTypeOrBase(observables, declaring, item.Name);
    }

    /// <summary>Gets whether a type or one of its base types has an observable of an event name.</summary>
    /// <param name="observables">The observable methods by class.</param>
    /// <param name="type">The type.</param>
    /// <param name="name">The event name.</param>
    /// <returns>Whether an observable exists.</returns>
    private static bool IsCoveredOnTypeOrBase(Dictionary<string, HashSet<string>> observables, Type type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (HasMember(observables, current, Prefix + name) || HasMember(observables, current, $"{Prefix}{name}{EventSuffix}") || HasOwnMember(current, Prefix + name))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Records a member that has no observable, unless the type already declares a member of that name.</summary>
    /// <param name="missing">The missing members.</param>
    /// <param name="observables">The observable methods by class.</param>
    /// <param name="type">The owner type.</param>
    /// <param name="member">The observable name.</param>
    private static void AddIfMissing(List<string> missing, Dictionary<string, HashSet<string>> observables, Type type, string member)
    {
        if (HasMember(observables, type, member) || HasOwnMember(type, member))
        {
            return;
        }

        missing.Add($"{type.FullName}.{member}");
    }

    /// <summary>Gets whether a type itself has a public member of a name, such as RPF's own <c>ButtonBase.ObserveClick()</c>.</summary>
    /// <param name="type">The type.</param>
    /// <param name="member">The member name.</param>
    /// <returns>Whether the member exists.</returns>
    private static bool HasOwnMember(Type type, string member) =>
        type.GetMember(member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy).Length > 0;

    /// <summary>Gets whether the generated class of a type has an observable of a name.</summary>
    /// <param name="observables">The observable methods by class.</param>
    /// <param name="type">The owner type.</param>
    /// <param name="member">The observable name.</param>
    /// <returns>Whether the observable exists.</returns>
    private static bool HasMember(Dictionary<string, HashSet<string>> observables, Type type, string member) =>
        observables.TryGetValue($"{type.Namespace}.{ClassName(type)}{ClassSuffix}", out var names) && names.Contains(member);

    /// <summary>Gets whether use of a member is a compile-time error, in which case no observable is generated.</summary>
    /// <param name="member">The member.</param>
    /// <returns>Whether the member is obsolete as an error.</returns>
    private static bool IsObsoleteError(MemberInfo member) => member.GetCustomAttribute<ObsoleteAttribute>() is { IsError: true };

    /// <summary>Names the generated class of a type: the names of the type and the types that contain it, without generic arity.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The class name without its suffix.</returns>
    private static string ClassName(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        name = tick < 0 ? name : name[..tick];
        return type.DeclaringType is { } outer ? ClassName(outer) + name : name;
    }
}
