// Fog that lies on a room's floor, rolls, and spills over the edge.
//
// On a computer it is marched: from where the line of sight goes into a box over the floor to where
// it comes out, or meets something (the camera's depth picture says where), sixteen looks at how
// thick it is there. On a phone or a standalone headset it is a few flat sheets, one over another,
// each showing the thickness at its own height. One mesh has both, and each platform throws away the
// part it has no use for. How thick it is at a place is the same arithmetic for both.
//
// Where somebody's head is, it thins, so that nobody's view is only fog.
Shader "Wirenook/World/Fog"
{
    Properties
    {
        _Color ("Colour", Color) = (0.9, 0.94, 1, 1)
        _Glow ("Light in it, from below", Color) = (0, 0, 0, 1)
        _Size ("The floor: half its width and depth, then how high the fog stands (metres)", Vector) = (12, 12, 0.5, 0)
        _Thick ("Thickness", Range(0, 6)) = 2
        _Cover ("How much of the floor it covers", Range(0, 1)) = 0.7
        _Flow ("Which way it rolls (metres a second)", Vector) = (0.12, 0.07, 0, 0)
        _CloudNoise ("Noise", 2D) = "gray" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "UnityLightingCommon.cginc"

    float4 _Color, _Glow, _Size, _Flow;
    float _Thick, _Cover;
    sampler2D _CloudNoise;

    // How thick it is at a place, in metres from the middle of the floor.
    float Fog(float3 p)
    {
        // Past the edge of the floor it falls, faster the farther out it has got.
        float out_ = max(max(abs(p.x) - _Size.x, abs(p.z) - _Size.y), 0);
        float y = p.y + out_ * out_ * 1.4;
        if (y > _Size.z * 1.6) return 0;
        float2 roll = _Flow.xy * _Time.y;
        // It tumbles: the noise is read lower down in the fog's own past, so the top runs ahead of
        // the bottom and turns over it.
        float broad = tex2Dlod(_CloudNoise, float4((p.xz - roll * (1 + y * 1.5)) * 0.06, 0, 0)).r;
        float2 bend = (broad - 0.5) * float2(1.1, -0.8);
        float fine = tex2Dlod(_CloudNoise, float4((p.xz - roll * 1.7 + bend) * 0.21 + y * float2(0.19, -0.23) - _Time.y * float2(0.004, -0.006), 0, 0)).r;
        float lump = broad * 0.6 + fine * 0.55;
        float top = _Size.z * (0.25 + 1.5 * lump);
        float body = smoothstep(top, top * 0.15, y) * smoothstep(-0.7, -0.1, y);
        float there = smoothstep(1 - _Cover, 1.25 - _Cover, lump + 0.12);
        return body * there * saturate(1 - out_ / 1.5);
    }

    // Its light: the sky's and the sun's, more of them higher up, and whatever glows under it.
    float3 Lit(float y)
    {
        float up = saturate(y / max(_Size.z, 0.01));
        float3 light = UNITY_LIGHTMODEL_AMBIENT.rgb * 0.85 + _LightColor0.rgb * (0.14 + 0.2 * up);
        return _Color.rgb * light + _Glow.rgb * (1 - up) * (1 - up);
    }
    ENDCG

    // A computer: the box, from inside or out.
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Cull Front
        ZTest Always
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma only_renderers d3d11
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _VRChatMirrorMode;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0; // x: 0 for the box, 1 for the sheets
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 screen : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = v.uv.x > 0.5 ? float4(0, 0, -1, 1) : UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // A mirror's depth is at a slant that the arithmetic below knows nothing of.
                clip(0.5 - _VRChatMirrorMode);
                float3 eye = _WorldSpaceCameraPos, ray = normalize(i.world - eye);
                float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                float met = depth / max(dot(ray, -UNITY_MATRIX_V[2].xyz), 1e-3);

                // Into the room's own metres. The rooms are never turned or stretched.
                float3 middle = unity_ObjectToWorld._m03_m13_m23;
                float3 from = eye - middle;
                float3 high = float3(_Size.x + 1.5, _Size.z * 1.6, _Size.y + 1.5), low = float3(-high.x, -2.2, -high.z);
                float3 inverse = 1 / (abs(ray) < 1e-5 ? 1e-5 : ray);
                float3 a = (low - from) * inverse, b = (high - from) * inverse;
                float3 near = min(a, b), far = max(a, b);
                float start = max(max(near.x, max(near.y, near.z)), 0), end = min(min(far.x, min(far.y, far.z)), met);
                // The floor stops it. The windows in the floors are not in the depth picture, and a march
                // that went on through one spent its looks on what is below, and showed the gaps between them.
                float floorAt = -from.y * inverse.y;
                float2 there = abs((from + ray * floorAt).xz);
                if (floorAt > 0 && there.x < _Size.x && there.y < _Size.y)
                {
                    if (from.y > 0) end = min(end, floorAt);
                    else start = max(start, floorAt);
                }
                clip(end - start);
                // A long look along the floor is spent on the near part of it.
                end = min(end, start + 22);

                const int Looks = 16;
                float pace = (end - start) / Looks;
                float2 pixel = i.pos.xy;
                // Enough to hide the steps and not so much that the dither shows.
                float jitter = 0.2 + 0.6 * frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
                float3 colour = 0;
                float clear = 1;
                for (int k = 0; k < Looks; k++)
                {
                    float at = start + (k + jitter) * pace;
                    float3 p = from + ray * at;
                    float thick = Fog(p) * _Thick * saturate(at * 0.8 - 0.25);
                    float lost = 1 - exp(-thick * pace);
                    colour += Lit(p.y) * lost * clear;
                    clear *= 1 - lost;
                }
                float whole = (1 - clear) * _Color.a;
                return fixed4(colour * _Color.a, whole);
            }
            ENDCG
        }
    }

    // Everything else: sheets.
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Cull Off
        Offset 0, -4 // a sheet level with the top of something lies over it
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 room : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = v.uv.x > 0.5 ? UnityObjectToClipPos(v.vertex) : float4(0, 0, -1, 1);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.room = o.world - unity_ObjectToWorld._m03_m13_m23;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 view = _WorldSpaceCameraPos - i.world;
                float away = length(view);
                // Seen at a slant, there is more fog between one sheet and the next.
                float through = _Size.z * 0.3 / max(abs(view.y) / away, 0.2);
                float hidden = (1 - exp(-Fog(i.room) * _Thick * through)) * saturate(away * 0.8 - 0.25) * _Color.a;
                return fixed4(Lit(i.room.y) * hidden, hidden);
            }
            ENDCG
        }
    }
    Fallback Off
}
