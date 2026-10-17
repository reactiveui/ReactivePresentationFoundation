Full declared public/protected metadata companion

The original four-argument flat checker remains unchanged. New modes:

```
Metadata capture /absolute/path/PresentationCore.dll > reference-or-product.json
Metadata compare reference.json product.json
Metadata control reference.json whitespace.json whitespace
Metadata control reference.json protected.json protected
Metadata control reference.json nullable.json nullable
Metadata control reference.json flags.json flags
Metadata control reference.json parameter.json parameter
Metadata control reference.json return.json return
```

Compare parses JSON, compares the contract structurally, and reports both raw and semantic equality. Source path, SHA256 and MVID remain in each untouched capture as provenance. Semantic comparison removes only physical NullableAttribute and NullableContextAttribute rows: recursive effective read/write nullability remains mandatory. No member, visibility, signature, flag or other attribute is filtered. The whitespace control should pass compare; the five remaining controls should fail with exit 1. Controls mutate captured JSON fixtures and do not change assemblies.

Capture uses MetadataLoadContext with product-local assemblies first and the genuine desktop/core 10.0.13 reference directories. The selected type is System.Windows.Media.Imaging.BitmapSizeOptions. This is metadata evidence only, not a Windows runtime behavior claim.
