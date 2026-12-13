// The shell round the room you are in: a box, seen from inside, coloured as the sky is in each
// direction, so that it can't be told from the sky. Everything beyond it is hidden: other rooms,
// halls, and the people in them. See docs/GATES.md.
//
// It is drawn after everything solid, in three coats on the one mesh, with the things in the sky
// drawn between the second and the third:
//   the sky coat     the sky's colours; marks the stencil (bit 64) where the shell is seen
//   the clear coat   where it is marked, sets the depth back to the far end, so that things in the
//                    sky can be drawn at their true distance, further off than the shell
//   the keep coat    puts the shell's own depth back, so that glass and words beyond it stay hidden
// The same shader with _Mark 0 and cull Back is a window onto the sky: a pane that shows what would
// be seen if there were nothing behind it.
Shader "Wirenook/World/Shell"
{
    Properties
    {
        [Enum(Sky, 0, Clear, 1, Keep, 2)] _Coat ("Coat", Float) = 0
        _Mark ("Stencil bits to mark", Float) = 64
        [Enum(UnityEngine.Rendering.CompareFunction)] _Where ("Where the stencil", Float) = 8
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 1
        _ColorMask ("Colour mask", Float) = 15
        _CloudNoise ("Cloud noise (tiles)", 2D) = "gray" {}
        _CloudPanorama ("Clouds all round (WorldClouds)", 2D) = "black" {}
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
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull [_Cull]
        ZWrite On
        ZTest [_ZTest]
        ColorMask [_ColorMask]
        Stencil
        {
            Ref [_Mark]
            ReadMask 64
            WriteMask [_Mark]
            Comp [_Where]
            Pass Replace
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "WirenookSky.cginc"

            float _Coat;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                // The clear coat is at the far end of the depth buffer, a hair inside it.
                #if defined(UNITY_REVERSED_Z)
                    if (_Coat > 0.5 && _Coat < 1.5) o.pos.z = o.pos.w * 0.0000001;
                #else
                    if (_Coat > 0.5 && _Coat < 1.5) o.pos.z = o.pos.w * 0.9999999;
                #endif
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_Coat > 0.5) return 0;
                return fixed4(WirenookWholeSky(normalize(i.world - _WorldSpaceCameraPos)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
