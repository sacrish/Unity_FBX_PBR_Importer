using UnityEngine;

[System.Serializable]
public class FbxImporterSettings : ScriptableObject
{
    public string prefixStaticModel = "SM_";
    public string prefixSkeletalModel = "SKM_ SK_";
    public string prefixTex = "T_ TEX_";
    public string prefixMat = "M_ MAT_ Material_";
    public bool autoAddMissingPrefixes = true;

    public string suffixBaseColor = "_Color _C _BaseColor _Diffuse _Albedo _D _Main _Diff";
    public string suffixMetal = "_Metalness _Metallic _M _Metal";
    public string suffixRough = "_Roughness _R _Rough";
    public string suffixNormal = "_Normal _N _NormalMap _Norm _NRM";
    public string suffixNormalGL = "_OpenGL _GL _NormalGL";
    public string suffixNormalDX = "_DirectX _D3D _DX _NormalDX";
    public string suffixAO = "_AO _AmbientOcclusion _Occlusion _A _O";
    public string suffixEmissive = "_Emissive _Emission _E";
}
