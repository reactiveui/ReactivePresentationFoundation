// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Computes trusted framework flags after their ordinary prepublication callouts.</summary>
public partial class DependencyObject
{
    /// <summary>The boxed false and true, at the index of their value, shared so that a flag change allocates no box.</summary>
    private static readonly object[] BooleanBoxes = [false, true];

    /// <summary>The factory of a flag that is set to true, shared so that the caller allocates no closure.</summary>
    private static readonly Func<DependencyObject, bool> ReturnsTrue = static _ => true;

    /// <summary>The factory of a flag that is set to false, shared so that the caller allocates no closure.</summary>
    private static readonly Func<DependencyObject, bool> ReturnsFalse = static _ => false;

    /// <summary>Sets an authorized Boolean local value to a known value.</summary>
    /// <param name="key">The authorization for a read-only Boolean property.</param>
    /// <param name="value">The value.</param>
    internal void SetDerivedReadOnlyBoolean(DependencyPropertyKey key, bool value) => SetDerivedReadOnlyBoolean(key, value ? ReturnsTrue : ReturnsFalse);

    /// <summary>Derives an authorized Boolean local value inside its existing effective-publication authority.</summary>
    /// <param name="key">The authorization for a read-only Boolean property.</param>
    /// <param name="valueFactory">The trusted factory, invoked once after mutation and getter callbacks.</param>
    internal void SetDerivedReadOnlyBoolean(DependencyPropertyKey key, Func<DependencyObject, bool> valueFactory)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(valueFactory);
        var property = key.DependencyProperty;
        property.ValidateKey(key);
        if (property.PropertyType != typeof(bool))
        {
            throw new ArgumentException("The derived read-only property must have Boolean type.", nameof(key));
        }

        VerifyPropertyStoreAccess();
        VerifyMutationAccess();
        var source = CaptureCurrentValueSource();
        InitializeStorage(property);
        var previous = ReadPublicationPreviousValue(property, ReadCurrentAssignmentPreviousValue(property));
        if (IsSealed)
        {
            return;
        }

        using var phase = BeginValuePublication(property);
        var publication = new ValuePublication(Phase: phase);
        object value = BooleanBoxes[valueFactory(this) ? 1 : 0];
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        ValidateRequestedValue(property, value);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local);
        InvalidateInheritedValueRequest(property);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        var retired = ReadLocalExpression(property);
        (_localValues ??= [])[property] = value;
        RetireCurrentValueSource(property, ExpressionValuePriority.Local, source);
        RebaseCurrentValueSource(property, ExpressionValuePriority.Local, source);
        InvalidateOlderValuePublications(property, phase);
        PublishDerivedReadOnlyBoolean(property, value, previous, retired, publication);
    }

    /// <summary>Preserves existing expression release and effective-publication first-error behavior.</summary>
    /// <param name="property">The authorized Boolean property.</param>
    /// <param name="value">The once-computed and validated raw value.</param>
    /// <param name="previous">The actual effective value after the ordinary getter.</param>
    /// <param name="retired">The actual expression retired by the raw write, if present.</param>
    /// <param name="publication">The same phase that owns factory and raw admission.</param>
    private void PublishDerivedReadOnlyBoolean(
        DependencyProperty property,
        object value,
        object? previous,
        Expression? retired,
        in ValuePublication publication)
    {
        if (retired is null)
        {
            UpdateEffectiveValue(property, value, previous, publication);
            return;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        TryReleaseLocalExpression(retired, ref failure);
        try
        {
            UpdateEffectiveValue(property, value, previous, publication);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }
}
