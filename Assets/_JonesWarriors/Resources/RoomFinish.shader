Shader "JohnsWarriors/RoomFinish" {
 Properties {
 _Color("Color",Color)=(1,1,1,1)
 [HideInInspector] _RendererColor("Renderer",Color)=(1,1,1,1)
 [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)
 [PerRendererData] _MainTex("Room",2D)="white"{}
 _Wall("Wall",2D)="white"{}
 _Floor("Floor",2D)="white"{}
 _WallTint("Wall tint",Color)=(1,1,1,1)
 _FloorTint("Floor tint",Color)=(1,1,1,1)
 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex SpriteVert
 #pragma fragment finish
 #include "UnitySprites.cginc"
 sampler2D _Wall,_Floor;
 float4 _WallTint,_FloorTint;
 float4 finish(v2f i):SV_Target {
 float2 uv=i.texcoord;
 float4 c=SampleSpriteTexture(uv);
 float2 p=float2(uv.x,1-uv.y);
 float edge=min(p.x,1-p.x);
 float2 w=(p-float2(.077,.19))/float2(.846,.41);
 float2 f=(p-float2(.079,.817))/float2(.842,.116);
 float3 wall=tex2D(_Wall,w).rgb;
 float3 floorCol=tex2D(_Floor,f).rgb;
 if(edge>.077 && p.y>.19 && p.y<.6 && edge*2+p.y>.489)
 c.rgb=lerp(c.rgb,wall,_WallTint.a)*_WallTint.rgb;
 if(edge>.079 && p.y>.817 && p.y<.933)
 c.rgb=lerp(c.rgb,floorCol,_FloorTint.a)*_FloorTint.rgb;
 return c*i.color;
 }
 ENDCG
 }
 }
}
