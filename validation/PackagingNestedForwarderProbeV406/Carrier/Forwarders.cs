// Deliberately reference only accessible public outer types.
// No duplicate type definitions, nested typeof expression, visibility rewrite,
// hand-authored metadata, friend assembly, or post-build PE modification.
using System.Runtime.CompilerServices;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: TypeForwardedTo(typeof(System.IO.Packaging.Package))]
[assembly: TypeForwardedTo(typeof(System.IO.Packaging.PackUriHelper))]
