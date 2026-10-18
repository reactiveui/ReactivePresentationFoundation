// SPDX-License-Identifier: MIT
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

// Compile against pinned genuine REF bytes once. Retain the DLL unchanged for candidate binding.
public static class TypedProbes
{
    public sealed record Snapshot(ClientSideProviderFactoryCallback? Callback, string? Class, string? Image, int Flags);
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ClientSideProviderDescription Short(ClientSideProviderFactoryCallback? callback, string? name) => new(callback, name);
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ClientSideProviderDescription Full(ClientSideProviderFactoryCallback? callback, string? name, string? image, ClientSideProviderMatchIndicator flags) => new(callback, name, image, flags);
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Snapshot Read(ClientSideProviderDescription value) => new(value.ClientSideProviderFactoryCallback, value.ClassName, value.ImageName, (int)value.Flags);
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static IRawElementProviderSimple? Invoke(ClientSideProviderFactoryCallback callback, IntPtr hwnd, int idChild, int idObject) => callback(hwnd, idChild, idObject);
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ClientSideProviderFactoryCallback CreateCallback() => new(ProviderDescriptionExercise.CallbackTarget);
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ClientSideProviderFactoryCallback? Identity(ClientSideProviderFactoryCallback? callback) => callback;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static IRawElementProviderSimple? SimpleIdentity(IRawElementProviderSimple? provider) => provider;
}

public static class ProviderDescriptionExercise
{
    private static int calls;
    private static IntPtr observedWindow;
    private static int observedChild;
    private static int observedObject;
    public static IRawElementProviderSimple? CallbackTarget(IntPtr hwnd, int idChild, int idObject)
    {
        calls++; observedWindow = hwnd; observedChild = idChild; observedObject = idObject;
        return null; // No provider implementation or native backend is invented.
    }
    private static void Require(bool condition, string detail)
    { if (!condition) throw new InvalidDataException(detail); }
    private static void Check(ClientSideProviderDescription value, ClientSideProviderFactoryCallback? callback, string? name, string? image, int flags)
    {
        var seen = TypedProbes.Read(value);
        Require(ReferenceEquals(seen.Callback, callback) && seen.Class == name && seen.Image == image && seen.Flags == flags,
            "Constructor/getter/callback identity observation differs.");
    }
    public static string Run()
    {
        calls = 0; observedWindow = IntPtr.Zero; observedChild = 0; observedObject = 0;
        var cases = new List<string>();
        Check(default, null, null, null, 0); cases.Add("default");
        (string? Input, string? Expected)[] shortCases = [(null, null), ("", ""), ("EDIT", "edit"), ("  BUTTON  ", "  button  ")];
        foreach (var test in shortCases)
        { Check(TypedProbes.Short(null, test.Input), null, test.Expected, null, 0); cases.Add("short:" + cases.Count); }
        (string? Class, string? Image, string? ExpectedClass, string? ExpectedImage)[] fullCases =
        [
            (null, null, null, null), (null, "CALC.EXE", null, "calc.exe"), ("EDIT", null, "edit", null),
            ("EDIT", "CALC.EXE", "edit", "calc.exe"), ("", "", "", ""),
            ("  EDIT  ", " C:\\APP.EXE ", "  edit  ", " c:\\app.exe ")
        ];
        var both = ClientSideProviderMatchIndicator.AllowSubstringMatch | ClientSideProviderMatchIndicator.DisallowBaseClassNameMatch;
        foreach (var test in fullCases)
        { Check(TypedProbes.Full(null, test.Class, test.Image, both), null, test.ExpectedClass, test.ExpectedImage, 3); cases.Add("full:" + cases.Count); }
        foreach (var bits in new[] { 0, 1, 2, 3, 4, -1, int.MinValue, int.MaxValue })
        { Check(TypedProbes.Full(null, null, null, (ClientSideProviderMatchIndicator)bits), null, null, null, bits); cases.Add("flags:" + bits); }
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Check(TypedProbes.Short(null, "EDIT I"), null, "edit i", null, 0);
            Check(TypedProbes.Full(null, "EDIT I", "IMAGE.EXE", ClientSideProviderMatchIndicator.None), null, "edit i", "image.exe", 0);
        }
        finally { CultureInfo.CurrentCulture = originalCulture; }
        cases.Add("Turkish current culture restored");
        var callback = TypedProbes.CreateCallback();
        Require(ReferenceEquals(TypedProbes.Identity(callback), callback) && TypedProbes.Identity(null) is null && TypedProbes.SimpleIdentity(null) is null,
            "Genuine typed delegate/provider identity failed.");
        var shortValue = TypedProbes.Short(callback, "EDIT");
        var fullValue = TypedProbes.Full(callback, "EDIT", "APP.EXE", ClientSideProviderMatchIndicator.AllowSubstringMatch);
        Check(shortValue, callback, "edit", null, 0); Check(fullValue, callback, "edit", "app.exe", 1);
        Require(calls == 0, "Constructors eagerly invoked callback.");
        var result = TypedProbes.Invoke(TypedProbes.Read(fullValue).Callback!, new IntPtr(123), -7, int.MinValue);
        Require(result is null && calls == 1 && observedWindow == new IntPtr(123) && observedChild == -7 && observedObject == int.MinValue,
            "Callback return/IntPtr/child/object forwarding failed.");
        cases.Add("callback identity, no eager invocation, all three arguments and typed null provider result");
        var original = TypedProbes.Full(callback, "EDIT", "APP.EXE", (ClientSideProviderMatchIndicator)(-1));
        var copy = original; original = default;
        Check(copy, callback, "edit", "app.exe", -1); Check(original, null, null, null, 0);
        cases.Add("copy survives original reassignment");
        Require(cases.Count == 22 && calls == 1, "Expected 22 cases and one explicit callback invocation.");
        Type[] types = [typeof(ClientSideProviderDescription), typeof(ClientSideProviderFactoryCallback), typeof(ClientSideProviderMatchIndicator), typeof(IRawElementProviderSimple)];
        return JsonSerializer.Serialize(new
        {
            caseCount = cases.Count, cases, callbackInvocations = calls,
            observations = types.Select(t => new { name = t.FullName, owner = t.Assembly.FullName, path = t.Assembly.Location, mvid = t.Module.ModuleVersionId }).ToArray(),
            owners = types.Select(t => t.Assembly).Distinct().Select(a => new { identity = a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray(),
            boundary = "22 managed data/delegate cases; callback returns null. No provider method, COM, accessibility tree, Windows or native behavior is exercised or claimed."
        }, new JsonSerializerOptions { WriteIndented = true });
    }
}
