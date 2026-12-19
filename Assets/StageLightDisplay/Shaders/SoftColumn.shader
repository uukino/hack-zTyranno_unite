Shader "StageLightDisplay/SoftColumn"
{
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) }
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
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float3 positionWS:TEXCOORD0;
                float3 positionOS:TEXCOORD1;
                half3 normalWS:TEXCOORD2;
                half alpha:TEXCOORD3;
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.positionOS=v.positionOS.xyz;
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.alpha=v.color.a;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 view=normalize(GetWorldSpaceViewDir(i.positionWS));
                float facing=abs(dot(normalize(i.normalWS),view));
                float edge=smoothstep(.02,.78,facing);
                float angle=atan2(i.positionOS.z,i.positionOS.x);
                float streak=pow(.5+.5*sin(angle*18+sin(i.positionOS.y*1.6-_Time.y*2)),6);
                half alpha=_BaseColor.a*i.alpha*edge*lerp(.48,1,streak);
                return half4(_BaseColor.rgb,alpha);
            }
            ENDHLSL
        }
    }
}
