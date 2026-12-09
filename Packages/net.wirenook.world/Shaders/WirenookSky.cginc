// The sky, worked out per pixel from the direction it is seen in, by day and by night, shared by
// the skybox and by the sky windows in the floors (WirenookAbyss.shader), which look down into the
// same sky from further up.
//
// _UdonNight is a global the world's DayNight behaviour sets for whoever is looking (0 by day, 1 by
// night, between while it turns); VRChat lets a world set only globals named _Udon*.

#ifndef WIRENOOK_SKY_INCLUDED
#define WIRENOOK_SKY_INCLUDED

float _UdonNight;
sampler2D _CloudNoise;

// Day: the site's own sky, sky blue overhead to a pale ice at the horizon with a lavender haze in
// it; under the horizon a sea of cloud and the blue under that.
static const float3 DayZenith = float3(0.102, 0.392, 0.718);   // sky, deepened
static const float3 DayMiddle = float3(0.102, 0.392, 0.718) * 0.55 + float3(0.651, 0.89, 0.97) * 0.45;
static const float3 DayHorizon = float3(0.80, 0.86, 1.0);
static const float3 DayDeep = float3(0.04, 0.12, 0.52);        // blue, under the clouds
static const float3 DayCloudTop = float3(1.0, 1.0, 1.0);
static const float3 DayCloudShade = float3(0.55, 0.50, 0.95);  // lavender in shadow

// Night: the press kit's night (#0b0c25 to #13153f), indigo at the horizon.
static const float3 NightZenith = float3(0.0033, 0.0037, 0.018);
static const float3 NightMiddle = float3(0.0069, 0.0074, 0.050);
static const float3 NightHorizon = float3(0.112, 0.037, 0.515);
static const float3 NightDeep = float3(0.0033, 0.0037, 0.018);
static const float3 NightCloudTop = float3(0.13, 0.11, 0.30);
static const float3 NightCloudShade = float3(0.02, 0.02, 0.07);

float3 WirenookHash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

// Two octaves of a tiling noise picture; lod rises with distance so the far clouds are their
// average rather than a shimmer.
float WirenookClouds(float2 p, float lod)
{
    float a = tex2Dlod(_CloudNoise, float4(p, 0, lod)).r;
    float b = tex2Dlod(_CloudNoise, float4(p * 2.7 + 0.31, 0, lod + 1)).r;
    return a * 0.68 + b * 0.32;
}

// The gradient with no clouds or stars.
float3 WirenookGradient(float up, float night)
{
    float3 day = up < 0.0
        ? lerp(DayHorizon, DayDeep, saturate(-up * 3.0))
        : (up < 0.3 ? lerp(DayHorizon, DayMiddle, up / 0.3) : lerp(DayMiddle, DayZenith, (up - 0.3) / 0.7));
    float3 dark = up < 0.0
        ? lerp(NightHorizon, NightDeep, saturate(-up * 4.0))
        : (up < 0.35 ? lerp(NightHorizon, NightMiddle, up / 0.35) : lerp(NightMiddle, NightZenith, (up - 0.35) / 0.65));
    return lerp(day, dark, night);
}

// The sea of cloud below, as seen along d from height above its tops; drift moves it.
float3 WirenookCloudSea(float3 d, float height, float2 drift, float night, float3 under)
{
    float down = max(-d.y, 0.0001);
    float along = height / down;
    float2 p = d.xz * along / 520.0 + drift;
    float lod = saturate(along / 2500.0) * 5.0;
    float c = WirenookClouds(p, lod);
    float cover = smoothstep(0.42, 0.66, c);
    float lit = smoothstep(0.5, 0.85, c);
    float3 top = lerp(DayCloudShade, DayCloudTop, lit);
    float3 dark = lerp(NightCloudShade, NightCloudTop, lit);
    float3 cloud = lerp(top, dark, night);
    float3 colour = lerp(under, cloud, cover);
    // Into the haze with distance.
    float haze = saturate(along / 6000.0);
    return lerp(colour, WirenookGradient(-0.02, night), haze * haze);
}

// Stars and the rabbit's moon, by night.
float3 WirenookNightThings(float3 d, float3 colour, float night, float3 star, float cells, float share,
    sampler2D moonTex, float3 moonDir, float moonSize, float3 moonGlow)
{
    if (night <= 0.001) return colour;
    float up = d.y;
    float3 p = d * cells;
    float3 cell = floor(p);
    float3 h = WirenookHash3(cell);
    if (h.x < share && up > 0.04)
    {
        float3 centre = cell + 0.3 + 0.4 * WirenookHash3(cell + 17.0);
        float near = length(p - centre);
        float bright = saturate(1 - near / (0.09 + 0.08 * h.y));
        float twinkle = 0.7 + 0.3 * sin(_Time.y * (0.6 + 1.6 * h.z) + h.y * 6.2832);
        colour = lerp(colour, star, bright * twinkle * saturate(up * 8) * (0.45 + 0.55 * h.z) * night);
    }

    float3 m = normalize(moonDir);
    float facing = dot(d, m);
    colour += moonGlow * pow(saturate(facing), 48) * night;
    if (facing > 0)
    {
        float3 across = normalize(cross(float3(0, 1, 0), m));
        float3 upward = cross(m, across);
        float2 at = float2(dot(d, across), dot(d, upward)) / moonSize * 0.5 + 0.5;
        if (all(at > 0) && all(at < 1))
        {
            float4 moon = tex2Dlod(moonTex, float4(at, 0, 0));
            colour = lerp(colour, moon.rgb, moon.a * night);
        }
    }
    return colour;
}

// Puffs overhead, thin by day and fewer by night.
float3 WirenookCloudsAbove(float3 d, float3 colour, float night, float2 drift)
{
    if (d.y <= 0.02) return colour;
    float along = 600.0 / d.y;
    float2 p = d.xz * along / 900.0 + drift;
    float lod = saturate(along / 5000.0) * 5.0;
    float c = WirenookClouds(p + 0.5, lod);
    float cover = smoothstep(0.58, 0.78, c) * saturate((d.y - 0.02) * 6.0);
    float3 cloud = lerp(lerp(DayCloudTop, DayCloudShade, 0.25), NightCloudTop * 0.6, night);
    return lerp(colour, cloud, cover * lerp(0.85, 0.35, night));
}

#endif
