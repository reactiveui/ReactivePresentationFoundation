// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Reactive.Tests;

/// <summary>Checks that every public dependency property and event of the WPF assemblies, the ribbon included, has a generated observable.</summary>
public sealed class GeneratedObservableCoverageTests
{
    /// <summary>The prefix of every observable member.</summary>
    private const string Prefix = "Observe";

    /// <summary>The suffix of a dependency property field.</summary>
    private const string PropertySuffix = "Property";

    /// <summary>The suffix of the class that holds the observables of a type.</summary>
    private const string ClassSuffix = "Observables";

    /// <summary>The root namespace of RPF's own additions, which are not part of the WPF API.</summary>
    private const string ExcludedNamespace = "RPF";

    /// <summary>The binding flags of the public static members of a type.</summary>
    private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The number of parameters of a sender and arguments handler.</summary>
    private const int SenderAndArguments = 2;

    /// <summary>Fewer dependency properties than this means the scan did not find the WPF types.</summary>
    private const int MinimumProperties = 1000;

    /// <summary>Fewer events than this means the scan did not find the WPF types.</summary>
    private const int MinimumEvents = 300;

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
                if (field.FieldType == typeof(DependencyProperty) && field.IsInitOnly && field.Name.EndsWith(PropertySuffix, StringComparison.Ordinal))
                {
                    checkedCount++;
                    AddIfMissing(missing, observables, type, Prefix + field.Name[..^PropertySuffix.Length]);
                }
            }
        }

        await Assert.That(checkedCount).IsGreaterThan(MinimumProperties);
        await Assert.That(missing).IsEmpty();
    }

    /// <summary>Every public event whose handler returns nothing and takes its values by value has an observable.</summary>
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
                if (IsObservableHandler(item.EventHandlerType!) && !HasMember(observables, type, $"{Prefix}{item.Name}Event"))
                {
                    checkedCount++;
                    AddIfMissing(missing, observables, type, Prefix + item.Name);
                }
            }
        }

        await Assert.That(checkedCount).IsGreaterThan(MinimumEvents);
        await Assert.That(missing).IsEmpty();
    }

    /// <summary>Lists the public classes and structs of the WPF assemblies outside RPF's own namespaces.</summary>
    /// <returns>The types.</returns>
    private static IEnumerable<Type> WpfTypes()
    {
        foreach (var assembly in (Assembly[])[typeof(DependencyObject).Assembly, typeof(UIElement).Assembly, typeof(FrameworkElement).Assembly, typeof(System.Windows.Controls.Ribbon.Ribbon).Assembly])
        {
            foreach (var type in assembly.GetExportedTypes())
            {
                if ((type.IsClass || type.IsValueType) && !type.IsEnum && type.Namespace is { } name && name != ExcludedNamespace
                    && !name.StartsWith($"{ExcludedNamespace}.", StringComparison.Ordinal) && !typeof(Delegate).IsAssignableFrom(type))
                {
                    yield return type;
                }
            }
        }
    }

    /// <summary>Lists the observable methods of every generated class by the namespace-qualified class name.</summary>
    /// <returns>The method names by class.</returns>
    private static Dictionary<string, HashSet<string>> ObservableMethods()
    {
        Dictionary<string, HashSet<string>> methods = [];
        foreach (var assembly in (Assembly[])[typeof(DependencyObjectExtensions).Assembly, typeof(System.Windows.Controls.Ribbon.RibbonObservables).Assembly])
        {
            foreach (var type in assembly.GetExportedTypes())
            {
                if (!type.Name.EndsWith(ClassSuffix, StringComparison.Ordinal))
                {
                    continue;
                }

                HashSet<string> names = [];
                foreach (var method in type.GetMethods(PublicStatic))
                {
                    _ = names.Add(method.Name);
                }

                methods[type.FullName!] = names;
            }
        }

        return methods;
    }

    /// <summary>Records a member that has no observable, unless the type already declares a member of that name.</summary>
    /// <param name="missing">The missing members.</param>
    /// <param name="observables">The observable methods by class.</param>
    /// <param name="type">The owner type.</param>
    /// <param name="member">The observable name.</param>
    private static void AddIfMissing(List<string> missing, Dictionary<string, HashSet<string>> observables, Type type, string member)
    {
        if (HasMember(observables, type, member) || type.GetMember(member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy).Length > 0)
        {
            return;
        }

        missing.Add($"{type.FullName}.{member}");
    }

    /// <summary>Gets whether the generated class of a type has an observable of a name.</summary>
    /// <param name="observables">The observable methods by class.</param>
    /// <param name="type">The owner type.</param>
    /// <param name="member">The observable name.</param>
    /// <returns>Whether the observable exists.</returns>
    private static bool HasMember(Dictionary<string, HashSet<string>> observables, Type type, string member) =>
        observables.TryGetValue($"{type.Namespace}.{ClassName(type)}{ClassSuffix}", out var names) && names.Contains(member);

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

    /// <summary>Gets whether a handler can be observed: it returns nothing and takes at most a sender and an argument, by value.</summary>
    /// <param name="handler">The handler delegate type.</param>
    /// <returns>Whether an observable can forward its values.</returns>
    private static bool IsObservableHandler(Type handler)
    {
        var invoke = handler.GetMethod(nameof(Action.Invoke))!;
        var parameters = invoke.GetParameters();
        return invoke.ReturnType == typeof(void)
            && parameters.Length <= SenderAndArguments
            && Array.TrueForAll(parameters, static p => !p.ParameterType.IsByRef && !p.ParameterType.IsByRefLike && !p.ParameterType.IsPointer);
    }
}
