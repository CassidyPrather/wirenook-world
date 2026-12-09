// A window in a floor onto the sky under the world. Three draws, in this order:
//
//   1. this shader's first pass (queue Geometry+10) marks the stencil wherever the window is seen
//      and nothing stands in front of it, and draws nothing;
//   2. WirenookAbyss.shader (Geometry+11), on a ball round the window, draws the sky far below
//      wherever the mark is, over whatever really lies under the floor, which is never seen;
//   3. this shader's second material (Geometry+12) lays the window's grid over that and writes
//      depth, so what is drawn later still meets a floor.
//
// The world stands on the window (a collider), and from above it looks as if nothing is there.
Shader "Wirenook/World/SkyWindow"
{
    Properties
    {
        [IntRange] _Ref ("Stencil value", Range(1, 255)) = 211
        _Color ("Grid colour (alpha: strength)", Color) = (0.84, 0.98, 1, 0.5)
        _Cells ("Grid cells per metre", Float) = 1
        _Line ("Line width (share of a cell)", Range(0, 0.5)) = 0.04
        [Toggle] _Mark ("Mark the stencil (first pass) rather than draw the grid", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "MARK"
            ColorMask 0
            ZWrite Off
            Cull Back
            Stencil { Ref [_Ref] Comp Always Pass Replace }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Mark;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                // The grid's material skips this pass by putting it behind the far plane.
                if (_Mark < 0.5) o.pos = float4(0, 0, -2, 1);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            Name "GRID"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color;
            float _Cells, _Line, _Mark;
            float _UdonNight;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_Mark > 0.5) o.pos = float4(0, 0, -2, 1);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 cell = frac(i.world.xz * _Cells);
                float2 edge = min(cell, 1 - cell);
                // Lines a constant width however far off, with a soft edge of a pixel.
                float2 width = fwidth(i.world.xz * _Cells);
                float2 on = 1 - smoothstep(_Line - width, _Line + width, edge);
                float onLine = max(on.x, on.y);
                // A little glass over the whole, so a floor is felt even where no line is.
                float alpha = saturate(onLine * _Color.a + 0.06);
                float3 colour = lerp(_Color.rgb, float3(0.45, 0.66, 1.0), saturate(_UdonNight));
                return fixed4(colour, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
