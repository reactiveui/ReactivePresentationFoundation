# Tree selection removal oracle

Runs TUnit against genuine Microsoft WPF 11.0.0 on Windows. `RemovalTests` checks selected leaf and branch removal, root fallback, clearing children and roots, generated leaf containers, explicit selection before layout, reentrant selection, removal during selection callbacks, and reparenting a removed item.

Run `dotnet run --project validation/TreeViewRemovalOracle/TreeViewRemovalOracle.csproj -- --report-trx`.

The matching portable regressions are in `tests/RPF.Presentation.Tests/TreeViewRemovalTests.cs`. A removed selected nested item selects its surviving parent. Removing a realized selected root selects the first remaining root; an unrealized remaining root does not become selected automatically.
