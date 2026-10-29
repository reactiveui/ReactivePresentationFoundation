// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace System.Xaml;

/// <summary>Constructs instances and coordinates their initialization callbacks.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Removes the reflection wrapper around a user exception.</summary>
    /// <param name="error">The captured invocation failure.</param>
    /// <returns>The original inner error when reflection wrapped it.</returns>
    private static Exception Unwrap(Exception error) => error is TargetInvocationException { InnerException: not null } invocation ? invocation.InnerException : error;

    /// <summary>Constructs an instance and starts its initialization once.</summary>
    /// <param name="frame">The frame requiring an instance.</param>
    private void EnsureInstance(ObjectFrame frame)
    {
        if (frame.Created)
        {
            return;
        }

        frame.Instance = CreateInstance(frame);
        frame.Created = true;
        if (_frames.Count == 1)
        {
            _root = frame.Instance;
        }

        BeginInitialization(frame);
        SetInstanceBaseUri(frame);
        if (ReferenceEquals(frame.Instance, ReadRootObjectContext()) &&
            frame.Instance is System.Windows.Markup.IComponentConnector connector)
        {
            try
            {
                connector.Connect(0, frame.Instance);
            }
            catch (Exception error) when (!IsCriticalUriContextError(error))
            {
                throw WriterError("Set connectionId threw an exception.", error);
            }
        }

        OnAfterBeginInit(frame.Instance);
    }

    /// <summary>Uses the existing root, factory method or constructor for an object.</summary>
    /// <param name="frame">The frame containing construction inputs.</param>
    /// <returns>The constructed or supplied instance.</returns>
    private object CreateInstance(ObjectFrame frame)
    {
        if (_frames.Count == 1 && _settings.RootObjectInstance is not null)
        {
            return ExistingRoot(frame.Type);
        }

        try
        {
            if (frame.FactoryMethod is not null)
            {
                return frame.Type.UnderlyingType.InvokeMember(
                    frame.FactoryMethod,
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.InvokeMethod,
                    null,
                    null,
                    frame.Arguments.ToArray(),
                    CultureInfo.CurrentCulture);
            }

            return frame.Type.UnderlyingType == typeof(string) && frame.Arguments.Count == 0
                ? string.Empty
                : frame.Type.Invoker.CreateInstance(frame.Arguments.ToArray());
        }
        catch (Exception error)
        {
            throw WriterError($"The invocation of the constructor on type '{frame.Type}' that matches the specified binding constraints threw an exception.", Unwrap(error));
        }
    }

    /// <summary>Validates the supplied root instance against the requested type.</summary>
    /// <param name="type">The declared root type.</param>
    /// <returns>The compatible root instance.</returns>
    private object ExistingRoot(XamlType type)
    {
        var instance = _settings.RootObjectInstance;
        if (type.UnderlyingType?.IsInstanceOfType(instance) == true)
        {
            return instance;
        }

        var actual = _schemaContext.GetXamlType(instance.GetType());
        throw new XamlParseException($"Cannot assign root instance of type '{{{actual.PreferredXamlNamespace}}}{actual.Name}' to type '{{{type.PreferredXamlNamespace}}}{type.Name}'.");
    }

    /// <summary>Raises the before-properties callback once for a constructed object.</summary>
    /// <param name="frame">The object receiving properties.</param>
    private void EnsureBeforeProperties(ObjectFrame frame)
    {
        if (frame.BeforeProperties || frame.Retrieved)
        {
            return;
        }

        frame.BeforeProperties = true;
        if (_frames.Count == 1 && ReferenceEquals(frame.Instance, _settings.RootObjectInstance))
        {
            return;
        }

        OnBeforeProperties(frame.Instance);
    }

    /// <summary>Begins initialization and wraps object initialization failures.</summary>
    /// <param name="frame">The object entering initialization.</param>
    private void BeginInitialization(ObjectFrame frame)
    {
        try
        {
            if (frame.Instance is ISupportInitialize initialize)
            {
                initialize.BeginInit();
            }
        }
        catch (Exception error)
        {
            throw WriterError($"Initialization of '{frame.Type}' threw an exception.", Unwrap(error));
        }
    }

    /// <summary>Ends initialization before raising the completion callback.</summary>
    /// <param name="frame">The object finishing initialization.</param>
    private void EndInitialization(ObjectFrame frame)
    {
        try
        {
            if (frame.Instance is ISupportInitialize initialize)
            {
                initialize.EndInit();
            }
        }
        catch (Exception error)
        {
            throw WriterError($"Initialization of '{frame.Type}' threw an exception.", Unwrap(error));
        }

        frame.Initialized = true;
        OnAfterEndInit(frame.Instance);
    }
}
