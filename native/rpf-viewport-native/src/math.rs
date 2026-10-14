use crate::abi::{Status, INVALID_ARGUMENT, UNSUPPORTED};

pub const IDENTITY: [f64; 16] = [
    1., 0., 0., 0., 0., 1., 0., 0., 0., 0., 1., 0., 0., 0., 0., 1.,
];
pub fn multiply(a: &[f64; 16], b: &[f64; 16]) -> [f64; 16] {
    let mut c = [0.; 16];
    for row in 0..4 {
        for col in 0..4 {
            for k in 0..4 {
                c[row * 4 + col] += a[row * 4 + k] * b[k * 4 + col];
            }
        }
    }
    c
}
/// WPF v*W becomes W^T*v in WGSL. WGSL matrices store columns, so W's
/// row-major bytes ALREADY are W^T's column-major bytes. Do not transpose twice.
pub fn gpu_columns(row_major: &[f64; 16]) -> Result<[[f32; 4]; 4], Status> {
    let mut columns = [[0.; 4]; 4];
    for i in 0..16 {
        let narrowed = row_major[i] as f32;
        if !row_major[i].is_finite() || !narrowed.is_finite() {
            return Err(INVALID_ARGUMENT);
        }
        columns[i / 4][i % 4] = narrowed;
    }
    Ok(columns)
}
pub fn affine_inverse(m: &[f64; 16]) -> Result<[f64; 16], Status> {
    gpu_columns(m)?;
    if m[3] != 0. || m[7] != 0. || m[11] != 0. || m[15] != 1. {
        return Err(UNSUPPORTED);
    }
    let mut a = [[0.; 8]; 4];
    for r in 0..4 {
        for c in 0..4 {
            a[r][c] = m[r * 4 + c];
        }
        a[r][r + 4] = 1.;
    }
    for c in 0..4 {
        let pivot = (c..4)
            .max_by(|&x, &y| a[x][c].abs().total_cmp(&a[y][c].abs()))
            .unwrap();
        if a[pivot][c] == 0. {
            return Err(UNSUPPORTED);
        }
        a.swap(c, pivot);
        let p = a[c][c];
        for value in &mut a[c] {
            *value /= p;
        }
        let pivot_row = a[c];
        for (row_index, row) in a.iter_mut().enumerate() {
            if row_index != c {
                let factor = row[c];
                for (value, pivot_value) in row.iter_mut().zip(pivot_row) {
                    *value -= factor * pivot_value;
                }
            }
        }
    }
    let mut inverse = [0.; 16];
    for r in 0..4 {
        for c in 0..4 {
            inverse[r * 4 + c] = a[r][c + 4];
        }
    }
    gpu_columns(&inverse)?;
    Ok(inverse)
}
pub fn transpose(m: &[f64; 16]) -> [f64; 16] {
    let mut t = [0.; 16];
    for r in 0..4 {
        for c in 0..4 {
            t[r * 4 + c] = m[c * 4 + r];
        }
    }
    t
}
pub fn determinant3(m: &[f64; 16]) -> f64 {
    m[0] * (m[5] * m[10] - m[6] * m[9]) - m[1] * (m[4] * m[10] - m[6] * m[8])
        + m[2] * (m[4] * m[9] - m[5] * m[8])
}
pub fn srgb(value: f32) -> f64 {
    let v = value.clamp(0., 1.) as f64;
    if v <= 0.0031308 {
        12.92 * v
    } else {
        1.055 * v.powf(1. / 2.4) - 0.055
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn asymmetric_translation_is_last_gpu_column() {
        let m = [
            2., 0., 0., 0., 0., 3., 0., 0., 0., 0., 4., 0., 5., 7., 11., 1.,
        ];
        let g = gpu_columns(&m).unwrap();
        assert_eq!(g[3], [5., 7., 11., 1.]);
        let v = [1., 2., 3., 1.];
        let mut result = [0.; 4];
        for r in 0..4 {
            for c in 0..4 {
                result[r] += g[c][r] * v[c];
            }
        }
        assert_eq!(result, [7., 13., 23., 1.]);
        let inverse = affine_inverse(&m).unwrap();
        let product = multiply(&m, &inverse);
        for i in 0..16 {
            assert!((product[i] - IDENTITY[i]).abs() < 1e-12);
        }
        let normals = gpu_columns(&transpose(&inverse)).unwrap();
        assert_eq!(normals[0][0], 0.5);
        assert_eq!(normals[2][2], 0.25);
    }
    #[test]
    fn singular_and_projective_world_are_rejected() {
        let mut m = IDENTITY;
        m[0] = 0.;
        assert_eq!(affine_inverse(&m), Err(UNSUPPORTED));
        m = IDENTITY;
        m[3] = 1.;
        assert_eq!(affine_inverse(&m), Err(UNSUPPORTED));
        m = IDENTITY;
        m[12] = f64::INFINITY;
        assert_eq!(affine_inverse(&m), Err(INVALID_ARGUMENT));
    }
}
