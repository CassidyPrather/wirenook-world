// For the flicker finder (WorldFlicker) only, never in the world: draws a renderer in one flat
// colour that names it, with the depth state the renderer's own material draws with (its cull,
// its depth write and its lift), so that which renderer wins each pixel is the same as when the
// world is drawn. The colour, and a picture to cut out by where one is cut out, are set as globals
// before each draw.
Shader "Hidden/Wirenook/World/FlickerId"
{
    Properties
    {
        _Cull ("Cull", Float) = 2
        _ZWrite ("ZWrite", Float) = 1
        _OffsetFactor ("Offset factor", Float) = 0
        _OffsetUnits ("Offset units", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest LEqual
            Offset [_OffsetFactor], [_OffsetUnits]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _WnId;
            sampler2D _WnMask;
            float4 _WnMask_ST;
            float _WnCutoff;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * _WnMask_ST.xy + _WnMask_ST.zw;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_WnCutoff > 0) clip(tex2D(_WnMask, i.uv).a - _WnCutoff);
                return _WnId;
            }
            ENDCG
        }
    }
}
