// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

var resources = new ThemeResources { ["AccentLabel"] = "stored fallback" };
var label = new TextBlock();
label.Resources.MergedDictionaries.Add(resources);
label.SetResourceReference(TextBlock.TextProperty, "AccentLabel");
var first = label.Text;
resources.CurrentLabel = "Night palette";
var second = label.Text;
var passed = first == "Day palette" && second == "Night palette" && resources.Requests >= 2 && SafetyChecks.Run();
Console.WriteLine($"Resource hook example: first={first}; second={second}; requests={resources.Requests}; passed={passed}");
return passed ? 0 : 1;

/// <summary>Uses the WPF override contract to supply a changing theme resource.</summary>
public class ThemeResources : ResourceDictionary
{
    /// <summary>Gets or sets the resource delivered on the next actual consumer request.</summary>
    public string CurrentLabel { get; set; } = "Day palette";

    /// <summary>Gets the number of actual winning resource requests.</summary>
    public int Requests { get; private set; }

    /// <inheritdoc/>
    protected override void OnGettingValue(object key, ref object value, out bool canCache)
    {
        base.OnGettingValue(key, ref value, out canCache);
        if (Equals(key, "AccentLabel"))
        {
            Requests++;
            value = CurrentLabel;
            canCache = false;
        }
    }
}

/// <summary>Checks callback lock release and actual weak-consumer lifetime outside production timing.</summary>
internal static class SafetyChecks
{
    /// <summary>Runs the thread and lifetime checks.</summary>
    /// <returns>Whether both operational checks pass.</returns>
    internal static bool Run()
    {
        var dictionary = new CallbackResources { ["entry"] = "raw" };
        var storageCompleted = false;
        dictionary.Callback = () => storageCompleted = Task.Run(() => dictionary.Remove("entry")).Wait(TimeSpan.FromSeconds(5));
        var requested = dictionary["entry"];
        var ownerElement = new TextBlock();
        var wrongThreadRejected = Task.Run(() =>
        {
            try
            {
                _ = ownerElement.Text;
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }).GetAwaiter().GetResult();
        var lifetimeResources = new CallbackResources { ["entry"] = "raw" };
        var weak = CreateConsumer(lifetimeResources);
        for (var index = 0; index < 3; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        var released = !weak.IsAlive;
        GC.KeepAlive(lifetimeResources);
        Console.WriteLine($"Resource hook safety: otherThreadStorageCompleted={storageCompleted}; rawRequest={requested}; consumerReleased={released}; wrongThreadRejected={wrongThreadRejected}");
        return storageCompleted && Equals(requested, "raw") && !dictionary.ContainsKey("entry") && released && wrongThreadRejected;
    }

    /// <summary>Separates the consumer's strong references from the observation frame.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference CreateConsumer(ResourceDictionary dictionary)
    {
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetResourceReference(TextBlock.TextProperty, "entry");
        _ = target.Text;
        return new(target);
    }

    /// <summary>Runs a one-shot callback and declines retained consumer caching.</summary>
    private sealed class CallbackResources : ResourceDictionary
    {
        /// <summary>Gets or sets the request callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            base.OnGettingValue(key, ref value, out canCache);
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            canCache = false;
        }
    }
}
