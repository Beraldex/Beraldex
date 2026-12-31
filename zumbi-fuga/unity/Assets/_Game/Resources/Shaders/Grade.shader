Shader "Fuga/Grade" {
  Properties { _MainTex("Cor e grade",2D)="white"{} _Color("Tom",Color)=(1,1,1,1) }
  SubShader { Tags{"Queue"="Transparent-20" "RenderType"="Transparent"} Cull Off
    Pass { Tags{"LightMode"="ForwardBase"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
      CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma multi_compile_instancing
      #include "UnityCG.cginc"
      sampler2D _MainTex; fixed4 _Color,_LightColor0; struct o{float4 p:SV_POSITION;float2 u:TEXCOORD0;fixed3 l:COLOR;};
      o v(appdata_base a){UNITY_SETUP_INSTANCE_ID(a);o r;r.p=UnityObjectToClipPos(a.vertex);r.u=a.texcoord.xy;float3 n=UnityObjectToWorldNormal(a.normal);
        r.l=_LightColor0.rgb*abs(dot(n,_WorldSpaceLightPos0.xyz))+ShadeSH9(float4(0,1,0,1));return r;}
      fixed4 f(o i):SV_Target{fixed4 c=tex2D(_MainTex,i.u)*_Color;c.rgb*=i.l;return c;}
      ENDCG }
    Pass { Tags{"LightMode"="ShadowCaster"} ZWrite On
      CGPROGRAM
      #pragma vertex v
      #pragma fragment f
      #pragma multi_compile_shadowcaster
      #pragma multi_compile_instancing
      #include "UnityCG.cginc"
      sampler2D _MainTex; struct o{V2F_SHADOW_CASTER;float2 u:TEXCOORD1;};
      o v(appdata_base v){UNITY_SETUP_INSTANCE_ID(v);o r;TRANSFER_SHADOW_CASTER_NORMALOFFSET(r) r.u=v.texcoord.xy;return r;}
      float4 f(o i):SV_Target{clip(tex2D(_MainTex,i.u).a-.5);SHADOW_CASTER_FRAGMENT(i)}
      ENDCG } } }
