Shader "Fuga/Veiculo" {
  // _Corte: meia largura, z de trás, z da frente e altura do teto aberto, em metros. _Escala: escala do modelo.
  Properties { _MainTex("Cor (alfa = pintura)",2D)="white"{} _Color("Pintura",Color)=(1,1,1,1) _Brilho("Brilho",Float)=1 _SpecColor("Reflexo",Color)=(.5,.5,.5,1)
    _Corte("Corte",Vector)=(0,0,0,99) _Escala("Escala",Vector)=(1,1,1,0) }
  SubShader { Tags{"RenderType"="Opaque"}
    CGPROGRAM
    #pragma surface surf BlinnPhong fullforwardshadows vertex:vert addshadow
    #pragma target 3.0
    sampler2D _MainTex; fixed4 _Color; half _Brilho; float4 _Corte,_Escala;
    struct Input { float2 uv_MainTex; float3 viewDir; float3 lugar; };
    void vert(inout appdata_full v, out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.lugar=v.vertex.xyz*_Escala.xyz; }
    void surf(Input i, inout SurfaceOutput o){
      float3 p=i.lugar;
      clip(max(max(abs(p.x)-_Corte.x,_Corte.w>p.y?1:-1),max(_Corte.y-p.z,p.z-_Corte.z)));
      fixed4 c=tex2D(_MainTex,i.uv_MainTex);
      o.Albedo=lerp(c.rgb,c.rgb*_Color.rgb,c.a)*_Brilho; o.Gloss=.35+.5*c.a; o.Specular=.6; o.Alpha=1;
      half r=1-saturate(dot(normalize(i.viewDir),o.Normal)); o.Emission=r*r*r*half3(.16,.18,.21)*_Brilho;
    }
    ENDCG }
  FallBack "Diffuse" }
