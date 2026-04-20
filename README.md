# Unity FBX PBR Importer

**English** | [中文](README_zh-CN.md)

A Unity plugin that automatically imports FBX models and textures (single or batch), then configures matching materials.

## 0. What This Plugin Can Do for You

This plugin automates the repetitive tasks that usually take the most time:

- Import FBX files in batch or one by one.
- Automatically find matching textures by name (or by naming rules).
- Automatically create materials and assign textures to the correct channels.
- Automatically remap FBX material slots to newly created materials.
- Automatically adjust texture import settings (normal map, sRGB, alpha, etc.).

In simple terms: you prepare the assets, and the plugin handles organization, material setup, and texture linking.

## 1. How to Install the Plugin

Download this repository, and place the `Editor` folder and its contents at any location in your project's `Assets` directory.

It's recommended to place this plugin and all its related files in a dedicated folder.

## 2. What You Must Prepare Before Importing (Most Important)

Import success mostly depends on clean naming. Do these 3 things first.

### 2.1 Use Clear Model Names

Recommended: `SM_SubjectName.fbx`  
Example: `SM_Small_House.fbx`

By default, the plugin ignores specific model filename prefixes (such as `SM_`, `SKM_`) and uses `Small_House` as the subject name.

### 2.2 Include “Subject + Type Suffix” in Texture Names

Recommended format: `T_Subject_TextureTypeSuffix.png`

Example (subject = `Small_House`):

- `T_Small_House_BaseColor.png`
- `T_Small_House_Metallic.png`
- `T_Small_House_Roughness.png`
- `T_Small_House_NormalGL.png`
- `T_Small_House_AO.png`
- `T_Small_House_Emissive.png`

Tip: matching is case-insensitive; resolution suffixes like `2K/4K` are automatically ignored.

### 2.3 Name Materials Properly in Your 3D Software (Important for Multi-Material Models)

If an FBX has multiple material slots, the plugin will prioritize matching textures by material slot name.

Recommended material names in Maya/Blender/3ds Max:

- `M_Body`
- `M_Glass`
- `M_Tire`

Then name textures accordingly:

- `T_Body_BaseColor`
- `T_Glass_BaseColor`
- `T_Tire_Roughness`

By default, the plugin ignores specific material name prefixes (`M_`, `MAT_`, `Material_`) and uses the remaining part as the matching subject.

## 3. How to Import Models and Textures

Open the plugin panel: `Tools > FBX PBR Importer`

### 3.1 Set the Import Target Folder

- Purpose: where imported assets will be placed.
- Default: `Assets/ImportedFBX`
- Click `Browse` to choose a folder inside the project.

### 3.2 Start Importing

You can use either of these two methods:

#### Drag-and-Drop Import

Drag directly into the designated area in the UI:

- one FBX file
- one folder containing FBX files

You can drag assets from inside the Unity project (useful for reorganizing existing assets), or drag files from Windows File Explorer.

#### File Browser Import

Click either button:

- `Select FBX File to Process`  
  Manually select a single FBX.
- `Select Folder for Batch Processing`  
  Manually select a folder for batch import.

> When using folder batch import, use `Include Subfolders (Batch Import)` to enable or disable subfolder scanning.

### 3.3 Processing Log

- Shows processing results for each model and texture.
- Failure reasons (for example, texture not found) are shown here.
- Click `Clear Log` to clear the log.

## 4. What the Plugin Does After Import

For each FBX, the plugin will:

1. Create a subfolder in the target directory (named after the model subject).
2. Handle the FBX:
   - FBX already inside the project: move it to the target subfolder.
   - External FBX: copy it to the target subfolder.
3. Search textures in the source folder and its subfolders, and match texture types.
4. Move/copy matched textures into the target subfolder.
5. Create material `M_SubjectName` (or `M_MaterialName`).
6. Automatically assign textures to corresponding shader channels.
7. If the FBX has material slots, automatically remap those slots to new materials.

## 5. Default Supported Texture Type Suffixes

- Base Color: `_Color _C _BaseColor _Diffuse _Albedo _D _Main _Diff`
- Metallic: `_Metalness _Metallic _M _Metal`
- Roughness: `_Roughness _R _Rough`
- Normal: `_Normal _N _NormalMap _Norm _NRM`
- Normal (GL): `_OpenGL _GL _NormalGL`
- Normal (DX): `_DirectX _D3D _DX _NormalDX`
- AO: `_AO _AmbientOcclusion _Occlusion _A _O`
- Emissive: `_Emissive _Emission _E`

A texture that matches the subject but has no type suffix will be used as a Base Color fallback.

## 6. Filename Filter Settings

If your project uses specific naming conventions, you can change recognized prefixes/suffixes in this panel:

- model prefixes
- texture prefixes
- material prefixes
- suffixes for each texture type

Separate multiple rules with spaces.

## 7. Shader Configuration

The plugin’s default shader is `Universal Render Pipeline/Autodesk Interactive/AntodeskInteractive`.
If you are not using the default shader, configure these items here:

- which shader to use
- property names for BaseColor/Metallic/Roughness/Normal/AO/Emissive
- texture toggle variable names for each channel (leave empty to skip toggles)

Supported actions:

- `Load Shader Preset`
- `Save Shader Preset`

## 8. Texture Import Settings Automatically Applied by the Plugin

- Normal textures are automatically set to `Normal Map`.
- If both GL and DX normal maps are found, GL is preferred.
- If only a DX normal map is found, `Flip Green Channel` is enabled automatically.
- BaseColor keeps color mode (sRGB on) and enables `Alpha Transparency`.
- Non-BaseColor textures (Metallic/Roughness/AO/Normal) are treated as data textures (sRGB off).

## 9. Practical Export Tips for Art Assets

- Use one clear subject name per model, and use the same subject for all related textures.
- For multi-material models, standardize material slot names in your DCC tool before exporting FBX.
- Keep textures next to the model or in its subfolders for easier searching.
- If a normal map follows DirectX convention, mark it with the `NormalDX` suffix.
- Keep one shared naming rule set across the team.

## 10. FAQ

### Q1: Textures were not assigned automatically after import

Check:

- whether texture filenames contain the subject name.
- whether the type suffix is included in your rules.
- whether textures are located in the model folder or its subfolders.

### Q2: Multi-material textures are assigned incorrectly

Usually material slot names do not match texture subjects.  
Please unify material names in your 3D software and re-export the FBX.

### Q3: Normal map looks inverted

Check whether a DX normal map is used without a proper suffix.  
It is recommended to name it explicitly as `NormalGL` or `NormalDX`.

### Q4: Why did my original FBX disappear from its old location

If the FBX was already inside the Unity project, the plugin moves it to the target folder instead of copying it.
