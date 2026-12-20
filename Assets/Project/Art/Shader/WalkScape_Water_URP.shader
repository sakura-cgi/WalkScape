
Shader "WalkScape/Water Refraction URP"
{
    Properties
    {
        _WaterColor ("Water Color", Color) = (0.02, 0.32, 0.40, 1)
        _DeepColor ("Deep Color", Color) = (0.01, 0.07, 0.16, 1)
        _WhiteColor ("White Light", Color) = (0.85, 1.0, 1.0, 1)

        _Alpha ("Transparency", Range(0.05, 1)) = 0.78
        _SlopeAlphaStrength ("Slope Alpha Strength", Range(0, 1)) = 0.35

        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _FresnelStrength ("Fresnel Strength", Range(0, 2)) = 0.8

        _SlopeThreshold ("Slope Threshold", Range(0, 1)) = 0.25
        _SlopeSoftness ("Slope Softness", Range(0.01, 0.5)) = 0.12
        _SlopeStrength ("Slope Highlight", Range(0, 3)) = 1.2

        _ContourScale ("Contour Scale", Range(1, 80)) = 18
        _ContourWidth ("Contour Width", Range(0.01, 0.45)) = 0.08
        _ContourStrength ("Contour Brightness", Range(0, 3)) = 0.8

        [Header(Grid Overlay)]
        [Toggle(_GRID_LINES)] _ShowGrid ("Show Grid Lines", Float) = 0
        _GridOpacity ("Grid Opacity", Range(0, 1)) = 0.25

        [Header(Refraction)]
        _RefractionStrength ("Refraction Strength", Range(0, 0.1)) = 0.02
        _RefractionTint ("Refraction Tint", Range(0, 1)) = 0.35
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
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _GRID_LINES

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _DeepColor;
                half4 _WhiteColor;

                float _Alpha;
                float _SlopeAlphaStrength;
                float _FresnelPower;
                float _FresnelStrength;

                float _SlopeThreshold;
                float _SlopeSoftness;
                float _SlopeStrength;

                float _ContourScale;
                float _ContourWidth;
                float _ContourStrength;
                float _GridOpacity;

                float _RefractionStrength;
                float _RefractionTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                #if defined(_GRID_LINES)
                    float2 gridUV : TEXCOORD0;
                #endif
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
                #if defined(_GRID_LINES)
                    float2 gridUV : TEXCOORD3;
                #endif
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos =
                    GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS =
                    TransformObjectToWorldNormal(input.normalOS);

                output.viewDirWS =
                    GetWorldSpaceViewDir(pos.positionWS);

                #if defined(_GRID_LINES)
                    output.gridUV = input.gridUV;
                #endif

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);

                // 現在のピクセルのスクリーン座標
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                // 水面法線をカメラ基準の方向へ変換
                float3 normalVS = TransformWorldToViewDir(N, true);
                // 法線の傾斜から背景のずれ量を計算
                float2 distortion = normalVS.xy * _RefractionStrength;
                // ずらした座標で背景を取得
                float2 refractedUV = saturate(screenUV + distortion);
                half3 refractedScene = SampleSceneColor(refractedUV);

                // 青緑の水面
                float facing = saturate(abs(N.y));
                half3 water = lerp(
                    _WaterColor.rgb,
                    _DeepColor.rgb,
                    facing * 0.55
                );

                #if defined(_GRID_LINES)
                    float2 gridDistance = abs(frac(input.gridUV + 0.5) - 0.5);
                    float2 gridFootprint = max(fwidth(input.gridUV), 0.0001);
                    float2 gridLines = 1.0 - smoothstep(0.015, 0.015 + gridFootprint, gridDistance);
                    gridLines *= 1.0 - smoothstep(0.25, 0.5, gridFootprint);
                    float gridBlend = max(gridLines.x, gridLines.y) * saturate(_GridOpacity);
                    water = lerp(water, _WhiteColor.rgb, gridBlend);
                #endif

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

                // Filter thin contours in screen space and converge to their average
                // coverage when several contour periods fit inside a pixel.
                float contourFootprint = fwidth(contourPhase);
                float contourEdge = _ContourWidth + 0.02;
                float contourHalfTransition = max(0.02, 0.5 * contourFootprint);
                float contour = 1.0 - smoothstep(
                    contourEdge - contourHalfTransition,
                    contourEdge + contourHalfTransition,
                    contourDistance
                );
                contour = lerp(contour, 2.0 * contourEdge, smoothstep(0.5, 1.0, contourFootprint));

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

                float slopeCoverage = smoothstep(0.0, 0.5, slope);
                float alpha = saturate(_Alpha) * lerp(1.0 - saturate(_SlopeAlphaStrength), 1.0, slopeCoverage);
                half3 finalColor = lerp(
                    refractedScene,
                    color,
                    saturate(alpha * _RefractionTint)
                    );
                    return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
