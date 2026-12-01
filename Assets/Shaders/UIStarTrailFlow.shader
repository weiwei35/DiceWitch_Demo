Shader "UI/DiceWitch/Star Trail Flow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Extracted Crayon Atlas", 2D) = "white" {}
        _WindowEllipse ("Visible Arc (Center XY / Radii ZW)", Vector) = (0.5,-0.2463,0.5273,1.3353)
        _EdgeFeather ("Arc Edge Softness", Range(0.001,0.2)) = 0.055
        _TopFeather ("Top Edge Softness", Range(0.001,0.2)) = 0.08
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t { float4 vertex:POSITION; float4 color:COLOR; float4 texcoord:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float4 uv:TEXCOORD0; float4 localPosition:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            float4 _ClipRect, _WindowEllipse;
            float _EdgeFeather, _TopFeather;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.localPosition=v.vertex;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                o.color=v.color;
                return o;
            }

            fixed4 frag(v2f i):SV_Target
            {
                // Every colored pixel comes from the original drawing.
                float4 color=tex2D(_MainTex,i.uv.xy)*i.color;
                // The ink's transparent gaps are not a panel silhouette. Use one
                // continuous stationary arc, feathered before the crescent border.
                float windowRadius=length((i.uv.zw-_WindowEllipse.xy)/max(_WindowEllipse.zw,float2(.001,.001)));
                color.a*=1-smoothstep(1-_EdgeFeather,1,windowRadius);
                color.a*=smoothstep(0,_TopFeather,1-i.uv.w);
                #ifdef UNITY_UI_CLIP_RECT
                color.a*=UnityGet2DClipping(i.localPosition.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a-.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
