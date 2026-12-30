Shader "Fuga/Marca" {
  Properties { _MainTex("Cor",2D)="white"{} _Color("Tom",Color)=(1,1,1,1) }
  SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1,-1
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #include "UnityCG.cginc"
      sampler2D _MainTex; fixed4 _Color; struct o{float4 p:SV_POSITION;float2 u:TEXCOORD0;};
      o v(appdata_img a){o r;r.p=UnityObjectToClipPos(a.vertex);r.u=a.texcoord;return r;}
      fixed4 f(o i):SV_Target{return tex2D(_MainTex,i.u)*_Color;}
      ENDCG } } }
