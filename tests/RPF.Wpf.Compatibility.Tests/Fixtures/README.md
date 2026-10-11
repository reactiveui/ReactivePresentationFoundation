The fixture DLL was compiled without portable RPF references by the Microsoft WPF SDK for net10.0-windows on 2026-10-11. Its source and SDK directives are preserved in WpfPrecompiledControl.cs.txt. It references the signed Microsoft PresentationFramework and WindowsBase identities and exercises a custom dependency property and Button content.

SHA-256: F44921DD801DEEBC992B3F9D7591D0D9C2D33C0B2C0AED12358EE1E0F7548381

To regenerate on Windows, copy the text source to WpfPrecompiledControl.cs and run dotnet build WpfPrecompiledControl.cs. Keep this checked-in DLL unchanged during compatibility tests; it is loaded through the host without PE rewriting.
