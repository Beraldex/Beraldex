Shader "Fuga/Cores" {
  // Malhas simples pintadas nos vértices; o alfa diz quanto a cor do material tinge.
  Properties { _Color("Tinta",Color)=(1,1,1,1) }
  SubShader { Tags{"RenderType"="Opaque"}
    CGPROGRAM
    #pragma surface surf Lambert fullforwardshadows vertex:vert
    fixed4 _Color; struct Input { fixed4 cor; };
    void vert(inout appdata_full v, out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.cor=v.color; }
    void surf(Input i, inout SurfaceOutput o){ o.Albedo=lerp(i.cor.rgb,i.cor.rgb*_Color.rgb,i.cor.a); o.Alpha=1; }
    ENDCG }
  FallBack "Diffuse" }
