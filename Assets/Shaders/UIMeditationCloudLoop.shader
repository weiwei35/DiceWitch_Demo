Shader "UI/DiceWitch/Meditation Cloud Loop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Cloud Artwork", 2D) = "white" {}
        _CloudOffset ("Horizontal Phase", Float) = 0
        _Overlap ("Seam Blend", Range(0.01, 0.2)) = 0.08
        _SourceU ("Sprite U Origin and Width", Vector) = (0,1,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 localPosition : TEXCOORD1; };
            sampler2D _MainTex;
            float4 _ClipRect, _SourceU;
            float _CloudOffset, _Overlap;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.localPosition = input.vertex.xy;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 SampleCloud(float x, float y)
            {
                half4 cloud = tex2D(_MainTex, float2(_SourceU.x + x * _SourceU.y, y));
                cloud.rgb *= cloud.a;
                return cloud;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float period = 1.0 - _Overlap;
                float x = (input.uv.x - _SourceU.x) / _SourceU.y;
                float u = frac(x - _CloudOffset) * period;
                half4 cloud = SampleCloud(u, input.uv.y);
                // Blend overlapping copies in premultiplied color so dark/clear brush edges
                // meet without a vertical stripe or a jump at the loop boundary.
                if (u < _Overlap)
                    cloud = lerp(SampleCloud(u + period, input.uv.y), cloud, smoothstep(0.0, _Overlap, u));

                half opacity = input.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                opacity *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif
                cloud.rgb *= input.color.rgb;
                cloud *= opacity;
                #ifdef UNITY_UI_ALPHACLIP
                clip(cloud.a - 0.001);
                #endif
                return cloud;
            }
            ENDCG
        }
    }
}
