// What drifts by in the sky, and the quantum bunny: three tones, shadow, the thing's own and light,
// from how the surface faces a light of its own, each running smoothly into the next. The website
// dithers its pictures of them. In a headset a dither in screen pixels crawls, and makes people sick.
Shader "Wirenook/World/Tones"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Shadow ("Shadow tone", Color) = (0.15, 0.08, 0.45, 1)
        _Light ("Light tone", Color) = (0.84, 0.98, 1, 1)
        _NightShadow ("Shadow tone by night", Color) = (0.02, 0.02, 0.08, 1)
        _NightLight ("Light tone by night", Color) = (0.45, 0.4, 0.95, 1)
        _LightDir ("Light direction (world)", Vector) = (0.4, 0.8, -0.3, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.CompareFunction)] _Where ("Where the stencil's 64 is (8: anywhere, 3: in the sky)", Float) = 8
    }
    SubShader
    {
        Stencil
        {
            Ref 64
            ReadMask 64
            Comp [_Where]
        }
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" }
        Cull [_Cull]

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color, _Shadow, _Light, _NightShadow, _NightLight, _LightDir;
            float _UdonNight;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.normal) * (facing > 0 ? 1 : -1);
                float lit = dot(n, normalize(_LightDir.xyz));
                float level = saturate(lit * 0.5 + 0.5) * 2.0;
                float night = saturate(_UdonNight);
                float3 shadow = lerp(_Shadow.rgb, _NightShadow.rgb, night);
                float3 light = lerp(_Light.rgb, _NightLight.rgb, night);
                float3 own = i.color.rgb * lerp(1.0, 0.45, night);
                float3 colour = level < 1.0 ? lerp(shadow, own, level) : lerp(own, light, level - 1.0);
                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
