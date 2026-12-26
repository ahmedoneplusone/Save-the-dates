// A sprite in the light of the hour (Game/Play/Lit.cs): the sprite's own colour times _Light, and a thin edge of _Rim along
// the side the light comes from: where a step toward the light leaves the shape.
Shader "Alhaq/Lit Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _Light ("Light", Color) = (1,1,1,1)
        _Rim ("Rim", Color) = (0,0,0,0)
        _RimDir ("Rim direction", Vector) = (0,1,0,0)
        _RimWidth ("Rim width (texels)", Float) = 7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;
            fixed4 _Light, _Rim;
            float4 _RimDir;
            float _RimWidth;
            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
                c.rgb *= _Light.rgb;
                fixed out1 = tex2D(_MainTex, IN.texcoord + _RimDir.xy * _MainTex_TexelSize.xy * _RimWidth).a;
                c.rgb = lerp(c.rgb, _Rim.rgb, saturate(1 - out1) * _Rim.a);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
