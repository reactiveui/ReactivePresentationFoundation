using System.Reflection;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace ResourceReferenceException.Contracts;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void ExceptionConstructorsPreserveMessageAndOriginalKey()
    {
        const string fallback = "Operation is not valid due to the current state of the object.";
        var empty = new ResourceReferenceKeyNotFoundException();
        Require(empty.Key is null && empty.Message == fallback && empty.HResult == unchecked((int)0x80131509));
        foreach (var message in new string?[] { null, "", "problem", "{0}", "line\nbreak" })
        {
            foreach (var key in new object?[] { null, "missing", 42, new InvalidDataException("key-error"), new object() })
            {
                var error = new ResourceReferenceKeyNotFoundException(message, key);
                Require(ReferenceEquals(error.Key, key) && error.Message == (message ?? fallback));
                Require(error.InnerException is null && error.HResult == unchecked((int)0x80131509));
            }
        }
    }

    [Test]
    public void SerializationRoundTripRetainsInheritedDataAndKeyIdentity()
    {
        foreach (var key in new object?[] { null, "key", new object(), new InvalidDataException("key-error") })
        {
            var original = new ResourceReferenceKeyNotFoundException("message", key) { HelpLink = "help", Source = "source" };
            original.Data["entry"] = "data";
            var info = NewInfo();
            original.GetObjectData(info, default);
            Require(ReferenceEquals(info.GetValue("Key", typeof(object)), key));
            var entries = new List<SerializationEntry>();
            foreach (var entry in info) entries.Add(entry);
            Require(entries[0].Name == "ClassName" && entries[^1].Name == "Key");
            Require(entries[^1].ObjectType == (key?.GetType() ?? typeof(object)));
            var restored = new Restored(info);
            Require(ReferenceEquals(restored.Key, key) && restored.Message == "message");
            Require(restored.HelpLink == "help" && restored.Source == "source" && Equals(restored.Data["entry"], "data"));
            Require(restored.InnerException is null && restored.HResult == original.HResult);
        }
    }

    [Test]
    public void SerializationRejectsNullAndMissingRequiredState()
    {
        var original = new ResourceReferenceKeyNotFoundException("message", new object());
        Require(Capture(() => original.GetObjectData(null, default)) is ArgumentNullException { ParamName: "info" });
        Require(Capture(() => _ = new Restored(null)) is ArgumentNullException { ParamName: "info" });
        var info = NewInfo();
        original.GetObjectData(info, default);
        foreach (var missing in new[] { "Key", "Message" })
        {
            var incomplete = NewInfo();
            foreach (var entry in info) if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            Require(Capture(() => _ = new Restored(incomplete)) is SerializationException);
        }
        Require(Capture(() => original.GetObjectData(info, default)) is SerializationException);
    }

    [Test]
    public void LookupDistinguishesAbsentAndStoredNullAcrossScopes()
    {
        var leaf = new FrameworkElement();
        var missing = new object();
        Require(leaf.TryFindResource(missing) is null);
        Require(Capture(() => leaf.FindResource(missing)) is ResourceReferenceKeyNotFoundException failure && ReferenceEquals(failure.Key, missing));
        Require(Capture(() => leaf.FindResource(null)) is ArgumentNullException { ParamName: "resourceKey" });
        Require(Capture(() => leaf.TryFindResource(null)) is ArgumentNullException { ParamName: "resourceKey" });
        var parent = new Border { Child = leaf };
        var ancestorValue = new object();
        parent.Resources["ancestor"] = ancestorValue;
        parent.Resources["null"] = null;
        Require(ReferenceEquals(leaf.FindResource("ancestor"), ancestorValue));
        Require(ReferenceEquals(leaf.TryFindResource("ancestor"), ancestorValue));
        Require(leaf.FindResource("null") is null && leaf.TryFindResource("null") is null);
        var own = new object();
        leaf.Resources["ancestor"] = own;
        Require(ReferenceEquals(leaf.FindResource("ancestor"), own));
        leaf.Resources["ancestor"] = null;
        Require(leaf.FindResource("ancestor") is null);
        var merged = new ResourceDictionary { ["merged"] = null };
        leaf.Resources.MergedDictionaries.Add(merged);
        Require(leaf.FindResource("merged") is null);
        var application = new Application();
        RPF.Presentation.PresentationRuntime.ActivateApplication(application);
        var appValue = new object();
        application.Resources["app"] = appValue;
        application.Resources["appNull"] = null;
        try
        {
            Require(ReferenceEquals(leaf.FindResource("app"), appValue));
            Require(leaf.FindResource("appNull") is null);
            Require(leaf.TryFindResource(missing) is null);
            Require(Capture(() => leaf.FindResource(missing)) is ResourceReferenceKeyNotFoundException appFailure && ReferenceEquals(appFailure.Key, missing));
        }
        finally
        {
            application.Resources.Remove("app");
            application.Resources.Remove("appNull");
            application.Shutdown();
        }
    }

    [Test]
    public void UnchangedOfficialReferenceCompiledCallerRunsAgainstProduct()
    {
        ResourceReferenceException.Genuine.Calls.Run();
    }

    private static SerializationInfo NewInfo() => new(typeof(ResourceReferenceKeyNotFoundException), new FormatterConverter());
    private static Exception? Capture(Action action) { try { action(); return null; } catch (Exception error) { return error; } }
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Resource contract assertion failed."); }
    private sealed class Restored(SerializationInfo? info) : ResourceReferenceKeyNotFoundException(info, default);
}
