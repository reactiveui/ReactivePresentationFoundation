// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows.Markup;

public sealed class Contracts
{
    [Test]
    public void ActualConstructorAndConsumerDispatch()
    {
        var assembly = typeof(InternalTypeHelper).Assembly;
        var expectedPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "WindowsBase.dll"));
        if (Path.GetFullPath(assembly.Location) != expectedPath || assembly.GetName().Name != "WindowsBase"
            || assembly.GetName().Version != new Version(10, 0, 0, 0)
            || Convert.ToHexStringLower(assembly.GetName().GetPublicKeyToken()!) != "31bf3856ad364e35")
            throw new InvalidOperationException("InternalTypeHelper did not bind to the physical canonical candidate WindowsBase.dll.");
        var methods = typeof(InternalTypeHelper).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (methods.Length != 5 || methods.Any(method => !method.IsAbstract || !method.IsFamilyOrAssembly || method.GetMethodBody() is not null))
            throw new InvalidOperationException("Expected precisely five protected internal abstract slots with no executable body.");
        InternalTypeHelperContractReferenceCallerV1858.VerifyAll();
    }
}
