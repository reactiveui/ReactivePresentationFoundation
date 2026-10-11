namespace RPF.Core;

/// <summary>A typed identity and default value for a portable reactive property.</summary>
/// <typeparam name="T">The property's value type.</typeparam>
public sealed class ReactiveProperty<T>
{
    private readonly Func<T, bool>? _validate;

    /// <summary>Creates a property identity with an optional value validator.</summary>
    /// <param name="name">The diagnostic property name.</param>
    /// <param name="defaultValue">The value returned when no local value is present.</param>
    /// <param name="validate">A predicate applied to the default and each assigned value.</param>
    public ReactiveProperty(string name, T defaultValue, Func<T, bool>? validate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        DefaultValue = defaultValue;
        _validate = validate;
        Validate(defaultValue);
    }

    /// <summary>Gets the diagnostic name; identity is determined by this object, not the name.</summary>
    public string Name { get; }

    /// <summary>Gets the value used when there is no local assignment.</summary>
    public T DefaultValue { get; }

    internal void Validate(T value)
    {
        if (_validate is not null && !_validate(value))
        {
            throw new ArgumentException($"The value is invalid for property '{Name}'.", nameof(value));
        }
    }
}
