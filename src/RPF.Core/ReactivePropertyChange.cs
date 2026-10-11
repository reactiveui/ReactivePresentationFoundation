namespace RPF.Core;

/// <summary>A synchronous effective-value change for a portable reactive property.</summary>
/// <typeparam name="T">The property's value type.</typeparam>
/// <param name="Property">The property whose effective value changed.</param>
/// <param name="OldValue">The effective value before the change.</param>
/// <param name="NewValue">The effective value after the change.</param>
public readonly record struct ReactivePropertyChange<T>(ReactiveProperty<T> Property, T OldValue, T NewValue);
