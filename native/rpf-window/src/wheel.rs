//! Unit-aware wheel conversion shared by native dispatch and protocol adapters.

const LINE_UNIT_DELTA: f64 = 120.0;

#[derive(Clone, Copy)]
pub(crate) enum WheelUnit {
    Lines,
    Pixels,
}

/// Returns saturated whole units and signed fractional remainders.
/// Invalid inputs or arithmetic overflow reject both axes atomically.
pub(crate) fn normalize_wheel_delta(
    unit: WheelUnit,
    horizontal: f64,
    vertical: f64,
    remainder: (f64, f64),
) -> Option<((i32, i32), (f64, f64))> {
    let scale = match unit {
        WheelUnit::Lines => LINE_UNIT_DELTA,
        WheelUnit::Pixels => 1.0,
    };
    let (horizontal, horizontal_remainder) = normalize_axis(horizontal, remainder.0, scale)?;
    let (vertical, vertical_remainder) = normalize_axis(vertical, remainder.1, scale)?;
    Some(((horizontal, vertical), (horizontal_remainder, vertical_remainder)))
}

fn normalize_axis(delta: f64, remainder: f64, scale: f64) -> Option<(i32, f64)> {
    if !delta.is_finite() || !remainder.is_finite() {
        return None;
    }
    let scaled = delta * scale;
    if !scaled.is_finite() {
        return None;
    }
    let accumulated = remainder + scaled;
    if !accumulated.is_finite() {
        return None;
    }
    let whole = accumulated.trunc();
    // Discard excess whole units at saturation; retain only the signed fraction.
    Some((whole as i32, accumulated - whole))
}
