// A prop: the colour is on the mesh's corners, and the first texture coordinate says how much a face
// glows and what it is finished in (WorldShape.cs): 0, a pixel grain laid over it by which way it
// looks, so no prop needs unwrapping; 1, metal, with the sky in it; 2, paint, smooth and a little
// shiny. One material draws every prop in the world.
Shader "Wirenook/World/Prop"
{
    Properties
    {
        _MainTex ("Grain (tiles, point filtered)", 2D) = "white" {}
        _Density ("Tiles per metre", Float) = 2
        _Glow ("Glow strength", Float) = 1.4
        _CloudNoise ("Noise, for how a metal is worn", 2D) = "gray" {}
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
        #include "WirenookSky.cginc"
        #include "Packages/net.wirenook.coherence/Shaders/Coherence.cginc"

        sampler2D _MainTex;
        float _Density;
        float _Glow;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            float4 placed; // where on the prop, in its own metres; and how much it glows
            float4 facing; // which way it looks, in the prop's own space; and its finish
            float3 tint;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            // The mesh's own space, in metres whatever the object's scale: the grain is the same
            // size on a pebble and on a mountain, and moves with a thing that moves.
            float3 scale = float3(
                length(unity_ObjectToWorld._m00_m10_m20),
                length(unity_ObjectToWorld._m01_m11_m21),
                length(unity_ObjectToWorld._m02_m12_m22));
            o.placed = float4(v.vertex.xyz * scale, v.texcoord.x);
            o.facing = float4(v.normal, v.texcoord.y);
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
            float3 n = abs(IN.facing.xyz);
            float2 uv = n.y >= n.x && n.y >= n.z ? IN.placed.xz : (n.x >= n.z ? IN.placed.zy : IN.placed.xy);
            float glow = IN.placed.w, finish = IN.facing.w;
            float metal = saturate(1 - abs(finish - 1)), paint = saturate(finish - 1);
            float2 at = uv * _Density;
            fixed3 grain = tex2Dgrad(_MainTex, at, ddx(at), ddy(at)).rgb;
            fixed3 colour = IN.tint * lerp(grain, fixed3(1, 1, 1), saturate(metal + paint));
            o.Albedo = colour * (1 - glow) * (1 - 0.45 * metal);
            o.Emission = colour * glow * _Glow * (1 - 0.88 * _UdonFaults.x); // nothing here glows by itself

            UNITY_BRANCH
            if (metal + paint > 0.01)
            {
                // What it reflects is worked out, not probed: the sky's own colours, which follow the
                // day, the night and the room's sky, darkening towards the floor as a room would.
                float3 face = normalize(IN.worldNormal), view = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float worn = tex2D(_CloudNoise, uv * 0.7).r;
                float3 bounce = reflect(-view, face);
                float3 sky = WirenookGradient(max(bounce.y, 0.02) * (0.75 + 0.5 * worn));
                sky *= lerp(0.3, 1, smoothstep(-0.55, 0.15, bounce.y));
                float edge = pow(1 - saturate(dot(face, view)), 5);
                o.Emission += (1 - glow) * sky * lerp((0.03 + 0.3 * edge).xxx, colour * (0.62 + 0.25 * worn) + edge * 0.3, metal);
                #ifdef UNITY_PASS_FORWARDBASE
                float3 toSun = normalize(_WorldSpaceLightPos0.xyz + 1e-5);
                float shine = pow(saturate(dot(bounce, toSun)), lerp(60, 34 - 14 * worn, metal)) * saturate(dot(face, toSun) * 4);
                o.Emission += (1 - glow) * _LightColor0.rgb * shine * lerp(fixed3(0.35, 0.35, 0.35), colour * 1.5, metal);
                #endif
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
