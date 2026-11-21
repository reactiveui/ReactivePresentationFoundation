# Binding-list filter integration

This managed TUnit fixture disables `RPF.CollectionViewReflectionFallbackEnabled` and exercises `BindingListCollectionView.CustomFilter` against an actual registered filtering list. It checks that the registered operation receives the filter, the ordinary annotated setter is not called, and clearing the filter calls `RemoveFilter`.

On Fedora 45 the focused case passed. This complements the source-linked Native AOT registry fixture; it does not establish Native AOT support for the complete collection view or folder dialog. The ordinary WPF-compatible path is covered separately by `validation/DataGridPropertyRegistration`.
