// What stands far off: the hills on the horizon, the ground beyond the map, the clouds. Unlit (the
// colour is on the mesh's corners, shaded once when it was made) and without the props' pixel grain,
// which at that distance would only shimmer. With a drift, the mesh turns slowly about the world's
// upright axis as it is drawn, so the clouds move with no Udon and stay one draw.
Shader "Wirenook/World/Distant"
{
    Properties
    {
        _Drift ("Drift (degrees a second about the world's upright axis)", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float _Drift;
            fixed4 _Tint;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                // A whole turn takes hours; the angle is kept small so that it stays exact however
                // long the world has been open.
                float angle = radians(fmod(_Time.y * _Drift, 360.0));
                float s = sin(angle), c = cos(angle);
                world.xz = float2(c * world.x - s * world.z, s * world.x + c * world.z);
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.color = v.color * _Tint;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(i.color.rgb, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
