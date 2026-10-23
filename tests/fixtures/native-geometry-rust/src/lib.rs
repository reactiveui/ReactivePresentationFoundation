//! Stable, allocation-free C ABI foundation. No window or renderer is implemented.

/// ABI version 1; breaking ABI changes increment this value.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_abi_version() -> u32 {
    1
}

/// Bit 0: rectangle hit testing. No rendering capability is advertised.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_capabilities() -> u32 {
    1
}

/// Half-open rectangle containment: left/top included, right/bottom excluded.
/// Returns -1 for invalid geometry, 0 outside, 1 inside.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_rect_contains(
    x: f64,
    y: f64,
    width: f64,
    height: f64,
    px: f64,
    py: f64,
) -> i32 {
    if ![x, y, width, height, px, py].iter().all(|v| v.is_finite()) || width < 0.0 || height < 0.0 {
        return -1;
    }
    let right = x + width;
    let bottom = y + height;
    if !right.is_finite() || !bottom.is_finite() {
        return -1;
    }
    i32::from(px >= x && py >= y && px < right && py < bottom)
}
