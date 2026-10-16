// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Serialization;
using System.Xaml;

namespace XamlParseExceptionContracts;

/// <summary>Verifies the managed parse exception contract independently of its implementation.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Literal values are independently observed exception contract expectations.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated values identify canonical serialized fields and expected messages.")]
public sealed class Contracts
{
    /// <summary>Exercises all public construction paths and inherited source coordinate behavior.</summary>
    /// <returns>A completed test.</returns>
    [Test]
    public Task PublicConstructionAndInheritedCoordinates()
    {
        const string fallback = "Exception of type 'System.Xaml.XamlParseException' was thrown.";
        Verify(new XamlParseException().Message == fallback, "Default message identifies the concrete type.");
        foreach (var message in new string?[] { null, string.Empty, "parse", "'parse'\n{0}" })
        {
            var inner = new InvalidOperationException("cause");
            var plain = new XamlParseException(message);
            var chained = new XamlParseException(message, inner);
            Verify(plain.Message == (message ?? fallback) && chained.Message == plain.Message, "Message and fallback are preserved.");
            Verify(ReferenceEquals(chained.InnerException, inner), "Inner exception identity is retained.");
            Verify(new XamlParseException(message, null).InnerException is null, "A null cause is accepted.");
            Verify(plain.LineNumber == 0 && plain.LinePosition == 0 && plain.HResult == unchecked((int)0x80131500), "Inherited initial state.");
        }

        var located = new LocatedException();
        located.Locate(3, 5);
        Verify(located.Message == "'parse' Line number '3' and line position '5'.", "Protected setters retain inherited formatting.");
        located.Locate(3, 0);
        Verify(located.Message == "'parse' Line number '3'.", "Zero position uses line-only formatting.");
        located.Locate(0, 5);
        Verify(located.Message == "parse", "Zero line suppresses coordinates.");
        return Task.CompletedTask;
    }

    /// <summary>Checks the protected serialization constructor and inherited serialization contract.</summary>
    /// <returns>A completed test.</returns>
    [Test]
    public Task SerializationRestoresCanonicalBaseFields()
    {
        var original = new LocatedException();
        original.Locate(3, 5);
        var info = new SerializationInfo(typeof(XamlParseException), new FormatterConverter());
        original.GetObjectData(info, default);
        Verify(info.GetInt32("Line") == 3 && info.GetInt32("Offset") == 5 && info.GetString("Message") == "parse", "Canonical inherited serialization fields.");
        var constructor = typeof(XamlParseException).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
        var restored = (XamlParseException)constructor.Invoke([info, default(StreamingContext)]);
        Verify(restored.Message == original.Message && restored.LineNumber == 3 && restored.LinePosition == 5, "Restored state matches the original.");
        Verify(restored.InnerException?.Message == "cause", "Inherited cause survives restoration.");
        try
        {
            _ = constructor.Invoke([null, default(StreamingContext)]);
            throw new InvalidOperationException("Null input must fail.");
        }
        catch (TargetInvocationException error) when (error.InnerException is ArgumentNullException { ParamName: "info" })
        {
            // The inherited exception constructor validates the record.
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks type ownership and the complete declared public and protected member shape.</summary>
    /// <returns>A completed test.</returns>
    [Test]
    public Task DeclaredMetadataMatchesReference()
    {
        var type = typeof(XamlParseException);
        Verify(type.Assembly.GetName().Name == "System.Xaml" && type.BaseType == typeof(XamlException) && !type.IsSealed && !type.IsAbstract, "Canonical owner and base type.");
        Verify(type.GetCustomAttributesData().Count == 0, "No type attributes are added.");
        const BindingFlags declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Verify(type.GetMethods(declared).Length == 0 && type.GetProperties(declared).Length == 0, "No declared methods or properties.");
        var constructors = type.GetConstructors(declared);
        var protectedConstructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
        Verify(constructors.Length == 4 && type.GetConstructors().Length == 3 && protectedConstructor.IsFamily, "Exactly three public and one protected constructor.");
        CheckConstructorParameters(constructors);
        var parameters = type.GetConstructor([typeof(string), typeof(Exception)])!.GetParameters();
        Verify(parameters[0].Name == "message" && parameters[1].Name == "innerException", "Canonical parameter names.");
        return Task.CompletedTask;
    }

    /// <summary>Checks constructor parameter attributes and nullability.</summary>
    /// <param name="constructors">The declared constructors.</param>
    private static void CheckConstructorParameters(ConstructorInfo[] constructors)
    {
        var nullable = new NullabilityInfoContext();
        foreach (var constructor in constructors)
        {
            Verify(constructor.GetCustomAttributesData().Count == 0, "No constructor attributes are added.");
            foreach (var parameter in constructor.GetParameters())
            {
                Verify(!parameter.IsOptional && !parameter.HasDefaultValue && parameter.GetCustomAttributesData().Count == 0, "Required parameters have no extra attributes.");
                if (!parameter.ParameterType.IsValueType)
                {
                    Verify(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "Reference parameters retain oblivious nullability.");
                }
            }
        }
    }

    /// <summary>Fails a test when an independently specified observation differs.</summary>
    /// <param name="condition">Whether the observation matches.</param>
    /// <param name="message">The expected contract.</param>
    private static void Verify(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exposes the inherited protected coordinate setters to a parse exception consumer.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1488", Justification = "The derived fixture intentionally uses a single constructor to exercise inherited state.")]
    private sealed class LocatedException : XamlParseException
    {
        /// <summary>Initializes a new instance of the <see cref="LocatedException"/> class.</summary>
        public LocatedException()
            : base("parse", new InvalidOperationException("cause"))
        {
        }

        /// <summary>Assigns the inherited coordinates.</summary>
        /// <param name="line">The source line.</param>
        /// <param name="position">The line position.</param>
        public void Locate(int line, int position)
        {
            LineNumber = line;
            LinePosition = position;
        }
    }
}
