Shader "Whisker Slope/CatTex"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; float3 nrm : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 nrm : TEXCOORD1; float3 view : TEXCOORD2; half fog : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(wp);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.nrm = TransformObjectToWorldNormal(i.nrm);
                o.view = GetWorldSpaceViewDir(wp);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 n = normalize(i.nrm);
                half3 v = normalize(i.view);
                Light l = GetMainLight();
                half ndl = saturate(dot(n, l.direction) * 0.45h + 0.55h);
                half3 amb = half3(0.42h, 0.43h, 0.48h);
                half3 lit = albedo * (l.color * ndl * 0.85h + amb);
                half rim = pow(1.0h - saturate(dot(n, v)), 2.5h);
                lit += albedo * rim * 0.35h + half3(1.0h, 0.9h, 0.75h) * rim * 0.12h;
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }
}
