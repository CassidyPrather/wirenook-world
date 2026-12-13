// Something very large, a long way off, that the sky has been used to fill in.
//
// The way it is done: tall boxes, each face cut into thin upright columns, and every column one flat
// colour, taken from the real sky behind it at some height or other and pulled down its whole length.
// Every column chooses its height again many times a second, out of only eight choices, so it seethes
// without going anywhere. The top of each column goes back to being sky at a height of its own, so
// the thing has no edge there. Nothing here is drawn in: it is all the sky, in the wrong place.
//
// The idea is tokioflo's, whose videos do it to footage; this is worked out afresh from the sky's
// own arithmetic, and uses nothing of theirs.
Shader "Wirenook/World/Monolith"
{
    Properties
    {
        _Column ("Width of a column (metres)", Float) = 0.8
        _Frames ("Frames in the loop", Float) = 8
        _Speed ("Frames a second", Float) = 25
        _Dark ("How much light it keeps", Range(0, 1)) = 0.42
        _CloudNoise ("Cloud noise", 2D) = "gray" {}
        _CloudPanorama ("Clouds, all round", 2D) = "black" {}
        _MoonTex ("Moon", 2D) = "black" {}
        _Star ("Stars", Color) = (1, 1, 1, 1)
        _StarCells ("Star cells", Float) = 150
        _StarShare ("Star share", Float) = 0.1
        _MoonDir ("Moon direction", Vector) = (0, 1, 0, 0)
        _MoonSize ("Moon size (radians)", Float) = 0.08
        _MoonGlow ("Moon glow", Color) = (0, 0, 0, 1)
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

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "WirenookSky.cginc"

            float _Column, _Frames, _Speed, _Dark;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0; // metres across the face, the faces one after another; and how far up it is, 0 to 1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 view : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.view = mul(unity_ObjectToWorld, v.vertex).xyz - _WorldSpaceCameraPos;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(i.view);
                float3 behind = WirenookWholeSky(view);
                float column = floor(i.uv.x / _Column);
                float frame = floor(fmod(_Time.y * _Speed, _Frames));
                float own = Hash(float2(column, 3)), now = Hash(float2(column, frame + 11)), slab = Hash(float2(floor(column / 9), 5));

                // Where in the sky this column is from. It keeps to its own part, and jitters there.
                float height = lerp(-0.12, 0.5, saturate(own * 0.55 + slab * 0.3 + (now - 0.5) * 0.35));
                float lean = (now - 0.5) * 0.16;
                float3 from = normalize(float3(view.x + view.z * lean, height, view.z - view.x * lean));
                float3 colour = WirenookWholeSky(from) * lerp(_Dark, 1.0, own * own);
                // Some columns have the colours of their neighbours a little out of step.
                if (now > 0.985) colour = colour.brg;

                float top = lerp(0.72, 1.0, Hash(float2(column, frame * 0.5 + 41)) * 0.5 + slab * 0.5);
                float shows = smoothstep(top, top - 0.18, i.uv.y) * smoothstep(0.0, 0.12, i.uv.y);
                return fixed4(lerp(behind, colour, shows), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
