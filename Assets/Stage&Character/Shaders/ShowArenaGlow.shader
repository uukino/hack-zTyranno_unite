Shader "ShowArena/Glow"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        [HDR] _HitFlashColor ("Hit Flash Color", Color) = (1,0,0,1)
        _HitFlashAmount ("Hit Flash Amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HitFlashColor;
                half _HitFlashAmount;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color * _BaseColor;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                return half4(lerp(i.color.rgb, _HitFlashColor.rgb, saturate(_HitFlashAmount)), i.color.a);
            }
            ENDHLSL
        }
    }
}
