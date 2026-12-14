Shader "RapidFreeze/Flurries" {
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Winter.cginc"
            struct v2f { float4 pos:SV_POSITION; float4 tint:COLOR; };
            v2f vert(float4 vertex:POSITION, float4 tint:COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.tint = tint;
                return o;
            }
            float4 frag(v2f i):SV_Target { return displayColor(i.tint.rgb, i.tint.a); }
            ENDCG
        }
    }
}
