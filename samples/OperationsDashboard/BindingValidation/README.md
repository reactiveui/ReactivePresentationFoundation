# Binding validation

This screen shows how to check user input before and after it reaches your data.

It uses `ValidationRule`, `IDataErrorInfo`, `INotifyDataErrorInfo`, exception validation, `Validation.Error` events, a style trigger for error display and a `BindingGroup` that commits or cancels several fields together. For new code, `INotifyDataErrorInfo` is the better choice than `IDataErrorInfo`.

The [Operations Dashboard](../README.md) links these files. Choose **Binding validation** there. Set `RPF_VALIDATION_PARITY_SCENARIO=full` to run every step automatically.

See [validation](../../../docs/data/validation.md).
