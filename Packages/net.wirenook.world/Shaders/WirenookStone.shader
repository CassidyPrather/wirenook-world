// A wall or a floor in a pixel texture laid by where the surface is in the world, not by its
// mesh: every wall has the same size of brick however long it is, and courses run on from one
// block to the next. For things that stand still.
Shader "Wirenook/World/Stone"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Texture (tiles, point filtered)", 2D) = "white" {}
        _Density ("Tiles per metre", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        float _Density;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 n = abs(IN.worldNormal);
            float2 uv = n.y >= n.x && n.y >= n.z ? IN.worldPos.xz : (n.x >= n.z ? IN.worldPos.zy : IN.worldPos.xy);
            o.Albedo = tex2D(_MainTex, uv * _Density).rgb * _Color.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
