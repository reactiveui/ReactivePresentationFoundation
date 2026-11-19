// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace RPF.Reactive.Generators;

/// <summary>The observable members generated for one type.</summary>
/// <param name="type">The type.</param>
internal sealed class OwnerModel(INamedTypeSymbol type)
{
    /// <summary>The prefix of every generated member name.</summary>
    private const string Prefix = "Observe";

    /// <summary>The suffix of an event observable whose plain name a property observable already has.</summary>
    private const string EventSuffix = "Event";

    /// <summary>The names already used by instance observables.</summary>
    private readonly HashSet<string> _instanceNames = [with(StringComparer.Ordinal)];

    /// <summary>The names already used by static observables.</summary>
    private readonly HashSet<string> _staticNames = [with(StringComparer.Ordinal)];

    /// <summary>Gets the type.</summary>
    internal INamedTypeSymbol Type { get; } = type;

    /// <summary>Gets the display name of the type.</summary>
    internal string Display { get; } = type.ToDisplayString(ObservableSourceWriter.TypeFormat);

    /// <summary>Gets the type parameter list of a generic type, such as <c>&lt;T&gt;</c>, or nothing.</summary>
    internal string TypeParameters { get; } = GenericText.ParameterList(type);

    /// <summary>Gets the constraint clauses of a generic type, or nothing.</summary>
    internal string Constraints { get; } = GenericText.ConstraintClauses(type);

    /// <summary>Gets the generated instance members.</summary>
    internal List<string> InstanceMembers { get; } = [];

    /// <summary>Gets the generated static members.</summary>
    internal List<string> StaticMembers { get; } = [];

    /// <summary>Gets whether nothing was generated for the type.</summary>
    internal bool IsEmpty => InstanceMembers.Count == 0 && StaticMembers.Count == 0;

    /// <summary>Adds the observable of a dependency property with an instance accessor.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="valueType">The property type.</param>
    /// <param name="field">The name of the dependency property field.</param>
    /// <param name="obsolete">The obsolete attribute, or null.</param>
    internal void AddInstanceProperty(string name, ITypeSymbol valueType, string field, string? obsolete)
    {
        if (ReserveInstance(Prefix + name) is not { } member)
        {
            return;
        }

        InstanceMembers.Add(ObservableSourceWriter.InstanceProperty(this, member, name, valueType, field, obsolete));
    }

    /// <summary>Adds the observable of an attached dependency property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="valueType">The property type.</param>
    /// <param name="target">The element type.</param>
    /// <param name="field">The name of the dependency property field.</param>
    /// <param name="obsolete">The obsolete attribute, or null.</param>
    internal void AddAttachedProperty(string name, ITypeSymbol valueType, ITypeSymbol target, string field, string? obsolete)
    {
        if (ReserveStatic(Prefix + name) is not { } member)
        {
            return;
        }

        StaticMembers.Add(ObservableSourceWriter.AttachedProperty(this, member, (name, valueType, target, field), obsolete));
    }

    /// <summary>Adds the observable of an instance or static event.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="isStatic">Whether the event is static.</param>
    /// <param name="shape">The handler shape.</param>
    /// <param name="obsolete">The obsolete attribute, or null.</param>
    internal void AddEvent(string name, bool isStatic, HandlerShape shape, string? obsolete)
    {
        if (isStatic && ReserveStatic(EventName(name, _staticNames)) is { } staticMember)
        {
            StaticMembers.Add(ObservableSourceWriter.StaticEvent(this, staticMember, name, shape, obsolete));
        }
        else if (!isStatic && ReserveInstance(EventName(name, _instanceNames)) is { } instanceMember)
        {
            InstanceMembers.Add(ObservableSourceWriter.InstanceEvent(this, instanceMember, name, shape, obsolete));
        }
    }

    /// <summary>Adds the observable of an attached event.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="target">The element type.</param>
    /// <param name="shape">The handler shape.</param>
    /// <param name="obsolete">The obsolete attribute, or null.</param>
    internal void AddAttachedEvent(string name, ITypeSymbol target, HandlerShape shape, string? obsolete)
    {
        if (ReserveStatic(EventName(name, _staticNames)) is not { } member)
        {
            return;
        }

        StaticMembers.Add(ObservableSourceWriter.AttachedEvent(this, member, (name, target), shape, obsolete));
    }

    /// <summary>Names an event observable, adding <c>Event</c> when a property observable already has the plain name.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="used">The names in use.</param>
    /// <returns>The member name.</returns>
    private static string EventName(string name, HashSet<string> used) => used.Contains(Prefix + name) ? $"{Prefix}{name}{EventSuffix}" : Prefix + name;

    /// <summary>Gets whether a type or one of its base types has an instance member that an extension of this name could not be called past.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name.</param>
    /// <returns>Whether the name is taken.</returns>
    private static bool HasInstanceMember(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (!member.IsStatic && member is not IMethodSymbol { Parameters.IsEmpty: false })
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Reserves an instance member name unless it is used or the type already has an instance member of that name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, or null.</returns>
    private string? ReserveInstance(string name) => !HasInstanceMember(Type, name) && _instanceNames.Add(name) ? name : null;

    /// <summary>Reserves a static member name unless it is used or the type already has a member of that name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, or null.</returns>
    private string? ReserveStatic(string name) => Type.GetMembers(name).IsEmpty && _staticNames.Add(name) ? name : null;
}
