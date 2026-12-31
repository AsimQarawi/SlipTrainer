// The crowd: all the people are one mesh that moves here, so they cost the headset almost nothing.
// Colour alpha is how much a point bobs. UV: x is the person's own rhythm, y how lively they are,
// z how far an arm goes up in a cheer, w marks a camera flash.
Shader "SlipTrainer/Crowd"
{
    Properties
    {
        _Ambient ("Light everywhere", Color) = (0.11, 0.13, 0.2, 1)
        _Ring ("Light from the ring", Color) = (0.6, 0.55, 0.48, 1)
        _Centre ("Where the ring light is", Vector) = (0, 3, 1.5, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Ambient, _Ring;
            float4 _Centre;
            float _Cheer; // set by CrowdMood: 0 is calm, 1 is a knockdown

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 person : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                half3 color : COLOR;
                UNITY_FOG_COORDS(0)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float rhythm = v.person.x * 6.283, cheer = _Cheer * v.person.y;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float beat = sin(_Time.y * (1.3 + v.person.x) + rhythm);
                world.y += v.color.a * (beat * 0.008 + abs(sin(_Time.y * 7 + rhythm)) * 0.16 * cheer);
                world.xz += v.color.a * beat * 0.014;
                world.y += v.person.z * cheer * 0.55;

                float3 normal = UnityObjectToWorldNormal(v.normal);
                float3 toRing = _Centre.xyz - world;
                float away = length(toRing);
                float lit = saturate(dot(normal, toRing / away) * 0.75 + 0.25) * saturate(1.45 - away * 0.105);
                o.color = v.color.rgb * (_Ambient.rgb + _Ring.rgb * lit);
                float flash = pow(saturate(sin(_Time.y * (0.5 + v.person.x) + rhythm * 9)), 90) * (1.5 + 3 * _Cheer) + 0.35;
                o.color = lerp(o.color, v.color.rgb * flash, v.person.w);
                o.position = mul(UNITY_MATRIX_VP, float4(world, 1));
                UNITY_TRANSFER_FOG(o, o.position);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = fixed4(i.color, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
