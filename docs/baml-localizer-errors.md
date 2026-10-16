# BAML localizer errors

`System.Windows.Markup.Localizer.BamlLocalizerError` names the error categories used by BAML localization notifications. `BamlLocalizerErrorNotifyEventArgs` carries the affected `BamlLocalizableResourceKey` and category, and `BamlLocalizerErrorNotifyEventHandler` is the corresponding notification delegate. These declarations define the error vocabulary and notification shape; they do not extract BAML, detect errors, or emit notifications by themselves.

## Error categories

The enum contains eleven stable named values, numbered from 0 through 10:

| Value | Member | Meaning |
| ---: | --- | --- |
| 0 | `DuplicateUid` | Multiple elements have the same unique identifier. |
| 1 | `DuplicateElement` | A translated resource repeats an element. |
| 2 | `IncompleteElementPlaceholder` | An element placeholder is incomplete. |
| 3 | `InvalidCommentingXml` | Localization comments contain invalid XML. |
| 4 | `InvalidLocalizationAttributes` | Localization attributes are invalid. |
| 5 | `InvalidLocalizationComments` | Localization comments are invalid. |
| 6 | `InvalidUid` | An element identifier is invalid. |
| 7 | `MismatchedElements` | Translated elements do not match source elements. |
| 8 | `SubstitutionAsPlaintext` | A substitution is treated as plain text. |
| 9 | `UidMissingOnChildElement` | A child element has no unique identifier. |
| 10 | `UnknownFormattingTag` | A formatting tag is unknown. |

## Notification data and handler

`BamlLocalizerErrorNotifyEventArgs` derives from `EventArgs` and exposes read-only `Key` and `Error` properties. The key identifies the resource associated with the notification; `Error` exposes the supplied category value. Its constructor is `internal`, so consumers receive these arguments from a notifying API rather than constructing them through the public API. There is no public constructor.

The delegate signature is `void (object sender, BamlLocalizerErrorNotifyEventArgs e)`. A caller can use it as the handler type where a localization API exposes an error notification. This declaration alone does not promise a specific event source, invocation order, or BAML processing workflow.

## Validation scope

The [focused parity record](../validation/BamlLocalizerErrorsParity/README.md) documents the public metadata and runtime observations. Those results cover declaration shape and error argument behavior only; they do not establish BAML extraction, error discovery, or report-emission behavior. Native platform execution has not been tested.
