# Coerced style

A type can replace the style of its elements by overriding the metadata of `FrameworkElement.StyleProperty` with a coerce
callback, as in WPF. The callback receives the style found for the element and returns the style to use:

- an element with a style of its own (local or from a parent template) passes that style to the callback;
- any other element passes the style found by the resource lookup (the implicit or theme style, or null);
- `CoerceValue(StyleProperty)` evaluates the callback again, applies the style it returns, and removes the style when the
  callback returns the style found for the element again.

The style an element has published from an earlier selection is not a base value. The property engine asks the element for the
value to hand to a coerce callback (`DependencyObject.ReadCoercionBase`), and a framework element without a style of its own
answers with the style from the lookup. Without this the callback received its own earlier result, so a style it had supplied
could never be taken back and no property change was raised.

For other properties the engine already hands the callback the default value each time a property without a value is
coerced; `CoerceDefaultValueTests` keeps that.

Verified on Linux. Not verified on Windows or macOS.
