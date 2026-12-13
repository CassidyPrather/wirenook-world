// The site's sky as a skybox. Rooms are seen inside a shell that draws the same sky
// (WirenookShell.shader); this one is for out of bounds, and for what reflects the skybox.
Shader "Wirenook/World/Sky"
{
    Properties
    {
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
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "WirenookSky.cginc"

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(WirenookWholeSky(normalize(i.dir)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
