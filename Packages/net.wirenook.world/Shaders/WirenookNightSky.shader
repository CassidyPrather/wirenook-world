// The night sky, worked out for each pixel from the direction it looks in, with no picture to wrap
// round the world: a picture has a seam where its edges meet and squeezes its top row into a point
// overhead, and this has neither. A gradient up from the horizon; stars from a hash of a 3D lattice
// of cells the direction falls in (a lattice has no poles and no edge); the rabbit's moon, a picture
// laid flat on the sky about its own direction.
Shader "Wirenook/World/NightSky"
{
    Properties
    {
        _Below ("Below the horizon", Color) = (0.1, 0.08, 0.2, 1)
        _Horizon ("Horizon", Color) = (0.2, 0.15, 0.4, 1)
        _Middle ("A third of the way up", Color) = (0.1, 0.08, 0.25, 1)
        _Zenith ("Overhead", Color) = (0.03, 0.02, 0.1, 1)
        _Star ("Stars", Color) = (1, 1, 1, 1)
        _StarCells ("Star cells across the sky's radius", Float) = 150
        _StarShare ("Share of cells with a star", Range(0, 1)) = 0.12
        _MoonTex ("Moon (RGBA)", 2D) = "black" {}
        _MoonDir ("Moon direction", Vector) = (0, 0.47, 0.88, 0)
        _MoonSize ("Moon picture's half width (radians)", Float) = 0.2
        _MoonGlow ("Glow round the moon", Color) = (0.15, 0.12, 0.25, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Below, _Horizon, _Middle, _Zenith, _Star, _MoonGlow;
            float _StarCells, _StarShare, _MoonSize;
            float4 _MoonDir;
            sampler2D _MoonTex;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float3 hash3(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Per pixel, not per corner of the sky's mesh: interpolated directions are not unit length.
                float3 d = normalize(i.dir);
                float up = d.y;

                float3 colour = up < 0
                    ? lerp(_Horizon.rgb, _Below.rgb, saturate(-up * 6))
                    : (up < 0.35 ? lerp(_Horizon.rgb, _Middle.rgb, up / 0.35) : lerp(_Middle.rgb, _Zenith.rgb, (up - 0.35) / 0.65));

                // Stars: which cell of the lattice the direction is in, and whether that cell has a
                // star, and where in it. A dot of about a pixel, twinkling slowly, none near the horizon.
                float3 p = d * _StarCells;
                float3 cell = floor(p);
                float3 h = hash3(cell);
                if (h.x < _StarShare && up > 0.04)
                {
                    float3 centre = cell + 0.3 + 0.4 * hash3(cell + 17.0);
                    float near = length(p - centre);
                    float bright = saturate(1 - near / (0.09 + 0.08 * h.y));
                    float twinkle = 0.7 + 0.3 * sin(_Time.y * (0.6 + 1.6 * h.z) + h.y * 6.2832);
                    colour = lerp(colour, _Star.rgb, bright * twinkle * saturate(up * 8) * (0.45 + 0.55 * h.z));
                }

                // The moon: the direction on two axes at right angles to the moon's, as a point on
                // its picture. tex2Dlod at the top level, so no level is picked by how fast that
                // point moves, and no line is drawn where it jumps.
                float3 m = normalize(_MoonDir.xyz);
                float facing = dot(d, m);
                colour += _MoonGlow.rgb * pow(saturate(facing), 48);
                if (facing > 0)
                {
                    float3 across = normalize(cross(float3(0, 1, 0), m));
                    float3 upward = cross(m, across);
                    float2 at = float2(dot(d, across), dot(d, upward)) / _MoonSize * 0.5 + 0.5;
                    if (all(at > 0) && all(at < 1))
                    {
                        fixed4 moon = tex2Dlod(_MoonTex, float4(at, 0, 0));
                        colour = lerp(colour, moon.rgb, moon.a);
                    }
                }

                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
