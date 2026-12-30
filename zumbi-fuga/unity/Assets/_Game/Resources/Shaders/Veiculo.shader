Shader "Fuga/Veiculo" {
  Properties { _MainTex("Cor (alfa = pintura)",2D)="white"{} _Color("Pintura",Color)=(1,1,1,1) _Brilho("Brilho",Float)=1 _SpecColor("Reflexo",Color)=(.5,.5,.5,1) }
  SubShader { Tags{"RenderType"="Opaque"}
    CGPROGRAM
    #pragma surface surf BlinnPhong fullforwardshadows
    #pragma target 3.0
    sampler2D _MainTex; fixed4 _Color; half _Brilho;
    struct Input { float2 uv_MainTex; float3 viewDir; };
    void surf(Input i, inout SurfaceOutput o){
      fixed4 c=tex2D(_MainTex,i.uv_MainTex);
      o.Albedo=lerp(c.rgb,c.rgb*_Color.rgb,c.a)*_Brilho; o.Gloss=.35+.5*c.a; o.Specular=.6; o.Alpha=1;
      half r=1-saturate(dot(normalize(i.viewDir),o.Normal)); o.Emission=r*r*r*half3(.16,.18,.21)*_Brilho;
    }
    ENDCG }
  FallBack "Diffuse" }
