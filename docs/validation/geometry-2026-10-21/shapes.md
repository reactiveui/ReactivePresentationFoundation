# Shape and mutable default follow-up

Environment: Linux, .NET SDK 11.0.100-rc.2.26504.105, net10.0 target.

Added Line, Polygon, Polyline, ordinary DependencyObject Freezable default ownership, and Shape retained stroke configuration. Implementation is C#. No additional native system function is required for this section.

Validation results are recorded after the focused build and tests complete. This is a bounded compatibility section, not a whole-WPF parity certification.

## Results

- Integrated `dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore -v:q`: succeeded, zero warnings and errors, analyzers enabled.
- Focused `*Shape*` suite: 21 passed.
- Existing RectangleTests: 9 passed; EllipseTests: 7 passed.
- WpfExtensibilityAudit against Microsoft.WindowsDesktop.App.Ref 10.0.13: all seven System.Windows.Shapes types have matching class contracts; zero missing accessible declarations or member-contract mismatches in this cohort. This audit does not compare every attribute or establish runtime parity.
- `git diff --check`: passed.

No full solution test run was performed. No remote synchronization was attempted because authentication is unavailable. Local commits retain the completed sections.
