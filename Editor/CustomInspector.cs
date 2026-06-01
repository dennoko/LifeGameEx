#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace lilToon
{
    // 名前の整合性チェックリスト (07_checklist.md 参照):
    //   この class 名          → LifeGameExInspector
    //   shaderName 定数        → "LifeGameEx"
    //   lilCustomShaderDatas   → ShaderName "LifeGameEx", EditorName "lilToon.LifeGameExInspector"
    //   asmdef ファイル名/name → LifeGameEx

    public class LifeGameExInspector : lilToonInspector
    {
        // --- LifeGame 描画設定プロパティ (lilToon マテリアル側) ---
        MaterialProperty _LG_Enable;
        MaterialProperty _LG_SimTex;
        MaterialProperty _LG_MaskSource;
        MaterialProperty _LG_Mask;
        MaterialProperty _LG_BlendMode;
        MaterialProperty _LG_CellColor;
        MaterialProperty _LG_EnableEmission;
        MaterialProperty _LG_EmissionColor;
        MaterialProperty _LG_EnableCutout;
        MaterialProperty _LG_CutoutInvert;

        private static bool isShowLifeGameProps;
        private const string shaderName = "LifeGameEx";

        protected override void LoadCustomProperties(MaterialProperty[] props, Material material)
        {
            isCustomShader = true;
            ReplaceToCustomShaders();
            isShowRenderMode = !material.shader.name.Contains("Optional");

            _LG_Enable         = FindProperty("_LG_Enable",         props);
            _LG_SimTex         = FindProperty("_LG_SimTex",         props);
            _LG_MaskSource     = FindProperty("_LG_MaskSource",     props);
            _LG_Mask           = FindProperty("_LG_Mask",           props);
            _LG_BlendMode      = FindProperty("_LG_BlendMode",      props);
            _LG_CellColor      = FindProperty("_LG_CellColor",      props);
            _LG_EnableEmission = FindProperty("_LG_EnableEmission", props);
            _LG_EmissionColor  = FindProperty("_LG_EmissionColor",  props);
            _LG_EnableCutout   = FindProperty("_LG_EnableCutout",   props);
            _LG_CutoutInvert   = FindProperty("_LG_CutoutInvert",   props);
        }

        protected override void DrawCustomProperties(Material material)
        {
            isShowLifeGameProps = Foldout("LifeGame Extension", "LifeGame Extension", isShowLifeGameProps);
            if (!isShowLifeGameProps) return;

            EditorGUILayout.BeginVertical(boxOuter);
            EditorGUILayout.LabelField("LifeGame Extension", customToggleFont);
            EditorGUILayout.BeginVertical(boxInnerHalf);

            m_MaterialEditor.ShaderProperty(_LG_Enable, "Enable LifeGame");

            if (_LG_Enable.floatValue < 0.5f)
            {
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.Space(4f);

            // ============================================================
            // Simulation Settings (CRT マテリアルのプロパティを編集)
            // ============================================================
            EditorGUILayout.LabelField("Simulation Settings", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(boxInner);

            m_MaterialEditor.TexturePropertySingleLine(
                new GUIContent("Simulation Texture (CRT)"), _LG_SimTex);

            var crt = _LG_SimTex.textureValue as CustomRenderTexture;
            if (crt != null && crt.material != null)
            {
                EditorGUI.indentLevel++;
                DrawCRTProperties(crt);
                EditorGUI.indentLevel--;
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "LifeGameSimulation マテリアルをアタッチした CustomRenderTexture を割り当ててください。",
                    MessageType.Info);
            }

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(4f);

            // ============================================================
            // Mask Settings
            // ============================================================
            EditorGUILayout.LabelField("Mask Settings", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(boxInner);

            m_MaterialEditor.ShaderProperty(_LG_MaskSource, "Mask Source");
            if (_LG_MaskSource.floatValue < 0.5f)
            {
                m_MaterialEditor.TexturePropertySingleLine(
                    new GUIContent("Mask Texture"), _LG_Mask);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "頂点カラーマスクは現在未実装です。Texture を選択してください。",
                    MessageType.Warning);
            }

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(4f);

            // ============================================================
            // Rendering Settings
            // ============================================================
            EditorGUILayout.LabelField("Rendering Settings", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(boxInner);

            // Main Color Blend
            EditorGUILayout.LabelField("Main Color Blend", EditorStyles.miniBoldLabel);
            EditorGUI.indentLevel++;
            m_MaterialEditor.ShaderProperty(_LG_BlendMode, "Blend Mode");
            m_MaterialEditor.ShaderProperty(_LG_CellColor, "Cell Color");
            EditorGUI.indentLevel--;

            EditorGUILayout.Space(4f);

            // Emission Option
            m_MaterialEditor.ShaderProperty(_LG_EnableEmission, "Enable Emission");
            if (_LG_EnableEmission.floatValue > 0.5f)
            {
                EditorGUI.indentLevel++;
                m_MaterialEditor.ShaderProperty(_LG_EmissionColor, "Emission Color (HDR)");
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(4f);

            // Cutout Option
            m_MaterialEditor.ShaderProperty(_LG_EnableCutout, "Enable Cutout");
            if (_LG_EnableCutout.floatValue > 0.5f)
            {
                EditorGUI.indentLevel++;
                m_MaterialEditor.ShaderProperty(_LG_CutoutInvert, "Invert Cutout");
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndVertical();
        }

        // CRT マテリアルのシミュレーションパラメータを表示・編集する
        private void DrawCRTProperties(CustomRenderTexture crt)
        {
            Material crtMat = crt.material;

            // --- Reset ボタン ---
            if (GUILayout.Button("Reset Simulation"))
            {
                Undo.RecordObject(crtMat, "Reset LifeGame Simulation");
                crtMat.SetFloat("_ResetTrigger", 1.0f);
                EditorUtility.SetDirty(crtMat);
                crt.Update(); // GPU に初期化パスを1回実行させる
                crtMat.SetFloat("_ResetTrigger", 0.0f);
                EditorUtility.SetDirty(crtMat);
                EditorUtility.SetDirty(crt);
            }

            // --- Update FPS ---
            {
                float period = crt.updatePeriod;
                int fps = (period > 0.0001f) ? Mathf.RoundToInt(1.0f / period) : 30;
                fps = Mathf.Clamp(fps, 1, 120);
                EditorGUI.BeginChangeCheck();
                int newFps = EditorGUILayout.IntSlider("Update FPS", fps, 1, 120);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(crt, "Change CRT Update FPS");
                    crt.updatePeriod = 1.0f / newFps;
                    EditorUtility.SetDirty(crt);
                }
            }

            // --- 残像 (Trail) ---
            {
                bool trailOn    = crtMat.GetFloat("_EnableTrail") > 0.5f;
                float decaySpd  = crtMat.GetFloat("_DecaySpeed");
                EditorGUI.BeginChangeCheck();
                bool newTrail   = EditorGUILayout.Toggle("Enable Trail (残像)", trailOn);
                float newDecay  = decaySpd;
                if (newTrail)
                {
                    EditorGUI.indentLevel++;
                    newDecay = EditorGUILayout.Slider("Decay Speed", decaySpd, 0.001f, 1.0f);
                    EditorGUI.indentLevel--;
                }
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(crtMat, "Change Trail Settings");
                    crtMat.SetFloat("_EnableTrail", newTrail ? 1.0f : 0.0f);
                    crtMat.SetFloat("_DecaySpeed", newDecay);
                    EditorUtility.SetDirty(crtMat);
                }
            }

            // --- 初期化モード ---
            {
                int   initMode   = crtMat.GetInt("_InitMode");
                float noiseProb  = crtMat.GetFloat("_NoiseProbability");
                Texture initTex  = crtMat.GetTexture("_InitTex");
                EditorGUI.BeginChangeCheck();
                int newInitMode  = EditorGUILayout.IntPopup("Init Mode", initMode,
                    new[] { "Random Noise", "Texture" }, new[] { 0, 1 });
                float newNoiseProb = noiseProb;
                Texture newInitTex = initTex;
                if (newInitMode == 0)
                {
                    EditorGUI.indentLevel++;
                    newNoiseProb = EditorGUILayout.Slider("Noise Probability", noiseProb, 0.01f, 1.0f);
                    EditorGUI.indentLevel--;
                }
                else
                {
                    EditorGUI.indentLevel++;
                    newInitTex = (Texture)EditorGUILayout.ObjectField(
                        "Init Texture", initTex, typeof(Texture2D), false);
                    EditorGUI.indentLevel--;
                }
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(crtMat, "Change Init Settings");
                    crtMat.SetInt("_InitMode", newInitMode);
                    crtMat.SetFloat("_NoiseProbability", newNoiseProb);
                    crtMat.SetTexture("_InitTex", newInitTex);
                    EditorUtility.SetDirty(crtMat);
                }
            }

            // --- ノイズ注入（自己崩壊防止）---
            {
                bool  injectOn  = crtMat.GetFloat("_EnableNoiseInject") > 0.5f;
                float injectRate = crtMat.GetFloat("_NoiseInjectRate");
                EditorGUI.BeginChangeCheck();
                bool newInject  = EditorGUILayout.Toggle("Constant Noise Injection (自己崩壊防止)", injectOn);
                float newRate   = injectRate;
                if (newInject)
                {
                    EditorGUI.indentLevel++;
                    newRate = EditorGUILayout.Slider("Noise Rate", injectRate, 0.0001f, 0.05f);
                    EditorGUI.indentLevel--;
                }
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(crtMat, "Change Noise Injection Settings");
                    crtMat.SetFloat("_EnableNoiseInject", newInject ? 1.0f : 0.0f);
                    crtMat.SetFloat("_NoiseInjectRate", newRate);
                    EditorUtility.SetDirty(crtMat);
                }
            }
        }

        protected override void ReplaceToCustomShaders()
        {
            lts         = Shader.Find(shaderName + "/lilToon");
            ltsc        = Shader.Find("Hidden/" + shaderName + "/Cutout");
            ltst        = Shader.Find("Hidden/" + shaderName + "/Transparent");
            ltsot       = Shader.Find("Hidden/" + shaderName + "/OnePassTransparent");
            ltstt       = Shader.Find("Hidden/" + shaderName + "/TwoPassTransparent");

            ltso        = Shader.Find("Hidden/" + shaderName + "/OpaqueOutline");
            ltsco       = Shader.Find("Hidden/" + shaderName + "/CutoutOutline");
            ltsto       = Shader.Find("Hidden/" + shaderName + "/TransparentOutline");
            ltsoto      = Shader.Find("Hidden/" + shaderName + "/OnePassTransparentOutline");
            ltstto      = Shader.Find("Hidden/" + shaderName + "/TwoPassTransparentOutline");

            ltsoo       = Shader.Find(shaderName + "/[Optional] OutlineOnly/Opaque");
            ltscoo      = Shader.Find(shaderName + "/[Optional] OutlineOnly/Cutout");
            ltstoo      = Shader.Find(shaderName + "/[Optional] OutlineOnly/Transparent");

            ltstess     = Shader.Find("Hidden/" + shaderName + "/Tessellation/Opaque");
            ltstessc    = Shader.Find("Hidden/" + shaderName + "/Tessellation/Cutout");
            ltstesst    = Shader.Find("Hidden/" + shaderName + "/Tessellation/Transparent");
            ltstessot   = Shader.Find("Hidden/" + shaderName + "/Tessellation/OnePassTransparent");
            ltstesstt   = Shader.Find("Hidden/" + shaderName + "/Tessellation/TwoPassTransparent");

            ltstesso    = Shader.Find("Hidden/" + shaderName + "/Tessellation/OpaqueOutline");
            ltstessco   = Shader.Find("Hidden/" + shaderName + "/Tessellation/CutoutOutline");
            ltstessto   = Shader.Find("Hidden/" + shaderName + "/Tessellation/TransparentOutline");
            ltstessoto  = Shader.Find("Hidden/" + shaderName + "/Tessellation/OnePassTransparentOutline");
            ltstesstto  = Shader.Find("Hidden/" + shaderName + "/Tessellation/TwoPassTransparentOutline");

            ltsl        = Shader.Find(shaderName + "/lilToonLite");
            ltslc       = Shader.Find("Hidden/" + shaderName + "/Lite/Cutout");
            ltslt       = Shader.Find("Hidden/" + shaderName + "/Lite/Transparent");
            ltslot      = Shader.Find("Hidden/" + shaderName + "/Lite/OnePassTransparent");
            ltsltt      = Shader.Find("Hidden/" + shaderName + "/Lite/TwoPassTransparent");

            ltslo       = Shader.Find("Hidden/" + shaderName + "/Lite/OpaqueOutline");
            ltslco      = Shader.Find("Hidden/" + shaderName + "/Lite/CutoutOutline");
            ltslto      = Shader.Find("Hidden/" + shaderName + "/Lite/TransparentOutline");
            ltsloto     = Shader.Find("Hidden/" + shaderName + "/Lite/OnePassTransparentOutline");
            ltsltto     = Shader.Find("Hidden/" + shaderName + "/Lite/TwoPassTransparentOutline");

            ltsref      = Shader.Find("Hidden/" + shaderName + "/Refraction");
            ltsrefb     = Shader.Find("Hidden/" + shaderName + "/RefractionBlur");
            ltsfur      = Shader.Find("Hidden/" + shaderName + "/Fur");
            ltsfurc     = Shader.Find("Hidden/" + shaderName + "/FurCutout");
            ltsfurtwo   = Shader.Find("Hidden/" + shaderName + "/FurTwoPass");
            ltsfuro     = Shader.Find(shaderName + "/[Optional] FurOnly/Transparent");
            ltsfuroc    = Shader.Find(shaderName + "/[Optional] FurOnly/Cutout");
            ltsfurotwo  = Shader.Find(shaderName + "/[Optional] FurOnly/TwoPass");
            ltsgem      = Shader.Find("Hidden/" + shaderName + "/Gem");
            ltsfs       = Shader.Find(shaderName + "/[Optional] FakeShadow");

            ltsover     = Shader.Find(shaderName + "/[Optional] Overlay");
            ltsoover    = Shader.Find(shaderName + "/[Optional] OverlayOnePass");
            ltslover    = Shader.Find(shaderName + "/[Optional] LiteOverlay");
            ltsloover   = Shader.Find(shaderName + "/[Optional] LiteOverlayOnePass");

            ltsm        = Shader.Find(shaderName + "/lilToonMulti");
            ltsmo       = Shader.Find("Hidden/" + shaderName + "/MultiOutline");
            ltsmref     = Shader.Find("Hidden/" + shaderName + "/MultiRefraction");
            ltsmfur     = Shader.Find("Hidden/" + shaderName + "/MultiFur");
            ltsmgem     = Shader.Find("Hidden/" + shaderName + "/MultiGem");
        }
    }
}
#endif
