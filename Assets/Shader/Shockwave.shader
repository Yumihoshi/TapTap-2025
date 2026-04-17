Shader "Custom/Shockwave"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Radius ("Radius", Range(0, 2)) = 0.5
        _Width ("Width", Range(0, 0.5)) = 0.1
        _Intensity ("Intensity", Float) = 1
        _Blur ("Blur", Range(0, 0.2)) = 0.05
        _Falloff ("Falloff", Range(0.1, 10)) = 2
        _NoiseScale ("Noise Scale", Range(1, 20)) = 8
        _NoiseStrength ("Noise Strength", Range(0, 0.2)) = 0.05
        _Distortion ("Distortion", Range(0, 0.1)) = 0.02
    }
    SubShader
    {
        Tags { 
            "RenderType"="Transparent" 
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Radius;
            float _Width;
            float _Intensity;
            float _Blur;
            float _Falloff;
            float _NoiseScale;
            float _NoiseStrength;
            float _Distortion;

            // 简单的噪声函数
            float noise(float2 uv)
            {
                return frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453);
            }

            // 平滑噪声
            float smoothNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                
                float a = noise(i);
                float b = noise(i + float2(1.0, 0.0));
                float c = noise(i + float2(0.0, 1.0));
                float d = noise(i + float2(1.0, 1.0));
                
                float2 u = f * f * (3.0 - 2.0 * f);
                
                return lerp(a, b, u.x) + 
                       (c - a) * u.y * (1.0 - u.x) + 
                       (d - b) * u.x * u.y;
            }

            // 分形噪声
            float fractalNoise(float2 uv)
            {
                float value = 0.0;
                float amplitude = 0.5;
                float frequency = 1.0;
                
                for (int i = 0; i < 3; i++)
                {
                    value += amplitude * smoothNoise(uv * frequency);
                    amplitude *= 0.5;
                    frequency *= 2.0;
                }
                
                return value;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            // 改进的冲击波函数 - 使用圆形映射和边缘优化
            float improvedWave(float2 uv, float radius, float width, float blur, float falloff)
            {
                // 将UV坐标转换到圆形空间
                float2 centeredUV = uv - float2(0.5, 0.5);
                
                // 应用圆形映射来修复多边形问题
                float aspectRatio = 1.0; // 如果是非正方形纹理可能需要调整
                centeredUV.x *= aspectRatio;
                
                // 计算极坐标
                float dist = length(centeredUV);
                float angle = atan2(centeredUV.y, centeredUV.x);
                
                // 添加一些噪声来破坏多边形对称性
                float noiseValue = fractalNoise(float2(angle * 8.0, dist * _NoiseScale + _Time.y)) * _NoiseStrength;
                dist += noiseValue;
                
                // 计算冲击波核心
                float ringCenter = radius + width * 0.5;
                float ringDist = abs(dist - ringCenter) / (width * 0.5);
                
                // 应用衰减曲线
                ringDist = pow(ringDist, falloff);
                
                // 双重模糊处理 - 让边缘更自然
                float wave1 = 1.0 - smoothstep(0.0, 1.0 + blur, ringDist);
                float wave2 = 1.0 - smoothstep(0.0, 1.0 + blur * 0.5, ringDist * 1.2);
                
                return wave1 * wave2;
            }

            // 添加光晕效果
            float glowEffect(float2 uv, float radius, float width)
            {
                float2 centeredUV = uv - float2(0.5, 0.5);
                float dist = length(centeredUV);
                
                // 在冲击波外侧添加柔和的光晕
                float glow = smoothstep(radius + width, radius + width * 0.5, dist);
                glow *= smoothstep(radius - width * 0.3, radius, dist);
                
                return glow * 0.3; // 降低光晕强度
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 基础冲击波
                float wave = improvedWave(i.uv, _Radius, _Width, _Blur, _Falloff);
                
                // 添加光晕效果
                float glow = glowEffect(i.uv, _Radius, _Width);
                
                // 组合效果
                float finalWave = saturate(wave + glow);
                
                // 应用颜色和强度
                fixed4 col = _Color;
                
                // 根据距离调整alpha - 让冲击波有深度感
                float2 centeredUV = i.uv - float2(0.5, 0.5);
                float dist = length(centeredUV);
                float depth = 1.0 - smoothstep(_Radius - _Width, _Radius + _Width, dist);
                
                col.a *= finalWave * _Intensity * (0.8 + 0.2 * depth);
                
                return col;
            }
            ENDCG
        }
    }
    
    // 简化版本用于低端设备
    SubShader
    {
        Tags { 
            "RenderType"="Transparent" 
            "Queue"="Transparent"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOCOORD0;
                float4 vertex : SV_POSITION;
            };

            fixed4 _Color;
            float _Radius;
            float _Width;
            float _Intensity;
            float _Blur;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 center = float2(0.5, 0.5);
                float2 uvOffset = i.uv - center;
                
                // 应用圆形校正
                uvOffset.x *= 1.0; // 可以根据精灵的宽高比调整
                
                float dist = length(uvOffset);
                
                // 简化的冲击波计算，但使用双重模糊
                float innerEdge = _Radius - _Width * 0.5;
                float outerEdge = _Radius + _Width * 0.5;
                
                float wave = smoothstep(innerEdge - _Blur, innerEdge + _Blur, dist) * 
                           (1.0 - smoothstep(outerEdge - _Blur, outerEdge + _Blur, dist));
                
                fixed4 col = _Color;
                col.a *= wave * _Intensity;
                return col;
            }
            ENDCG
        }
    }
    
    FallBack "Sprites/Default"
}