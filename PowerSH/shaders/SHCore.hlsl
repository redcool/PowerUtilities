#if !defined(SHCORE_HLSL)
#define SHCORE_HLSL

/**
    Real Spherical Harmonics (Y-up, Band 0..3 / 16 Coefficients, Orthonormal on S^2)
    #define Y0(v)  (1.0 / 2.0) * sqrt(1.0 / PI)
    #define Y1(v)  sqrt(3.0 / (4.0 * PI)) * v.z
    #define Y2(v)  sqrt(3.0 / (4.0 * PI)) * v.y
    #define Y3(v)  sqrt(3.0 / (4.0 * PI)) * v.x
    #define Y4(v)  (1.0 / 2.0) * sqrt(15.0 / PI) * v.x * v.z
    #define Y5(v)  (1.0 / 2.0) * sqrt(15.0 / PI) * v.z * v.y
    #define Y6(v)  (1.0 / 4.0) * sqrt(5.0 / PI) * (2.0 * v.y * v.y - v.x * v.x - v.z * v.z)
    #define Y7(v)  (1.0 / 2.0) * sqrt(15.0 / PI) * v.x * v.y
    #define Y8(v)  (1.0 / 4.0) * sqrt(15.0 / PI) * (v.x * v.x - v.z * v.z)
    #define Y9(v)  (1.0 / 4.0) * sqrt(35.0 / (2.0 * PI)) * (3.0 * v.x * v.x - v.z * v.z) * v.z
    #define Y10(v) (1.0 / 2.0) * sqrt(105.0 / PI) * v.x * v.z * v.y
    #define Y11(v) (1.0 / 4.0) * sqrt(21.0 / (2.0 * PI)) * v.z * (4.0 * v.y * v.y - v.x * v.x - v.z * v.z)
    #define Y12(v) (1.0 / 4.0) * sqrt(7.0 / PI) * v.y * (2.0 * v.y * v.y - 3.0 * v.x * v.x - 3.0 * v.z * v.z)
    #define Y13(v) (1.0 / 4.0) * sqrt(21.0 / (2.0 * PI)) * v.x * (4.0 * v.y * v.y - v.x * v.x - v.z * v.z)
    #define Y14(v) (1.0 / 4.0) * sqrt(105.0 / PI) * (v.x * v.x - v.z * v.z) * v.y
    #define Y15(v) (1.0 / 4.0) * sqrt(35.0 / (2.0 * PI)) * (v.x * v.x - 3.0 * v.z * v.z) * v.x
*/

#ifndef PI
#define PI 3.14159265359
#endif

// Exact constants computed with PI = 3.14159265358979323846 (fixed from 3.1415 truncation)
#define Y0(v)  (0.28209479177387814)
#define Y1(v)  (0.4886025119029199 * (v).z)
#define Y2(v)  (0.4886025119029199 * (v).y)
#define Y3(v)  (0.4886025119029199 * (v).x)
#define Y4(v)  (1.0925484305920792 * (v).x * (v).z)
#define Y5(v)  (1.0925484305920792 * (v).z * (v).y)
#define Y6(v)  (0.31539156525252005 * (2.0 * (v).y * (v).y - (v).x * (v).x - (v).z * (v).z))
#define Y7(v)  (1.0925484305920792 * (v).x * (v).y)
#define Y8(v)  (0.5462742152960396 * ((v).x * (v).x - (v).z * (v).z))
#define Y9(v)  (0.5900435899266435 * (3.0 * (v).x * (v).x - (v).z * (v).z) * (v).z)
#define Y10(v) (2.890611442640554 * (v).x * (v).z * (v).y)
#define Y11(v) (0.4570457994644658 * (v).z * (4.0 * (v).y * (v).y - (v).x * (v).x - (v).z * (v).z))
#define Y12(v) (0.3731763325901154 * (v).y * (2.0 * (v).y * (v).y - 3.0 * (v).x * (v).x - 3.0 * (v).z * (v).z))
#define Y13(v) (0.4570457994644658 * (v).x * (4.0 * (v).y * (v).y - (v).x * (v).x - (v).z * (v).z))
#define Y14(v) (1.445305721320277 * ((v).x * (v).x - (v).z * (v).z) * (v).y)
#define Y15(v) (0.5900435899266435 * ((v).x * (v).x - 3.0 * (v).z * (v).z) * (v).x)

// Normalized Lambert cosine-lobe convolution weights (A_l / PI): L0=1, L1=2/3, L2=1/4, L3=0
#define SH_LAMBERT_L0 1.0
#define SH_LAMBERT_L1 0.6666666666666666
#define SH_LAMBERT_L2 0.25
#define SH_LAMBERT_L3 0.0

StructuredBuffer<float4> _SHBuffer;

float EvalSHBasis(uint idx, float3 v)
{
    switch (idx)
    {
        case 0:  return Y0(v);
        case 1:  return Y1(v);
        case 2:  return Y2(v);
        case 3:  return Y3(v);
        case 4:  return Y4(v);
        case 5:  return Y5(v);
        case 6:  return Y6(v);
        case 7:  return Y7(v);
        case 8:  return Y8(v);
        case 9:  return Y9(v);
        case 10: return Y10(v);
        case 11: return Y11(v);
        case 12: return Y12(v);
        case 13: return Y13(v);
        case 14: return Y14(v);
        case 15: return Y15(v);
        default: return 0.0;
    }
}

float3 GetSH16(float3 n)
{
    float coefs[16] = {
        Y0(n), Y1(n), Y2(n), Y3(n),
        Y4(n), Y5(n), Y6(n), Y7(n), Y8(n),
        Y9(n), Y10(n), Y11(n), Y12(n), Y13(n), Y14(n), Y15(n)
    };
    float3 c = 0.0;
    [unroll]
    for (int i = 0; i < 16; i++)
    {
        c += _SHBuffer[i].rgb * coefs[i];
    }
    return max(c, 0.0);
}

float3 GetSH9(float3 n)
{
    float coefs[9] = {
        Y0(n), Y1(n), Y2(n), Y3(n),
        Y4(n), Y5(n), Y6(n), Y7(n), Y8(n)
    };
    float3 c = 0.0;
    [unroll]
    for (int i = 0; i < 9; i++)
    {
        c += _SHBuffer[i].rgb * coefs[i];
    }
    return max(c, 0.0);
}

// Evaluate physically-convolved Lambert diffuse irradiance from raw Radiance SH coefficients
float3 GetSH9Irradiance(float3 n)
{
    float3 c = _SHBuffer[0].rgb * (Y0(n) * SH_LAMBERT_L0);
    c += _SHBuffer[1].rgb * (Y1(n) * SH_LAMBERT_L1);
    c += _SHBuffer[2].rgb * (Y2(n) * SH_LAMBERT_L1);
    c += _SHBuffer[3].rgb * (Y3(n) * SH_LAMBERT_L1);
    c += _SHBuffer[4].rgb * (Y4(n) * SH_LAMBERT_L2);
    c += _SHBuffer[5].rgb * (Y5(n) * SH_LAMBERT_L2);
    c += _SHBuffer[6].rgb * (Y6(n) * SH_LAMBERT_L2);
    c += _SHBuffer[7].rgb * (Y7(n) * SH_LAMBERT_L2);
    c += _SHBuffer[8].rgb * (Y8(n) * SH_LAMBERT_L2);
    return max(c, 0.0);
}

#endif // SHCORE_HLSL
