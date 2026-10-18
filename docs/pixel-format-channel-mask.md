# Pixel format channel masks

`System.Windows.Media.PixelFormatChannelMask` in PresentationCore describes the bytes of a pixel-format color-channel bit mask. It is a value type with a read-only `IList<byte> Mask` property, object and static equality, `==`, `!=`, and `GetHashCode()`.

Channel masks ordinarily come from pixel-format metadata through `PixelFormat.Masks`. That producer integration is absent from this bounded implementation. There is no public byte-array constructor or public factory for creating a populated mask. The internal byte-array constructor is an implementation detail used by focused fixtures; it is not a consumer API.

## Default values and snapshots

Normal struct initialization is available:

```csharp
using System.Windows.Media;

PixelFormatChannelMask first = default;
PixelFormatChannelMask second = new();

bool hasNoMask = first.Mask is null;                    // true
bool same = PixelFormatChannelMask.Equals(first, second); // true
int hash = first.GetHashCode();                        // 0
```

`default(PixelFormatChannelMask).Mask` returns **null**, not an empty list. Check for null before reading the returned list. When backing bytes exist, each `Mask` access returns a fresh read-only wrapper over a cloned byte array, typed as `IList<byte>`. It supports reading, enumeration and copying; list mutation operations throw `NotSupportedException`. Repeated reads return distinct snapshots, including for an empty backing array.

The internal constructor retains its array reference, and copying the struct copies that reference. If an internal producer later changes those bytes, subsequent snapshots reflect the change, while earlier snapshots retain their values. Equality and hashing also use the current backing bytes. The read-only snapshot does not make the retained internal storage immutable.

## Equality and hashing

Equality compares byte counts and then every byte in order. Distinct backing arrays with identical contents compare equal. A null backing array and an empty backing array compare equal even though their `Mask` properties return null and an empty snapshot respectively. A single zero byte differs from both because its length is one. Trailing zero bytes also affect equality.

`Equals(object)` accepts another boxed `PixelFormatChannelMask`; null and objects of other types compare unequal. The static `Equals(left, right)` method and the equality operators use the same byte comparison. The struct does not implement `IEquatable<PixelFormatChannelMask>` and has no typed instance `Equals` overload.

The canonical hash is the unchecked 32-bit sum of `mask[i] * 256 * i`. The first byte contributes zero, so every one-byte mask hashes to zero; different masks can share a hash. Use equality to compare masks, rather than comparing their hashes. Internal backing-byte changes can alter equality and hashing, so a value whose backing storage may change is unsuitable as a stable dictionary key.

The [dated validation record](validation/pixel-format-channel-mask-2026-10-18/README.md) tracks verification. The actual-product fixture, exact public metadata, genuine-reference default-state caller and whole-file coverage gates passed. Independent archive extraction and review are required before publication. This slice adds no `PixelFormat`, `PixelFormats`, WIC/native producer, image decoding, rendering or whole-WPF parity.
