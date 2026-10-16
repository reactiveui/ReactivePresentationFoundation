using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
namespace ResourceProperty;

public static class Journal
{
    public static readonly Exception BodyError = new InvalidOperationException("body-sentinel");
    public static readonly Exception GetterError = new InvalidOperationException("getter-sentinel");
    public static readonly Exception BeginError = new InvalidOperationException("begin-sentinel");
    public static readonly Exception EndError = new InvalidOperationException("end-sentinel");
    public static readonly List<string> Events = new();
    public static string Mode = "";
    public static OwnerBase? Captured;
    public static bool Recording = true;
    public static int Owners;
    public static int Entries;
    public static int Getters;
    public static int TemplateGetters;
    public static void Log(string text) { if (Recording) Events.Add(text); }
    public static OwnerBase Owner() => Volatile.Read(ref Captured) ?? throw new InvalidOperationException("Owner was not captured.");
}
public sealed class TrackedDictionary : ResourceDictionary, ISupportInitialize
{
    public TrackedDictionary(string identity) => Identity = identity;
    public string Identity { get; }
    public int BeginAttempts { get; private set; }
    public int Acquired { get; private set; }
    public int EndAttempts { get; private set; }
    public bool Active { get; private set; }
    void ISupportInitialize.BeginInit()
    {
        BeginAttempts++;
        if (Journal.Mode == "begin-error") throw Journal.BeginError;
        base.BeginInit();
        Acquired++;
        Active = true;
        if (Journal.Recording) Journal.Events.Add("begin:" + Identity);
        if (Journal.Mode == "begin-switch") Journal.Owner().Current = Journal.Owner().Second;
    }
    void ISupportInitialize.EndInit()
    {
        EndAttempts++;
        Active = false;
        if (Journal.Recording) Journal.Events.Add("end:" + Identity);
        base.EndInit();
        if (Journal.Mode is "end-error" or "body-end-error") throw Journal.EndError;
        if (Journal.Mode == "end-reopen") ((ISupportInitialize)this).BeginInit();
    }
}
public class OwnerBase : Grid
{
    protected OwnerBase()
    {
        Id = ++Journal.Owners;
        First = new("A" + Id);
        Second = new("B" + Id);
        Current = First;
        Journal.Captured = this;
        if (Journal.Mode == "foreign-phase") ((ISupportInitialize)First).BeginInit();
    }
    public int Id { get; }
    public TrackedDictionary First { get; }
    public TrackedDictionary Second { get; }
    public ResourceDictionary Current { get; set; }
    public int GetterCalls { get; private set; }
    public new ResourceDictionary Resources
    {
        get
        {
            GetterCalls++;
            Journal.Getters++;
            if (Journal.Recording) Journal.Events.Add("get:" + Id + ":" + GetterCalls);
            if (Journal.Mode is "getter-error" or "competing-errors") throw Journal.GetterError;
            if ((Journal.Mode is "switch-second-getter" or "two-block-switch") && GetterCalls == 2) Current = Second;
            return Journal.Mode == "getter-null" ? null! : Current;
        }
    }
}
public partial class Owner : OwnerBase { public Owner() => InitializeComponent(); }
public partial class EmptyOwner : OwnerBase { public EmptyOwner() => InitializeComponent(); }
public partial class TwoBlockOwner : OwnerBase { public TwoBlockOwner() => InitializeComponent(); }
public partial class MergedOwner : OwnerBase { public MergedOwner() => InitializeComponent(); }
public partial class SourceOwner : OwnerBase { public SourceOwner() => InitializeComponent(); }
public sealed class Entry
{
    public Entry()
    {
        var owner = Journal.Owner();
        Journal.Entries++;
        if (Journal.Recording) Journal.Events.Add("entry:" + Journal.Entries + ":A-active=" + owner.First.Active);
        if (Journal.Mode is "entry-error" or "competing-errors") throw Journal.BodyError;
        if (Journal.Mode == "entry-switch" && Journal.Entries == 1) owner.Current = owner.Second;
        if (Journal.Mode == "same-owner" && Journal.Entries == 1) ((Owner)owner).InitializeComponent();
        if (Journal.Mode == "other-owner" && Journal.Entries == 1)
        {
            try { var nested = new EmptyOwner(); Journal.Log("nested-initialized:" + nested.IsInitialized); }
            finally { Journal.Captured = owner; }
        }
    }
    public double Value
    {
        set
        {
            if (Journal.Mode is "setter-error" or "body-end-error" && Journal.Entries == 2) throw Journal.BodyError;
        }
    }
}
public partial class TemplateOwner : Grid
{
    public TemplateOwner()
    {
        First = new();
        First["Accent"] = "A";
        Second = new();
        Second["Accent"] = "B";
        Current = First;
        InitializeComponent();
    }
    public ResourceDictionary? First { get; private set; }
    public ResourceDictionary Second { get; }
    public ResourceDictionary Current { get; set; }
    public int GetterCalls { get; private set; }
    public new ResourceDictionary Resources { get { GetterCalls++; Journal.TemplateGetters++; return Current; } }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public object[] CaptureAndSwitch(bool holdOld)
    {
        var old = First ?? throw new InvalidOperationException("Old dictionary already released.");
        var template = (DataTemplate)old["row"];
        var weak = new WeakReference(old);
        Current = Second;
        First = null;
        return new object[] { this, template, weak, holdOld ? old : null! };
    }
}
public static class PublicCalls
{
    public static void SetMode(string mode)
    {
        Journal.Mode = mode;
        Journal.Recording = true;
        Journal.Events.Clear();
        Journal.Captured = null;
        Journal.Owners = Journal.Entries = Journal.Getters = Journal.TemplateGetters = 0;
        ResourceDictionary.RegisterSource(new Uri("memory://resources-before/source"), static () =>
        {
            var owner = Journal.Owner();
            Journal.Log("source:A-active=" + owner.First.Active);
            if (Journal.Mode == "source-switch") owner.Current = owner.Second;
            return new ResourceDictionary { ["loaded"] = "source-value" };
        });
    }
    public static object Construct()
    {
        return Journal.Mode switch
        {
            "empty" => new EmptyOwner(),
            "two-block" or "two-block-switch" => new TwoBlockOwner(),
            "merged" => new MergedOwner(),
            "source" or "source-switch" => new SourceOwner(),
            _ => new Owner(),
        };
    }
    public static object Snapshot(Exception? error)
    {
        var owner = Journal.Owner();
        var firstKind = ReferenceEquals(error, Journal.BodyError) ? "body" : ReferenceEquals(error, Journal.GetterError) ? "getter" :
            ReferenceEquals(error, Journal.BeginError) ? "begin" : ReferenceEquals(error, Journal.EndError) ? "end" : error is null ? "none" : "other";
        var result = new { mode = Journal.Mode, firstKind, errorType = error?.GetType().FullName, errorMessage = error?.Message,
            owner = owner.Id, owner.IsInitialized, owner.GetterCalls, owners = Journal.Owners, entries = Journal.Entries,
            getters = Journal.Getters, first = DictionarySnapshot(owner.First), second = DictionarySnapshot(owner.Second),
            events = Journal.Events.ToArray(), thread = Environment.CurrentManagedThreadId };
        Journal.Mode = "manual-cleanup";
        if (owner.First.Active) ((ISupportInitialize)owner.First).EndInit();
        if (owner.Second.Active) ((ISupportInitialize)owner.Second).EndInit();
        Journal.Captured = null;
        return result;
    }
    public static object Calibrate()
    {
        var dictionary = new TrackedDictionary("calibration");
        ((ISupportInitialize)dictionary).BeginInit();
        var active = dictionary.Active;
        Exception? duplicate = null;
        try { ((ISupportInitialize)dictionary).BeginInit(); } catch (Exception error) { duplicate = error; }
        ((ISupportInitialize)dictionary).EndInit();
        return new { initiallyActive = active, duplicateRejected = duplicate is InvalidOperationException, dictionary.BeginAttempts,
            dictionary.Acquired, dictionary.EndAttempts, endedActive = dictionary.Active, thread = Environment.CurrentManagedThreadId };
    }
    public static object TemplateLate()
    {
        var owner = new TemplateOwner();
        var initialGets = owner.GetterCalls;
        var capture = owner.CaptureAndSwitch(false);
        var value = (TextBlock)((DataTemplate)capture[1]).LoadContent();
        return new { initialGets, afterGets = owner.GetterCalls, value.Text, value.IsInitialized,
            thread = Environment.CurrentManagedThreadId };
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object[] Lifetime(bool holdOld) => new TemplateOwner().CaptureAndSwitch(holdOld);
    public static object CreateOwner() => new Owner();
    public static Func<object> PrepareFactory()
    {
        var state = new TemplateOwner().CaptureAndSwitch(false);
        var template = (DataTemplate)state[1];
        return () => template.LoadContent();
    }
    public static void ResetCounters()
    {
        Journal.Recording = false;
        Journal.Events.Clear();
        Journal.Owners = Journal.Entries = Journal.Getters = Journal.TemplateGetters = 0;
        Journal.Captured = null;
    }
    public static object Counters() => new { owners = Journal.Owners, entries = Journal.Entries, getters = Journal.Getters,
        templateGetters = Journal.TemplateGetters, thread = Environment.CurrentManagedThreadId };
    private static object DictionarySnapshot(TrackedDictionary dictionary) => new { dictionary.Identity, dictionary.BeginAttempts,
        dictionary.Acquired, dictionary.EndAttempts, dictionary.Active, dictionary.Count,
        keys = dictionary.Keys.Cast<object>().Select(key => key.ToString()).Order(StringComparer.Ordinal).ToArray(),
        merged = dictionary.MergedDictionaries.Count, source = dictionary.Source?.OriginalString };
}
