Shader "Fuga/Objeto" {
  Properties { _MainTex("Cor",2D)="white"{} _Color("Tom",Color)=(1,1,1,1) }
  SubShader { Tags{"RenderType"="Opaque"}
    CGPROGRAM
    #pragma surface surf Lambert fullforwardshadows
    sampler2D _MainTex; fixed4 _Color; struct Input { float2 uv_MainTex; };
    void surf(Input i, inout SurfaceOutput o){ o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb; o.Alpha=1; }
    ENDCG }
  FallBack "Diffuse" }
