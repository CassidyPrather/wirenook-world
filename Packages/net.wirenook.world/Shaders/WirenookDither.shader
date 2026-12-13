// What drifts by in the sky, drawn as the website draws its floating pictures (the dithered grill,
// the dithered bunny): a few flat tones laid down by an ordered dither in screen pixels, shadow to
// light, from how the surface faces a light of its own. _Fade dissolves it in the same dither.
//
// With _Manifold on, the mesh is a Calabi–Yau surface (WorldArt.Manifold) whose up is not fixed:
// the second texture coordinate holds the imaginary parts of z1 and z2, and up is the two mixed at
// an angle that turns slowly, so the surface folds through itself. Normals are then worked out
// per pixel from the surface itself, which also gives the flat facets the dither wants.
Shader "Wirenook/World/Dither"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Shadow ("Shadow tone", Color) = (0.15, 0.08, 0.45, 1)
        _Light ("Light tone", Color) = (0.84, 0.98, 1, 1)
        _NightShadow ("Shadow tone by night", Color) = (0.02, 0.02, 0.08, 1)
        _NightLight ("Light tone by night", Color) = (0.45, 0.4, 0.95, 1)
        _Pixel ("Screen pixels to a dither cell", Float) = 2
        _Fade ("Fade (0 whole, 1 gone)", Range(0, 1)) = 0
        _LightDir ("Light direction (world)", Vector) = (0.4, 0.8, -0.3, 0)
        [Toggle] _Manifold ("Calabi-Yau (up from the second UV)", Float) = 0
        _Turn ("Manifold's turn: middle (degrees)", Float) = 45
        _Sway ("Manifold's turn: either way (degrees)", Float) = 35
        _Rate ("Manifold's turn: radians a second", Float) = 0.25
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
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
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
            float _Pixel, _Fade, _Manifold, _Turn, _Sway, _Rate;
            float _UdonNight;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv2 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : COLOR;
                float4 screen : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 local = v.vertex;
                if (_Manifold > 0.5)
                {
                    float turn = radians(_Turn + _Sway * sin(_Time.y * _Rate));
                    local.y = cos(turn) * v.uv2.x + sin(turn) * v.uv2.y;
                }
                o.pos = UnityObjectToClipPos(local);
                o.world = mul(unity_ObjectToWorld, local).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color * _Color;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            // The 4 x 4 Bayer matrix, as thresholds from 0 to 1.
            float Bayer(float2 cell)
            {
                int2 c = int2(fmod(cell, 4.0));
                int i = c.x + c.y * 4;
                float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[i] + 0.5) / 16.0;
            }

            fixed4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float2 pixel = i.screen.xy / max(i.screen.w, 1e-5) * _ScreenParams.xy;
                float threshold = Bayer(floor(pixel / max(_Pixel, 1.0)));
                clip(threshold - _Fade * 1.001);

                float3 n = _Manifold > 0.5
                    ? normalize(cross(ddy(i.world), ddx(i.world)))
                    : normalize(i.normal) * (facing > 0 ? 1 : -1);
                float lit = dot(n, normalize(_LightDir.xyz));
                if (_Manifold > 0.5) lit = abs(lit);
                // Three bands, shadow, the thing's own colour, light, with the dither between each.
                float level = saturate(lit * 0.5 + 0.5) * 2.0;
                float band = floor(level + threshold - 0.5 + 0.5);
                float night = saturate(_UdonNight);
                float3 shadow = lerp(_Shadow.rgb, _NightShadow.rgb, night);
                float3 light = lerp(_Light.rgb, _NightLight.rgb, night);
                float3 own = i.color.rgb * lerp(1.0, 0.45, night);
                float3 colour = band < 0.5 ? shadow : (band < 1.5 ? own : light);
                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
