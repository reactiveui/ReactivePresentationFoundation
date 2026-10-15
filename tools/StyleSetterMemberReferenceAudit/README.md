# Selected MemberRef profile reader

This metadata-only reader compares selected call-site declaration signatures with the current Style/trigger setter getter and UIElementCollection.Add declarations. Its historical `obsolete`/`obsoleteCount` field names mean a current-profile difference; they are not a runtime incompatibility verdict. In particular a void-returning Add MemberRef can still bind the inherited Collection<UIElement>.Add method. Actual loader/fixture execution is required to establish failure or success.

The [combined validation record](../../docs/validation/style-setters-current-eae35d5/README.md) preserves raw output and a transparent jq transformation with accurate profile labels. Its actual negative control identifies the old Style and TriggerBase setter getter returns. The current selected assembly set has no profile differences. No PE implementation bodies are read.
