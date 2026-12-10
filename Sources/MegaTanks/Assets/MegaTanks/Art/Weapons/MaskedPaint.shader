Shader "MegaTanks/Masked Sprite Paint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _PaintMask ("Paint mask (white paints)", 2D) = "black" {}
        _PaintShadow ("Shadow", Color) = (0.1,0.15,0.05,1)
        _PaintMidtone ("Midtone", Color) = (0.4,0.5,0.2,1)
        _PaintHighlight ("Highlight", Color) = (0.9,0.9,0.6,1)
        _ShadeRange ("Source shade range", Vector) = (0.1,0.8,0,0)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("Renderer color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable external alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment PaintFrag
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            sampler2D _PaintMask;
            fixed4 _PaintShadow, _PaintMidtone, _PaintHighlight;
            float4 _ShadeRange;
            fixed4 PaintFrag(v2f input) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(input.texcoord);
                // Value retains the existing painted facets, scratches and highlights.
                float value = dot(source.rgb, float3(.299, .587, .114));
                float shade = saturate((value - _ShadeRange.x) / max(.001, _ShadeRange.y - _ShadeRange.x));
                fixed3 paint = shade < .5 ? lerp(_PaintShadow.rgb, _PaintMidtone.rgb, shade * 2)
                    : lerp(_PaintMidtone.rgb, _PaintHighlight.rgb, shade * 2 - 1);
                paint *= saturate(value / max(.001, _ShadeRange.x));
                source.rgb = lerp(source.rgb, paint, tex2D(_PaintMask, input.texcoord).r);
                source *= input.color;
                source.rgb *= source.a;
                return source;
            }
            ENDCG
        }
    }
}
