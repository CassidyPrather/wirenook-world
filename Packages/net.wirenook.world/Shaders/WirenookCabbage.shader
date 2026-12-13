// A winter cabbage: the Coherence Works kit's manifold (Manifold.cginc), with this world's sky in
// its lacquer. _Fade takes it away in an ordered dither, as everything else in the sky goes.
Shader "Wirenook/World/Cabbage"
{
    Properties
    {
        _Degree ("Degree (the mesh's number)", Float) = 5
        _Warm ("Film: one end", Color) = (1, 0.84, 0.96, 1)
        _Cool ("Film: the other", Color) = (0.45, 0.96, 1, 1)
        _Turn ("Turn (degrees)", Float) = 45
        _Rate ("Turning: up and the hidden, degrees a second", Float) = 14
        _Second ("Turning: across and the hidden, degrees a second", Float) = 5
        _Fade ("Fade (0 whole, 1 gone)", Range(0, 1)) = 0
        _CloudNoise ("Cloud noise", 2D) = "gray" {}
        _CloudPanorama ("Clouds, all round", 2D) = "black" {}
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
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            #include "WirenookSky.cginc"

            // The clouds with it only where it is a mirror: five looks at them would be four too many.
            float3 CabbageSky(float3 d)
            {
                return WirenookGradient(d.y);
            }
            #define MANIFOLD_SKY(d) CabbageSky(d)
            #include "Packages/net.wirenook.coherence/Shaders/Manifold.cginc"

            float4 _Warm, _Cool;
            float _Degree, _Turn, _Rate, _Second, _Fade;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 imaginary : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : COLOR;
                float4 screen : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at, normal;
                ManifoldCorner(v.vertex, v.imaginary, _Degree, radians(_Turn + fmod(_Time.y * _Rate, 360)), radians(fmod(_Time.y * _Second, 360)), at, normal);
                o.pos = UnityObjectToClipPos(at);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                o.normal = UnityObjectToWorldNormal(normal);
                o.color = v.color.rgb;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            // The 4 x 4 Bayer matrix, as thresholds from 0 to 1.
            float Bayer(float2 cell)
            {
                int2 c = int2(fmod(cell, 4.0));
                float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[c.x + c.y * 4] + 0.5) / 16.0;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 pixel = i.screen.xy / max(i.screen.w, 1e-5) * _ScreenParams.xy;
                clip(Bayer(floor(pixel * 0.5)) - _Fade * 1.001);
                float3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                float night = saturate(_UdonNight);
                float3 colour = ManifoldGloss(n, view, normalize(_WorldSpaceLightPos0.xyz + float3(0, 1e-4, 0)), max(_LightColor0.rgb, 0.35), i.color * lerp(1, 0.6, night), _Warm.rgb, _Cool.rgb);
                float3 bounce = reflect(-view, dot(n, view) < 0 ? -n : n);
                float3 clouds = WirenookCloudsOver(bounce, float3(0, 0, 0));
                return fixed4(colour + clouds * 0.25, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
