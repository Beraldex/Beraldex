Shader "Fuga/Chuva" {
  // Gotas ou flocos: cada quadrado guarda uma posição de 0 a 1 e cai em ciclo dentro da caixa.
  Properties { _MainTex("Cor",2D)="white"{} _Color("Tom",Color)=(1,1,1,1) _Vel("Quedas por segundo",Float)=1 _Larg("Largura",Float)=.05 _Comp("Comprimento",Float)=1 _Vento("Balanco",Float)=0
    _Centro("Centro",Vector)=(0,0,0,0) _Caixa("Caixa",Vector)=(40,16,60,0) }
  SubShader { Tags{"Queue"="Transparent+200" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
    Pass { CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #include "UnityCG.cginc"
      sampler2D _MainTex; fixed4 _Color; float _Vel,_Larg,_Comp,_Vento; float4 _Centro,_Caixa;
      struct o{float4 p:SV_POSITION;float2 u:TEXCOORD0;};
      o v(appdata_img a){ o r; float3 q=a.vertex.xyz;
        float y=frac(q.y-_Time.y*_Vel*(.8+.4*frac(q.x*17)));
        float3 w=_Centro.xyz+float3((q.x-.5)*_Caixa.x+sin(_Time.y*1.3+q.z*40)*_Vento,y*_Caixa.y,(q.z-.5)*_Caixa.z);
        float3 up=_Vento>0?UNITY_MATRIX_V[1].xyz:float3(.08,1,0);
        w+=UNITY_MATRIX_V[0].xyz*(a.texcoord.x-.5)*_Larg+up*(a.texcoord.y-.5)*_Comp;
        r.p=mul(UNITY_MATRIX_VP,float4(w,1)); r.u=a.texcoord; return r; }
      fixed4 f(o i):SV_Target{ return tex2D(_MainTex,i.u)*_Color; }
      ENDCG } } }
