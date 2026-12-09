// The world's sky, by day and by night (WirenookSky.cginc): no picture wrapped round the world, so
// no seam and no pinch overhead. The world floats in it: under the horizon is a sea of cloud far
// below, drifting, and the deep blue under that.
Shader "Wirenook/World/Sky"
{
    Properties
    {
        _CloudNoise ("Cloud noise (tiles)", 2D) = "gray" {}
        _SeaDepth ("Cloud tops below the world (m)", Float) = 180
        _Drift ("Cloud drift (per second)", Vector) = (0.0011, 0.0004, 0, 0)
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
            #include "WirenookSky.cginc"

            float4 _Star, _MoonGlow, _MoonDir, _Drift;
            float _StarCells, _StarShare, _MoonSize, _SeaDepth;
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

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float night = saturate(_UdonNight);
                float3 colour = WirenookGradient(d.y, night);
                float2 drift = _Drift.xy * _Time.y;
                if (d.y < 0)
                {
                    float3 under = WirenookGradient(-0.6, night);
                    float3 sea = WirenookCloudSea(d, _SeaDepth, drift, night, under);
                    // The horizon itself is soft: the sea fades into the haze over a degree or two.
                    colour = lerp(colour, sea, saturate(-d.y * 30.0));
                }
                else
                {
                    colour = WirenookCloudsAbove(d, colour, night, drift * 0.6);
                    colour = WirenookNightThings(d, colour, night, _Star.rgb, _StarCells, _StarShare,
                        _MoonTex, _MoonDir.xyz, _MoonSize, _MoonGlow.rgb);
                }
                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
