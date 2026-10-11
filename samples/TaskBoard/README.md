# Project task board

An ordinary WPF task editor with projects, nested observable task collections and reusable TaskCard views. Add tasks, edit their titles, mark tasks complete and hide completed tasks. Summary bindings and completion converters update with the same INotifyPropertyChanged models on both backends.

The sample uses nested ItemsControl data templates, two-way TextBox and CheckBox bindings, filtered observable collections, a merged theme dictionary, implicit label styles and a button template with a named trigger target. Filtering rebuilds each project's visible collection; it does not rely on the unimplemented WPF CollectionView filtering surface.

The application project differs from `TaskBoard.csproj.before` only by replacing `Microsoft.NET.Sdk` with `RPF.Sdk`. Its XAML and C# are unchanged between native WPF and portable builds. The board deliberately uses the currently supported control subset.

The repository smoke command publishes both backends and runs TUnit checks for realized nested views, bound Unicode edits, item changes, completion conversion, filtering, themes, layout and screenshot pixels. Test-only instrumentation is included through `RPFAdvancedProbeSource`; committed text is synthetic and does not claim operating-system keyboard injection.
