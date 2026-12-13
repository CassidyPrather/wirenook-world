// A flat, unlit surface whose blending, depth writing and alpha cutoff are material properties.
// One shader for everything in the world that is not lit: sign faces, stickers, the sky's moon,
// and every pane of the render-queue gallery, where the point is that each material differs from
// the next only in queue, blend and ZWrite.
Shader "Wirenook/World/Pane"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
        _Cutoff ("Alpha cutoff (0: none)", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Scroll ("Texture scroll per second (xy)", Vector) = (0, 0, 0, 0)
        _LiftSlope ("Lift, by slope (0, or -1 when lifted)", Float) = 0
        _Lift ("Lift, in steps of the depth buffer (0: none; less lies over more)", Float) = 0
        [NoScaleOffset] _Other ("The same picture, untranslated", 2D) = "white" {}
        _Cells ("How many cards across and down (0: it is never untranslated)", Vector) = (0, 0, 0, 0)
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
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            // For what lies on a surface (a sign's face on its edge, a picture, a glow): see the Stone shader.
            Offset [_LiftSlope], [_Lift]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Other;
            float4 _Cells, _UdonFaults;
            float4 _MainTex_ST;
            float4 _Scroll;
            float _Cutoff;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) + _Scroll.xy * _Time.y;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 picture = tex2D(_MainTex, i.uv);
                if (_Cells.x > 0.5)
                {
                    // The translation main: each card goes over in its own time (Mains.cs).
                    fixed4 other = tex2Dgrad(_Other, i.uv, ddx(i.uv), ddy(i.uv));
                    float2 cell = floor(i.uv * _Cells.xy);
                    float turn = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453) * 0.9 + 0.05;
                    picture = lerp(picture, other, step(turn, _UdonFaults.z));
                }
                fixed4 colour = picture * UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                clip(colour.a - _Cutoff);
                UNITY_APPLY_FOG(i.fogCoord, colour);
                return colour;
            }
            ENDCG
        }
    }
}
