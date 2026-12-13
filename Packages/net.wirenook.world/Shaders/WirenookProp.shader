// A low-poly prop: the colour is on the mesh's corners, a pixel grain is laid over it by which way
// each face looks (so no prop needs unwrapping), and the first texture coordinate says how much a
// face glows. One material draws every prop in the world.
Shader "Wirenook/World/Prop"
{
    Properties
    {
        _MainTex ("Grain (tiles, point filtered)", 2D) = "white" {}
        _Density ("Tiles per metre", Float) = 2
        _Glow ("Glow strength", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        // Props are never lightmapped, and what a surface shader may pass from vertex to pixel is
        // counted (ten on a phone): the lightmap variants are left out and the rest is packed.
        #pragma surface surf Lambert vertex:vert fullforwardshadows addshadow nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.0
        #include "Packages/net.wirenook.coherence/Shaders/Coherence.cginc"

        sampler2D _MainTex;
        float _Density;
        float _Glow;

        struct Input
        {
            float3 grain; // where on the grain, and in z how much the face glows
            float3 tint;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            // The mesh's own space, in metres whatever the object's scale: the grain is the same
            // size on a pebble and on a mountain, and moves with a thing that moves. Faces are
            // flat, so which way one looks can be settled here, per corner.
            float3 scale = float3(
                length(unity_ObjectToWorld._m00_m10_m20),
                length(unity_ObjectToWorld._m01_m11_m21),
                length(unity_ObjectToWorld._m02_m12_m22));
            float3 placed = v.vertex.xyz * scale;
            float3 n = abs(v.normal);
            float2 uv = n.y >= n.x && n.y >= n.z ? placed.xz : (n.x >= n.z ? placed.zy : placed.xy);
            o.grain = float3(uv * _Density, v.texcoord.x);
            o.tint = v.color.rgb;
            if (_UdonIncoherence > 0.001)
            {
                float3 world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                v.vertex.xyz = mul(unity_WorldToObject, float4(world + CoherenceSlip(world, _UdonIncoherence), 1)).xyz;
                o.tint = CoherenceMistake(o.tint, world, _UdonIncoherence);
            }
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed3 colour = IN.tint * tex2D(_MainTex, IN.grain.xy).rgb;
            o.Albedo = colour * (1 - IN.grain.z);
            o.Emission = colour * IN.grain.z * _Glow * (1 - 0.88 * _UdonFaults.x); // nothing here glows by itself
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
