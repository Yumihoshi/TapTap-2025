// GridShader.shader
Shader "Custom/GridShader"
{
    Properties
    {
        _PrimaryColor ("Primary Color", Color) = (0, 0.3, 0.6, 1)
        _SecondaryColor ("Secondary Color", Color) = (0, 0.8, 1, 1)
        _AccentColor ("Accent Color", Color) = (0.2, 1, 1, 1)
        _PatternScale ("Pattern Scale", Float) = 4.0
        _LineWidth ("Line Width", Range(0.001, 0.1)) = 0.015
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.5
        _ScrollSpeed ("Scroll Speed", Vector) = (0.05, 0.05, 0, 0)
        _NoiseIntensity ("Noise Intensity", Range(0, 1)) = 0.3
        _CircuitSpeed ("Circuit Speed", Float) = 0.5
    }
    
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        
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
            
            float4 _PrimaryColor;
            float4 _SecondaryColor;
            float4 _AccentColor;
            float _PatternScale;
            float _LineWidth;
            float _GlowIntensity;
            float2 _ScrollSpeed;
            float _NoiseIntensity;
            float _CircuitSpeed;
            
            // 简单的噪声函数
            float noise(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            
            // 平滑噪声
            float smoothNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                
                float a = noise(i);
                float b = noise(i + float2(1.0, 0.0));
                float c = noise(i + float2(0.0, 1.0));
                float d = noise(i + float2(1.0, 1.0));
                
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            
            // 分形噪声
            float fractalNoise(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.5;
                float frequency = 1.0;
                
                for (int i = 0; i < 4; i++)
                {
                    value += amplitude * smoothNoise(p * frequency);
                    amplitude *= 0.5;
                    frequency *= 2.0;
                }
                
                return value;
            }
            
            // 创建线条图案
            float linePattern(float2 uv)
            {
                float2 grid = frac(uv * _PatternScale);
                float lines = 0.0;
                
                // 水平线条
                lines += smoothstep(_LineWidth, _LineWidth + 0.01, grid.y);
                lines += smoothstep(1.0 - _LineWidth, 1.0 - _LineWidth - 0.01, grid.y);
                
                // 垂直线条 - 更少更宽
                float verticalLineWidth = _LineWidth * 2.0;
                lines += smoothstep(verticalLineWidth, verticalLineWidth + 0.01, grid.x) * 0.5;
                lines += smoothstep(1.0 - verticalLineWidth, 1.0 - verticalLineWidth - 0.01, grid.x) * 0.5;
                
                return saturate(lines);
            }
            
            // 创建圆形图案
            float circlePattern(float2 uv)
            {
                float2 gridPos = floor(uv * _PatternScale * 0.5);
                float2 gridCenter = (gridPos + 0.5) / (_PatternScale * 0.5);
                float2 pixelPos = frac(uv * _PatternScale * 0.5);
                
                float dist = distance(pixelPos, float2(0.5, 0.5));
                float circle = smoothstep(0.2, 0.2 - _LineWidth, dist);
                circle -= smoothstep(0.15, 0.15 - _LineWidth, dist);
                
                // 只有某些位置有圆圈
                float pattern = frac(sin(dot(gridPos, float2(12.9898, 78.233))) * 43758.5453);
                return circle * step(0.7, pattern);
            }
            
            // 创建电路板走线图案
            float circuitPattern(float2 uv)
            {
                float2 tiledUV = uv * _PatternScale;
                float2 gridPos = floor(tiledUV);
                float2 localUV = frac(tiledUV);
                
                float circuit = 0.0;
                
                // 基于位置创建不同的走线模式
                float hash = frac(sin(dot(gridPos, float2(127.1, 311.7))) * 43758.5453);
                
                if (hash < 0.3)
                {
                    // L形走线
                    circuit = smoothstep(_LineWidth, _LineWidth + 0.01, localUV.x);
                    circuit += smoothstep(_LineWidth, _LineWidth + 0.01, localUV.y);
                }
                else if (hash < 0.6)
                {
                    // 对角线
                    circuit = smoothstep(_LineWidth, _LineWidth + 0.01, abs(localUV.x - localUV.y));
                }
                else
                {
                    // 交叉线
                    circuit = smoothstep(_LineWidth, _LineWidth + 0.01, localUV.x);
                    circuit += smoothstep(_LineWidth, _LineWidth + 0.01, localUV.y);
                }
                
                return saturate(circuit);
            }
            
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            
            fixed4 frag (v2f i) : SV_Target
            {
                // 添加时间偏移以实现滚动效果
                float2 uv = i.uv + _Time.y * _ScrollSpeed;
                
                // 生成各种图案
                float lines = linePattern(uv);
                float circles = circlePattern(uv);
                float circuits = circuitPattern(uv);
                
                // 添加噪声变化
                float noiseVal = fractalNoise(uv * 2.0 + _Time.y * _CircuitSpeed) * _NoiseIntensity;
                
                // 组合图案
                float pattern = lines * 0.6 + circles * 0.8 + circuits * 0.4 + noiseVal * 0.3;
                pattern = saturate(pattern);
                
                // 创建颜色变化
                float pulse = (sin(_Time.y * 0.5) + 1.0) * 0.3 + 0.7;
                
                // 基础颜色
                fixed4 col = _PrimaryColor;
                
                // 添加图案颜色
                col.rgb += pattern * _SecondaryColor.rgb * _GlowIntensity * pulse;
                
                // 高亮部分使用强调色
                float highlight = step(0.7, pattern);
                col.rgb = lerp(col.rgb, _AccentColor.rgb, highlight * 0.5);
                
                // 透明度基于图案强度
                col.a = pattern * _PrimaryColor.a;
                
                return col;
            }
            ENDCG
        }
    }
}