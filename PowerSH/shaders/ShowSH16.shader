Shader "Unlit/ShowSH 16"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [Enum(SH9,0,SH16,1,SH9_Irradiance,2)]_Mode("_Mode",int) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SHCore.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal:NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 normal:TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            int _Mode;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);

                if (_Mode == 0)
                    return half4(GetSH9(n), 1.0);
                if (_Mode == 2)
                    return half4(GetSH9Irradiance(n), 1.0);
                return half4(GetSH16(n), 1.0);
            }
            ENDCG
        }
    }
}
