// Draws the clouds all round the world into one picture, by marching a ray through two layers of
// them for every direction: a broken sea of cumulus far below, and heaps of it standing at the
// horizon and overhead, flat underneath and cauliflowered on top. Run once by WorldClouds, in the
// editor; nobody's headset ever runs this.
//
// Out: red, sunlight the cloud sends this way; green, skylight; blue, what the haze between takes;
// alpha, how much of what is behind is hidden. All three colours are already times the alpha.
Shader "Hidden/Wirenook/CloudBake"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 5.0
            #include "UnityCG.cginc"

            float3 _SunDir;
            float4 _Window; // the part of the picture this strip is: xy its corner, zw its size

            float3 Hash(float3 p)
            {
                uint3 q = uint3(int3(p) + 4096);
                q = q * uint3(1597334673u, 3812015801u, 2798796415u);
                uint n = q.x ^ q.y ^ q.z;
                uint3 r = n * uint3(1597334673u, 3812015801u, 2798796415u);
                return float3(r & 0xFFFFFFu) / 16777215.0;
            }

            float Gradient(float3 p)
            {
                float3 i = floor(p), f = p - i;
                float3 u = f * f * f * (f * (f * 6 - 15) + 10);
                float total = 0;
                for (int c = 0; c < 8; c++)
                {
                    float3 o = float3(c & 1, (c >> 1) & 1, (c >> 2) & 1);
                    float3 g = Hash(i + o) * 2 - 1;
                    float3 w = lerp(1 - u, u, o);
                    total += dot(g, f - o) * w.x * w.y * w.z;
                }
                return total;
            }

            // 1 at the middle of a billow, 0 between them.
            float Billow(float3 p)
            {
                float3 i = floor(p), f = p - i;
                float nearest = 1;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    float3 o = float3(x, y, z);
                    float3 d = o + Hash(i + o + 71.0) - f;
                    nearest = min(nearest, dot(d, d));
                }
                return 1 - sqrt(nearest);
            }

            float Fbm(float3 p)
            {
                return Gradient(p) * 0.55 + Gradient(p * 2.03 + 11.3) * 0.28 + Gradient(p * 4.1 + 5.1) * 0.15;
            }

            float Remap(float v, float a, float b)
            {
                return saturate((v - a) / (b - a));
            }

            // How thick the cloud is at a point, from the world's middle, in metres.
            float Density(float3 p, bool fine)
            {
                float thick = 0;
                // The sea, tops about 170 m down, with towers standing out of it here and there.
                float h = (p.y + 620.0) / 480.0;
                if (h > 0 && h < 1)
                {
                    float weather = Fbm(float3(p.xz / 1500.0, 3.7)) + 0.5;
                    float tall = lerp(0.35, 1.0, smoothstep(0.45, 0.75, weather));
                    float profile = smoothstep(0, 0.12, h) * smoothstep(tall, tall * 0.45, h);
                    float body = Fbm(p / 420.0) * 0.9 + 0.5;
                    body = body * 0.55 + Billow(p / 210.0) * 0.45;
                    float cover = lerp(0.36, 0.74, saturate(weather));
                    thick = Remap(body * profile, 1 - cover, 1 - cover + 0.22);
                }
                // Heaps above, from 260 m, standing well off and growing taller with distance.
                float off = length(p.xz);
                float ceiling = 420.0 + min(off, 9000.0) * 0.16;
                float k = (p.y - 260.0 - off * 0.012) / ceiling;
                if (k > 0 && k < 1 && off > 700.0)
                {
                    float weather = Fbm(float3(p.xz / 2600.0, 19.1)) + 0.5;
                    weather = smoothstep(0.42, 0.78, weather);
                    float tall = lerp(0.2, 1.0, weather);
                    float profile = smoothstep(0, 0.05, k) * smoothstep(tall, tall * 0.35, k);
                    float body = Fbm(p / 700.0 + 40.0) * 0.8 + 0.5;
                    body = body * 0.5 + Billow(p / 380.0 + 9.0) * 0.5;
                    float cover = weather * 0.66;
                    thick = max(thick, Remap(body * profile, 1 - cover, 1 - cover + 0.2));
                }
                if (thick <= 0 || !fine) return thick;
                // Cauliflower: the edges eaten by smaller and smaller billows.
                float eat = Billow(p / 74.0) * 0.55 + Billow(p / 31.0) * 0.3 + Billow(p / 13.0) * 0.15;
                return Remap(thick, (1 - eat) * 0.62, 1.0);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = _Window.xy + i.uv * _Window.zw;
                float yaw = uv.x * 6.2831853, pitch = (uv.y - 0.5) * 3.14159265;
                float3 d = float3(sin(yaw) * cos(pitch), sin(pitch), cos(yaw) * cos(pitch));
                float facing = dot(d, _SunDir);
                // Light goes on through a cloud more than it turns back: bright rims towards the sun.
                float through = 0.75 + 1.6 * pow(saturate(facing), 6.0) + 0.25 * pow(saturate(-facing), 2.0);

                float3 colour = 0;
                float left = 1;
                float t = 60.0 + 20.0 * Hash(float3(uv * 8192.0, 1)).x;
                for (int n = 0; n < 420 && left > 0.01; n++)
                {
                    float stride = max(7.0, t * 0.011);
                    float3 p = d * t;
                    if (t > 16000.0 || p.y > 2600.0 || p.y < -700.0) break;
                    if (Density(p, false) <= 0)
                    {
                        t += stride * 1.6;
                        continue;
                    }
                    float thick = Density(p, true);
                    if (thick > 0)
                    {
                        float shade = 0;
                        float reach = 14.0;
                        float3 q = p;
                        for (int s = 0; s < 7; s++)
                        {
                            q += _SunDir * reach;
                            shade += Density(q, s < 4) * reach;
                            reach *= 1.6;
                        }
                        float sun = max(exp(-shade * 0.022), exp(-shade * 0.0055) * 0.45);
                        sun *= 1 - exp(-thick * 9.0) * 0.45; // the edges a little darker, as powder is
                        float sky = 0.55 + 0.45 * saturate((p.y > 0 ? (p.y - 260.0) / 700.0 : (p.y + 560.0) / 380.0));
                        float stopped = 1 - exp(-thick * stride * 0.055);
                        float haze = 1 - exp(-t / 7500.0);
                        colour += left * stopped * float3(sun * through * (1 - haze), sky * (1 - haze), haze);
                        left *= 1 - stopped;
                    }
                    t += stride;
                }
                float alpha = saturate((1 - left) / 0.99);
                return float4(saturate(colour * float3(0.62, 0.55, 1)), alpha);
            }
            ENDCG
        }
    }
}
