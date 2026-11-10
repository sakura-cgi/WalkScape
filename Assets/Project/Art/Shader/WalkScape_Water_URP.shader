
Shader "WalkScape/Water URP"
{
    Properties
    {
        _WaterColor ("Water Color", Color) = (0.02, 0.32, 0.40, 1)
        _DeepColor ("Deep Color", Color) = (0.01, 0.07, 0.16, 1)
        _WhiteColor ("White Light", Color) = (0.85, 1.0, 1.0, 1)

        _Alpha ("Transparency", Range(0.05, 1)) = 0.78

        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _FresnelStrength ("Fresnel Strength", Range(0, 2)) = 0.8

        _SlopeThreshold ("Slope Threshold", Range(0, 1)) = 0.25
        _SlopeSoftness ("Slope Softness", Range(0.01, 0.5)) = 0.12
        _SlopeStrength ("Slope Highlight", Range(0, 3)) = 1.2

        _ContourScale ("Contour Scale", Range(1, 80)) = 18
        _ContourWidth ("Contour Width", Range(0.01, 0.45)) = 0.08
        _ContourStrength ("Contour Brightness", Range(0, 3)) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "WaterSurface"

            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _DeepColor;
                half4 _WhiteColor;

                float _Alpha;
                float _FresnelPower;
                float _FresnelStrength;

                float _SlopeThreshold;
                float _SlopeSoftness;
                float _SlopeStrength;

                float _ContourScale;
                float _ContourWidth;
                float _ContourStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs pos =
                    GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS =
                    TransformObjectToWorldNormal(input.normalOS);

                output.viewDirWS =
                    GetWorldSpaceViewDir(pos.positionWS);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);

                // 青緑の水面
                float facing = saturate(abs(N.y));
                half3 water = lerp(
                    _WaterColor.rgb,
                    _DeepColor.rgb,
                    facing * 0.55
                );

                // 視線角度による縁の明るさ
                float fresnel = pow(
                    1.0 - saturate(dot(N, V)),
                    _FresnelPower
                );

                // 水平面から傾いた部分を抽出
                float slope = 1.0 - abs(N.y);
                float slopeMask = smoothstep(
                    _SlopeThreshold,
                    _SlopeThreshold + max(_SlopeSoftness, 0.001),
                    slope
                );

                // 高さの等値線：同じ高さ付近に白い筋を作る
                // 波が上下すると線も一緒に移動する
                float contourPhase =
                    input.positionWS.y * _ContourScale;

                float contourDistance =
                    abs(frac(contourPhase) - 0.5);

                float contour = 1.0 - smoothstep(
                    _ContourWidth,
                    _ContourWidth + 0.04,
                    contourDistance
                );

                // 急な斜面を中心に筋を強調
                float lineMask = contour * slopeMask;

                float highlight = saturate(
                    fresnel * _FresnelStrength
                    + slopeMask * _SlopeStrength
                    + lineMask * _ContourStrength
                );

                half3 color = lerp(
                    water,
                    _WhiteColor.rgb,
                    highlight
                );

                // 白い筋のある箇所は少し不透明にする
                float alpha = saturate(
                    _Alpha + lineMask * 0.15
                );

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
