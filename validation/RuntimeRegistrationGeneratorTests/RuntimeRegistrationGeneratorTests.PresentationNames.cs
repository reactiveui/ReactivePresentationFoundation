// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Verifies presentation namespace type-name registration.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Presentation mappings register accessible closed source types for framework and application assemblies.</summary>
    /// <param name="assemblyName">The assembly being compiled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PresentationCore")]
    [Arguments("Application")]
    public async Task PresentationMappingsRegisterNamesInTheDeclaringAssembly(string assemblyName)
    {
        const int ExpectedSplitCount = 2;
        var result = Generate(
            """
            [assembly: System.Windows.Markup.XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "App.Controls", AssemblyName = "OtherAssembly")]
            [assembly: System.Windows.Markup.XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "App.Controls", AssemblyName = "OtherAssembly")]
            [assembly: System.Windows.Markup.XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "")]
            [assembly: System.Windows.Markup.XmlnsDefinition("urn:other", "App.Other")]
            public class GlobalOwner { }
            namespace App.Controls
            {
                public partial class Widget { }
                public partial class Widget { }
                internal class InternalOwner { }
                public delegate void Callback();
                public class OpenOwner<T> { }
                public class Container { private class Hidden { } protected class ProtectedOwner { } }
                [System.Obsolete("Not usable from source", true)] public class OldOwner { }
                [System.Obsolete("Not usable from source", true)] public class OldContainer { public class Nested { } }
                [System.Diagnostics.CodeAnalysis.Experimental("RPFTEST001")] public class PreviewOwner { }
            }
            namespace App.Controls.Nested { public class Unmapped { } }
            namespace App.Other { public class OtherOwner { } }
            """,
            assemblyName: assemblyName);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("RegisterTypeName(typeof(global::App.Controls.Widget))").Length).IsEqualTo(ExpectedSplitCount);
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::App.Controls.InternalOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::GlobalOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::App.Controls.Callback))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::App.Controls.OpenOwner", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("Type.GetType(\"App.Controls.Container+Hidden\", throwOnError: true)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("Type.GetType(\"App.Controls.Container+ProtectedOwner\", throwOnError: true)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::App.Controls.Nested.Unmapped))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterTypeName(typeof(global::App.Other.OtherOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("Type.GetType(\"App.Controls.OldOwner\", throwOnError: true)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("Type.GetType(\"App.Controls.OldContainer+Nested\", throwOnError: true)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("Type.GetType(\"App.Controls.PreviewOwner\", throwOnError: true)", StringComparison.Ordinal)).IsTrue();
    }
}
