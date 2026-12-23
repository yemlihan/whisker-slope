Shader "Whisker Slope/Terrain"
{
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) _Grass ("Grass", 2D) = "white" {} _Mud ("Mud", 2D) = "white" {} _UseVC ("Use vertex colour", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Mud); SAMPLER(sampler_Mud);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _UseVC;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; float3 nrm : NORMAL; half4 col : COLOR; };
            struct Varyings { float4 cs : SV_POSITION; half4 col : COLOR; float3 nrm : TEXCOORD0; half fog : TEXCOORD1; float3 wp : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(wp);
                o.col = i.col; o.wp = wp;
                o.nrm = TransformObjectToWorldNormal(i.nrm);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 an = abs(normalize(i.nrm));
                float2 uvp = (an.y >= an.x && an.y >= an.z) ? i.wp.xz : (an.x > an.z ? i.wp.zy : i.wp.xy);      // vertical faces use their own projection (no stretched streaks)
                float2 uv = uvp * 0.16;
                half3 g = lerp(SAMPLE_TEXTURE2D(_Grass, sampler_Grass, uv).rgb, SAMPLE_TEXTURE2D_LOD(_Grass, sampler_Grass, uv, 5.0).rgb, 0.7h) * SAMPLE_TEXTURE2D(_Grass, sampler_Grass, uv * 0.21 + 0.37).rgb * 2.0h;
                half3 m = SAMPLE_TEXTURE2D(_Mud, sampler_Mud, uv * 0.8).rgb * SAMPLE_TEXTURE2D(_Mud, sampler_Mud, uv * 0.17 + 0.11).rgb * 2.0h;
                half3 vc = i.col.rgb;
                half mudW = saturate((vc.r - vc.g) * 5.0h);
                half sat = max(vc.r, max(vc.g, vc.b)) - min(vc.r, min(vc.g, vc.b));
                half rockW = saturate((0.12h - sat) * 12.0h) * _UseVC;
                half3 tex = lerp(g, m, mudW * _UseVC);
                half3 ground = tex * lerp(half3(1,1,1), vc / max(0.25h, max(vc.r, max(vc.g, vc.b))), 0.0h);
                half3 albedo = lerp(ground, vc, rockW) * _BaseColor.rgb;
                half3 n = normalize(i.nrm);
                if (n.y < 0.0h) n = -n;
                Light l = GetMainLight();
                half ndl = saturate(dot(n, l.direction) * 0.5h + 0.5h);
                half3 lit = albedo * (l.color * ndl * 0.8h + half3(0.45h, 0.46h, 0.5h));
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }
}
