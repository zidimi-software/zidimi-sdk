sampler2D Input : register(s0);

float4 Brightness : register(c0);
float4 Contrast : register(c1);
float4 Saturation : register(c2);
float4 Grayscale : register(c3);
float4 Sepia : register(c4);
float4 Tint : register(c5);
float4 TintOpacity : register(c6);
float4 BlurRadius : register(c7);
float4 TexelSize : register(c8);
float4 BlurMode : register(c9);
float4 MotionAngle : register(c10);

float4 Sample(float2 uv)
{
    return tex2D(Input, saturate(uv));
}

float4 BlurGaussian(float2 uv, float radius)
{
    float2 d = TexelSize.xy * (radius * 0.48);
    float4 c = Sample(uv) * 0.16;

    // Ring 1 (inner ring: 4 taps at 0.55 distance)
    float2 d1 = d * 0.55;
    c += (Sample(uv + float2( d1.x, 0.0)) + Sample(uv - float2( d1.x, 0.0))) * 0.11;
    c += (Sample(uv + float2(0.0,  d1.y)) + Sample(uv - float2(0.0,  d1.y))) * 0.11;

    // Ring 2 (mid ring: 4 diagonal taps at 1.0 distance)
    float2 d2 = d * 1.0;
    c += (Sample(uv + float2( d2.x,  d2.y)) + Sample(uv - float2( d2.x,  d2.y))) * 0.065;
    c += (Sample(uv + float2( d2.x, -d2.y)) + Sample(uv - float2( d2.x, -d2.y))) * 0.065;

    // Ring 3 (outer axis taps at 1.45 distance)
    float2 d3 = d * 1.45;
    c += (Sample(uv + float2( d3.x, 0.0)) + Sample(uv - float2( d3.x, 0.0))) * 0.045;
    c += (Sample(uv + float2(0.0,  d3.y)) + Sample(uv - float2(0.0,  d3.y))) * 0.045;

    // Ring 4 (far corners at 1.9 distance)
    float2 d4 = d * 1.9;
    c += (Sample(uv + float2( d4.x,  d4.y)) + Sample(uv - float2( d4.x,  d4.y))) * 0.0225;
    c += (Sample(uv + float2( d4.x, -d4.y)) + Sample(uv - float2( d4.x, -d4.y))) * 0.0225;

    return c / 1.13;
}

float4 BlurBox(float2 uv, float radius)
{
    float2 d = TexelSize.xy * (radius * 0.55);
    float4 c = 0;
    c += Sample(uv + float2(-1.1 * d.x, -1.1 * d.y));
    c += Sample(uv + float2(-0.37 * d.x, -1.1 * d.y));
    c += Sample(uv + float2( 0.37 * d.x, -1.1 * d.y));
    c += Sample(uv + float2( 1.1 * d.x, -1.1 * d.y));
    c += Sample(uv + float2(-1.1 * d.x, -0.37 * d.y));
    c += Sample(uv + float2(-0.37 * d.x, -0.37 * d.y));
    c += Sample(uv + float2( 0.37 * d.x, -0.37 * d.y));
    c += Sample(uv + float2( 1.1 * d.x, -0.37 * d.y));
    c += Sample(uv + float2(-1.1 * d.x,  0.37 * d.y));
    c += Sample(uv + float2(-0.37 * d.x,  0.37 * d.y));
    c += Sample(uv + float2( 0.37 * d.x,  0.37 * d.y));
    c += Sample(uv + float2( 1.1 * d.x,  0.37 * d.y));
    c += Sample(uv + float2(-1.1 * d.x,  1.1 * d.y));
    c += Sample(uv + float2(-0.37 * d.x,  1.1 * d.y));
    c += Sample(uv + float2( 0.37 * d.x,  1.1 * d.y));
    c += Sample(uv + float2( 1.1 * d.x,  1.1 * d.y));
    return c / 16.0;
}

float4 BlurStack(float2 uv, float radius)
{
    float2 d = TexelSize.xy * (radius * 0.4);
    float4 c = Sample(uv) * 4.0;
    c += (Sample(uv + float2(d.x, 0)) + Sample(uv - float2(d.x, 0)) + Sample(uv + float2(0, d.y)) + Sample(uv - float2(0, d.y))) * 3.0;
    c += (Sample(uv + float2(d.x*2, 0)) + Sample(uv - float2(d.x*2, 0)) + Sample(uv + float2(0, d.y*2)) + Sample(uv - float2(0, d.y*2))) * 2.0;
    c += (Sample(uv + float2(d.x*3, 0)) + Sample(uv - float2(d.x*3, 0)) + Sample(uv + float2(0, d.y*3)) + Sample(uv - float2(0, d.y*3))) * 1.0;
    c += (Sample(uv + d) + Sample(uv - d) + Sample(uv + float2(d.x, -d.y)) + Sample(uv + float2(-d.x, d.y))) * 2.0;
    c += (Sample(uv + d*2.0) + Sample(uv - d*2.0) + Sample(uv + float2(d.x*2.0, -d.y*2.0)) + Sample(uv + float2(-d.x*2.0, d.y*2.0))) * 1.0;
    return c / 36.0;
}

float4 BlurKawase(float2 uv, float radius, bool dual)
{
    float2 d = TexelSize.xy * (radius * 0.7);
    float2 dx = float2(d.x, 0);
    float2 dy = float2(0, d.y);
    float2 dd = d * 0.70710678;
    float4 c = Sample(uv) * 2.0;
    c += Sample(uv + dx + dy);
    c += Sample(uv - dx - dy);
    c += Sample(uv + dx - dy);
    c += Sample(uv - dx + dy);
    if (dual)
    {
        c += Sample(uv + dd * 1.6);
        c += Sample(uv - dd * 1.6);
        c += Sample(uv + float2(dd.x, -dd.y) * 1.6);
        c += Sample(uv + float2(-dd.x, dd.y) * 1.6);
        c += (Sample(uv + dx * 2.0) + Sample(uv - dx * 2.0) + Sample(uv + dy * 2.0) + Sample(uv - dy * 2.0)) * 0.5;
        return c / 12.0;
    }
    return c / 6.0;
}

float4 BlurMotion(float2 uv, float radius, float angle)
{
    float2 dir = float2(cos(angle), sin(angle)) * TexelSize.xy * radius;
    float4 c = Sample(uv);
    c += Sample(uv + dir * 0.2);
    c += Sample(uv - dir * 0.2);
    c += Sample(uv + dir * 0.4);
    c += Sample(uv - dir * 0.4);
    c += Sample(uv + dir * 0.6);
    c += Sample(uv - dir * 0.6);
    c += Sample(uv + dir * 0.8);
    c += Sample(uv - dir * 0.8);
    c += Sample(uv + dir * 1.0);
    c += Sample(uv - dir * 1.0);
    return c / 11.0;
}

float4 BlurRadial(float2 uv, float radius)
{
    float2 delta = (uv - 0.5) * (radius * 0.015);
    float4 c = Sample(uv);
    c += Sample(uv + delta * 0.2);
    c += Sample(uv - delta * 0.2);
    c += Sample(uv + delta * 0.4);
    c += Sample(uv - delta * 0.4);
    c += Sample(uv + delta * 0.6);
    c += Sample(uv - delta * 0.6);
    c += Sample(uv + delta * 0.8);
    c += Sample(uv - delta * 0.8);
    c += Sample(uv + delta * 1.0);
    c += Sample(uv - delta * 1.0);
    return c / 11.0;
}

float4 BlurBilateral(float2 uv, float radius)
{
    float2 d = TexelSize.xy * (radius * 0.6);
    float4 center = Sample(uv);
    float4 totalColor = center * 0.25;
    float totalWeight = 0.25;

    float2 offsets[8] = {
        float2( 1.0,  0.0), float2(-1.0,  0.0), float2( 0.0,  1.0), float2( 0.0, -1.0),
        float2( 0.7,  0.7), float2(-0.7,  0.7), float2( 0.7, -0.7), float2(-0.7, -0.7)
    };

    for (int i = 0; i < 8; i++)
    {
        float4 s = Sample(uv + offsets[i] * d);
        float3 diff = s.rgb - center.rgb;
        float colorDist = dot(diff, diff);
        float w = exp(-colorDist * 24.0);
        totalColor += s * w;
        totalWeight += w;
    }

    return totalColor / max(0.001, totalWeight);
}

float4 BlurSurface(float2 uv, float radius)
{
    float2 d = TexelSize.xy * (radius * 0.6);
    float4 center = Sample(uv);
    float4 totalColor = center;
    float totalWeight = 1.0;

    float2 offsets[8] = {
        float2( 1.0,  0.0), float2(-1.0,  0.0), float2( 0.0,  1.0), float2( 0.0, -1.0),
        float2( 0.7,  0.7), float2(-0.7,  0.7), float2( 0.7, -0.7), float2(-0.7, -0.7)
    };

    for (int i = 0; i < 8; i++)
    {
        float4 s = Sample(uv + offsets[i] * d);
        float diff = max(abs(s.r - center.r), max(abs(s.g - center.g), abs(s.b - center.b)));
        float w = saturate(1.0 - diff * 5.0);
        totalColor += s * w;
        totalWeight += w;
    }

    return totalColor / max(0.001, totalWeight);
}

float4 Med3(float4 a, float4 b, float4 c)
{
    return max(min(a, b), min(max(a, b), c));
}

float4 BlurMedianApprox(float2 uv, float radius)
{
    float2 d = TexelSize.xy * radius;
    float4 a = Sample(uv + float2(-d.x, -d.y));
    float4 b = Sample(uv + float2( 0.0, -d.y));
    float4 c = Sample(uv + float2( d.x, -d.y));
    float4 d0 = Sample(uv + float2(-d.x,  0.0));
    float4 e = Sample(uv);
    float4 f = Sample(uv + float2( d.x,  0.0));
    float4 g = Sample(uv + float2(-d.x,  d.y));
    float4 h = Sample(uv + float2( 0.0,  d.y));
    float4 i = Sample(uv + float2( d.x,  d.y));

    float4 rowMed = Med3(Med3(a, b, c), Med3(d0, e, f), Med3(g, h, i));
    float4 colMed = Med3(Med3(a, d0, g), Med3(b, e, h), Med3(c, f, i));
    return 0.5 * (rowMed + colMed);
}

float4 ApplyBlur(float2 uv, float radius, float mode, float angle)
{
    if (radius < 0.5) return Sample(uv);
    if (mode < 0.5) return BlurGaussian(uv, radius);
    if (mode < 1.5) return BlurBox(uv, radius);
    if (mode < 2.5) return BlurStack(uv, radius);
    if (mode < 3.5) return BlurKawase(uv, radius, false);
    if (mode < 4.5) return BlurKawase(uv, radius, true);
    if (mode < 5.5) return BlurMotion(uv, radius, angle);
    if (mode < 6.5) return BlurRadial(uv, radius);
    if (mode < 7.5) return BlurBilateral(uv, radius);
    if (mode < 8.5) return BlurSurface(uv, radius);
    return BlurMedianApprox(uv, radius);
}

float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    float4 color = ApplyBlur(uv, BlurRadius.x, BlurMode.x, MotionAngle.x);

    color.rgb = saturate(color.rgb + Brightness.x);
    float contrastAmount = Contrast.x * 255.0;
    float contrastFactor = (259.0 * (contrastAmount + 255.0)) / (255.0 * (259.0 - contrastAmount));
    color.rgb = saturate((color.rgb - 0.5019608) * contrastFactor + 0.5019608);

    float luminance = dot(color.rgb, float3(0.2126, 0.7152, 0.0722));
    color.rgb = lerp(luminance.xxx, color.rgb, max(0.0, Saturation.x));
    color.rgb = lerp(color.rgb, luminance.xxx, saturate(Grayscale.x));

    float3 sepia = float3(
        dot(color.rgb, float3(0.393, 0.769, 0.189)),
        dot(color.rgb, float3(0.349, 0.686, 0.168)),
        dot(color.rgb, float3(0.272, 0.534, 0.131)));
    color.rgb = lerp(color.rgb, sepia, saturate(Sepia.x));

    color.rgb = lerp(color.rgb, Tint.rgb, saturate(TintOpacity.x) * Tint.a);
    color.rgb = min(color.rgb, color.a);
    return color;
}
