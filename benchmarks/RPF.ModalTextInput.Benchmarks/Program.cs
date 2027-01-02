// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.ModalTextInput.Benchmarks;

if (args is ["--trace-folder-completion", var variant, var loops] && int.TryParse(loops, out var folderIterations))
{
    const int TraceFolders = 8;
    var fixture = new MacFolderOptionsBenchmarks { Folders = TraceFolders };
    fixture.Setup();
    Func<bool> operation = variant switch
    {
        "base" => fixture.Original,
        "changed" => fixture.Complete,
        _ => throw new ArgumentException("Expected base or changed."),
    };
    for (var index = 0; index < folderIterations; index++)
    {
        if (!operation())
        {
            throw new InvalidOperationException("Folder selection failed.");
        }
    }
}
else if (args is ["--trace-files", var operation])
{
    const int TraceOperations = 100_000;
    var fixture = new MacFileDialogBenchmarks();
    fixture.Setup();
    for (var index = 0; index < TraceOperations; index++)
    {
        if (!(operation == "accept" ? fixture.Accept() : fixture.PrepareAndAccept()))
        {
            throw new InvalidOperationException("File selection was rejected.");
        }
    }
}
else if (args is ["--trace-clauses", var repetitions] && int.TryParse(repetitions, out int count))
{
    const int TraceClauses = 4;
    using var fixture = new ImeClauseBenchmarks { Clauses = TraceClauses };
    fixture.Setup();
    var accepted = false;
    var commands = 0;
    for (int i = 0; i < count; i++)
    {
        accepted = fixture.Reconvert();
        commands = fixture.DrawClauses();
    }

    if (commands == 0 || (!accepted && Environment.GetEnvironmentVariable("RPF_REQUIRE_RECONVERSION") == "1"))
    {
        throw new InvalidOperationException("The clause benchmark did not draw or route the command.");
    }
}
else if (args is ["--trace-folder-environment", var token])
{
    const int TraceOperations = 100_000;
    var fixture = new FolderEnvironmentBenchmarks
    {
        Token = token switch
        {
            "plain" => false,
            "token" => true,
            _ => throw new ArgumentException("Folder name must be plain or token."),
        },
    };
    fixture.Setup();
    try
    {
        string[]? result = null;
        for (var index = 0; index < TraceOperations; index++)
        {
            result = fixture.Resolve();
        }

        GC.KeepAlive(result);
    }
    finally
    {
        fixture.Cleanup();
    }
}
else if (args is ["--trace-folder-selection", var selection])
{
    const int TraceOperations = 2_000_000;
    const int TraceChildren = 4;
    var fixture = new FolderMixedSelectionBenchmarks
    {
        Children = TraceChildren,
        Mixed = selection switch
        {
            "mixed" => true,
            "current" => false,
            _ => throw new ArgumentException("Selection case must be mixed or current."),
        },
    };
    fixture.Setup();
    string? result = null;
    for (var index = 0; index < TraceOperations; index++)
    {
        result = fixture.ReconcileSelection();
    }

    GC.KeepAlive(result);
}
else if (args is ["--preflight-window"])
{
    foreach (var explicitDimensions in new[] { false, true })
    {
        foreach (var sizing in new[] { SizeToContent.Manual, SizeToContent.Width, SizeToContent.Height, SizeToContent.WidthAndHeight })
        {
            var fixture = new WindowCreationBenchmarks { ExplicitDimensions = explicitDimensions, Sizing = sizing };
            fixture.Setup();
            fixture.Cleanup();
        }
    }
}
else if (args is ["--trace-window", var dimension])
{
    const int TraceOperations = 1_000;
    var fixture = new WindowCreationBenchmarks
    {
        ExplicitDimensions = dimension switch
        {
            "explicit" => true,
            "auto" => false,
            _ => throw new ArgumentException("Dimension case must be explicit or auto."),
        },
        Sizing = SizeToContent.Manual,
    };
    fixture.Setup();
    try
    {
        for (var i = 0; i < TraceOperations; i++)
        {
            fixture.ShowAndClose();
        }
    }
    finally
    {
        fixture.Cleanup();
    }
}
else if (args is ["--preflight-ime"])
{
    foreach (var rich in new[] { false, true })
    {
        foreach (var loss in new[] { FocusLoss.None, FocusLoss.Start, FocusLoss.Update, FocusLoss.Restore })
        {
            var fixture = new ImeFocusBenchmarks { Rich = rich, Loss = loss };
            fixture.Setup();
            fixture.Cleanup();
        }
    }
}
else if (args is ["--trace-ime", var editor, var focus])
{
    const int TraceBatches = 1_250;
    var rich = editor switch
    {
        "text" => false,
        "rich" => true,
        _ => throw new ArgumentException("Editor must be text or rich."),
    };
    var loss = focus switch
    {
        "none" => FocusLoss.None,
        "start" => FocusLoss.Start,
        "update" => FocusLoss.Update,
        "restore" => FocusLoss.Restore,
        _ => throw new ArgumentException("Focus case must be none, start, update, or restore."),
    };
    var fixture = new ImeFocusBenchmarks { Rich = rich, Loss = loss };
    fixture.Setup();
    var operations = 0;
    try
    {
        for (var i = 0; i < TraceBatches; i++)
        {
            fixture.SetupBatch();
            fixture.PumpPreedit();
            operations += ImeFocusBenchmarks.BatchSize;
            fixture.CleanupBatch();
        }
    }
    finally
    {
        fixture.Cleanup();
    }

    if (operations != TraceBatches * ImeFocusBenchmarks.BatchSize)
    {
        throw new InvalidOperationException($"Incomplete trace workload: {operations} operations.");
    }
}
else if (args is ["--trace", var mode])
{
    const int TraceOperations = 5_000_000;
    var fixture = new ModalTextInputBenchmarks { Suppressed = mode == "suppressed" };
    fixture.Setup();
    try
    {
        for (var i = 0; i < TraceOperations; i++)
        {
            fixture.PumpModeChange();
        }
    }
    finally
    {
        fixture.Cleanup();
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(ModalTextInputBenchmarks).Assembly).Run(args);
}
