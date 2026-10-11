// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Preserves style application failure and request authority through restoration.</content>
public partial class FrameworkElement
{
    /// <summary>Retains rejected literal setters until their actual sealed definition or value changes.</summary>
    private Dictionary<DependencyProperty, RejectedStyleSetter>? _rejectedStyleSetters;

    /// <summary>Publishes actual implicit styles without manufacturing an assignment for a miss or null entry.</summary>
    /// <param name="style">The selected style.</param>
    /// <param name="styleIsLocal">Whether an explicit local assignment owns the public style.</param>
    private void PublishSelectedStyle(Style? style, bool styleIsLocal)
    {
        if (styleIsLocal || style is not null)
        {
            SetStyleValue(StyleProperty, style, styleIsLocal ? BaseValueSourceInternal.Style : BaseValueSourceInternal.ImplicitReference);
            return;
        }

        if (ReadStoredStyleValueSource(StyleProperty) == BaseValueSourceInternal.Unknown)
        {
            return;
        }

        ClearStyleValue(StyleProperty);
    }

    /// <summary>Applies a native style setter without retrying a previously rejected unchanged definition during unrelated resource refresh.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The selected definition value.</param>
    private void ApplyNativeStyleSetter(DependencyProperty property, object? value)
    {
        var source = _themeStyleProperties?.Contains(property) == true ? BaseValueSourceInternal.ThemeStyle : BaseValueSourceInternal.Style;
        if (_rejectedStyleSetters?.TryGetValue(property, out var rejected) == true && rejected.Matches(value, source, _styleTraversal))
        {
            return;
        }

        _ = _rejectedStyleSetters?.Remove(property);
        try
        {
            SetStyleValue(property, value, source);
        }
        catch
        {
            (_rejectedStyleSetters ??= [])[property] = new(value, source, _styleTraversal);
            RetainSkippedStyleSetters(property);
            if (_styleApplication is { } application)
            {
                application.HasRejectedLiteralSetter = true;
            }

            throw;
        }
    }

    /// <summary>Preserves the unapplied remainder of a rejected sealed definition through unrelated refreshes.</summary>
    /// <param name="rejected">The first setter whose application failed.</param>
    private void RetainSkippedStyleSetters(DependencyProperty rejected)
    {
        var skipped = false;
        foreach (var pair in _styleSetterValues)
        {
            if (skipped)
            {
                var source = _themeStyleProperties?.Contains(pair.Key) == true ? BaseValueSourceInternal.ThemeStyle : BaseValueSourceInternal.Style;
                _rejectedStyleSetters![pair.Key] = new(pair.Value, source, _styleTraversal);
            }

            skipped |= ReferenceEquals(pair.Key, rejected);
        }
    }

    /// <summary>Releases rejection history for properties no longer supplied by the selected definition.</summary>
    /// <param name="values">The current style values.</param>
    private void ClearStaleRejectedStyleSetters(Dictionary<DependencyProperty, object?> values)
    {
        if (_rejectedStyleSetters is not { Count: > 0 } rejected)
        {
            return;
        }

        foreach (var property in new List<DependencyProperty>(rejected.Keys))
        {
            if (!values.ContainsKey(property))
            {
                _ = rejected.Remove(property);
            }
        }
    }

    /// <summary>Restores a previous style when new trigger evaluation fails.</summary>
    /// <param name="value">The new local style.</param>
    /// <param name="validated">Whether the dependency-property validator already accepted the value.</param>
    private void SetLocalStyle(object? value, bool validated = false)
    {
        var previous = ReadExplicitResourceStyle();
        var wasLocal = HasLocalValue(StyleProperty);
        var request = ++_styleRequest;
        var previousApplication = _styleApplication;
        var application = new StyleApplication();
        _styleApplication = application;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            PublishLocalStyle(value, validated);
            if (!_resourcesResolved || _resourceVersion != ResourceDictionary.GetVersion() || HasInvalidResourceExpression)
            {
                RefreshResources();
            }
        }
        catch (Exception exception)
        {
            failure = application.RetirementFailure ?? Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            if (application.HasRejectedLiteralSetter && request == _styleRequest)
            {
                _resourcesResolved = true;
                _resourceVersion = application.ResourceVersion;
            }
            else
            {
                RestoreFailedStyle(previous, wasLocal, request, ref failure);
            }
        }
        finally
        {
            _styleApplication = previousApplication;
        }

        (failure ?? application.RetirementFailure)?.Throw();
    }

    /// <summary>Restores only the current failed request while preserving its original failure.</summary>
    /// <param name="previous">The previous style.</param>
    /// <param name="wasLocal">Whether the previous style was local.</param>
    /// <param name="request">The failed request revision.</param>
    /// <param name="failure">The original or first failure.</param>
    private void RestoreFailedStyle(object? previous, bool wasLocal, ulong request, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (request == _styleRequest)
            {
                RestoreStyle(previous, wasLocal, request);
            }
            else
            {
                RefreshResources();
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Captures a rejected setter's immutable definition graph using reference identities only.</summary>
    /// <param name="value">The rejected definition value.</param>
    /// <param name="source">The producer.</param>
    /// <param name="definitions">The actual sealed definitions selected for this application.</param>
    private sealed class RejectedStyleSetter(object? value, BaseValueSourceInternal source, HashSet<Style> definitions)
    {
        /// <summary>Retains reference-only membership independently of subsequent style collection.</summary>
        private readonly HashSet<Style> _definitions = new(definitions, ReferenceEqualityComparer.Instance);

        /// <summary>Checks an unchanged definition without application equality or value evaluation.</summary>
        /// <param name="candidate">The selected definition value.</param>
        /// <param name="producer">The selected producer.</param>
        /// <param name="graph">The selected sealed definition graph.</param>
        /// <returns>Whether ordinary refresh must preserve the rejected entry's accepted predecessor.</returns>
        internal bool Matches(object? candidate, BaseValueSourceInternal producer, HashSet<Style> graph) =>
            source == producer && ReferenceEquals(value, candidate) && _definitions.SetEquals(graph);
    }

    /// <summary>Separates admitted style retirement failures from rejected application failures.</summary>
    private sealed class StyleApplication
    {
        /// <summary>Gets or sets whether applying a literal setter rejected its dependent property value.</summary>
        internal bool HasRejectedLiteralSetter { get; set; }

        /// <summary>Gets or sets the resource version captured for this selected definition.</summary>
        internal long ResourceVersion { get; set; }

        /// <summary>Gets or sets the first error from releasing the previous style's observations.</summary>
        internal Runtime.ExceptionServices.ExceptionDispatchInfo? RetirementFailure { get; set; }
    }
}
