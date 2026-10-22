# TextBounds and TextRunBounds

The sealed WPF result types now expose their canonical read-only getters with
internal construction. TextBounds retains its supplied run-bound list directly;
there is no wrapper or defensive copy. TextRunBounds retains the run and source
index, computing its length with unchecked end-minus-start subtraction. Neither
carrier validates indices, directions, null references or empty rectangles.
Readonly private storage prevents accidental replacement without changing the API.

The [pinned WPF source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextBounds.cs)
defines both types. RPF keeps them in separate files for its source-style rules.
Internal parameter spelling is private implementation detail; public signatures,
construction accessibility, slot flags and nullable-oblivious getters are retained.
The only suppressions prevent primary constructors from making WPF's internal
construction public.

See [local validation](validation/text-bounds-2026-10-22/README.md). Tests exercise
internal construction by reflection, without adding a public factory. These are
formatter result carriers; TextFormatter/TextLine result production remains
outstanding.
