using UnityEngine;

[System.Serializable]
public class ShaderImporterConfig : ScriptableObject
{
    public string shaderName = "Universal Render Pipeline/Autodesk Interactive/AutodeskInteractive";

    // Channel property names
    public string propBaseColor = "_MainTex";
    public string propMetallic = "_MetallicGlossMap";
    public string propRoughness = "_SpecGlossMap";
    public string propNormal = "_BumpMap";
    public string propAO = "_OcclusionMap";
    public string propEmissive = "_EmissionMap";

    // Texture toggle property names
    public string switchBaseColor = "_UseColorMap";
    public string switchMetallic = "_UseMetallicMap";
    public string switchRoughness = "_UseRoughnessMap";
    public string switchNormal = "_UseNormalMap";
    public string switchAO = "_UseAoMap";
    public string switchEmissive = "_UseEmissiveMap";
}
