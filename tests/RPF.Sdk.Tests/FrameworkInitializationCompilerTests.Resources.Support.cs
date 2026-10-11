// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Supplies independent getter and phase witnesses for actual generated resource population.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>The public-protocol fixture used by actual emitted page and template consumers.</summary>
    private const string ResourcePopulationSupport = """
        internal static class ResourceJournal
        {
            internal static readonly Exception Body = new InvalidOperationException("resource-body");
            internal static readonly Exception Getter = new InvalidOperationException("resource-getter");
            internal static readonly Exception Begin = new InvalidOperationException("resource-begin");
            internal static readonly Exception End = new InvalidOperationException("resource-end");
            internal static string Mode = "stable";
            internal static View? Owner;
            internal static int Entries;
            internal static bool SourceSawActive;
            internal static readonly List<string> Phases = new();
        }
        public sealed class PopulationDictionary : global::System.Windows.ResourceDictionary, global::System.ComponentModel.ISupportInitialize
        {
            public int Attempts;
            public int Begins;
            public int Ends;
            public bool Active;
            void global::System.ComponentModel.ISupportInitialize.BeginInit()
            {
                Attempts++;
                if (ResourceJournal.Mode == "begin-error") throw ResourceJournal.Begin;
                base.BeginInit(); Begins++; Active = true;
                if (ResourceJournal.Mode == "begin-switch") ResourceJournal.Owner!.Current = ResourceJournal.Owner.Second;
            }
            void global::System.ComponentModel.ISupportInitialize.EndInit()
            {
                Ends++; Active = false; base.EndInit();
                if (ResourceJournal.Mode == "end-switch") ResourceJournal.Owner!.Current = ResourceJournal.Owner.Second;
                if (ResourceJournal.Mode == "end-reopen")
                {
                    ((global::System.ComponentModel.ISupportInitialize)this).BeginInit();
                    throw ResourceJournal.End;
                }
                if (ResourceJournal.Mode is "end-error" or "body-end-error") throw ResourceJournal.End;
            }
        }
        public partial class View
        {
            public View() { Current = First; ResourceJournal.Owner = this; }
            public PopulationDictionary First { get; } = new();
            public PopulationDictionary Second { get; } = new();
            public global::System.Windows.ResourceDictionary Current { get; set; }
            public int Gets;
            public new global::System.Windows.ResourceDictionary Resources
            {
                get
                {
                    Gets++;
                    if (ResourceJournal.Mode is "getter-error" or "competing-errors") throw ResourceJournal.Getter;
                    if (ResourceJournal.Mode == "getter-switch" && Gets == 2) Current = Second;
                    return Current;
                }
            }
        }
        public sealed class PopulationEntry
        {
            public PopulationEntry()
            {
                ResourceJournal.Entries++;
                var owner = ResourceJournal.Owner!;
                ResourceJournal.Phases.Add(owner.First.Active ? "A" : owner.Second.Active ? "B" : "none");
                if (ResourceJournal.Mode == "competing-errors") throw ResourceJournal.Body;
                if (ResourceJournal.Mode == "entry-switch") owner.Current = owner.Second;
            }
            public double Value
            {
                set
                {
                    if ((ResourceJournal.Mode is "body-error" or "body-end-error") && ResourceJournal.Entries == 2)
                        throw ResourceJournal.Body;
                }
            }
        }
        public sealed class PopulationFactoryHost : global::System.Windows.Controls.UserControl
        {
            public PopulationFactoryHost() { Last = this; Current = Dictionary; Dictionary["Accent"] = "A"; }
            public static PopulationFactoryHost? Last;
            public PopulationDictionary Dictionary { get; } = new();
            public global::System.Windows.ResourceDictionary Current { get; set; }
            public int Gets;
            public new global::System.Windows.ResourceDictionary Resources { get { Gets++; return Current; } }
        }
        """;

    /// <summary>Two real resource entries with observable constructor and setter callbacks.</summary>
    private const string ResourcePopulationEntries = """
        <probe:PopulationEntry x:Key="first" Value="1" />
        <probe:PopulationEntry x:Key="second" Value="2" />
        """;
}
