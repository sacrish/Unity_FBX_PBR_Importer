using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine.Rendering;

public class FbxPbrImporterWindow : EditorWindow
{
    private enum ModelMeshType
    {
        Static,
        Skeletal
    }

    [System.Serializable]
    private class FilenameRulesPreset
    {
        public string prefixStaticModel;
        public string prefixSkeletalModel;
        public string prefixTex;
        public string prefixMat;
        public bool autoAddMissingPrefixes = true;
        public string suffixBaseColor;
        public string suffixMetal;
        public string suffixRough;
        public string suffixNormal;
        public string suffixNormalGL;
        public string suffixNormalDX;
        public string suffixAO;
        public string suffixEmissive;
    }

    [System.Serializable]
    private class ShaderConfigPreset
    {
        public string shaderName;
        public string propBaseColor;
        public string propMetallic;
        public string propRoughness;
        public string propNormal;
        public string propAO;
        public string propEmissive;
        public string switchBaseColor;
        public string switchMetallic;
        public string switchRoughness;
        public string switchNormal;
        public string switchAO;
        public string switchEmissive;
        public List<CustomShaderTextureProperty> customProperties;
    }

    // --- Variable definitions ---
    private FbxImporterSettings currentSettings;
    private ShaderImporterConfig activeShaderConfig;
    private Shader selectedShaderObj; // Shader picker used in the UI

    private string defaultSettingsDir = "Assets/Settings";

    // Reset to default when opening the window/compiling; no longer saved to config files
    private string importTargetFolder = "Assets/_ImportedFBX";

    private bool includeSubFolders = true;
    private Vector2 scrollPos;
    private Vector2 logScrollPos;
    private bool showSettings = false;
    private bool showShaderConfig = false;

    private List<string> processLogs = new List<string>();

    [MenuItem("Tools/FBX PBR Importer")]
    public static void ShowWindow()
    {
        GetWindow<FbxPbrImporterWindow>("FBX PBR Importer 1.1.0");
    }

    private void OnEnable()
    {
        LoadSettings();
        EnsureDefaultShaderConfig();
    }

    private void OnGUI()
    {
        if (currentSettings == null) LoadSettings();
        if (activeShaderConfig == null) EnsureDefaultShaderConfig();

        GUILayout.Label("Quick FBX Model & PBR Texture Importer 1.1.0", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // --- Target folder settings ---
        EditorGUILayout.BeginHorizontal();
        importTargetFolder = EditorGUILayout.TextField("Import Target Folder", importTargetFolder);
        if (GUILayout.Button("Browse", GUILayout.Width(60)))
        {
            string path = EditorUtility.OpenFolderPanel("Select Import Target Folder", "Assets", "");
            if (!string.IsNullOrEmpty(path))
            {
                importTargetFolder = GetRelativePath(path);
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        // --- Drag-and-drop area ---
        Rect dropArea = GUILayoutUtility.GetRect(0.0f, 80.0f, GUILayout.ExpandWidth(true));
        GUI.Box(dropArea, "\n\nDrag FBX files/folders from inside or outside the project into this area\n(They will be automatically moved/copied and organized into the target folder)", EditorStyles.helpBox);
        HandleDragAndDrop(dropArea);

        EditorGUILayout.Space();

        // --- Import buttons ---
        includeSubFolders = EditorGUILayout.Toggle("Include Subfolders (Batch Import)", includeSubFolders);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Select FBX File to Process", GUILayout.Height(30)))
        {
            string path = EditorUtility.OpenFilePanel("Select FBX File", "", "fbx");
            if (!string.IsNullOrEmpty(path))
            {
                AddLog($"---------- Start single-file processing ----------");
                ProcessFile(path);
            }
        }
        if (GUILayout.Button("Select Folder for Batch Processing", GUILayout.Height(30)))
        {
            string folderPath = EditorUtility.OpenFolderPanel("Select Folder Containing FBX Files", "", "");
            if (!string.IsNullOrEmpty(folderPath))
            {
                AddLog($"---------- Start batch folder processing ----------");
                ProcessFolder(folderPath);
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        // --- Log panel ---
        GUILayout.Label("Processing Log:", EditorStyles.boldLabel);
        logScrollPos = EditorGUILayout.BeginScrollView(logScrollPos, "box", GUILayout.Height(120));
        foreach (string log in processLogs)
        {
            EditorGUILayout.SelectableLabel(log, EditorStyles.label, GUILayout.Height(16));
        }
        EditorGUILayout.EndScrollView();
        if (GUILayout.Button("Clear Log")) processLogs.Clear();

        EditorGUILayout.Space();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        // --- Prefix/Suffix settings panel ---
        showSettings = EditorGUILayout.Foldout(showSettings, "Filename Filter Settings (Prefix/Suffix Matching Rules)");
        if (showSettings)
        {
            EditorGUI.BeginChangeCheck();

            currentSettings.prefixStaticModel = EditorGUILayout.TextField("Static Mesh Prefix", currentSettings.prefixStaticModel);
            currentSettings.prefixSkeletalModel = EditorGUILayout.TextField("Skeletal Mesh Prefix", currentSettings.prefixSkeletalModel);
            currentSettings.prefixTex = EditorGUILayout.TextField("Texture Prefix", currentSettings.prefixTex);
            currentSettings.prefixMat = EditorGUILayout.TextField("Material Prefix", currentSettings.prefixMat);
            currentSettings.autoAddMissingPrefixes = EditorGUILayout.Toggle("Auto Add Missing Prefixes", currentSettings.autoAddMissingPrefixes);

            EditorGUILayout.Space();
            GUILayout.Label("Texture Suffixes (space-separated)", EditorStyles.miniBoldLabel);
            currentSettings.suffixBaseColor = EditorGUILayout.TextField("Base Color", currentSettings.suffixBaseColor);
            currentSettings.suffixMetal = EditorGUILayout.TextField("Metallic", currentSettings.suffixMetal);
            currentSettings.suffixRough = EditorGUILayout.TextField("Roughness", currentSettings.suffixRough);
            currentSettings.suffixNormal = EditorGUILayout.TextField("Normal", currentSettings.suffixNormal);
            currentSettings.suffixNormalGL = EditorGUILayout.TextField("  - OpenGL standard", currentSettings.suffixNormalGL);
            currentSettings.suffixNormalDX = EditorGUILayout.TextField("  - DirectX standard", currentSettings.suffixNormalDX);
            currentSettings.suffixAO = EditorGUILayout.TextField("Ambient Occlusion (AO)", currentSettings.suffixAO);
            currentSettings.suffixEmissive = EditorGUILayout.TextField("Emissive", currentSettings.suffixEmissive);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(currentSettings);
                AssetDatabase.SaveAssets();
            }
            if (GUILayout.Button("Reset Filename Rules to Default"))
            {
                ResetFilenameRulesToDefault();
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Load Filename Rules JSON Preset"))
            {
                LoadFilenameRulesPresetFromJson();
            }
            if (GUILayout.Button("Save Filename Rules JSON Preset"))
            {
                SaveFilenameRulesPresetAsJson();
            }
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Locate Filter Config Asset (Ping Asset)")) EditorGUIUtility.PingObject(currentSettings);
            EditorGUILayout.Space();
        }

        // --- Shader configuration panel ---
        showShaderConfig = EditorGUILayout.Foldout(showShaderConfig, "Shader Configuration");
        if (showShaderConfig)
        {
            EditorGUI.BeginChangeCheck();

            // Shader picker
            if (selectedShaderObj == null && !string.IsNullOrEmpty(activeShaderConfig.shaderName))
            {
                selectedShaderObj = Shader.Find(activeShaderConfig.shaderName);
            }
            selectedShaderObj = EditorGUILayout.ObjectField("Shader", selectedShaderObj, typeof(Shader), false) as Shader;
            if (selectedShaderObj != null) activeShaderConfig.shaderName = selectedShaderObj.name;
            else activeShaderConfig.shaderName = "";
            if (GUILayout.Button("Auto Detect Property Names"))
            {
                AutoDetectShaderPropertyNames();
            }

            EditorGUILayout.Space();
            GUILayout.Label("Channel Property Names (space-separated)", EditorStyles.miniBoldLabel);
            activeShaderConfig.propBaseColor = EditorGUILayout.TextField("Base Color", activeShaderConfig.propBaseColor);
            activeShaderConfig.propMetallic = EditorGUILayout.TextField("Metallic", activeShaderConfig.propMetallic);
            activeShaderConfig.propRoughness = EditorGUILayout.TextField("Roughness", activeShaderConfig.propRoughness);
            activeShaderConfig.propNormal = EditorGUILayout.TextField("Normal Map", activeShaderConfig.propNormal);
            activeShaderConfig.propAO = EditorGUILayout.TextField("Ambient Occlusion", activeShaderConfig.propAO);
            activeShaderConfig.propEmissive = EditorGUILayout.TextField("Emissive", activeShaderConfig.propEmissive);

            EditorGUILayout.Space();
            GUILayout.Label("Texture Toggle Properties (space-separated, leave empty to skip)", EditorStyles.miniBoldLabel);
            activeShaderConfig.switchBaseColor = EditorGUILayout.TextField("Base Color Toggle", activeShaderConfig.switchBaseColor);
            activeShaderConfig.switchMetallic = EditorGUILayout.TextField("Metallic Toggle", activeShaderConfig.switchMetallic);
            activeShaderConfig.switchRoughness = EditorGUILayout.TextField("Roughness Toggle", activeShaderConfig.switchRoughness);
            activeShaderConfig.switchNormal = EditorGUILayout.TextField("Normal Toggle", activeShaderConfig.switchNormal);
            activeShaderConfig.switchAO = EditorGUILayout.TextField("AO Toggle", activeShaderConfig.switchAO);
            activeShaderConfig.switchEmissive = EditorGUILayout.TextField("Emissive Toggle", activeShaderConfig.switchEmissive);

            EditorGUILayout.Space();
            GUILayout.Label("Custom Texture Properties (property name + texture suffixes)", EditorStyles.miniBoldLabel);
            EnsureCustomPropertiesList();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Property Name");
            GUILayout.Label("Texture Suffixes");
            GUILayout.Space(76);
            EditorGUILayout.EndHorizontal();
            int removeCustomIndex = -1;
            for (int i = 0; i < activeShaderConfig.customProperties.Count; i++)
            {
                CustomShaderTextureProperty customProperty = activeShaderConfig.customProperties[i];
                EditorGUILayout.BeginHorizontal();
                customProperty.propertyName = EditorGUILayout.TextField(customProperty.propertyName);
                customProperty.textureSuffixes = EditorGUILayout.TextField(customProperty.textureSuffixes);
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    removeCustomIndex = i;
                }
                EditorGUILayout.EndHorizontal();
            }
            if (removeCustomIndex >= 0)
            {
                activeShaderConfig.customProperties.RemoveAt(removeCustomIndex);
            }
            if (GUILayout.Button("Add Custom Property"))
            {
                activeShaderConfig.customProperties.Add(new CustomShaderTextureProperty());
            }

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(activeShaderConfig);
            }
            if (GUILayout.Button("Reset Shader Config to Default"))
            {
                ResetShaderConfigToDefault();
            }

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Load Shader JSON Preset"))
            {
                LoadShaderPresetFromJson();
            }
            if (GUILayout.Button("Save Shader JSON Preset"))
            {
                SaveShaderPresetAsJson();
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Locate Current Shader Config (Ping Asset)")) EditorGUIUtility.PingObject(activeShaderConfig);
            EditorGUILayout.Space();
        }

        EditorGUILayout.EndScrollView();
    }

    private void AddLog(string msg)
    {
        string time = System.DateTime.Now.ToString("HH:mm:ss");
        processLogs.Add($"[{time}] {msg}");
        logScrollPos.y = float.MaxValue;
        Repaint();
    }

    private void ResetFilenameRulesToDefault()
    {
        currentSettings.prefixStaticModel = "SM_";
        currentSettings.prefixSkeletalModel = "SKM_ SK_";
        currentSettings.prefixTex = "T_ TEX_";
        currentSettings.prefixMat = "M_ MAT_ Material_";
        currentSettings.autoAddMissingPrefixes = true;

        currentSettings.suffixBaseColor = "_Color _C _BaseColor _Diffuse _Albedo _D _Main _Diff";
        currentSettings.suffixMetal = "_Metalness _Metallic _M _Metal";
        currentSettings.suffixRough = "_Roughness _R _Rough";
        currentSettings.suffixNormal = "_Normal _N _NormalMap _Norm _NRM";
        currentSettings.suffixNormalGL = "_OpenGL _GL _NormalGL";
        currentSettings.suffixNormalDX = "_DirectX _D3D _DX _NormalDX";
        currentSettings.suffixAO = "_AO _AmbientOcclusion _Occlusion _A _O";
        currentSettings.suffixEmissive = "_Emissive _Emission _E";

        EditorUtility.SetDirty(currentSettings);
        AssetDatabase.SaveAssets();
        AddLog("Filename filter settings reset to default values.");
    }

    private void ResetShaderConfigToDefault()
    {
        activeShaderConfig.shaderName = "Universal Render Pipeline/Autodesk Interactive/AutodeskInteractive";

        activeShaderConfig.propBaseColor = "_MainTex";
        activeShaderConfig.propMetallic = "_MetallicGlossMap";
        activeShaderConfig.propRoughness = "_SpecGlossMap";
        activeShaderConfig.propNormal = "_BumpMap";
        activeShaderConfig.propAO = "_OcclusionMap";
        activeShaderConfig.propEmissive = "_EmissionMap";

        activeShaderConfig.switchBaseColor = "_UseColorMap";
        activeShaderConfig.switchMetallic = "_UseMetallicMap";
        activeShaderConfig.switchRoughness = "_UseRoughnessMap";
        activeShaderConfig.switchNormal = "_UseNormalMap";
        activeShaderConfig.switchAO = "_UseAoMap";
        activeShaderConfig.switchEmissive = "_UseEmissiveMap";
        activeShaderConfig.customProperties = new List<CustomShaderTextureProperty>();

        selectedShaderObj = Shader.Find(activeShaderConfig.shaderName);

        EditorUtility.SetDirty(activeShaderConfig);
        AssetDatabase.SaveAssets();
        AddLog("Shader configuration reset to default values.");
    }

    private void LoadFilenameRulesPresetFromJson()
    {
        string path = EditorUtility.OpenFilePanel("Select Filename Rules JSON Preset", GetDefaultPresetFolderAbsolute(), "json");
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = File.ReadAllText(path);
            FilenameRulesPreset preset = JsonUtility.FromJson<FilenameRulesPreset>(json);
            if (preset == null)
            {
                AddLog($"  [Warning] Failed to load filename rules preset: invalid JSON. ({path})");
                return;
            }

            ApplyFilenameRulesPreset(preset);
            EditorUtility.SetDirty(currentSettings);
            AssetDatabase.SaveAssets();
            AddLog($"Filename rules preset loaded from JSON: {path}");
        }
        catch (System.Exception e)
        {
            AddLog($"  [Error] Failed to load filename rules preset: {e.Message}");
        }
    }

    private void SaveFilenameRulesPresetAsJson()
    {
        string path = EditorUtility.SaveFilePanel("Save Filename Rules JSON Preset", GetDefaultPresetFolderAbsolute(), "FbxImporterFilenameRules", "json");
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = JsonUtility.ToJson(CreateFilenameRulesPreset(), true);
            File.WriteAllText(path, json);
            if (IsInternalPath(path)) AssetDatabase.Refresh();
            AddLog($"Filename rules preset saved as JSON: {path}");
        }
        catch (System.Exception e)
        {
            AddLog($"  [Error] Failed to save filename rules preset: {e.Message}");
        }
    }

    private void LoadShaderPresetFromJson()
    {
        string path = EditorUtility.OpenFilePanel("Select Shader JSON Preset", GetDefaultPresetFolderAbsolute(), "json");
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = File.ReadAllText(path);
            ShaderConfigPreset preset = JsonUtility.FromJson<ShaderConfigPreset>(json);
            if (preset == null)
            {
                AddLog($"  [Warning] Failed to load shader preset: invalid JSON. ({path})");
                return;
            }

            ApplyShaderConfigPreset(preset);
            selectedShaderObj = Shader.Find(activeShaderConfig.shaderName);
            EditorUtility.SetDirty(activeShaderConfig);
            AssetDatabase.SaveAssets();
            AddLog($"Shader preset loaded from JSON: {path}");
        }
        catch (System.Exception e)
        {
            AddLog($"  [Error] Failed to load shader preset: {e.Message}");
        }
    }

    private void SaveShaderPresetAsJson()
    {
        string path = EditorUtility.SaveFilePanel("Save Shader JSON Preset", GetDefaultPresetFolderAbsolute(), "ShaderImporterConfig", "json");
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = JsonUtility.ToJson(CreateShaderConfigPreset(), true);
            File.WriteAllText(path, json);
            if (IsInternalPath(path)) AssetDatabase.Refresh();
            AddLog($"Shader preset saved as JSON: {path}");
        }
        catch (System.Exception e)
        {
            AddLog($"  [Error] Failed to save shader preset: {e.Message}");
        }
    }

    private string GetDefaultPresetFolderAbsolute()
    {
        EnsureFolderExists(defaultSettingsDir);
        string relativeToAssets = defaultSettingsDir.StartsWith("Assets/")
            ? defaultSettingsDir.Substring("Assets/".Length)
            : "";
        return Path.Combine(Application.dataPath, relativeToAssets).Replace('\\', '/');
    }

    private FilenameRulesPreset CreateFilenameRulesPreset()
    {
        return new FilenameRulesPreset
        {
            prefixStaticModel = currentSettings.prefixStaticModel,
            prefixSkeletalModel = currentSettings.prefixSkeletalModel,
            prefixTex = currentSettings.prefixTex,
            prefixMat = currentSettings.prefixMat,
            autoAddMissingPrefixes = currentSettings.autoAddMissingPrefixes,
            suffixBaseColor = currentSettings.suffixBaseColor,
            suffixMetal = currentSettings.suffixMetal,
            suffixRough = currentSettings.suffixRough,
            suffixNormal = currentSettings.suffixNormal,
            suffixNormalGL = currentSettings.suffixNormalGL,
            suffixNormalDX = currentSettings.suffixNormalDX,
            suffixAO = currentSettings.suffixAO,
            suffixEmissive = currentSettings.suffixEmissive
        };
    }

    private ShaderConfigPreset CreateShaderConfigPreset()
    {
        return new ShaderConfigPreset
        {
            shaderName = activeShaderConfig.shaderName,
            propBaseColor = activeShaderConfig.propBaseColor,
            propMetallic = activeShaderConfig.propMetallic,
            propRoughness = activeShaderConfig.propRoughness,
            propNormal = activeShaderConfig.propNormal,
            propAO = activeShaderConfig.propAO,
            propEmissive = activeShaderConfig.propEmissive,
            switchBaseColor = activeShaderConfig.switchBaseColor,
            switchMetallic = activeShaderConfig.switchMetallic,
            switchRoughness = activeShaderConfig.switchRoughness,
            switchNormal = activeShaderConfig.switchNormal,
            switchAO = activeShaderConfig.switchAO,
            switchEmissive = activeShaderConfig.switchEmissive,
            customProperties = CloneCustomProperties(activeShaderConfig.customProperties)
        };
    }

    private void ApplyFilenameRulesPreset(FilenameRulesPreset preset)
    {
        if (preset.prefixStaticModel != null) currentSettings.prefixStaticModel = preset.prefixStaticModel;
        if (preset.prefixSkeletalModel != null) currentSettings.prefixSkeletalModel = preset.prefixSkeletalModel;
        if (preset.prefixTex != null) currentSettings.prefixTex = preset.prefixTex;
        if (preset.prefixMat != null) currentSettings.prefixMat = preset.prefixMat;
        currentSettings.autoAddMissingPrefixes = preset.autoAddMissingPrefixes;
        if (preset.suffixBaseColor != null) currentSettings.suffixBaseColor = preset.suffixBaseColor;
        if (preset.suffixMetal != null) currentSettings.suffixMetal = preset.suffixMetal;
        if (preset.suffixRough != null) currentSettings.suffixRough = preset.suffixRough;
        if (preset.suffixNormal != null) currentSettings.suffixNormal = preset.suffixNormal;
        if (preset.suffixNormalGL != null) currentSettings.suffixNormalGL = preset.suffixNormalGL;
        if (preset.suffixNormalDX != null) currentSettings.suffixNormalDX = preset.suffixNormalDX;
        if (preset.suffixAO != null) currentSettings.suffixAO = preset.suffixAO;
        if (preset.suffixEmissive != null) currentSettings.suffixEmissive = preset.suffixEmissive;
    }

    private void ApplyShaderConfigPreset(ShaderConfigPreset preset)
    {
        if (preset.shaderName != null) activeShaderConfig.shaderName = preset.shaderName;
        if (preset.propBaseColor != null) activeShaderConfig.propBaseColor = preset.propBaseColor;
        if (preset.propMetallic != null) activeShaderConfig.propMetallic = preset.propMetallic;
        if (preset.propRoughness != null) activeShaderConfig.propRoughness = preset.propRoughness;
        if (preset.propNormal != null) activeShaderConfig.propNormal = preset.propNormal;
        if (preset.propAO != null) activeShaderConfig.propAO = preset.propAO;
        if (preset.propEmissive != null) activeShaderConfig.propEmissive = preset.propEmissive;
        if (preset.switchBaseColor != null) activeShaderConfig.switchBaseColor = preset.switchBaseColor;
        if (preset.switchMetallic != null) activeShaderConfig.switchMetallic = preset.switchMetallic;
        if (preset.switchRoughness != null) activeShaderConfig.switchRoughness = preset.switchRoughness;
        if (preset.switchNormal != null) activeShaderConfig.switchNormal = preset.switchNormal;
        if (preset.switchAO != null) activeShaderConfig.switchAO = preset.switchAO;
        if (preset.switchEmissive != null) activeShaderConfig.switchEmissive = preset.switchEmissive;
        if (preset.customProperties != null) activeShaderConfig.customProperties = CloneCustomProperties(preset.customProperties);
    }

    private void EnsureCustomPropertiesList()
    {
        if (activeShaderConfig.customProperties == null)
        {
            activeShaderConfig.customProperties = new List<CustomShaderTextureProperty>();
        }
    }

    private List<CustomShaderTextureProperty> CloneCustomProperties(List<CustomShaderTextureProperty> source)
    {
        List<CustomShaderTextureProperty> result = new List<CustomShaderTextureProperty>();
        if (source == null) return result;

        foreach (CustomShaderTextureProperty item in source)
        {
            if (item == null) continue;
            result.Add(new CustomShaderTextureProperty
            {
                propertyName = item.propertyName,
                textureSuffixes = item.textureSuffixes
            });
        }

        return result;
    }

    private void AutoDetectShaderPropertyNames()
    {
        Shader shader = selectedShaderObj;
        if (shader == null && !string.IsNullOrEmpty(activeShaderConfig.shaderName))
        {
            shader = Shader.Find(activeShaderConfig.shaderName);
        }

        if (shader == null)
        {
            AddLog("  [Warning] Auto-detect failed: no shader selected.");
            return;
        }

        List<string> texProps = new List<string>();
        List<string> numberProps = new List<string>();

        int propCount = shader.GetPropertyCount();
        for (int i = 0; i < propCount; i++)
        {
            string propName = shader.GetPropertyName(i);
            ShaderPropertyType propType = shader.GetPropertyType(i);
            if (propType == ShaderPropertyType.Texture)
            {
                texProps.Add(propName);
            }
            else if (propType == ShaderPropertyType.Float || propType == ShaderPropertyType.Range)
            {
                numberProps.Add(propName);
            }
        }

        string detectedBase = FindMatchingTextureProperties(texProps, "basecolor");
        string detectedMetal = FindMatchingTextureProperties(texProps, "metallic");
        string detectedRough = FindMatchingTextureProperties(texProps, "roughness");
        string detectedNormal = FindMatchingTextureProperties(texProps, "normal");
        string detectedAO = FindMatchingTextureProperties(texProps, "ao");
        string detectedEmissive = FindMatchingTextureProperties(texProps, "emissive");

        if (!string.IsNullOrEmpty(detectedBase)) activeShaderConfig.propBaseColor = detectedBase;
        if (!string.IsNullOrEmpty(detectedMetal)) activeShaderConfig.propMetallic = detectedMetal;
        if (!string.IsNullOrEmpty(detectedRough)) activeShaderConfig.propRoughness = detectedRough;
        if (!string.IsNullOrEmpty(detectedNormal)) activeShaderConfig.propNormal = detectedNormal;
        if (!string.IsNullOrEmpty(detectedAO)) activeShaderConfig.propAO = detectedAO;
        if (!string.IsNullOrEmpty(detectedEmissive)) activeShaderConfig.propEmissive = detectedEmissive;
        int customAddedCount = AddUnrecognizedTexturePropertiesToCustomList(
            texProps,
            detectedBase,
            detectedMetal,
            detectedRough,
            detectedNormal,
            detectedAO,
            detectedEmissive);

        string detectedBaseToggle = FindMatchingToggleProperties(numberProps, "basecolor");
        string detectedMetalToggle = FindMatchingToggleProperties(numberProps, "metallic");
        string detectedRoughToggle = FindMatchingToggleProperties(numberProps, "roughness");
        string detectedNormalToggle = FindMatchingToggleProperties(numberProps, "normal");
        string detectedAOToggle = FindMatchingToggleProperties(numberProps, "ao");
        string detectedEmissiveToggle = FindMatchingToggleProperties(numberProps, "emissive");

        if (!string.IsNullOrEmpty(detectedBaseToggle)) activeShaderConfig.switchBaseColor = detectedBaseToggle;
        if (!string.IsNullOrEmpty(detectedMetalToggle)) activeShaderConfig.switchMetallic = detectedMetalToggle;
        if (!string.IsNullOrEmpty(detectedRoughToggle)) activeShaderConfig.switchRoughness = detectedRoughToggle;
        if (!string.IsNullOrEmpty(detectedNormalToggle)) activeShaderConfig.switchNormal = detectedNormalToggle;
        if (!string.IsNullOrEmpty(detectedAOToggle)) activeShaderConfig.switchAO = detectedAOToggle;
        if (!string.IsNullOrEmpty(detectedEmissiveToggle)) activeShaderConfig.switchEmissive = detectedEmissiveToggle;

        activeShaderConfig.shaderName = shader.name;
        selectedShaderObj = shader;

        EditorUtility.SetDirty(activeShaderConfig);
        AssetDatabase.SaveAssets();

        AddLog($"Auto-detect completed for shader: {shader.name}");
        AddLog($"  Properties -> Base:{activeShaderConfig.propBaseColor}, Metal:{activeShaderConfig.propMetallic}, Rough:{activeShaderConfig.propRoughness}, Normal:{activeShaderConfig.propNormal}, AO:{activeShaderConfig.propAO}, Emissive:{activeShaderConfig.propEmissive}");
        AddLog($"  Toggles    -> Base:{activeShaderConfig.switchBaseColor}, Metal:{activeShaderConfig.switchMetallic}, Rough:{activeShaderConfig.switchRoughness}, Normal:{activeShaderConfig.switchNormal}, AO:{activeShaderConfig.switchAO}, Emissive:{activeShaderConfig.switchEmissive}");
        AddLog($"  Custom texture properties added for review: {customAddedCount}");
    }

    private int AddUnrecognizedTexturePropertiesToCustomList(List<string> texProps, params string[] recognizedPropGroups)
    {
        EnsureCustomPropertiesList();

        HashSet<string> recognized = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (string propGroup in recognizedPropGroups)
        {
            foreach (string prop in SplitPropertyNames(propGroup))
            {
                recognized.Add(prop);
            }
        }

        HashSet<string> existing = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (CustomShaderTextureProperty customProperty in activeShaderConfig.customProperties)
        {
            if (customProperty == null || string.IsNullOrEmpty(customProperty.propertyName)) continue;
            existing.Add(customProperty.propertyName);
        }

        int added = 0;
        foreach (string prop in texProps)
        {
            if (string.IsNullOrEmpty(prop)) continue;
            if (recognized.Contains(prop)) continue;
            if (existing.Contains(prop)) continue;

            activeShaderConfig.customProperties.Add(new CustomShaderTextureProperty
            {
                propertyName = prop,
                textureSuffixes = ""
            });
            existing.Add(prop);
            added++;
        }

        return added;
    }

    private string FindMatchingTextureProperties(List<string> texProps, string channel)
    {
        if (texProps == null || texProps.Count == 0) return "";

        List<string> matches = new List<string>();

        foreach (string prop in texProps)
        {
            int score = ScoreTextureProperty(prop, channel);
            if (score > 0)
            {
                matches.Add(prop);
            }
        }

        return JoinPropertyNames(matches);
    }

    private int ScoreTextureProperty(string propName, string channel)
    {
        string p = propName.ToLowerInvariant();
        int score = 0;

        if (channel == "basecolor")
        {
            if (p == "_maintex") score += 120;
            if (p == "_basemap") score += 120;
            if (p.Contains("base") && p.Contains("map")) score += 70;
            if (p.Contains("albedo")) score += 70;
            if (p.Contains("diffuse")) score += 60;
            if (p.Contains("color")) score += 50;
            if (p.Contains("main")) score += 40;
            if (ContainsAny(p, "normal", "bump", "metal", "rough", "spec", "occlusion", "ao", "emiss")) score -= 80;
        }
        else if (channel == "metallic")
        {
            if (p == "_metallicglossmap") score += 140;
            if (p.Contains("metallic")) score += 90;
            if (p.Contains("metalness")) score += 90;
            if (p.Contains("metal")) score += 60;
            if (p.Contains("mask")) score += 25;
            if (ContainsAny(p, "normal", "bump", "occlusion", "ao", "emiss", "base", "albedo", "color")) score -= 70;
        }
        else if (channel == "roughness")
        {
            if (p == "_specglossmap") score += 130;
            if (p.Contains("roughness")) score += 100;
            if (p.Contains("rough")) score += 90;
            if (p.Contains("gloss")) score += 65;
            if (p.Contains("spec")) score += 45;
            if (ContainsAny(p, "normal", "bump", "occlusion", "ao", "emiss", "base", "albedo", "color")) score -= 70;
        }
        else if (channel == "normal")
        {
            if (p == "_bumpmap") score += 140;
            if (p.Contains("normal")) score += 110;
            if (p.Contains("bump")) score += 110;
            if (ContainsAny(p, "occlusion", "ao", "emiss", "metal", "rough", "spec", "base", "albedo", "color")) score -= 80;
        }
        else if (channel == "ao")
        {
            if (p == "_occlusionmap") score += 140;
            if (p.Contains("occlusion")) score += 110;
            if (p.Contains("_ao") || p.EndsWith("ao")) score += 90;
            if (ContainsAny(p, "normal", "bump", "emiss", "metal", "rough", "spec", "base", "albedo", "color")) score -= 70;
        }
        else if (channel == "emissive")
        {
            if (p == "_emissionmap") score += 140;
            if (p.Contains("emiss")) score += 110;
            if (p.Contains("emission")) score += 110;
            if (ContainsAny(p, "normal", "bump", "occlusion", "ao", "metal", "rough", "spec", "base", "albedo")) score -= 70;
        }

        return score;
    }

    private string FindMatchingToggleProperties(List<string> numberProps, string channel)
    {
        if (numberProps == null || numberProps.Count == 0) return "";

        List<string> matches = new List<string>();

        foreach (string prop in numberProps)
        {
            int score = ScoreToggleProperty(prop, channel);
            if (score > 0)
            {
                matches.Add(prop);
            }
        }

        return JoinPropertyNames(matches);
    }

    private int ScoreToggleProperty(string propName, string channel)
    {
        string p = propName.ToLowerInvariant();
        int channelScore = 0;

        if (channel == "basecolor")
        {
            if (p == "_usecolormap") channelScore += 120;
            if (ContainsAny(p, "color", "base", "albedo", "diffuse")) channelScore += 50;
        }
        else if (channel == "metallic")
        {
            if (p == "_usemetallicmap") channelScore += 120;
            if (ContainsAny(p, "metallic", "metalness", "metal")) channelScore += 50;
        }
        else if (channel == "roughness")
        {
            if (p == "_useroughnessmap") channelScore += 120;
            if (ContainsAny(p, "roughness", "rough", "gloss", "spec")) channelScore += 50;
        }
        else if (channel == "normal")
        {
            if (p == "_usenormalmap") channelScore += 120;
            if (ContainsAny(p, "normal", "bump")) channelScore += 50;
        }
        else if (channel == "ao")
        {
            if (p == "_useaomap") channelScore += 120;
            if (ContainsAny(p, "ao", "occlusion")) channelScore += 50;
        }
        else if (channel == "emissive")
        {
            if (p == "_useemissivemap") channelScore += 120;
            if (ContainsAny(p, "emissive", "emission", "emiss")) channelScore += 50;
        }

        if (channelScore <= 0) return 0;
        if (!HasBoolLikeToken(p)) return 0;

        int usageScore = 0;
        if (p.StartsWith("_use")) usageScore += 50;
        if (p.Contains("enable") || p.Contains("enabled")) usageScore += 35;
        if (p.Contains("toggle")) usageScore += 35;
        if (p.Contains("has")) usageScore += 30;
        if (p.Contains("is")) usageScore += 20;
        if (p.Contains("map")) usageScore += 25;

        return channelScore + usageScore;
    }

    private bool HasBoolLikeToken(string propertyName)
    {
        return ContainsAny(propertyName, "use", "enable", "enabled", "toggle", "has", "is", "active", "on");
    }

    private bool ContainsAny(string text, params string[] tokens)
    {
        foreach (string token in tokens)
        {
            if (text.Contains(token)) return true;
        }
        return false;
    }

    private List<string> SplitPropertyNames(string propertyNames)
    {
        if (string.IsNullOrEmpty(propertyNames)) return new List<string>();

        return propertyNames
            .Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)
            .Distinct(System.StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private string JoinPropertyNames(List<string> propertyNames)
    {
        if (propertyNames == null || propertyNames.Count == 0) return "";

        return string.Join(" ", propertyNames
            .Where(p => !string.IsNullOrEmpty(p))
            .Distinct(System.StringComparer.OrdinalIgnoreCase));
    }

    private void SetTextureOnProperties(Material mat, string propertyNames, Texture2D texture)
    {
        foreach (string propertyName in SplitPropertyNames(propertyNames))
        {
            if (mat.HasProperty(propertyName))
            {
                mat.SetTexture(propertyName, texture);
            }
            else
            {
                AddLog($"  [Warning] Shader texture property not found on material: {propertyName}");
            }
        }
    }

    private void SetFloatOnProperties(Material mat, string propertyNames, float value)
    {
        foreach (string propertyName in SplitPropertyNames(propertyNames))
        {
            if (mat.HasProperty(propertyName))
            {
                mat.SetFloat(propertyName, value);
            }
            else
            {
                AddLog($"  [Warning] Shader float property not found on material: {propertyName}");
            }
        }
    }

    private void LoadSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:FbxImporterSettings");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            currentSettings = AssetDatabase.LoadAssetAtPath<FbxImporterSettings>(path);
        }
        else
        {
            currentSettings = ScriptableObject.CreateInstance<FbxImporterSettings>();
            EnsureFolderExists(defaultSettingsDir);
            AssetDatabase.CreateAsset(currentSettings, $"{defaultSettingsDir}/FbxImporterSettings.asset");
            AssetDatabase.SaveAssets();
        }
    }

    private void EnsureDefaultShaderConfig()
    {
        if (activeShaderConfig != null) return;

        string[] guids = AssetDatabase.FindAssets("t:ShaderImporterConfig");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            activeShaderConfig = AssetDatabase.LoadAssetAtPath<ShaderImporterConfig>(path);
        }
        else
        {
            activeShaderConfig = ScriptableObject.CreateInstance<ShaderImporterConfig>();
            EnsureFolderExists(defaultSettingsDir);
            AssetDatabase.CreateAsset(activeShaderConfig, $"{defaultSettingsDir}/DefaultShaderConfig.asset");
            AssetDatabase.SaveAssets();
        }
    }

    private void HandleDragAndDrop(Rect dropArea)
    {
        Event evt = Event.current;
        switch (evt.type)
        {
            case EventType.DragUpdated:
            case EventType.DragPerform:
                if (!dropArea.Contains(evt.mousePosition)) return;

                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

                if (evt.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    AddLog($"---------- Start processing dragged files ----------");
                    foreach (string draggedPath in DragAndDrop.paths)
                    {
                        if (Directory.Exists(draggedPath))
                        {
                            ProcessFolder(draggedPath);
                        }
                        else if (draggedPath.ToLower().EndsWith(".fbx"))
                        {
                            ProcessFile(draggedPath);
                        }
                    }
                }
                break;
        }
    }

    private bool IsInternalPath(string absolutePath)
    {
        absolutePath = absolutePath.Replace('\\', '/');
        string dataPath = Application.dataPath.Replace('\\', '/');
        return absolutePath.StartsWith(dataPath, System.StringComparison.OrdinalIgnoreCase);
    }

    private string GetRelativePath(string absolutePath)
    {
        absolutePath = absolutePath.Replace('\\', '/');
        string dataPath = Application.dataPath.Replace('\\', '/');

        if (absolutePath.StartsWith(dataPath, System.StringComparison.OrdinalIgnoreCase))
            return "Assets" + absolutePath.Substring(dataPath.Length);

        return absolutePath;
    }

    private string GetAllModelPrefixes()
    {
        return $"{currentSettings.prefixStaticModel} {currentSettings.prefixSkeletalModel}";
    }

    private string GetModelPrefixes(ModelMeshType modelMeshType)
    {
        return modelMeshType == ModelMeshType.Skeletal
            ? currentSettings.prefixSkeletalModel
            : currentSettings.prefixStaticModel;
    }

    private string GetFirstPrefix(string prefixSettings)
    {
        if (string.IsNullOrEmpty(prefixSettings)) return "";

        string[] prefixes = prefixSettings.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        return prefixes.Length > 0 ? prefixes[0] : "";
    }

    private bool HasAnyPrefix(string name, string prefixSettings)
    {
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(prefixSettings)) return false;

        string[] prefixes = prefixSettings.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (string prefix in prefixes)
        {
            if (name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private ModelMeshType DetectModelMeshType(string fbxRelPath)
    {
        GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(fbxRelPath);
        if (root != null && root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0)
        {
            return ModelMeshType.Skeletal;
        }

        return ModelMeshType.Static;
    }

    private string RenameModelAssetWithPrefixIfNeeded(string fbxRelPath, string cleanModelName, ModelMeshType modelMeshType)
    {
        if (!currentSettings.autoAddMissingPrefixes) return fbxRelPath;

        string fileName = Path.GetFileNameWithoutExtension(fbxRelPath);
        if (HasAnyPrefix(fileName, GetAllModelPrefixes())) return fbxRelPath;

        string prefix = GetFirstPrefix(GetModelPrefixes(modelMeshType));
        if (string.IsNullOrEmpty(prefix)) return fbxRelPath;

        string folder = Path.GetDirectoryName(fbxRelPath).Replace('\\', '/');
        string newPath = $"{folder}/{prefix}{cleanModelName}.fbx";
        if (newPath == fbxRelPath) return fbxRelPath;

        string err = AssetDatabase.MoveAsset(fbxRelPath, newPath);
        if (!string.IsNullOrEmpty(err))
        {
            AddLog($"  [Warning] Failed to add model prefix: {err} (source: {fbxRelPath})");
            return fbxRelPath;
        }

        AssetDatabase.ImportAsset(newPath, ImportAssetOptions.ForceUpdate);
        AddLog($"  Added {modelMeshType} model prefix: {newPath}");
        return newPath;
    }

    private string GetTextureFileNameWithOptionalPrefix(string texFileName)
    {
        texFileName = NormalizeAssetFileName(texFileName);

        if (!currentSettings.autoAddMissingPrefixes) return texFileName;

        string nameWithoutExt = Path.GetFileNameWithoutExtension(texFileName);
        if (HasAnyPrefix(nameWithoutExt, currentSettings.prefixTex)) return texFileName;

        string prefix = GetFirstPrefix(currentSettings.prefixTex);
        if (string.IsNullOrEmpty(prefix)) return texFileName;

        return $"{prefix}{nameWithoutExt}{Path.GetExtension(texFileName)}";
    }

    private string NormalizeAssetFileName(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        string normalizedName = NormalizeAssetName(nameWithoutExt);

        return $"{normalizedName}{extension}";
    }

    private string NormalizeAssetName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;

        string normalized = name.Trim().Replace('\u3000', ' ');
        normalized = Regex.Replace(normalized, @"[\\/:*?""<>|]", "_");
        normalized = Regex.Replace(normalized, @"\s+", " ");
        normalized = Regex.Replace(normalized, @"\s+([A-Za-z0-9])", match => match.Groups[1].Value.ToUpperInvariant());
        normalized = normalized.Replace(" ", "");

        return normalized;
    }

    private void ProcessFolder(string folderAbsolutePath)
    {
        SearchOption option = includeSubFolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        string[] files = Directory.GetFiles(folderAbsolutePath, "*.fbx", option);

        if (files.Length == 0)
        {
            AddLog($"No FBX files found in folder: {folderAbsolutePath}");
            return;
        }

        float count = 0;
        foreach (string file in files)
        {
            EditorUtility.DisplayProgressBar("Processing models", $"Processing {Path.GetFileName(file)}...", count / files.Length);
            ProcessFile(file);
            count++;
        }
        EditorUtility.ClearProgressBar();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        AddLog($"Batch processing completed. Total models processed: {files.Length}.");
    }

    private void ProcessFile(string sourceAbsolutePath)
    {
        sourceAbsolutePath = sourceAbsolutePath.Replace('\\', '/');
        bool isInternal = IsInternalPath(sourceAbsolutePath);
        string sourceDir = Path.GetDirectoryName(sourceAbsolutePath).Replace('\\', '/');
        string sourceModelFileName = Path.GetFileNameWithoutExtension(sourceAbsolutePath);
        string modelFileName = NormalizeAssetName(sourceModelFileName);
        string cleanModelName = StripPrefix(modelFileName, GetAllModelPrefixes());

        AddLog($"Start processing model: {sourceModelFileName} ({(isInternal ? "internal project" : "external")} source)");

        // 1. Determine and create target folder
        string targetFolder = $"{importTargetFolder.TrimEnd('/')}/{cleanModelName}";
        EnsureFolderExists(targetFolder);

        // 2. Copy or move FBX to target folder, then force import to read materials
        string targetFbxRelPath = $"{targetFolder}/{NormalizeAssetFileName(Path.GetFileName(sourceAbsolutePath))}";

        if (isInternal)
        {
            string relSourcePath = GetRelativePath(sourceAbsolutePath);
            if (relSourcePath != targetFbxRelPath)
            {
                MoveAssetSafe(relSourcePath, targetFbxRelPath);
            }
        }
        else
        {
            string destAbsPath = Path.Combine(Application.dataPath, targetFbxRelPath.Substring(7)).Replace('\\', '/');
            try
            {
                File.Copy(sourceAbsolutePath, destAbsPath, true);
            }
            catch (System.Exception e)
            {
                AddLog($"  [Error] Failed to copy FBX: {e.Message}");
                return;
            }
        }

        AssetDatabase.ImportAsset(targetFbxRelPath, ImportAssetOptions.ForceUpdate);
        ModelImporter modelImporter = AssetImporter.GetAtPath(targetFbxRelPath) as ModelImporter;

        if (modelImporter == null)
        {
            AddLog($"  [Error] Failed to get ModelImporter. The file may be corrupted or not a valid FBX. ({targetFbxRelPath})");
            return;
        }

        ModelMeshType modelMeshType = DetectModelMeshType(targetFbxRelPath);
        targetFbxRelPath = RenameModelAssetWithPrefixIfNeeded(targetFbxRelPath, cleanModelName, modelMeshType);
        modelImporter = AssetImporter.GetAtPath(targetFbxRelPath) as ModelImporter;
        if (modelImporter == null)
        {
            AddLog($"  [Error] Failed to get ModelImporter after prefix rename. ({targetFbxRelPath})");
            return;
        }

        SerializedObject so = new SerializedObject(modelImporter);
        SerializedProperty materials = so.FindProperty("m_Materials");

        // 3. Read material slots and search matching textures in source folder
        List<string> fbxMatNames = new List<string>();
        List<string> subjectNames = new List<string>();
        List<Dictionary<string, string>> matToTexturesList = new List<Dictionary<string, string>>();

        if (materials != null && materials.arraySize > 0)
        {
            for (int i = 0; i < materials.arraySize; i++)
            {
                string fbxMatName = materials.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                fbxMatNames.Add(fbxMatName);

                string subjectName = cleanModelName;
                if (materials.arraySize > 1)
                {
                    subjectName = StripPrefix(fbxMatName, currentSettings.prefixMat);
                }
                subjectNames.Add(subjectName);

                Dictionary<string, string> textures = SearchTextures(sourceDir, subjectName);
                if (textures.Count == 0 && materials.arraySize == 1)
                {
                    subjectName = StripPrefix(fbxMatName, currentSettings.prefixMat);
                    subjectNames[i] = subjectName;
                    textures = SearchTextures(sourceDir, subjectName);
                }
                matToTexturesList.Add(textures);
                AddLog($"  - Detected material slot [{fbxMatName}] -> matched {textures.Count(k => k.Key != "IsDXNormal")} textures in source folder.");
            }
        }
        else
        {
            AddLog($"  Model has no material slots. Will use model name [{cleanModelName}] to match textures and generate materials.");
            fbxMatNames.Add(null);
            subjectNames.Add(cleanModelName);

            Dictionary<string, string> textures = SearchTextures(sourceDir, cleanModelName);
            matToTexturesList.Add(textures);
            AddLog($"  - Matched by model name -> found {textures.Count(k => k.Key != "IsDXNormal")} textures in source folder.");
        }

        // 4. Move/copy matched textures into target folder
        HashSet<string> movedTexPaths = new HashSet<string>();
        foreach (var texDict in matToTexturesList)
        {
            List<string> keys = new List<string>(texDict.Keys);
            foreach (string key in keys)
            {
                if (key == "IsDXNormal") continue;

                string oldTexAbsPath = texDict[key].Replace('\\', '/');
                string texFileName = GetTextureFileNameWithOptionalPrefix(Path.GetFileName(oldTexAbsPath));
                string newTexRelPath = $"{targetFolder}/{texFileName}";

                if (!movedTexPaths.Contains(oldTexAbsPath))
                {
                    if (isInternal)
                    {
                        string oldTexRelPath = GetRelativePath(oldTexAbsPath);
                        if (oldTexRelPath != newTexRelPath)
                        {
                            MoveAssetSafe(oldTexRelPath, newTexRelPath);
                        }
                    }
                    else
                    {
                        string destTexAbsPath = Path.Combine(Application.dataPath, newTexRelPath.Substring(7)).Replace('\\', '/');
                        try
                        {
                            File.Copy(oldTexAbsPath, destTexAbsPath, true);
                        }
                        catch (System.Exception e)
                        {
                            AddLog($"  [Error] Failed to copy texture: {oldTexAbsPath} \n{e.Message}");
                        }
                    }
                    movedTexPaths.Add(oldTexAbsPath);
                }

                texDict[key] = newTexRelPath;
            }
        }

        if (!isInternal || movedTexPaths.Count > 0)
        {
            AssetDatabase.Refresh();
        }

        // 5. Create materials from migrated textures and adjust texture import settings
        Dictionary<string, Material> remapDict = new Dictionary<string, Material>();
        for (int i = 0; i < subjectNames.Count; i++)
        {
            Material newMat = CreateMaterial(targetFolder, subjectNames[i], matToTexturesList[i]);

            if (newMat != null && !string.IsNullOrEmpty(fbxMatNames[i]))
            {
                remapDict[fbxMatNames[i]] = newMat;
            }
        }

        // 6. Re-fetch model importer (reference may be lost after refresh) and write material remaps
        if (remapDict.Count > 0)
        {
            modelImporter = AssetImporter.GetAtPath(targetFbxRelPath) as ModelImporter;
            if (modelImporter != null)
            {
                foreach (var kvp in remapDict)
                {
                    modelImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kvp.Key), kvp.Value);
                }
                modelImporter.SaveAndReimport();
            }
        }

        AddLog($"  Completed: {modelFileName} and texture materials are ready in {targetFolder}");
    }

    private void EnsureFolderExists(string folderPath)
    {
        if (string.IsNullOrEmpty(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string currentPath = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string nextPath = currentPath + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(currentPath, parts[i]);
            }
            currentPath = nextPath;
        }
    }

    private string MoveAssetSafe(string oldPath, string newPath)
    {
        if (oldPath == newPath) return oldPath;

        string err = AssetDatabase.MoveAsset(oldPath, newPath);
        if (string.IsNullOrEmpty(err))
            return newPath;

        AddLog($"  [Warning] Failed to move asset: {err} (source: {oldPath})");
        return oldPath;
    }

    private string StripPrefix(string name, string prefixSettings)
    {
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(prefixSettings)) return name;

        string[] prefixes = prefixSettings.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (string p in prefixes)
        {
            if (name.StartsWith(p, System.StringComparison.OrdinalIgnoreCase))
            {
                return name.Substring(p.Length);
            }
        }
        return name;
    }

    private string StripResolution(string name)
    {
        return Regex.Replace(name, @"[_-]?[1248]K$", "", RegexOptions.IgnoreCase);
    }

    private Dictionary<string, string> SearchTextures(string folderAbsolutePath, string subjectName)
    {
        Dictionary<string, string> result = new Dictionary<string, string>();
        if (!Directory.Exists(folderAbsolutePath)) return result;

        string[] allTextures = Directory.GetFiles(folderAbsolutePath, "*.*", SearchOption.AllDirectories)
            .Where(s => s.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) ||
                        s.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) ||
                        s.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase) ||
                        s.EndsWith(".tga", System.StringComparison.OrdinalIgnoreCase) ||
                        s.EndsWith(".tiff", System.StringComparison.OrdinalIgnoreCase) ||
                        s.EndsWith(".tif", System.StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Replace('\\', '/')).ToArray();

        string lowerSubject = subjectName.ToLower();
        string normalGLPath = null;
        string normalDXPath = null;
        string defaultNormalPath = null;

        foreach (string texPath in allTextures)
        {
            string fileName = NormalizeAssetName(Path.GetFileNameWithoutExtension(texPath));
            fileName = StripResolution(fileName);
            string cleanFileName = StripPrefix(fileName, currentSettings.prefixTex);
            string cleanLower = cleanFileName.ToLower();

            if (!cleanLower.Contains(lowerSubject)) continue;

            if (MatchSuffix(cleanFileName, currentSettings.suffixBaseColor))
                result["BaseColor"] = texPath;
            else if (MatchSuffix(cleanFileName, currentSettings.suffixMetal))
                result["Metallic"] = texPath;
            else if (MatchSuffix(cleanFileName, currentSettings.suffixRough))
                result["Roughness"] = texPath;
            else if (MatchSuffix(cleanFileName, currentSettings.suffixAO))
                result["AO"] = texPath;
            else if (MatchSuffix(cleanFileName, currentSettings.suffixEmissive))
                result["Emissive"] = texPath;
            else if (MatchSuffix(cleanFileName, currentSettings.suffixNormal))
            {
                if (MatchSuffix(cleanFileName, currentSettings.suffixNormalGL)) normalGLPath = texPath;
                else if (MatchSuffix(cleanFileName, currentSettings.suffixNormalDX)) normalDXPath = texPath;
                else defaultNormalPath = texPath;
            }
            else if (TryMatchCustomTexture(cleanFileName, texPath, result))
            {
                continue;
            }
            else
            {
                if (!result.ContainsKey("BaseColor")) result["BaseColor"] = texPath;
            }
        }

        if (normalGLPath != null) result["Normal"] = normalGLPath;
        else if (normalDXPath != null)
        {
            result["Normal"] = normalDXPath;
            result["IsDXNormal"] = "true";
        }
        else if (defaultNormalPath != null) result["Normal"] = defaultNormalPath;

        return result;
    }

    private bool TryMatchCustomTexture(string cleanFileName, string texPath, Dictionary<string, string> result)
    {
        if (activeShaderConfig == null || activeShaderConfig.customProperties == null) return false;

        foreach (CustomShaderTextureProperty customProperty in activeShaderConfig.customProperties)
        {
            if (customProperty == null) continue;
            if (string.IsNullOrEmpty(customProperty.propertyName)) continue;
            if (string.IsNullOrEmpty(customProperty.textureSuffixes)) continue;

            if (MatchSuffix(cleanFileName, customProperty.textureSuffixes))
            {
                result[GetCustomTextureKey(customProperty.propertyName)] = texPath;
                return true;
            }
        }

        return false;
    }

    private bool MatchSuffix(string fileName, string suffixSettings)
    {
        string[] suffixes = suffixSettings.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (string s in suffixes)
        {
            if (fileName.EndsWith(s, System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private string GetCustomTextureKey(string propertyName)
    {
        return $"Custom:{propertyName}";
    }

    private bool TryGetCustomTexturePropertyName(string textureKey, out string propertyName)
    {
        propertyName = null;
        const string prefix = "Custom:";
        if (!textureKey.StartsWith(prefix, System.StringComparison.Ordinal)) return false;

        propertyName = textureKey.Substring(prefix.Length);
        return !string.IsNullOrEmpty(propertyName);
    }

    private Material CreateMaterial(string folder, string subjectName, Dictionary<string, string> textures)
    {
        string matName = NormalizeAssetName($"{GetFirstPrefix(currentSettings.prefixMat)}{subjectName}");
        string matPath = $"{folder}/{matName}.mat";

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader shader = Shader.Find(activeShaderConfig.shaderName);
            if (shader == null)
            {
                AddLog($"  [Warning] Configured shader not found: {activeShaderConfig.shaderName}. Falling back to standard URP Lit.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }

        // Dynamically map channels using configuration entries
        if (textures.ContainsKey("BaseColor"))
        {
            Texture2D tex = ProcessTexture(textures["BaseColor"], false, false, true);
            SetTextureOnProperties(mat, activeShaderConfig.propBaseColor, tex);
            SetFloatOnProperties(mat, activeShaderConfig.switchBaseColor, 1f);
        }
        if (textures.ContainsKey("Metallic"))
        {
            Texture2D tex = ProcessTexture(textures["Metallic"], true, false, false);
            SetTextureOnProperties(mat, activeShaderConfig.propMetallic, tex);
            SetFloatOnProperties(mat, activeShaderConfig.switchMetallic, 1f);
        }
        if (textures.ContainsKey("Roughness"))
        {
            Texture2D tex = ProcessTexture(textures["Roughness"], true, false, false);
            SetTextureOnProperties(mat, activeShaderConfig.propRoughness, tex);
            SetFloatOnProperties(mat, activeShaderConfig.switchRoughness, 1f);
        }
        if (textures.ContainsKey("Normal"))
        {
            bool isDX = textures.ContainsKey("IsDXNormal");
            Texture2D tex = ProcessTexture(textures["Normal"], true, true, false, isDX);
            SetTextureOnProperties(mat, activeShaderConfig.propNormal, tex);
            SetFloatOnProperties(mat, activeShaderConfig.switchNormal, 1f);
        }
        if (textures.ContainsKey("AO"))
        {
            Texture2D tex = ProcessTexture(textures["AO"], true, false, false);
            SetTextureOnProperties(mat, activeShaderConfig.propAO, tex);
            SetFloatOnProperties(mat, activeShaderConfig.switchAO, 1f);
        }
        if (textures.ContainsKey("Emissive"))
        {
            Texture2D tex = ProcessTexture(textures["Emissive"], false, false, false);
            SetTextureOnProperties(mat, activeShaderConfig.propEmissive, tex);
            SetFloatOnProperties(mat, activeShaderConfig.switchEmissive, 1f);
            mat.EnableKeyword("_EMISSION");
        }
        foreach (var kvp in textures)
        {
            if (!TryGetCustomTexturePropertyName(kvp.Key, out string propertyName)) continue;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(kvp.Value);
            if (tex == null) continue;

            if (mat.HasProperty(propertyName))
            {
                mat.SetTexture(propertyName, tex);
            }
            else
            {
                AddLog($"  [Warning] Custom shader property not found on material: {propertyName}");
            }
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private Texture2D ProcessTexture(string path, bool isLinear, bool isNormal, bool hasAlpha, bool flipGreen = false)
    {
        TextureImporter texImporter = AssetImporter.GetAtPath(path) as TextureImporter;
        if (texImporter != null)
        {
            bool changed = false;

            if (isNormal && texImporter.textureType != TextureImporterType.NormalMap)
            {
                texImporter.textureType = TextureImporterType.NormalMap;
                changed = true;
            }
            if (isLinear && texImporter.sRGBTexture)
            {
                texImporter.sRGBTexture = false;
                changed = true;
            }
            if (hasAlpha && !texImporter.alphaIsTransparency)
            {
                texImporter.alphaIsTransparency = true;
                changed = true;
            }
            if (isNormal && flipGreen && !texImporter.flipGreenChannel)
            {
                texImporter.flipGreenChannel = true;
                changed = true;
            }

            if (changed)
            {
                texImporter.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
