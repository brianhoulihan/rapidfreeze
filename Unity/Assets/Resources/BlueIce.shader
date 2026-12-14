Shader "RapidFreeze/BlueIce" {
    Properties { [HideInInspector] _IceMirror ("Reflection", 2D) = "black" {} }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Winter.cginc"
            sampler2D _IceMirror;
            struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float4 screen:TEXCOORD1; };
            v2f vert(float4 vertex:POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld,vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 p = i.world.xz;
                float3 ray = normalize(i.world - _WorldSpaceCameraPos.xyz);
                float2 uv = i.screen.xy/i.screen.w;
                uv.y = 1-uv.y;
                float m = mist(p*1.7);
                float wave = mist(p*float2(4,15));
                uv += (float2(m,wave)-.5) * float2(.011,.024);
                float3 reflection = tex2D(_IceMirror,saturate(uv)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    reflection = LinearToGammaSpace(reflection);
                #endif
                float3 ice = lerp(float3(.44,.72,.86),float3(.47,.39,.63),_Evening);
                float f = pow(saturate(1+ray.y),3);
                float3 result = lerp(ice,reflection,.20 + .46*f);
                float gleam = saturate(dot(normalize(ray.xz),normalize(_SunDir.xz)));
                result += lerp(float3(.29,.26,.21),float3(.67,.34,.19),_Evening)
                    *pow(gleam,40+120*wave)*smoothstep(-.84,-.08,ray.y);
                float2 lines = float2(p.x+.39*p.y, p.x-.62*p.y) * 3.7;
                lines += .07*mist(p*.7);
                float2 scratch = abs(frac(lines)-.5);
                float marks = 1-smoothstep(0,.028,min(scratch.x,scratch.y));
                result += .13*marks*smoothstep(.44,.85,m) + .125*(m-.4) + .074*(wave-.5);
                result += .04*hash21(floor(p*80));
                return displayColor(haze(result,i.world),1);
            }
            ENDCG
        }
    }
}
