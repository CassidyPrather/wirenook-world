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
        _LiftSlope ("Lift, by slope (0, or -1 when lifted)", Float) = 0
        _Lift ("Lift, in steps of the depth buffer (0: none; less lies over more)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        // A floor laid over the ground, a carpet over a floor: pulled towards the eye by steps of
        // the depth buffer, so that it wins at every distance without standing off what it lies on.
        Offset [_LiftSlope], [_Lift]

        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        float _Density;

        struct Input
        {
            float3 worldPos;
        };

        void surf(Input IN, inout SurfaceOutput o)
        {
            // Which way the face looks, from the face itself (how its position changes across the
            // screen), not from the normal the mesh carries: on a round thing that normal turns
            // across a face, and the texture would switch from one projection to another partway
            // over it, drawing a line there.
            float3 n = abs(normalize(cross(ddx(IN.worldPos), ddy(IN.worldPos))));
            float2 uv = n.y >= n.x && n.y >= n.z ? IN.worldPos.xz : (n.x >= n.z ? IN.worldPos.zy : IN.worldPos.xy);
            o.Albedo = tex2D(_MainTex, uv * _Density).rgb * _Color.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
