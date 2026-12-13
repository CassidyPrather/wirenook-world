// The sky, worked out per pixel from the direction it is seen in: shared by the skybox, the shell
// round each room (WirenookShell.shader), the sky windows and what reflects the sky.
//
// Its colours are globals the world's DayNight behaviour sets for whoever is looking (VRChat lets a
// world set only globals named _Udon*): the site's day or night, or a room's own. The clouds are a
// picture of the whole sky all round (WorldClouds), raymarched once when the world is built and
// coloured here, so they have the shapes and the soft edges of real ones at the cost of a picture.

#ifndef WIRENOOK_SKY_INCLUDED
#define WIRENOOK_SKY_INCLUDED

float _UdonNight, _UdonClouds;
float4 _UdonSkyZenith, _UdonSkyMiddle, _UdonSkyHorizon, _UdonSkyDeep, _UdonCloudTop, _UdonCloudShade;
sampler2D _CloudNoise, _CloudPanorama;

float3 WirenookHash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

// 1 where nothing has set the sky (the editor's scene view): then it is a plain day.
float WirenookUnset()
{
    return _UdonSkyHorizon.a < 0.5 ? 1.0 : 0.0;
}

// The gradient with no clouds or stars.
float3 WirenookGradient(float up)
{
    float unset = WirenookUnset();
    float3 zenith = lerp(_UdonSkyZenith.rgb, float3(0.102, 0.392, 0.718), unset);
    float3 middle = lerp(_UdonSkyMiddle.rgb, float3(0.35, 0.62, 0.83), unset);
    float3 horizon = lerp(_UdonSkyHorizon.rgb, float3(0.80, 0.86, 1.0), unset);
    float3 deep = lerp(_UdonSkyDeep.rgb, float3(0.04, 0.12, 0.52), unset);
    if (up < 0.0) return lerp(horizon, deep, saturate(-up * 3.0));
    return up < 0.3 ? lerp(horizon, middle, up / 0.3) : lerp(middle, zenith, (up - 0.3) / 0.7);
}

// The clouds along d over what is behind them. The picture holds, for each direction, how much
// sunlight the cloud there sends this way (red), how much light of the sky (green), how much is
// lost in the haze between (blue) and how much of what is behind it hides (alpha).
float3 WirenookCloudsOver(float3 d, float3 behind)
{
    float2 uv = float2(atan2(d.x, d.z) / 6.2831853, asin(clamp(d.y, -1.0, 1.0)) / 3.14159265 + 0.5);
    uv.x += _Time.y * 0.00012;
    // The edges seethe: the picture is read a little to one side or the other, by two noises
    // drifting across each other.
    float2 broad = float2(uv.x * 10.0, uv.y * 5.0);
    float2 seethe = float2(tex2Dlod(_CloudNoise, float4(broad + _Time.y * float2(0.004, 0.0015), 0, 1)).r,
        tex2Dlod(_CloudNoise, float4(broad.yx * 1.3 - _Time.y * float2(0.003, 0.002) + 0.4, 0, 1)).r) - 0.5;
    float4 cloud = tex2Dlod(_CloudPanorama, float4(uv + seethe * float2(0.003, 0.004), 0, 0));
    float fine = tex2Dlod(_CloudNoise, float4(float2(uv.x * 64.0, uv.y * 32.0) + _Time.y * 0.006, 0, 0)).r;
    float alpha = saturate(cloud.a - (1.0 - cloud.a) * cloud.a * (fine - 0.35) * 1.6) * max(_UdonClouds, WirenookUnset());
    cloud.rgb *= alpha / max(cloud.a, 0.004);
    float3 top = lerp(_UdonCloudTop.rgb, float3(1, 1, 1), WirenookUnset());
    float3 shade = lerp(_UdonCloudShade.rgb, float3(0.5, 0.55, 0.9), WirenookUnset());
    return behind * (1.0 - alpha) + top * cloud.r + shade * cloud.g + WirenookGradient(0.02) * cloud.b;
}

// Stars, and the rabbit's moon, by night.
float3 WirenookNightThings(float3 d, float3 colour, float night, float3 star, float cells, float share,
    sampler2D moonTex, float3 moonDir, float moonSize, float3 moonGlow)
{
    if (night <= 0.001) return colour;
    float3 p = d * cells;
    float3 cell = floor(p);
    float3 h = WirenookHash3(cell);
    if (h.x < share && d.y > 0.04)
    {
        float3 centre = cell + 0.3 + 0.4 * WirenookHash3(cell + 17.0);
        float bright = saturate(1 - length(p - centre) / (0.09 + 0.08 * h.y));
        float twinkle = 0.7 + 0.3 * sin(_Time.y * (0.6 + 1.6 * h.z) + h.y * 6.2832);
        colour = lerp(colour, star, bright * twinkle * saturate(d.y * 8) * (0.45 + 0.55 * h.z) * night);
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

float4 _Star, _MoonGlow, _MoonDir;
float _StarCells, _StarShare, _MoonSize;
sampler2D _MoonTex;

// All of it, along d.
float3 WirenookWholeSky(float3 d)
{
    float3 colour = WirenookGradient(d.y);
    colour = WirenookNightThings(d, colour, saturate(_UdonNight), _Star.rgb, _StarCells, _StarShare,
        _MoonTex, _MoonDir.xyz, _MoonSize, _MoonGlow.rgb);
    return WirenookCloudsOver(d, colour);
}

#endif
