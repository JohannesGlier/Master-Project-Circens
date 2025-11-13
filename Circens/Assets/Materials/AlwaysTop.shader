Shader "Unlit/AlwaysTop"
{
    Properties{
    [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 0

    _OutlineColor("Outline Color", Color) = (1, 1, 1, 1)
    _OutlineWidth("Outline Width", Range(0, 10)) = 2

    _EmissionMap("Emission Map", 2D) = "black" {}/////////////////
    [HDR] _EmissionColor("Emission Color", Color) = (0,0,0)/////////////
    _Emission("Emission", Range(0, 100)) = 50/////////////////////////

    _MainTex("Albedo", 2D) = "white" {}///////////////////
    }

        SubShader{
          Tags {
            "Queue" = "Transparent+110"
            "RenderType" = "Transparent"
            "DisableBatching" = "True"
          }

          Pass {
            Name "Fill"
            Cull Off
            ZTest[_ZTest]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            Stencil {
              Ref 1
              Comp NotEqual
            }

            CGPROGRAM
            #include "UnityCG.cginc"

            #pragma vertex vert
            #pragma fragment frag

            struct appdata {
              float4 vertex : POSITION;
              float2 uv : TEXCOORD0;
              float3 normal : NORMAL;
              float3 smoothNormal : TEXCOORD3;
              UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f {
              float4 position : SV_POSITION;
              float2 uv : TEXCOORD0;
              fixed4 color : COLOR;
              UNITY_VERTEX_OUTPUT_STEREO
            };

            uniform fixed4 _OutlineColor;
            uniform float _OutlineWidth;

            uniform fixed4 _MainTex;////////////////////////
            uniform fixed4 albedo;// = tex2D(_MainTex, input.uv);////////////////////

            uniform float4 _EmissionColor;////////////////////
            uniform float _Emission;/////////////////////
            uniform sampler2D _EmissionMap;//////////////////

            v2f vert(appdata input) {
              v2f output;

              UNITY_SETUP_INSTANCE_ID(input);
              UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

              float3 normal = any(input.smoothNormal) ? input.smoothNormal : input.normal;
              float3 viewPosition = UnityObjectToViewPos(input.vertex);
              float3 viewNormal = normalize(mul((float3x3)UNITY_MATRIX_IT_MV, normal));

              output.position = UnityViewToClipPos(viewPosition + viewNormal * -viewPosition.z * _OutlineWidth / 1000.0);
              output.color = _OutlineColor;




              half4 outputvar = half4(_OutlineColor.rgb /** lighting.rgb*/, _OutlineColor.a);/////////////////
              half4 emission = tex2Dlod(_EmissionMap, float4(input.uv, 0, 0)) * _EmissionColor;///////////////
              outputvar.rgb += emission.rgb;////////////////////////

              output.color += outputvar;////////

              return output;
            }

            fixed4 frag(v2f input) : SV_Target {
              return input.color;
            }






            ENDCG
          }
    }
}
