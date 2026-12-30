Shader "JohnsWarriors/CrystalPulse" {
 Properties {
  [PerRendererData] _MainTex ("Glow",2D)="white"{}
  _Color ("Tint", Color)=(1,1,1,1)
  [HideInInspector] _RendererColor ("Renderer Color",Color)=(1,1,1,1)
  [HideInInspector] _Flip ("Flip", Vector)=(1,1,1,1)
  _Intensity ("Intensity",Range(0,2))=1
  _Pulse ("Pulse depth",Range(0,1))=.32
  _Speed ("Speed",Range(0,4))=1.6
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
  Cull Off ZWrite Off Blend SrcAlpha One ColorMask RGB
  Pass {
   CGPROGRAM
   #pragma vertex SpriteVert
   #pragma fragment GlowFrag
   #include "UnitySprites.cginc"
   float _Intensity,_Pulse,_Speed;
   half4 GlowFrag(v2f i):SV_Target {
    half4 c=SampleSpriteTexture(i.texcoord)*i.color;
    c.rgb*=_Intensity*(1+_Pulse*sin(_Time.y*_Speed+i.texcoord.y*2));
    return c;
   }
   ENDCG
  }
 }
}
