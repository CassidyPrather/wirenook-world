// The theater's screen: the video and nothing else, unlit, on PC and on Quest.
//
// USharpVideo's own screen shader is built on Unity's Standard shader, and its
// mobile path does not compile for GLES3, so on Quest it draws nothing. This
// one reads what USharpVideo's VideoScreenHandler writes: the video texture in
// _EmissionMap, and _IsAVProInput when it comes from AVPro, which is upside down
// and in gamma space. A video of another shape is letterboxed to the screen's
// 16:9, with black bars.
Shader "Wirenook/World/Video Screen"
{
    Properties
    {
        _EmissionMap ("Video", 2D) = "black" {}
        [Toggle] _IsAVProInput ("From AVPro", Int) = 0
        _TargetAspectRatio ("Screen aspect", Float) = 1.7777778
        _Brightness ("Brightness", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _EmissionMap;
            float4 _EmissionMap_TexelSize;
            int _IsAVProInput;
            float _TargetAspectRatio;
            float _Brightness;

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
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 size = _EmissionMap_TexelSize.zw;
                float visible = 1;
                if (size.y > 0)
                {
                    float aspect = size.x / size.y;
                    if (abs(aspect - _TargetAspectRatio) > 0.001)
                    {
                        float2 scale = aspect > _TargetAspectRatio ? float2(1, _TargetAspectRatio / aspect) : float2(aspect / _TargetAspectRatio, 1);
                        uv = (uv - 0.5) / scale + 0.5;
                        visible = all(uv >= 0) && all(uv <= 1) ? 1 : 0;
                    }
                }
                #if UNITY_UV_STARTS_AT_TOP
                if (_IsAVProInput) uv.y = 1 - uv.y;
                #endif
                float3 colour = tex2D(_EmissionMap, uv).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                if (_IsAVProInput) colour = pow(colour, 2.2);
                #endif
                return fixed4(colour * visible * _Brightness, 1);
            }
            ENDCG
        }
    }
}
