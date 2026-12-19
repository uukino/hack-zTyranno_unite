Shader "ShowArena/Toon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _RimColor ("Rim Color", Color) = (0.22,0.38,0.65,1)
        [HDR] _HitFlashColor ("Hit Flash Color", Color) = (1,0,0,1)
        _HitFlashAmount ("Hit Flash Amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half4 _HitFlashColor;
                half _HitFlashAmount;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light l = GetMainLight();
                half d = saturate(dot(n, l.direction) * 0.5h + 0.5h);
                half band = 0.38h + 0.32h * smoothstep(0.39h, 0.43h, d) + 0.30h * smoothstep(0.74h, 0.78h, d);
                half rim = 1.0h - saturate(dot(n, normalize(GetWorldSpaceViewDir(i.positionWS))));
                half3 col = _BaseColor.rgb * (0.42h + band * 0.68h * l.color.rgb);
                col += _RimColor.rgb * smoothstep(0.72h, 0.79h, rim) * 0.32h;
                col = lerp(col, _HitFlashColor.rgb * (0.8h + 0.4h * band), saturate(_HitFlashAmount));
                return half4(col, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
