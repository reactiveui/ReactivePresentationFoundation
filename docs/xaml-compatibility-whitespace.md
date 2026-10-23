# Whitespace through compatibility wrappers

The XML XAML parser follows the visible whitespace scopes used by WPF's
`XamlScanner`, compared against dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

An ignorable ProcessContent wrapper or a hidden AlternateContent wrapper does not
introduce a visible XAML scanner frame. Its `xml:space` attribute therefore does
not change the preservation mode of exposed text or visible descendants. Visible
elements inherit the visible parent's mode, apply their own override, and restore
the enclosing mode when they end. Physical namespace and markup compatibility
scopes are retained independently.

Both XML Whitespace and SignificantWhitespace tokens reach the parser. Formatting
whitespace is skipped at grammar boundaries when preservation is disabled; text
runs use WPF's chunk-aware accumulator before final boundary trimming. For
example, a whitespace-only chunk after existing text is discarded in default
mode: `one<u:Wrap> </u:Wrap>two` produces `onetwo` when Wrap is transparent.
Preserved mode retains the chunk. This source behavior differs from concatenating
all XML text and then collapsing spaces.

When compatibility processing is disabled, wrappers remain visible and their own
whitespace attributes apply normally. Attributes on property elements retain the
existing grammar validation; this change does not admit otherwise invalid
property-element attributes.

Tests in `XamlCompatibilityWhitespaceTests` cover preserved whitespace-only string content,
normalization, visible descendants and overrides, property content, empty and
sibling scopes, hidden AlternateContent, and disabled compatibility processing.
Linux validation receipts are under
`docs/compatibility-receipts/xaml-whitespace32/`.

Text normalization also follows WPF's East Asian newline rules, trimming metadata
on neighboring child types, and whitespace-significant collection metadata.
The East Asian path retains the source's historical two-character whitespace-run
condition and surrogate calculation rather than substituting standard Unicode
normalization. Preserved text removes carriage returns as WPF's accumulator does.
These checks do not establish complete WPF API or binary compatibility. Public
WPF loader/BAML integration and the remaining API surface need further work.
