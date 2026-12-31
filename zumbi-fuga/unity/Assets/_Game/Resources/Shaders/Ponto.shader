Shader "Fuga/Ponto" {
  Properties { _MainTex("Cor",2D)="white"{} _Color("Tom",Color)=(1,1,1,1) }
  SubShader { Tags{"Queue"="Overlay" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #include "UnityCG.cginc"
      sampler2D _MainTex; struct o{float4 p:SV_POSITION;float2 u:TEXCOORD0;fixed4 c:COLOR;};
      o v(appdata_full a){o r;r.p=UnityObjectToClipPos(a.vertex);r.u=a.texcoord;r.c=a.color;return r;}
      fixed4 f(o i):SV_Target{return tex2D(_MainTex,i.u)*i.c;}
      ENDCG } } }
