// A real material (marble, terrazzo, plate, plaster: scripts/import-surfaces.py) laid by where the
// surface is in the world, so floors and walls of any size match and run on from one to the next.
// Rooms move by whole 8 m tiles, so a density that repeats a whole number of times in 8 m stays put.
//
// It is lit by the sun, the ambient light and, where the world has them, light volumes; and it
// reflects the sky's own colours by its gloss, which follow day, night and the room's sky without a
// reflection probe. Indoors _Sky turns that down.
Shader "Wirenook/World/Surface"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Colour", 2D) = "white" {}
        _Map ("Normal in red and green, roughness in blue", 2D) = "bump" {}
        _Density ("Tiles per metre", Float) = 0.5
        _Gloss ("Gloss (over the picture's own)", Range(0, 2)) = 1
        _Metal ("Metal", Range(0, 1)) = 0
        _Bump ("Relief", Range(0, 3)) = 1
        _Sky ("How much sky it sees", Range(0, 1)) = 1
        _Lamp ("The light of a hall's lamps", Color) = (0, 0, 0, 0)
        [Toggle] _Regards ("It turns to look at whoever looks at it", Float) = 0
        [Toggle] _Loose ("May be shuffled, to hide that it repeats", Float) = 0
        _CloudNoise ("Noise to shuffle it by", 2D) = "gray" {}
        _LiftSlope ("Lift, by slope (0, or -1 when lifted)", Float) = 0
        _Lift ("Lift, in steps of the depth buffer (0: none; less lies over more)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        Offset [_LiftSlope], [_Lift]

        CGPROGRAM
        #pragma surface surf Polished vertex:vert fullforwardshadows addshadow nolightmap nodynlightmap nodirlightmap nometa noforwardadd
        #pragma target 3.0
        #include "WirenookSky.cginc"
        #include "Packages/net.wirenook.coherence/Shaders/Coherence.cginc"

        sampler2D _MainTex, _Map;
        fixed4 _Color;
        half4 _Lamp;
        float _Density, _Gloss, _Metal, _Bump, _Sky, _Loose, _Regards;

        struct Input
        {
            float3 worldPos;
            float3 facing;
            float3 tint;
            float3 carved;  // where the stone is, however the statue has turned since
            float3 cut;     // and which way it faced
        };

        struct Polished
        {
            fixed3 Albedo;
            fixed3 Normal;
            fixed3 Emission;
            half Specular;
            fixed Gloss;
            fixed Alpha;
        };

        // Normals are worked out in the world here, not across a mesh's own tangents, so the
        // lighting takes the world's normal from surf by way of these.
        half4 LightingPolished(Polished s, half3 viewDir, UnityGI gi)
        {
            half3 n = normalize(s.Normal);
            half lit = saturate(dot(n, gi.light.dir));
            half3 h = normalize(gi.light.dir + viewDir);
            half smooth = s.Gloss;
            half power = exp2(1.0 + smooth * 9.0);
            half shine = pow(saturate(dot(n, h)), power) * (power + 8.0) * 0.04 * smooth * lit;
            half3 own = lerp(half3(0.04, 0.04, 0.04), s.Albedo, _Metal);
            half3 body = s.Albedo * (1.0 - _Metal * 0.85);
            half3 colour = body * (gi.light.color * lit + gi.indirect.diffuse) + own * gi.light.color * shine * 6.0;
            return half4(colour, 1);
        }

        void LightingPolished_GI(Polished s, UnityGIInput data, inout UnityGI gi)
        {
            gi = UnityGlobalIllumination(data, 1.0, s.Normal);
        }

        float3 Across(float3 face)
        {
            return normalize(cross(face, abs(face.y) > 0.9 ? float3(1, 0, 0) : float3(0, 1, 0)));
        }

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            // A frame whose three axes are the world's, so a world normal written in surf comes
            // through the surface shader's own change of space unharmed.
            o.carved = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
            o.cut = UnityObjectToWorldNormal(v.normal);
            if (_Regards > 0.5)
            {
                // A statue keeps its face to you; with nothing left to pay attention with, its back.
                // Between the eyes, so that both see it turned the same way.
                #if defined(USING_STEREO_MATRICES)
                float3 eye = (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]) * 0.5;
                #else
                float3 eye = _WorldSpaceCameraPos;
                #endif
                float3 you = mul(unity_WorldToObject, float4(eye, 1)).xyz;
                float angle = atan2(you.x, you.z) + _UdonFaults.w * 3.14159265;
                float s, c;
                sincos(angle, s, c);
                v.vertex.xz = float2(v.vertex.x * c + v.vertex.z * s, v.vertex.z * c - v.vertex.x * s);
                v.normal.xz = float2(v.normal.x * c + v.normal.z * s, v.normal.z * c - v.normal.x * s);
            }
            if (_UdonIncoherence > 0.001)
            {
                float3 slipped = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                slipped += CoherenceSlip(slipped, _UdonIncoherence);
                v.vertex.xyz = mul(unity_WorldToObject, float4(slipped, 1)).xyz;
            }
            o.facing = UnityObjectToWorldNormal(v.normal);
            v.tangent = float4(mul((float3x3)unity_WorldToObject, Across(o.facing)), unity_WorldTransformParams.w);
            o.tint = v.color.rgb;
        }

        void surf(Input IN, inout Polished o)
        {
            float3 face = normalize(IN.facing);
            float3 side = abs(_Regards > 0.5 ? IN.cut : face);
            float2 uv;
            float3 along, up;
            float3 spot = _Regards > 0.5 ? IN.carved : IN.worldPos;
            if (_UdonIncoherence > 0.001) spot += CoherenceBoil(spot, _UdonIncoherence);
            if (side.y >= side.x && side.y >= side.z) { uv = spot.xz; along = float3(1, 0, 0); up = float3(0, 0, 1); }
            else if (side.x >= side.z) { uv = spot.zy; along = float3(0, 0, 1); up = float3(0, 1, 0); }
            else { uv = spot.xy; along = float3(1, 0, 0); up = float3(0, 1, 0); }
            uv *= _Density;
            fixed3 colour, map;
            if (_Loose > 0.5)
            {
                // Two copies of the picture, each moved somewhere else in every patch of the floor,
                // the patches wandering as a noise does, so no two places match.
                float patch = tex2D(_CloudNoise, uv * 0.037).r * 9.0;
                float which = floor(patch), part = patch - which;
                float2 a = uv + frac(sin(float2(which * 12.9898, which * 78.233)) * 43758.5453);
                float2 b = uv + frac(sin(float2((which + 1) * 12.9898, (which + 1) * 78.233)) * 43758.5453);
                float2 dx = ddx(uv), dy = ddy(uv);
                fixed3 one = tex2Dgrad(_MainTex, a, dx, dy).rgb, two = tex2Dgrad(_MainTex, b, dx, dy).rgb;
                float mix = smoothstep(0.25, 0.75, part - 0.15 * dot(one - two, 1));
                colour = lerp(one, two, mix);
                map = lerp(tex2Dgrad(_Map, a, dx, dy).rgb, tex2Dgrad(_Map, b, dx, dy).rgb, mix);
            }
            else
            {
                colour = tex2D(_MainTex, uv).rgb;
                map = tex2D(_Map, uv).rgb;
            }
            float2 lean = (map.rg * 2 - 1) * _Bump;
            float3 n = normalize(face + along * lean.x + up * lean.y);

            o.Albedo = colour * _Color.rgb * IN.tint;
            float smooth = saturate((1 - map.b) * _Gloss);
            float wet = 0;
            if (_UdonFaults.y > 0.001 && face.y > 0.7)
            {
                // The water main: it comes up through the floor, in puddles that join.
                float depth = tex2D(_CloudNoise, IN.worldPos.xz * 0.11).r + tex2D(_CloudNoise, IN.worldPos.zx * 0.43).r * 0.25;
                wet = smoothstep(0.02, 0.1, _UdonFaults.y * 0.6 - depth);
                float2 drop = sin(length(frac(IN.worldPos.xz * 0.5 + floor(_Time.y * 0.7) * 0.37) - 0.5) * 60 - _Time.y * 9);
                o.Albedo *= lerp(float3(1, 1, 1), float3(0.34, 0.42, 0.5), wet);
                smooth = lerp(smooth, 0.97, wet);
                n = normalize(lerp(n, float3(drop.x * 0.02, 1, drop.x * 0.015), wet));
            }
            if (_UdonIncoherence > 0.001) o.Albedo = CoherenceMistake(o.Albedo, IN.worldPos, _UdonIncoherence);
            o.Gloss = smooth;
            o.Specular = smooth;
            o.Alpha = 1;

            // The sky in it: more at a glancing angle, sharper the smoother it is.
            float3 view = normalize(_WorldSpaceCameraPos - IN.worldPos);
            float facingYou = saturate(dot(n, view));
            float edge = pow(1 - facingYou, 5);
            float3 bounce = reflect(-view, n);
            float3 sky = WirenookGradient(lerp(0.35, bounce.y, smooth));
            float3 own = lerp(float3(0.04, 0.04, 0.04), o.Albedo, _Metal);
            o.Emission = sky * _Sky * smooth * (own + (1 - own) * max(edge * 0.85, wet * 0.3));

            // In a hall: a lamp hangs in the middle of every tile, and a line of light runs along the
            // cornice at 3 m, thrown up at the vault and down the walls. Worked out, not cast: every
            // hall has them in the same places.
            float3 toLamp = float3(round(IN.worldPos.x / 8.0) * 8.0, 3.4, round(IN.worldPos.z / 8.0) * 8.0) - IN.worldPos;
            float away = dot(toLamp, toLamp);
            float lamp = (0.35 + 0.65 * saturate(dot(n, toLamp) / sqrt(away + 0.01))) * 5.0 / (5.0 + away);
            float above = IN.worldPos.y - 3.0;
            float cornice = above > 0 ? 0.75 / (1.0 + above * 1.1) : 0.5 / (1.0 + above * above * 1.4);
            o.Emission += o.Albedo * _Lamp.rgb * (lamp + cornice) * (1 - 0.94 * _UdonFaults.x);

            // Into the space the surface shader wants it in.
            float3 t = Across(face);
            float3 b = cross(face, t);
            o.Normal = float3(dot(n, t), dot(n, b), dot(n, face));
        }
        ENDCG
    }
    FallBack "Diffuse"
}
