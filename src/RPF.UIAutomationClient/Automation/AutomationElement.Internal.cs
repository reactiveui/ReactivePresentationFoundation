// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/AutomationElement.cs.
using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using MS.Internal.Automation;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>The parts of the automation element that read from providers and fill caches.</summary>
public sealed partial class AutomationElement
{
    /// <summary>The divisor that finds the middle of a side.</summary>
    private const double HalfDivisor = 2;

    /// <summary>Gets the provider the element presents.</summary>
    internal IRawElementProviderSimple Provider => _provider;

    /// <summary>Creates an element for a provider, without cached information.</summary>
    /// <param name="provider">The provider, or null.</param>
    /// <returns>The element, or null when there is no provider.</returns>
    internal static AutomationElement FromProvider(IRawElementProviderSimple provider) => provider is null ? null : new(provider, true, null);

    /// <summary>Creates an element for a provider with the information a cache request asks for.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="request">The request.</param>
    /// <returns>The element.</returns>
    internal static AutomationElement CreateCached(IRawElementProviderSimple provider, CacheRequest request)
    {
        AutomationElement element = new(provider, request.AutomationElementMode != AutomationElementMode.None, new());
        element.PopulateCache(request, request.TreeScope, null);
        return element;
    }

    /// <summary>Gets the default value of a property.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The value that a property has when its provider does not support it.</returns>
    internal static object DefaultOf(AutomationProperty property) =>
        Schema.TryGetProperty(property, out var info) ? info.DefaultValue : throw new ArgumentException("The property is not known to the automation client.", nameof(property));

    /// <summary>Reads the current value of a property from the provider.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The value as the client API returns it, or null when the provider does not support the property.</returns>
    internal object ReadLive(AutomationProperty property)
    {
        if (!Schema.TryGetProperty(property, out var info))
        {
            throw new ArgumentException("The property is not known to the automation client.", nameof(property));
        }

        if (property.Id == AutomationElementIdentifiers.RuntimeIdProperty.Id)
        {
            return ReadRuntimeId();
        }

        if (Schema.FindPatternByAvailability(property) is { } availability)
        {
            return _provider.GetPatternProvider(availability.Pattern.Id) is not null;
        }

        var raw = ReadRawOrPatternValue(property);
        if (property.Id == AutomationElementIdentifiers.LocalizedControlTypeProperty.Id && raw is null or "")
        {
            return (ReadLive(AutomationElementIdentifiers.ControlTypeProperty) as ControlType)?.LocalizedControlType;
        }

        return raw is null ? null : Schema.Convert(info, raw);
    }

    /// <summary>Creates the object of a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="cached">Whether the object reads from the cache.</param>
    /// <returns>The pattern object, or null when the provider does not support the pattern.</returns>
    internal BasePattern CreatePattern(AutomationPattern pattern, bool cached) =>
        _provider.GetPatternProvider(pattern.Id) is { } patternProvider ? PatternFactory.Create(pattern, this, patternProvider, cached) : null;

    /// <summary>Reads the value of a property of a pattern, from the cache or from the provider.</summary>
    /// <param name="property">The property.</param>
    /// <param name="cached">Whether to read from the cache.</param>
    /// <returns>The value.</returns>
    internal object GetPatternValue(AutomationProperty property, bool cached) => cached ? GetCachedPropertyValue(property) : GetCurrentPropertyValue(property);

    /// <summary>Throws when the element cannot read from its provider.</summary>
    internal void RequireLive()
    {
        if (_live)
        {
            return;
        }

        throw new InvalidOperationException("The element was returned in the mode None and has no reference to the user interface element.");
    }

    /// <summary>Throws when no cache request stored information with the element.</summary>
    private void RequireCache()
    {
        if (_cache is not null)
        {
            return;
        }

        throw new InvalidOperationException("No cache request stored information with the element.");
    }

    /// <summary>Throws when the arguments of a search are invalid.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="condition">The condition.</param>
    private void ValidateSearch(TreeScope scope, Condition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        if (scope == 0 || (scope & ~(TreeScope.Subtree | TreeScope.Parent | TreeScope.Ancestors)) != 0)
        {
            throw new ArgumentException("The scope must combine the members of TreeScope.", nameof(scope));
        }

        RequireLive();
    }

    /// <summary>Reads the value of a property from the provider, or from the pattern interface when the property belongs to a pattern.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The value, or null when the provider does not support the property.</returns>
    private object ReadRawOrPatternValue(AutomationProperty property)
    {
        var raw = _provider.GetPropertyValue(property.Id);
        if (ReferenceEquals(raw, NotSupported))
        {
            raw = null;
        }

        if (raw is not null || Schema.FindPatternOfProperty(property) is not { } owner || _provider.GetPatternProvider(owner.Pattern.Id) is not { } patternProvider)
        {
            return raw;
        }

        _ = PatternPropertyReader.TryRead(property, patternProvider, out raw);
        return raw;
    }

    /// <summary>Reads the runtime identifier from the provider.</summary>
    /// <returns>The identifier.</returns>
    private int[] ReadRuntimeId() =>
        _provider is IRawElementProviderFragment fragment && fragment.GetRuntimeId() is { } id
            ? id
            : [AutomationInteropProvider.AppendRuntimeId, RuntimeHelpers.GetHashCode(_provider)];

    /// <summary>Reads the runtime identifier from the cache.</summary>
    /// <returns>The identifier.</returns>
    private int[] ReadCachedRuntimeId()
    {
        RequireCache();
        return _cache.TryGetProperty(RuntimeIdProperty, out var value) && value is int[] id ? id : throw new InvalidOperationException("The runtime identifier is not cached.");
    }

    /// <summary>Stores the information a cache request asks for.</summary>
    /// <param name="request">The request.</param>
    /// <param name="scope">The part of the tree to cache, starting at this element.</param>
    /// <param name="parent">The element whose children are being cached, or null.</param>
    private void PopulateCache(CacheRequest request, TreeScope scope, AutomationElement parent)
    {
        _cache.Parent = parent;
        var properties = request.RequestedProperties;
        for (var index = 0; index < properties.Count; index++)
        {
            _cache.SetProperty(properties[index], ReadLive(properties[index]));
        }

        var patterns = request.RequestedPatterns;
        for (var index = 0; index < patterns.Count; index++)
        {
            CachePattern(patterns[index]);
        }

        if ((scope & (TreeScope.Children | TreeScope.Descendants)) == 0)
        {
            return;
        }

        _cache.SetChildren(CacheChildren(request, scope));
    }

    /// <summary>Stores a pattern and its properties.</summary>
    /// <param name="pattern">The pattern.</param>
    private void CachePattern(AutomationPattern pattern)
    {
        if (Schema.FindPattern(pattern) is not { } info)
        {
            return;
        }

        _cache.SetProperty(info.AvailableProperty, ReadLive(info.AvailableProperty));
        var created = CreatePattern(pattern, true);
        _cache.SetPattern(pattern, created);
        if (created is null)
        {
            return;
        }

        for (var index = 0; index < info.Properties.Length; index++)
        {
            _cache.SetProperty(info.Properties[index], ReadLive(info.Properties[index]));
        }
    }

    /// <summary>Creates the cached children of the element.</summary>
    /// <param name="request">The request.</param>
    /// <param name="scope">The scope of the request at this element.</param>
    /// <returns>The children in the view of the request.</returns>
    private List<AutomationElement> CacheChildren(CacheRequest request, TreeScope scope)
    {
        var childScope = (scope & TreeScope.Descendants) != 0 ? TreeScope.Element | TreeScope.Descendants : TreeScope.Element;
        var live = request.AutomationElementMode != AutomationElementMode.None;
        List<AutomationElement> children = [];
        for (var child = ElementTree.FilteredChild(_provider, true, request.TreeFilter); child is not null; child = ElementTree.FilteredSibling(child, true, request.TreeFilter))
        {
            AutomationElement element = new(child, live, new());
            element.PopulateCache(request, childScope, this);
            children.Add(element);
        }

        return children;
    }
}
