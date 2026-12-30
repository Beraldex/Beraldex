Shader "Fuga/Chao" {
  Properties { _MainTex("Cor",2D)="white"{} _Color("Tom",Color)=(1,1,1,1) _Escala("Repete",Float)=.25 }
  SubShader { Tags{"RenderType"="Opaque"}
    CGPROGRAM
    #pragma surface surf Lambert fullforwardshadows
    #pragma target 3.0
    sampler2D _MainTex; fixed4 _Color; float _Escala;
    struct Input { float3 worldPos; };
    void surf(Input i, inout SurfaceOutput o){
      float2 p=i.worldPos.xz*_Escala; half3 a=tex2D(_MainTex,p).rgb, b=tex2D(_MainTex,p.yx*.37+.3).rgb;
      o.Albedo=lerp(a,b,.4)*_Color.rgb*(.82+.36*tex2D(_MainTex,p*.09).g); o.Alpha=1; }
    ENDCG }
  FallBack "Diffuse" }
