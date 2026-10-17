# Calendar date ranges

`System.Windows.Controls.CalendarDateRange` is a sealed `INotifyPropertyChanged` range with `Start` and `End`. The parameterless constructor spans `DateTime.MinValue` through `DateTime.MaxValue`; the single-date constructor uses that date for both bounds. Constructor values retain their time and `DateTime.Kind`; setters use `DateTime` equality when deciding whether a value changed.

`End` reports the later of the stored end and `Start`. A reversed constructor range is accepted. Moving `Start` can expose a previously stored end again. Setting `End` to a value whose coerced result equals the current visible end does nothing, including leaving the stored end unchanged.

A changed `Start` raises `PropertyChanged("Start")`, followed by `PropertyChanged("End")` only when the visible end changes. A changed visible end raises `PropertyChanged("End")`. Notifications are synchronous. Internal prechange notification runs before assignment and can veto by throwing; inclusive intersection and the internal changing arguments support subsequent calendar work. These internal contracts do not establish a Calendar control, rendering, selection or date-picker implementation.

Public event accessors forward to a private field-like event, preserving compiler-provided atomic subscription updates and SDK-exact public accessor metadata. Notification invocation retains normal delegate snapshot semantics; date mutations themselves are not made thread-safe.

The [dated evidence seal](validation/calendar-date-range-2026-10-17/README.md) records the accepted recovery-v1256 .NET 10 cohort: eight passing tests, an official-reference caller against six physical application-directory actors, exact raw and semantic public metadata with 313 rejected leaf mutations, and whole-file coverage of both new sources at 40/40 executable lines and 14/14 branches. Official WindowsDesktop 10.0.13 references supply compile and metadata input; no Windows runtime oracle is claimed. Strict framework and facade .NET 10 builds completed with zero warnings and errors. Other frameworks and the separate pending System.Xaml receiver fixture are outside this acceptance.
