Shader "Port09/Sign lettering" {
 Properties { _MainTex("Font",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
 V vert(appdata_full input){V o;o.p=UnityObjectToClipPos(input.vertex);o.uv=input.texcoord;o.c=input.color;return o;}
 fixed4 frag(V i):SV_Target {return fixed4(i.c.rgb,tex2D(_MainTex,i.uv).a*i.c.a);}
 ENDCG
 }
 }
}
