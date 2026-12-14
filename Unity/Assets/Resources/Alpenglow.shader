Shader "RapidFreeze/Alpenglow" {
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Winter.cginc"
            struct v2f { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            v2f vert(float4 vertex:POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.ray = vertex.xyz;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 ray = normalize(i.ray);
                float y = max(ray.y,0);
                float r = length(ray-_SunDir);
                float glow = exp(-3*r);
                float3 day = lerp(float3(.88,.95,1),float3(.16,.53,.89),smoothstep(0,.64,y));
                float3 evening = lerp(float3(1,.56,.34),float3(.88,.34,.49),smoothstep(.075,.205,y));
                evening = lerp(evening,float3(.38,.22,.56),smoothstep(.135,.35,y));
                evening = lerp(evening,float3(.073,.067,.24),smoothstep(.34,.85,y));
                float3 color = lerp(day,evening,_Evening);
                float2 uv = ray.xz / max(.04,y) * float2(.39,1.32);
                uv.x += _RiverTime*.005;
                float cloud = .65*mist(uv) + .25*mist(uv*3.4) + .1*mist(uv*9);
                color += smoothstep(.48,.85,cloud)*smoothstep(.025,.22,y)*lerp(.28,.16,_Evening);
                color += lerp(float3(.26,.16,.07),float3(.58,.56,.12),_Evening)*glow;
                color += float3(.32,.36,.25)*exp(-12*r);
                color = lerp(color,float3(1,.99,.83),1-smoothstep(.032,.035,r));
                float2 stars = ray.xy * 265;
                color += _Evening*step(.996,hash21(floor(stars)))*smoothstep(.23,.48,y)
                    *(1-smoothstep(.04,.31,length(frac(stars)-.5)));
                float2 ridgeUV = ray.xz*5;
                float ridge = .026 + .073*mist(ridgeUV) + .027*mist(ridgeUV*4) + .008*mist(ridgeUV*17);
                color = lerp(fogColor()*.86, color, smoothstep(ridge-.002, ridge+.001,ray.y));
                return displayColor(color,1);
            }
            ENDCG
        }
    }
}
