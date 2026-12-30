Shader "Fuga/Pessoa" {
  Properties { _MainTex("Cor",2D)="white"{} _Color("Roupa",Color)=(1,1,1,1) _Roupa("Quanto tinge",Range(0,1))=0 _Zumbi("Zumbi",Range(0,1))=0 _Cutoff("Corte",Range(0,1))=0 }
  SubShader { Tags{"RenderType"="Opaque"} Cull Off
    CGPROGRAM
    #pragma surface surf Lambert addshadow fullforwardshadows
    #pragma target 3.0
    sampler2D _MainTex; fixed4 _Color; half _Roupa,_Zumbi,_Cutoff;
    struct Input { float2 uv_MainTex; float3 viewDir; };
    float h(float2 p){ return frac(sin(dot(p,float2(127.1,311.7)))*43758.5); }
    float n(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y); }
    void surf(Input i, inout SurfaceOutput o){
      fixed4 c=tex2D(_MainTex,i.uv_MainTex); clip(c.a-_Cutoff);
      half l=dot(c.rgb,half3(.35,.5,.15));
      half pele=smoothstep(.06,.16,c.r-c.b)*smoothstep(.0,.05,c.g-c.b)*smoothstep(.02,.08,c.r-c.g)*step(c.r,.98);
      half3 tinta=_Color.rgb*(.28+l*1.05);
      half3 a=lerp(c.rgb,tinta,_Roupa*(1-pele*.85));
      float m=n(i.uv_MainTex*9)*.6+n(i.uv_MainTex*27)*.4;
      half3 z=(lerp(l.xxx,c.rgb,.35)*1.15+.13)*half3(.80,.95,.68); z=lerp(z,half3(.10,.07,.05),smoothstep(.55,.75,m)*.6);
      o.Albedo=lerp(a,z,_Zumbi); o.Alpha=1;
      half r=1-saturate(abs(dot(normalize(i.viewDir),o.Normal))); o.Emission=r*r*.10*lerp(half3(1,.95,.85),half3(.5,.8,.6),_Zumbi);
    }
    ENDCG }
  FallBack "Diffuse" }
