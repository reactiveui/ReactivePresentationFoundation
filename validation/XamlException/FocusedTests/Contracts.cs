// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Runtime.Serialization;
using System.Xaml;

namespace XamlExceptionContracts;

/// <summary>Tests the public and protected XAML exception contract observed from official managed execution.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Literal coordinates are independently observed test inputs and expected values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated literals spell out independent exception and serialized-field expectations.")]
public sealed class Contracts
{
    /// <summary>Checks constructors, original message identity and exception chaining.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task ConstructorsRetainMessageAndCause()
    {
        const string defaultMessage = "Exception of type 'System.Xaml.XamlException' was thrown.";
        Require(new XamlException().Message == defaultMessage, "Default exception message.");
        foreach (var message in new string?[] { null, string.Empty, "problem", "problem.", "{0}", "line\nbreak" })
        {
            var cause = new InvalidOperationException("cause");
            var plain = new XamlException(message);
            var chained = new XamlException(message, cause);
            Require(plain.Message == (message ?? defaultMessage), "Supplied or base-generated message.");
            Require(chained.Message == plain.Message, "Cause does not replace the error message.");
            Require(ReferenceEquals(chained.InnerException, cause), "Cause identity.");
            Require(plain.LineNumber == 0 && plain.LinePosition == 0, "Default source coordinates.");
            Require(plain.HResult == unchecked((int)0x80131500), "Inherited exception HRESULT.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks the zero-coordinate conventions and verbatim coordinate storage.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task CoordinatesControlMessageFormatting()
    {
        foreach (var line in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            foreach (var position in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
            {
                var value = new XamlException("problem", null, line, position);
                Require(value.LineNumber == line && value.LinePosition == position, "Coordinates remain unmodified.");
                var expected = "problem";
                if (line != 0)
                {
                    expected = position == 0
                        ? $"'problem' Line number '{line}'."
                        : $"'problem' Line number '{line}' and line position '{position}'.";
                }

                Require(value.Message == expected, "Observed line and position formatting.");
                Require(value.InnerException is null, "Null cause accepted.");
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks that protected setters affect subsequent message reads and use current numeric culture.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task DerivedSettersAndCurrentCultureAreObserved()
    {
        var value = new MutableException("problem");
        Require(value.Message == "problem", "Initial unadorned message.");
        value.SetCoordinates(7, 0);
        Require(value.Message == "'problem' Line number '7'.", "Line-only message.");
        value.SetCoordinates(7, 9);
        Require(value.Message == "'problem' Line number '7' and line position '9'.", "Message refresh after position change.");
        value.SetCoordinates(0, 9);
        Require(value.Message == "problem", "Resetting the line removes coordinates.");
        var previous = CultureInfo.CurrentCulture;
        try
        {
            var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            custom.NumberFormat.NegativeSign = "minus";
            CultureInfo.CurrentCulture = custom;
            value.SetCoordinates(-1, -2);
            Require(value.Message == "'problem' Line number 'minus1' and line position 'minus2'.", "Current culture formats coordinates.");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks serialization keys, base message, cause identity, restored coordinates and null guards.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task SerializationRetainsBaseDataAndCoordinates()
    {
        var cause = new InvalidOperationException("inner");
        var original = new XamlException("problem", cause, 3, 5) { HelpLink = "https://example.test/help", Source = "source" };
        original.Data["key"] = "value";
        var info = NewInfo();
        original.GetObjectData(info, default);
        Require(info.GetInt32("Line") == 3 && info.GetInt32("Offset") == 5, "Canonical coordinate field names.");
        Require(info.GetString("Message") == "problem", "Serialization stores the original message without formatting.");
        var entries = new List<string>();
        foreach (var entry in info)
        {
            entries.Add(entry.Name);
        }

        Require(entries[0] == "Line" && entries[1] == "Offset" && entries[2] == "ClassName", "Coordinates precede base exception data.");
        var restored = Restore(info);
        Require(restored.Message == original.Message && restored.LineNumber == 3 && restored.LinePosition == 5, "Round trip preserves coordinates and formatting.");
        Require(ReferenceEquals(restored.InnerException, cause), "Round trip retains the supplied cause.");
        Require(restored.HelpLink == original.HelpLink && restored.Source == original.Source && Equals(restored.Data["key"], "value"), "Inherited exception data survives.");
        Require(Capture(() => original.GetObjectData(null, default)) is ArgumentNullException { ParamName: "info" }, "Null output record guard.");
        Require(Capture(static () => Restore(null!)) is ArgumentNullException { ParamName: "info" }, "Null input record guard.");
        return Task.CompletedTask;
    }

    /// <summary>Checks inherited deserialization failures and required coordinate fields.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task DeserializationRequiresCoordinatesAfterBaseFields()
    {
        var info = NewInfo();
        new XamlException("problem", null, 3, 5).GetObjectData(info, default);
        foreach (var missing in new[] { "Line", "Offset", "Message" })
        {
            var incomplete = NewInfo();
            foreach (var entry in info)
            {
                if (entry.Name != missing)
                {
                    incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
                }
            }

            Require(Capture(() => Restore(incomplete)) is SerializationException, "Missing required serialized member fails.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks canonical ownership, visibility, virtual slots and oblivious reference positions.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PublicProtectedMetadataIsCanonical()
    {
        var type = typeof(XamlException);
        Require(type.Assembly.GetName().Name == "System.Xaml" && type.BaseType == typeof(Exception) && !type.IsSealed, "Canonical owner and open exception base.");
        var nullable = new NullabilityInfoContext();
        foreach (var propertyName in new[] { "LineNumber", "LinePosition" })
        {
            var property = type.GetProperty(propertyName)!;
            Require(property.GetMethod!.IsPublic && !property.GetMethod.IsVirtual && property.SetMethod!.IsFamily, "Public getter and protected setter.");
        }

        var message = type.GetProperty("Message")!.GetMethod!;
        Require(message.IsVirtual && !message.IsFinal && message.GetBaseDefinition().DeclaringType == typeof(Exception), "Overridable message slot.");
        Require(nullable.Create(message.ReturnParameter).ReadState == NullabilityState.Unknown, "Canonical oblivious message return.");
        CheckConstructorMetadata(type, nullable);
        var serialization = type.GetMethod("GetObjectData")!;
        Require(serialization.IsVirtual && !serialization.IsFinal && serialization.GetCustomAttribute<ObsoleteAttribute>() is null, "Canonical serialization override without added obsolescence.");
        return Task.CompletedTask;
    }

    /// <summary>Checks constructor parameter metadata separately from the member visibility checks.</summary>
    /// <param name="type">The exception type.</param>
    /// <param name="nullable">The nullable metadata reader.</param>
    private static void CheckConstructorMetadata(Type type, NullabilityInfoContext nullable)
    {
        var constructor = type.GetConstructor([typeof(string), typeof(Exception), typeof(int), typeof(int)])!;
        var parameters = constructor.GetParameters();
        Require(parameters[0].Name == "message" && parameters[1].Name == "innerException" && parameters[2].Name == "lineNumber" && parameters[3].Name == "linePosition", "Canonical parameter names.");
        Require(nullable.Create(parameters[0]).ReadState == NullabilityState.Unknown, "Canonical oblivious message parameter.");
    }

    /// <summary>Creates a formatter-compatible serialization record for managed contract tests.</summary>
    /// <returns>A fresh record.</returns>
    private static SerializationInfo NewInfo() => new(typeof(XamlException), new FormatterConverter());

    /// <summary>Invokes the canonical protected serialization constructor.</summary>
    /// <param name="info">The serialized data.</param>
    /// <returns>The restored exception.</returns>
    private static XamlException Restore(SerializationInfo info)
    {
        var constructor = typeof(XamlException).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
        try
        {
            return (XamlException)constructor.Invoke([info, default(StreamingContext)]);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            throw exception.InnerException;
        }
    }

    /// <summary>Captures a managed operation failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The failure, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Fails the test when an observation is incorrect.</summary>
    /// <param name="condition">Whether the observation matches.</param>
    /// <param name="message">The expected contract.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exposes both protected coordinate setters to a derived consumer.</summary>
    /// <param name="message">The original error message.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1488", Justification = "This private test fixture needs only a message constructor to exercise protected setters.")]
    private sealed class MutableException(string message) : XamlException(message)
    {
        /// <summary>Updates the protected coordinates.</summary>
        /// <param name="line">The new line.</param>
        /// <param name="position">The new position.</param>
        public void SetCoordinates(int line, int position)
        {
            LineNumber = line;
            LinePosition = position;
        }
    }
}
