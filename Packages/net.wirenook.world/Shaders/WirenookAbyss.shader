// The sky under a sky window (see WirenookSkyWindow.shader): drawn on a ball round the window,
// only where the window marked the stencil, over everything, so that whatever lies under the
// floor is never seen and the floor seems to be over nothing. A sea of cloud far below drifting,
// a nearer veil drifting faster across it, and by night the stars below as above.
Shader "Wirenook/World/Abyss"
{
    Properties
    {
        [IntRange] _Ref ("Stencil value", Range(1, 255)) = 211
        _CloudNoise ("Cloud noise (tiles)", 2D) = "gray" {}
        _CloudPanorama ("Clouds all round (WorldClouds)", 2D) = "black" {}
        _VeilDepth ("Veil below (m)", Float) = 35
        _Drift ("Drift (per second)", Vector) = (0.0011, 0.0004, 0.006, 0.002)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+11" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Stencil { Ref [_Ref] Comp Equal }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WirenookSky.cginc"

            float4 _Drift;
            float _VeilDepth;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Looking down through a floor is looking down; a window seen edge-on is still sky.
                float3 d = normalize(i.world - _WorldSpaceCameraPos);
                d.y = min(d.y, -0.02);
                d = normalize(d);
                float3 colour = WirenookWholeSky(d);

                // The veil: thin cloud much nearer, moving faster, for depth.
                float along = _VeilDepth / max(-d.y, 0.05);
                float2 p = d.xz * along / 160.0 + _Drift.zw * _Time.y;
                float veil = smoothstep(0.55, 0.8, tex2Dlod(_CloudNoise, float4(p, 0, 0)).r * 0.68 + tex2Dlod(_CloudNoise, float4(p * 2.7 + 0.31, 0, 1)).r * 0.32);
                colour = lerp(colour, _UdonCloudTop.rgb, veil * 0.4);

                // By night, stars beneath too: the world hangs in the middle of them.
                float night = saturate(_UdonNight);
                if (night > 0.001)
                {
                    float3 q = -d * 150.0;
                    float3 cell = floor(q);
                    float3 h = WirenookHash3(cell);
                    if (h.x < 0.08)
                    {
                        float3 centre = cell + 0.3 + 0.4 * WirenookHash3(cell + 17.0);
                        float bright = saturate(1 - length(q - centre) / (0.1 + 0.08 * h.y));
                        colour = lerp(colour, float3(0.9, 0.9, 1), bright * night * (1 - veil) * 0.8);
                    }
                }
                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
