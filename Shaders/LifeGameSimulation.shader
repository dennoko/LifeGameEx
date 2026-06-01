// ライフゲーム CustomRenderTexture 更新シェーダー
// Unity の CustomRenderTexture に設定して使用する。
//
// チャンネル仕様（出力テクスチャ）:
//   R: セルの生死   1.0=生存 / 0.0=死滅  ← custom.hlsl カットアウト判定用
//   G: 残像値       1.0=最大 / 0.0=消滅  ← custom.hlsl 表示強度用
//
// 初期化: _ResetTrigger=1.0 にして crt.Update() を呼ぶと初期状態を出力し、
//         その後 _ResetTrigger=0.0 に戻すと通常シミュレーションを再開する。

Shader "Hidden/LifeGameEx/LifeGameSimulation"
{
    Properties
    {
        _InitTex            ("Initial Pattern Texture", 2D) = "black" {}
        [IntRange] _InitMode    ("Init Mode (0=Random 1=Texture)", Range(0, 1)) = 0
        _NoiseSeed          ("Noise Seed", Float) = 0.0
        _NoiseProbability   ("Noise Probability", Range(0.0, 1.0)) = 0.3
        [Toggle] _EnableTrail   ("Enable Trail", Float) = 1.0
        _DecaySpeed         ("Decay Speed", Range(0.001, 1.0)) = 0.05
        [Toggle] _EnableNoiseInject ("Enable Noise Injection", Float) = 0.0
        _NoiseInjectRate    ("Noise Injection Rate", Range(0.0, 0.05)) = 0.001
        _ResetTrigger       ("Reset Trigger (internal use)", Float) = 0.0
    }

    SubShader
    {
        Lighting Off
        Blend One Zero

        Pass
        {
            Name "LifeGameUpdate"

            CGPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCustomRenderTexture.cginc"

            sampler2D _SelfTexture2D;
            float4    _SelfTexture2D_TexelSize; // xy = 1/width, 1/height

            sampler2D _InitTex;
            float     _InitMode;
            float     _NoiseSeed;
            float     _NoiseProbability;
            float     _EnableTrail;
            float     _DecaySpeed;
            float     _EnableNoiseInject;
            float     _NoiseInjectRate;
            float     _ResetTrigger;

            // UV ベースのハッシュ関数（決定的疑似乱数）
            float hash(float2 p, float seed)
            {
                p.x += seed * 0.137;
                p.y += seed * 0.073;
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // フレームごとに変化するハッシュ（ノイズ注入用）
            float hashTime(float2 p, float seed)
            {
                float3 q = frac(float3(p.xyx) * float3(443.897, 441.423, 437.195));
                q += dot(q, q.yzx + 19.19) + seed;
                return frac((q.x + q.y) * q.z);
            }

            float4 frag(v2f_customrendertexture i) : COLOR
            {
                float2 uv = i.globalTexcoord.xy;
                float2 ts = _SelfTexture2D_TexelSize.xy; // (1/w, 1/h)

                // ============================================================
                // リセットモード: _ResetTrigger > 0.5 のとき初期状態を出力
                // ============================================================
                if (_ResetTrigger > 0.5)
                {
                    float state = 0.0;
                    if (_InitMode < 0.5)
                    {
                        // ランダム初期化: NoiseProbability の確率で生存
                        state = step(1.0 - _NoiseProbability, hash(uv, _NoiseSeed));
                    }
                    else
                    {
                        // テクスチャ初期化: R チャンネル 0.5 以上を生存とする
                        state = step(0.5, tex2D(_InitTex, uv).r);
                    }
                    return float4(state, state, 0.0, 1.0);
                }

                // ============================================================
                // ライフゲーム更新 (B3/S23 ルール)
                // ============================================================
                float4 cur   = tex2D(_SelfTexture2D, uv);
                float  alive = step(0.5, cur.r); // 現在の生死 (binary)
                float  trail = cur.g;             // 現在の残像値 (0-1)

                // 8近傍の生存セルを数える（トーラス状折り返し）
                float n = 0.0;
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2(-ts.x, -ts.y))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2( 0.0,  -ts.y))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2( ts.x, -ts.y))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2(-ts.x,  0.0))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2( ts.x,  0.0))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2(-ts.x,  ts.y))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2( 0.0,   ts.y))).r);
                n += step(0.5, tex2D(_SelfTexture2D, frac(uv + float2( ts.x,  ts.y))).r);

                // B3: 死滅セルで近傍=3 → 誕生
                // S23: 生存セルで近傍=2 or 3 → 生存
                float newAlive;
                if (alive > 0.5)
                    newAlive = (abs(n - 2.0) < 0.5 || abs(n - 3.0) < 0.5) ? 1.0 : 0.0;
                else
                    newAlive = (abs(n - 3.0) < 0.5) ? 1.0 : 0.0;

                // ノイズ注入（全滅防止）: 極小確率でランダムにセルを誕生させる
                if (_EnableNoiseInject > 0.5)
                {
                    float noise = hashTime(uv, _NoiseSeed + _Time.y * 137.3);
                    if (noise < _NoiseInjectRate)
                        newAlive = 1.0;
                }

                // 残像計算
                // Trail ON: 生存→1.0, 死滅→前フレームから DecaySpeed ずつ減衰
                // Trail OFF: バイナリ (newAlive と同値)
                float newTrail;
                if (_EnableTrail > 0.5)
                    newTrail = newAlive > 0.5 ? 1.0 : max(0.0, trail - _DecaySpeed);
                else
                    newTrail = newAlive;

                return float4(newAlive, newTrail, 0.0, 1.0);
            }
            ENDCG
        }
    }
}
