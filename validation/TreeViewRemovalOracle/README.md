# Tree selection removal oracle

Runs TUnit against genuine Microsoft WPF 11.0.0 on Windows. `RemovalTests` checks selected leaf and branch removal, root fallback, clearing children and roots, generated leaf containers, explicit selection before layout, reentrant selection, removal during selection callbacks, and reparenting a removed item.

`PresentationTests` checks that the native expansion target is nonfocusable and toggles expansion without selecting its item, and that explicit null brushes and asymmetric border thickness reach the native template. Portable presentation regressions are in `tests/RPF.Presentation.Tests/TreeViewPresentationTests.cs`.

Run `dotnet run --project validation/TreeViewRemovalOracle/TreeViewRemovalOracle.csproj -- --report-trx`.

The matching portable regressions are in `tests/RPF.Presentation.Tests/TreeViewRemovalTests.cs`. A removed selected nested item selects its surviving parent. Removing a realized selected root selects the first remaining root; an unrealized remaining root does not become selected automatically.
