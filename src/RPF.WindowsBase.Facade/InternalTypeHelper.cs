// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Defines access supplied by a markup consumer for its internal types and members.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class InternalTypeHelper
{
    /// <summary>Initializes a new instance of the <see cref="InternalTypeHelper"/> class.</summary>
    protected InternalTypeHelper()
    {
    }

    /// <summary>Creates an instance of a type in the consumer's context.</summary>
    /// <param name="type">The type to instantiate.</param>
    /// <param name="culture">The culture used for the operation.</param>
    /// <returns>The created instance.</returns>
    protected internal abstract object CreateInstance(Type type, CultureInfo culture);

    /// <summary>Gets a property value in the consumer's context.</summary>
    /// <param name="propertyInfo">The property to read.</param>
    /// <param name="target">The object that owns the property.</param>
    /// <param name="culture">The culture used for the operation.</param>
    /// <returns>The property value.</returns>
    protected internal abstract object GetPropertyValue(PropertyInfo propertyInfo, object target, CultureInfo culture);

    /// <summary>Sets a property value in the consumer's context.</summary>
    /// <param name="propertyInfo">The property to write.</param>
    /// <param name="target">The object that owns the property.</param>
    /// <param name="value">The new property value.</param>
    /// <param name="culture">The culture used for the operation.</param>
    protected internal abstract void SetPropertyValue(PropertyInfo propertyInfo, object target, object value, CultureInfo culture);

    /// <summary>Creates a delegate in the consumer's context.</summary>
    /// <param name="delegateType">The delegate type.</param>
    /// <param name="target">The object that owns the handler.</param>
    /// <param name="handler">The handler method name.</param>
    /// <returns>The created delegate.</returns>
    protected internal abstract Delegate CreateDelegate(Type delegateType, object target, string handler);

    /// <summary>Attaches an event handler in the consumer's context.</summary>
    /// <param name="eventInfo">The event to attach to.</param>
    /// <param name="target">The object that owns the event.</param>
    /// <param name="handler">The handler to attach.</param>
    protected internal abstract void AddEventHandler(EventInfo eventInfo, object target, Delegate handler);
}

#nullable restore annotations
