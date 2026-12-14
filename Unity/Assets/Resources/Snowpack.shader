Shader "RapidFreeze/Snowpack" {
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Winter.cginc"
            struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float3 col:COLOR; };
            v2f vert(float4 vertex:POSITION, float3 normal:NORMAL, float4 tint:COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.normal = UnityObjectToWorldNormal(normal);
                o.col = tint.rgb;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 n = normalize(i.normal);
                float3 view = normalize(_WorldSpaceCameraPos.xyz-i.world);
                float direct = saturate(dot(n,_SunDir));
                float3 fill = lerp(float3(.65,.76,.92),float3(.53,.44,.72),_Evening);
                float3 sun = lerp(float3(.56,.49,.36),float3(.96,.53,.26),_Evening);
                float3 light = fill*(.77 + .19*n.y + .13*saturate(dot(n,view))) + sun*direct;
                float3 col = i.col * light;
                // Bring back the warmth of the jacket on the shaded side.
                float red = smoothstep(.33,.64,i.col.r-i.col.g);
                col += red * i.col * float3(.33,.18,.08);
                float snow = smoothstep(.71,.9,i.col.b);
                float2 ground = i.world.xz + i.world.y*.54;
                col += snow*(mist(ground*1.4)*.064 + hash21(floor(ground*122))*.052 - .049);
                col += .14 * sun * pow(1-saturate(abs(dot(view,n))),4) * direct;
                // Cabin lamps stay amber after sunset.
                if (i.col.r > .99 && i.col.g > .72 && i.col.b < .45)
                    col = float3(1,.77,.38);
                return displayColor(haze(col,i.world),1);
            }
            ENDCG
        }
    }
}
