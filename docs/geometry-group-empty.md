# GeometryGroup emptiness

GeometryGroup.IsEmpty now asks each child whether it is empty and stops at the
first nonempty child. It no longer constructs flattened path geometry merely to
answer a structural query. Null/empty children and all-empty nested groups return
true; zero-length lines, zero-radius ellipses and bare path figures remain
structurally nonempty, regardless of a singular group transform.

This follows the [pinned WPF v10.0.13 implementation](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GeometryGroup.cs).
The indexed loop also avoids allocating an enumerator. The fixed-input local
probe records allocation falling from 10,457,088 bytes to zero over 256 warmed
calls on a group containing one zero-radius ellipse. These measurements apply
to this scenario; elapsed samples are not native WPF performance comparisons.

See the [validation receipt](validation/geometry-group-empty-2026-10-22/README.md).
Public declarations are unchanged. Curve-preserving group conversion, transformed
arc foundations and complete native geometry behavior remain separate work.
