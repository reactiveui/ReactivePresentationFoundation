// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DependencyPropertyNullableFixture;

/// <summary>Exercises canonical registration, metadata and authorization call boundaries.</summary>
public static class PropertyCalls
{
    /// <summary>The actual positive value supplied to the validated property.</summary>
    private const int AssignedValue = 17;

    /// <summary>The writable identity with a known non-null requested-value validator.</summary>
    private static readonly DependencyProperty ValidatedProperty = DependencyProperty.Register("NullableValidatedValue", typeof(int), typeof(Owner), new(0), IsNonNegative);

    /// <summary>The actual read-only authorization used by the operational graph.</summary>
    private static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly("NullableReadOnlyValue", typeof(int), typeof(Owner), new(0), IsNonNegative);

    /// <summary>Forwards nullable discovery results to every canonical registration overload.</summary>
    /// <param name="name">The discovered property name.</param>
    /// <param name="propertyType">The discovered value type.</param>
    /// <param name="ownerType">The discovered registration owner.</param>
    /// <param name="metadata">The optional metadata description.</param>
    /// <param name="validate">The optional requested-value validator.</param>
    public static void ForwardRegistration(string? name, Type? propertyType, Type? ownerType, PropertyMetadata? metadata, ValidateValueCallback? validate)
    {
        _ = DependencyProperty.Register(name: name, propertyType: propertyType, ownerType: ownerType);
        _ = DependencyProperty.Register(name: name, propertyType: propertyType, ownerType: ownerType, typeMetadata: metadata);
        _ = DependencyProperty.Register(name: name, propertyType: propertyType, ownerType: ownerType, typeMetadata: metadata, validateValueCallback: validate);
        _ = DependencyProperty.RegisterAttached(name: name, propertyType: propertyType, ownerType: ownerType);
        _ = DependencyProperty.RegisterAttached(name: name, propertyType: propertyType, ownerType: ownerType, defaultMetadata: metadata);
        _ = DependencyProperty.RegisterAttached(name: name, propertyType: propertyType, ownerType: ownerType, defaultMetadata: metadata, validateValueCallback: validate);
        _ = DependencyProperty.RegisterReadOnly(name: name, propertyType: propertyType, ownerType: ownerType, typeMetadata: metadata);
        _ = DependencyProperty.RegisterReadOnly(name: name, propertyType: propertyType, ownerType: ownerType, typeMetadata: metadata, validateValueCallback: validate);
        _ = DependencyProperty.RegisterAttachedReadOnly(name: name, propertyType: propertyType, ownerType: ownerType, defaultMetadata: metadata);
        _ = DependencyProperty.RegisterAttachedReadOnly(name: name, propertyType: propertyType, ownerType: ownerType, defaultMetadata: metadata, validateValueCallback: validate);
    }

    /// <summary>Forwards nullable owner and metadata discovery results through both ownership paths.</summary>
    /// <param name="property">The actual property identity.</param>
    /// <param name="ownerType">The discovered owner type.</param>
    /// <param name="metadata">The forwarded metadata description.</param>
    /// <param name="key">The optional authorization forwarded to its overload.</param>
    public static void ForwardOwners(DependencyProperty property, Type? ownerType, PropertyMetadata? metadata, DependencyPropertyKey? key)
    {
        _ = property.AddOwner(ownerType: ownerType);
        _ = property.AddOwner(ownerType: ownerType, typeMetadata: metadata);
        property.OverrideMetadata(forType: ownerType, typeMetadata: metadata);
        property.OverrideMetadata(forType: ownerType, typeMetadata: metadata, key: key);
    }

    /// <summary>Looks up metadata using a nullable discovered runtime type.</summary>
    /// <param name="property">The actual property being queried.</param>
    /// <param name="forType">The forwarded owner type.</param>
    /// <returns>The owner's metadata.</returns>
    public static PropertyMetadata ForType(DependencyProperty property, Type? forType) => property.GetMetadata(forType: forType);

    /// <summary>Exercises the already-compatible instance overload as a control.</summary>
    /// <param name="property">The actual identity being queried.</param>
    /// <param name="instance">The forwarded dependency object.</param>
    /// <returns>The instance's metadata.</returns>
    public static PropertyMetadata ForInstance(DependencyProperty property, DependencyObject? instance) => property.GetMetadata(dependencyObject: instance);

    /// <summary>Exercises the already-compatible descriptor overload as a control.</summary>
    /// <param name="property">The actual registered identity.</param>
    /// <param name="descriptor">The forwarded type descriptor.</param>
    /// <returns>The represented owner's metadata.</returns>
    public static PropertyMetadata ForDescriptor(DependencyProperty property, DependencyObjectType? descriptor) => property.GetMetadata(dependencyObjectType: descriptor);

    /// <summary>Forwards nullable metadata discovery through the real authorization key.</summary>
    /// <param name="key">The actual authorization instance.</param>
    /// <param name="forType">The discovered derived owner type.</param>
    /// <param name="metadata">The forwarded override description.</param>
    public static void ForwardKey(DependencyPropertyKey key, Type? forType, PropertyMetadata? metadata) => key.OverrideMetadata(forType: forType, typeMetadata: metadata);

    /// <summary>Returns an actual registered validator, not an absent callback.</summary>
    /// <returns>The non-null validator supplied during registration.</returns>
    public static ValidateValueCallback Validator() => ValidatedProperty.ValidateValueCallback;

    /// <summary>Returns the real key's property through its canonical getter.</summary>
    /// <param name="key">The actual authorization key.</param>
    /// <returns>The associated property identity.</returns>
    public static DependencyProperty KeyProperty(DependencyPropertyKey key) => key.DependencyProperty;

    /// <summary>Passes nullable values to the requested-value validator.</summary>
    /// <param name="property">The validated identity.</param>
    /// <param name="value">The caller's requested value.</param>
    /// <returns>The existing validation result.</returns>
    public static bool ValidValue(DependencyProperty property, object? value) => property.IsValidValue(value);

    /// <summary>Exercises the already-compatible nullable type validation control.</summary>
    /// <param name="property">The registered identity.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The type compatibility result.</returns>
    public static bool ValidType(DependencyProperty property, object? value) => property.IsValidType(value);

    /// <summary>Returns a registered property's stable name.</summary>
    /// <param name="property">The canonical identity.</param>
    /// <returns>The property name.</returns>
    public static string Name(DependencyProperty property) => property.Name;

    /// <summary>Returns the canonical unavailable-value sentinel.</summary>
    /// <returns>The existing sentinel object.</returns>
    public static object Unset() => DependencyProperty.UnsetValue;

    /// <summary>Runs valid registration, ownership, lookup, validator and key operations.</summary>
    /// <returns>Whether the actual identity and authorization graph stays coherent.</returns>
    public static bool Observe()
    {
        var owner = new Owner();
        owner.SetValue(ValidatedProperty, AssignedValue);
        owner.SetValue(ReadOnlyKey, AssignedValue);
        var sameMetadata = ReferenceEquals(ForType(ValidatedProperty, typeof(Owner)), ForInstance(ValidatedProperty, owner)) &&
            ReferenceEquals(ForDescriptor(ValidatedProperty, owner.DependencyObjectType), ValidatedProperty.DefaultMetadata);
        var added = ValidatedProperty.AddOwner(typeof(AddedOwner), new(AssignedValue));
        ValidatedProperty.OverrideMetadata(typeof(DerivedOwner), new(AssignedValue));
        ForwardKey(ReadOnlyKey, typeof(DerivedOwner), new(AssignedValue));
        var derived = new DerivedOwner();
        var correct = sameMetadata && ReferenceEquals(added, ValidatedProperty) &&
            (int)owner.GetValue(ValidatedProperty) == AssignedValue && (int)owner.GetValue(KeyProperty(ReadOnlyKey)) == AssignedValue &&
            (int)derived.GetValue(ValidatedProperty) == AssignedValue && (int)derived.GetValue(KeyProperty(ReadOnlyKey)) == AssignedValue &&
            ObserveValidation();
        owner.ClearValue(ReadOnlyKey);
        return correct && (int)owner.GetValue(KeyProperty(ReadOnlyKey)) == 0;
    }

    /// <summary>Checks actual registered validation and canonical identity controls.</summary>
    /// <returns>Whether validation and identity helpers retain their real behavior.</returns>
    private static bool ObserveValidation() => Validator()(AssignedValue) && !ValidValue(ValidatedProperty, -1) && !ValidType(ValidatedProperty, null) &&
        Name(ValidatedProperty) == "NullableValidatedValue" && ReferenceEquals(Unset(), DependencyProperty.UnsetValue);

    /// <summary>Accepts only non-negative integers through the real validator contract.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the integer value is valid.</returns>
    private static bool IsNonNegative(object value) => value is int number && number >= 0;

    /// <summary>Owns the actual registered identities.</summary>
    public class Owner : DependencyObject;

    /// <summary>Receives real derived metadata and key-authorized metadata overrides.</summary>
    public class DerivedOwner : Owner;

    /// <summary>Receives an additional identity owner without changing the original owner.</summary>
    public class AddedOwner : DependencyObject;
}
