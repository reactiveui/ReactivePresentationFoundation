// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides real user services and assertions without product-private state access.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>The unresolved original name.</summary>
    private const string OriginalName = "original:Type";

    /// <summary>The independent accepted replacement name.</summary>
    private const string ChangedName = "changed:Type";

    /// <summary>The finite physical-thread timeout.</summary>
    private const int WorkerSeconds = 5;

    /// <summary>The finite collection-attempt bound.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>The repeated resolver failure count.</summary>
    private const int RepeatedFailures = 2;

    /// <summary>The length of a noninterned lifetime name.</summary>
    private const int PayloadNameLength = 64;

    /// <summary>The actual outer service trace entry.</summary>
    private const string OuterService = "outer-service";

    /// <summary>The actual outer resolver trace entry.</summary>
    private const string OuterResolve = "outer-resolve";

    /// <summary>The actual nested service trace entry.</summary>
    private const string NestedService = "nested-service";

    /// <summary>The actual nested resolver trace entry.</summary>
    private const string NestedResolve = "nested-resolve";

    /// <summary>Missing, unrelated and throwing services remain distinct user outcomes.</summary>
    private enum ServiceFailure
    {
        /// <summary>No service is supplied.</summary>
        Missing,

        /// <summary>An unrelated object is supplied.</summary>
        Wrong,

        /// <summary>The user callback throws.</summary>
        Throws,
    }

    /// <summary>Asserts an observed public contract.</summary>
    /// <param name="condition">The checked condition.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Retains the exact exception object for identity and public parameter checks.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The real public operation.</param>
    /// <returns>The actual original exception.</returns>
    private static T Expect<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            return error;
        }

        throw new InvalidOperationException("The expected public exception was not thrown.");
    }

    /// <summary>Checks the two public state properties without inspecting private fields.</summary>
    /// <param name="extension">The extension to observe.</param>
    /// <param name="type">The expected current type.</param>
    /// <param name="name">The expected current name.</param>
    private static void State(TypeExtension extension, Type? type, string? name) =>
        Require(extension.Type == type && extension.TypeName == name, "The public type/name state matches the observed operation.");

    /// <summary>A real caller owns service and resolver callback policy.</summary>
    /// <param name="result">The normally returned type.</param>
    private sealed class Resolver(Type? result = null) : IServiceProvider, IXamlTypeResolver
    {
        /// <summary>Gets the actual service invocation count.</summary>
        public int Services { get; private set; }

        /// <summary>Gets the actual resolver invocation count.</summary>
        public int Resolutions { get; private set; }

        /// <summary>Gets the last actual requested service identity.</summary>
        public Type? RequestedService { get; private set; }

        /// <summary>Gets the names actually passed by the product.</summary>
        public List<string?> Names { get; } = [];

        /// <summary>Gets or sets optional real service callback behavior.</summary>
        public Func<Type, object?>? Service { get; set; }

        /// <summary>Gets or sets optional real resolver callback behavior.</summary>
        public Func<string?, Type?>? Resolution { get; set; }

        /// <summary>Gets or sets a consumer-owned lifetime payload.</summary>
        public object? Payload { get; set; }

        /// <summary>Records and supplies the requested public service.</summary>
        /// <param name="serviceType">The actual requested type.</param>
        /// <returns>The user service or callback result.</returns>
        public object? GetService(Type serviceType)
        {
            Services++;
            RequestedService = serviceType;
            if (Service is { } callback)
            {
                return callback(serviceType);
            }

            return serviceType == typeof(IXamlTypeResolver) ? this : null;
        }

        /// <summary>Records and resolves the actual supplied name.</summary>
        /// <param name="qualifiedTypeName">The product's name at the actual call.</param>
        /// <returns>The user-supplied result.</returns>
        public Type? Resolve(string? qualifiedTypeName)
        {
            Resolutions++;
            Names.Add(qualifiedTypeName);
            return Resolution is { } callback ? callback(qualifiedTypeName) : result;
        }
    }
}
