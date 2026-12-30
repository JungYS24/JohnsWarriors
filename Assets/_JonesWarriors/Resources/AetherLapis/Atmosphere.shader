Shader "JohnsWarriors/AetherLapis"
{
 Properties { [PerRendererData] _MainTex ("Layer", 2D) = "white" {} }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Seconds, _Flash, _Strike, _Layer, _Cell;
   struct Vertex {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   Vertex vert(appdata_base v){
       Vertex o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.uv=v.texcoord.xy;
       return o;
   }
   float hash(float2 p){
       float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   float noise(float2 p){
       float2 i=floor(p),f=frac(p);
       f=f*f*(3-2*f);
       return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                   lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float falls(float2 uv,float2 lip,float width,float lengthY){
       float y=(lip.y-uv.y)/lengthY;
       float x=(uv.x-lip.x)/width;
       if(abs(x)>1.5 || y<0 || y>1) return 0;
       float t=_Seconds;
       x+=y*y*.32*sin(y*6-t*2);
       float n=noise(float2(x*11,y*6-t*4));
       float strands=pow(abs(sin(18*x+.6*n)),8);
       return (1-smoothstep(.22,1,abs(x)))*(1-smoothstep(.28,1,y))*
            (.08+.3*n+.46*strands)*(.55+.45*noise(float2(x*4,y*18-t*11)));
   }
   float spores(float2 uv){
       float2 p=uv*float2(23,13);
       p.y-=_Seconds*.52;
       float2 cell=floor(p);
       float seed=hash(cell);
       float2 delta=frac(p)-.5-.31*float2(sin(seed*75+_Seconds*.72),cos(seed*56));
       float d=dot(delta,delta);
       return (exp(-d*1100)+.18*exp(-d*95))*smoothstep(.53,.95,seed)*
           (.56+.44*sin(seed*42+_Seconds*1.7));
   }
   half4 frag(Vertex v):SV_Target {
       float2 uv=v.uv;
       float t=_Seconds;
       if(_Layer<.5){
           float2 sky=uv+float2(.006*sin(t*.18),.003*cos(t*.25))*sin(uv*3.14159);
           half3 c=tex2D(_MainTex,sky).rgb;
           float water=falls(sky,float2(.295,.851),.009,.39)
                     +falls(sky,float2(.217,.524),.005,.24)
                     +falls(sky,float2(.763,.843),.008,.29)
                     +falls(sky,float2(.683,.537),.011,.34);
           c+=water*float3(.53,.76,1);
           float mist=noise(sky*float2(4,11)+float2(t*.046,0))*
                      noise(sky*float2(9,22)-float2(t*.068,0));
           c=lerp(c,float3(.84,.61,1),mist*.65*(1-smoothstep(.06,.25,abs(sky.y-.38))));
           if(_Flash>.001){
               float y=sky.y;
               float x=sky.x-.46-.1*(y-.5)-_Strike;
               float2 p=float2(y,_Strike*100);
               x+=(noise(p*10)-.5)*.08+(noise(p*43)-.5)*.027+(noise(p*149)-.5)*.009;
               float bolt=exp(-abs(x)*560)*2+exp(-abs(x)*55)*.6;
               c+=float3(.68,.56,1)*_Flash*smoothstep(.39,.74,y)*(bolt+.22);
           }
           return half4(c,1);
       }
       if(_Layer<1.5){
           half4 rock=tex2D(_MainTex,float2((uv.x+_Cell)/3,uv.y));
           rock.rgb=lerp(rock.rgb,float3(.64,.46,.86),.21+.12*_Cell)+.14*_Flash;
           return rock;
       }
       if(_Layer<2.5){
           // Extend the foundation to the screen edge without shifting the walkable path.
           uv.y=uv.y<.25 ? uv.y*.588 : .147+(uv.y-.25)/1.2;
           half4 c=tex2D(_MainTex,uv);
           float glow=smoothstep(.35,.95,c.b)*smoothstep(.22,.4,abs(uv.x-.5));
           c.rgb*=1+glow*(.12+.23*sin(t*1.4+uv.x*10+uv.y*7))+.06*_Flash;
           return c;
       }
       float2 edge=abs(uv-.5)*2;
       float shade=.68*smoothstep(.44,1.42,dot(edge,edge));
       uv.x+=.0025*sin(uv.y*13+t)*sin(uv.x*3.14159);
       half4 f=tex2D(_MainTex,uv);
       float dust=spores(uv)*.85;
       float a=lerp(shade,1,f.a);
       float3 rgb=f.rgb*f.a*(1-shade)+float3(.012,.004,.026)*shade;
       return half4((rgb+float3(.91,.65,1)*dust)/max(.001,a+dust),saturate(a+dust));
   }
   ENDCG
  }
 }
}
