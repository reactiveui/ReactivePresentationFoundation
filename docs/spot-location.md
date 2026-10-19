# Spot location data

> **Accepted bounded contract:** `System.Windows.Xps.Packaging.SpotLocation` is admitted in `RPF.ReachFramework`. The [dated validation dossier](validation/spot-location-2026-10-18/README.md) and [root result ledger](validation/spot-location-2026-10-18/ROOT-RESULTS.md) record the sealed v3928 technical closure, the v3938 exact-base replay, the root clean overlay replay, and the focused integration rerun. Acceptance is limited to the passive managed carrier described below.

`System.Windows.Xps.Packaging.SpotLocation` is a public, unsealed mutable class in physical assembly `ReachFramework`. It groups a page URI with two coordinates:

```csharp
using System;
using System.Windows.Xps.Packaging;

var location = new SpotLocation
{
    PageUri = new Uri("/Documents/1/Pages/2.fpage", UriKind.Relative),
    StartX = 48.5,
    StartY = 72.0,
};

Uri page = location.PageUri;
double x = location.StartX;
double y = location.StartY;
```

The parameterless constructor leaves the CLR defaults: `PageUri` is `null`, while `StartX` and `StartY` are positive zero. All three properties have public getters and setters. Each setter directly replaces one private mutable field; each getter directly returns that field. Separate instances have separate storage, and a derived class uses the same base storage because the class is unsealed.

## URI storage

`PageUri` preserves the assigned `Uri` reference. It accepts `null`, relative URIs, and absolute URIs. It does not clone the object, convert a relative URI to an absolute URI, resolve it against a base URI, inspect a package, or require an XPS part to exist.

```csharp
var relative = new Uri("/Documents/1/Pages/2.fpage", UriKind.Relative);
location.PageUri = relative;
bool sameReference = ReferenceEquals(relative, location.PageUri); // true

location.PageUri = null;
bool cleared = location.PageUri is null; // true
```

The genuine WPF 10.0.13 declaration is nullable-oblivious rather than annotated. Consumers using nullable reference types should treat `PageUri` as able to return or accept `null`.

## Exact coordinate storage

`StartX` and `StartY` accept every `double` bit pattern. The class performs no range check, finiteness check, clamping, rounding, unit conversion, canonicalization, or relationship check between the two values. It preserves positive and negative zero, subnormal values, finite extremes, positive and negative infinity, and every NaN sign and payload bit pattern.

For checks where exact IEEE 754 identity matters, compare the raw bits rather than using numeric equality:

```csharp
long bits = unchecked((long)0xfff8_0000_0000_0042UL);
double value = BitConverter.Int64BitsToDouble(bits);

location.StartX = value;
bool preserved = BitConverter.DoubleToInt64Bits(location.StartX) == bits; // true
```

Assigning `double.NaN` or an infinity is valid storage behavior. Whether those values make sense to a later consumer is the caller's responsibility. `SpotLocation` does not define coordinate units, page bounds, drawing behavior, equality, hashing, or change notification.

## Operational boundary

The class is only a managed data carrier. Constructing it or changing a property does not:

- open, read, write, or validate an XPS package;
- serialize XML or create a signature definition;
- notify `XpsSignatureDefinition` or set its modification state;
- position, draw, sign, print, or render anything;
- call native or Windows APIs.

Its source body uses only `System.Object`, `System.Uri`, and `System.Double`, so the carrier itself has no platform service dependency. That narrow fact does not establish that XPS packaging, signatures, printing, or rendering work on a portable backend or on any particular operating system. Strict `net8.0`, `net9.0`, `net10.0`, and `net11.0` owner builds and the four-asset special-version package audit passed within the recorded closure; release-feed availability and genuine Windows WPF runtime behavior are not claimed.

The validation dossier records the exact WPF 10.0.13 source, reference, runtime-metadata, license, corrected-overlay, current-main, PageMedia predecessor, and independent-review pins. The bounded result is **ACCEPT** for passive construction and storage, selected metadata/IL/layout/inventory, candidate binding, scoped coverage, and audited package shape. XPS services, broad regression coverage, release publication, and genuine Windows execution remain **HOLD**.
