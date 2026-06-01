//----------------------------------------------------------------------------------------------------------------------
// Macro

// Custom variables (scalar / vector)
// テクスチャ以外の全パラメータをここに定義する（行末の \ を忘れずに、最終行のみ \ なし）
#define LIL_CUSTOM_PROPERTIES \
    float  _LG_Enable;          \
    float  _LG_MaskSource;      \
    float4 _LG_CellColor;       \
    float  _LG_BlendMode;       \
    float  _LG_EnableEmission;  \
    float4 _LG_EmissionColor;   \
    float  _LG_EnableCutout;    \
    float  _LG_CutoutInvert;

// Custom textures (TEXTURE2D 宣言のみ。サンプラーは shared sampler を使用)
#define LIL_CUSTOM_TEXTURES \
    TEXTURE2D(_LG_SimTex);  \
    TEXTURE2D(_LG_Mask);

// Add vertex shader input (必要なセマンティクスを有効化)
//#define LIL_REQUIRE_APP_POSITION
//#define LIL_REQUIRE_APP_TEXCOORD0
//#define LIL_REQUIRE_APP_COLOR
//#define LIL_REQUIRE_APP_NORMAL
//#define LIL_REQUIRE_APP_TANGENT

// Add vertex shader output
//#define LIL_V2F_FORCE_TEXCOORD0
//#define LIL_V2F_FORCE_POSITION_WS
//#define LIL_CUSTOM_V2F_MEMBER(id0,id1,id2,id3,id4,id5,id6,id7)

// ジオメトリシェーダーは使用しないため LIL_CUSTOM_VERT_COPY は不要
//#define LIL_CUSTOM_VERT_COPY

//----------------------------------------------------------------------------------------------------------------------
// Pixel Shader Hooks
//
// CRT テクスチャのチャンネル仕様:
//   R: セルの生死 (1.0=生存, 0.0=死滅)  ← カットアウト判定に使用
//   G: 残像値   (1.0=最大, 0.0=消滅)  ← 表示強度(メイン・エミッション)に使用
//
// マスクテクスチャ: R チャンネルが有効範囲 (1.0=表示, 0.0=非表示)
// デフォルトは "white" なのでマスク未設定時は全面有効

// --- メインカラー合成 (BEFORE_SHADOW: MAIN/MAIN2ND/MAIN3RD 後、トゥーンシャドウ前) ---
#define BEFORE_SHADOW \
    if (_LG_Enable > 0.5) { \
        float4 _lgState = LIL_SAMPLE_2D(_LG_SimTex, sampler_linear_clamp, fd.uv0); \
        float _lgI = _lgState.g * LIL_SAMPLE_2D(_LG_Mask, sampler_linear_clamp, fd.uv0).r; \
        float3 _lgSrc = _LG_CellColor.rgb; \
        float  _lgA   = _lgI * _LG_CellColor.a; \
        if      (_LG_BlendMode < 0.5) fd.col.rgb = lerp(fd.col.rgb, _lgSrc, _lgA); \
        else if (_LG_BlendMode < 1.5) fd.col.rgb = lerp(fd.col.rgb, fd.col.rgb * _lgSrc, _lgA); \
        else                          fd.col.rgb = saturate(fd.col.rgb + _lgSrc * _lgA); \
    }

// --- エミッション追加 (BEFORE_EMISSION_1ST: lilToon 標準エミッションに加算) ---
#define BEFORE_EMISSION_1ST \
    if (_LG_Enable > 0.5 && _LG_EnableEmission > 0.5) { \
        float4 _lgStateE = LIL_SAMPLE_2D(_LG_SimTex, sampler_linear_clamp, fd.uv0); \
        float _lgIE = _lgStateE.g * LIL_SAMPLE_2D(_LG_Mask, sampler_linear_clamp, fd.uv0).r; \
        fd.emissionColor.rgb += _LG_EmissionColor.rgb * _lgIE * _LG_EmissionColor.a; \
    }

// --- カットアウト (BEFORE_OUTPUT: 死滅セル位置のピクセルを破棄) ---
// マスク外 (mask=0) は常に表示。マスク内 (mask=1) はセル状態で破棄判定
// _LG_CutoutInvert=0: 死滅→破棄(セルが見える)  _LG_CutoutInvert=1: 生存→破棄(穴が空く)
#define BEFORE_OUTPUT \
    if (_LG_Enable > 0.5 && _LG_EnableCutout > 0.5) { \
        float4 _lgStateC = LIL_SAMPLE_2D(_LG_SimTex, sampler_linear_clamp, fd.uv0); \
        float _lgCellC = step(0.5, _lgStateC.r); \
        float _lgMaskC = LIL_SAMPLE_2D(_LG_Mask, sampler_linear_clamp, fd.uv0).r; \
        float _lgCutC  = _LG_CutoutInvert > 0.5 ? (1.0 - _lgCellC) : _lgCellC; \
        clip(_lgCutC * _lgMaskC + (1.0 - _lgMaskC) - 0.5); \
    }

//----------------------------------------------------------------------------------------------------------------------
// Variable reference (for editor reference only — not compiled)
//----------------------------------------------------------------------------------------------------------------------
// Vertex shader inputs (appdata)
// float4 input.positionOS / float2 input.uv0 / float4 input.color / float3 input.normalOS / float4 input.tangentOS
//
// lilFragData fd members used above:
//   float2  fd.uv0          - raw TEXCOORD0 (no tiling/offset transform)
//   float4  fd.col          - current color (rgb=color, a=alpha)
//   float3  fd.emissionColor - emission color (float4 in practice, use .rgb)
