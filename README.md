# Unity FBX PBR Importer

**English** | [中文](README_zh-CN.md)

A Unity Editor tool for importing FBX models and their PBR textures, organizing files, creating materials, and wiring texture channels automatically.

## Table of Contents

- [Unity FBX PBR Importer](#unity-fbx-pbr-importer)
  - [Table of Contents](#table-of-contents)
  - [0. What This Plugin Does](#0-what-this-plugin-does)
  - [1. Installation](#1-installation)
  - [2. Prepare Assets Before Import](#2-prepare-assets-before-import)
    - [2.1 Model Names](#21-model-names)
    - [2.2 Texture Names](#22-texture-names)
    - [2.3 Material Slot Names in DCC Apps](#23-material-slot-names-in-dcc-apps)
  - [3. Import Workflow](#3-import-workflow)
    - [3.1 Import Target Folder](#31-import-target-folder)
    - [3.2 Import Methods](#32-import-methods)
    - [3.3 Processing Log](#33-processing-log)
  - [4. What Happens During Import](#4-what-happens-during-import)
  - [5. Filename Rules](#5-filename-rules)
    - [Prefixes](#prefixes)
    - [Auto Add Missing Prefixes](#auto-add-missing-prefixes)
    - [Texture Type Suffixes](#texture-type-suffixes)
  - [6. Filename Normalization](#6-filename-normalization)
  - [7. JSON Presets](#7-json-presets)
  - [8. Shader Configuration](#8-shader-configuration)
    - [Built-In Channels](#built-in-channels)
    - [Texture Toggle Properties](#texture-toggle-properties)
    - [Auto Detect Property Names](#auto-detect-property-names)
  - [9. Custom Texture Properties](#9-custom-texture-properties)
  - [10. Texture Import Settings](#10-texture-import-settings)
  - [11. FAQ](#11-faq)
    - [Textures were not assigned](#textures-were-not-assigned)
    - [Multi-material textures are assigned incorrectly](#multi-material-textures-are-assigned-incorrectly)
    - [The normal map looks inverted](#the-normal-map-looks-inverted)
    - [My original FBX moved](#my-original-fbx-moved)
    - [Auto-detected shader fields look wrong](#auto-detected-shader-fields-look-wrong)

## 0. What This Plugin Does

This plugin helps artists and technical artists reduce repetitive setup work in Unity:

- Import one FBX or batch import a folder of FBX files.
- Search matching textures by model/material names and suffix rules.
- Create Unity materials automatically.
- Assign textures to shader properties.
- Remap FBX material slots to generated materials.
- Adjust common texture import settings.
- Normalize imported asset names.
- Save and load readable JSON presets for filename rules and shader settings.

## 1. Installation

Download this repository and place the `Editor` folder anywhere under your Unity project's `Assets` folder.

Recommended layout:

```text
Assets/YourTools/FBX_PBR_Importer/Editor
```

Open Unity and wait for scripts to compile. Then open:

```text
Tools > FBX PBR Importer
```

## 2. Prepare Assets Before Import

Good naming is the main requirement for reliable automatic matching.

### 2.1 Model Names

Use a clear subject name. Use PascalCase for multi-word subjects instead of underscores.

Recommended static mesh:

```text
SM_SmallHouse.fbx
```

Recommended skeletal mesh:

```text
SKM_Character.fbx
```

The plugin can detect whether an imported FBX contains `SkinnedMeshRenderer`. If it does, it is treated as a Skeletal Mesh; otherwise it is treated as a Static Mesh.

### 2.2 Texture Names

Use this pattern:

```text
T_SubjectName_TextureType.png
```

Example:

```text
T_SmallHouse_BaseColor.png
T_SmallHouse_Metallic.png
T_SmallHouse_Roughness.png
T_SmallHouse_NormalGL.png
T_SmallHouse_AO.png
T_SmallHouse_Emissive.png
```

Matching is case-insensitive. Resolution tags like `2K`, `4K`, and `8K` at the end of the name are ignored during matching.

### 2.3 Material Slot Names in DCC Apps

For multi-material FBX files, the plugin matches textures by FBX material slot names.

Recommended material names in Maya, Blender, or 3ds Max:

```text
M_Body
M_Glass
M_Tire
M_CarWindow
```

Then use matching texture subjects:

```text
T_Body_BaseColor.png
T_Glass_BaseColor.png
T_Tire_Roughness.png
T_CarWindow_BaseColor.png
```

## 3. Import Workflow

Open the plugin panel:

```text
Tools > FBX PBR Importer
```

### 3.1 Import Target Folder

Set where imported assets will be placed.

Default:

```text
Assets/_ImportedFBX
```

Each FBX gets its own subfolder named after the cleaned model subject.

### 3.2 Import Methods

Use either method:

- Drag an FBX file or folder into the drag area.
- Click `Select FBX File to Process`.
- Click `Select Folder for Batch Processing`.

When importing a folder, use `Include Subfolders (Batch Import)` to control recursive FBX scanning.

### 3.3 Processing Log

The log shows what was processed, how many textures were matched, and any warnings or errors.

## 4. What Happens During Import

For each FBX, the plugin:

1. Normalizes the model filename.
2. Creates a target subfolder.
3. Moves project-internal FBX files or copies external FBX files.
4. Detects Static Mesh vs Skeletal Mesh.
5. Adds a missing model prefix if enabled.
6. Searches textures in the source folder and subfolders.
7. Normalizes texture filenames.
8. Adds a missing texture prefix if enabled.
9. Moves or copies matched textures to the target folder.
10. Creates material files using the first configured material prefix.
11. Assigns textures to shader properties.
12. Remaps FBX material slots to generated materials when slots exist.

If no texture is matched, the plugin still creates a material using the configured shader.

## 5. Filename Rules

Open `Filename Filter Settings` to configure naming rules.

### Prefixes

Default values:

```text
Static Mesh Prefix: SM_
Skeletal Mesh Prefix: SKM_ SK_
Texture Prefix: T_ TEX_
Material Prefix: M_ MAT_ Material_
```

Multiple values are separated by spaces. When the plugin needs to add a missing prefix, it uses the first value in that field.

### Auto Add Missing Prefixes

`Auto Add Missing Prefixes` is enabled by default.

When enabled:

- Static meshes without a model prefix get the first Static Mesh prefix.
- Skeletal meshes without a model prefix get the first Skeletal Mesh prefix.
- Textures without a texture prefix get the first Texture prefix.
- Created materials use the first Material prefix.

### Texture Type Suffixes

Default values:

```text
Base Color: _Color _C _BaseColor _Diffuse _Albedo _D _Main _Diff
Metallic: _Metalness _Metallic _M _Metal
Roughness: _Roughness _R _Rough
Normal: _Normal _N _NormalMap _Norm _NRM
Normal (GL): _OpenGL _GL _NormalGL
Normal (DX): _DirectX _D3D _DX _NormalDX
AO: _AO _AmbientOcclusion _Occlusion _A _O
Emissive: _Emissive _Emission _E
```

A matching texture without a recognized type suffix is used as Base Color fallback.

## 6. Filename Normalization

Imported model, texture, and generated material filenames are normalized.

Rules:

- Trim leading/trailing spaces.
- Treat repeated spaces as one space.
- Treat full-width spaces as normal spaces.
- Remove spaces and capitalize the first character after each space.
- Replace unsafe characters `\ / : * ? " < > |` with `_`.

Examples:

```text
Small house.fbx -> SmallHouse.fbx
SM_small house wall.fbx -> SM_smallHouseWall.fbx
T_small house_BaseColor.png -> T_smallHouse_BaseColor.png
M_Body:Glass.mat -> M_Body_Glass.mat
```

## 7. JSON Presets

The plugin keeps current settings as Unity assets internally, but shareable presets are JSON files.

Filename rules:

- `Load Filename Rules JSON Preset`
- `Save Filename Rules JSON Preset`

Shader settings:

- `Load Shader JSON Preset`
- `Save Shader JSON Preset`

JSON presets are readable and suitable for version control or sharing between projects.

## 8. Shader Configuration

Open `Shader Configuration` to choose the shader and property mappings.

### Built-In Channels

Supported built-in channels:

```text
Base Color
Metallic
Roughness
Normal
AO
Emissive
```

Each channel property field can contain multiple shader property names separated by spaces.

Example:

```text
_BaseMap _BaseColor _MainTex
```

When a texture is matched, it is assigned to all listed properties that exist on the material.

### Texture Toggle Properties

Toggle fields also support multiple space-separated property names.

When a texture is matched, every listed toggle property is set to `1`.

Leave a toggle field empty if the shader does not need toggles.

### Auto Detect Property Names

`Auto Detect Property Names` scans the selected shader and fills likely texture channels and toggle properties.

The detector:

- Uses Unity's current shader property API.
- Collects multiple likely properties for the same channel.
- Filters toggle candidates with bool-like words such as `use`, `enable`, `enabled`, `toggle`, `has`, `is`, `active`, and `on`.
- Adds unrecognized texture properties to the custom property list for manual review.

Always review the result for custom shaders.

## 9. Custom Texture Properties

Use `Custom Texture Properties` for shader texture channels outside the common PBR set.

Each row has:

```text
Property Name
Texture Suffixes
```

Both fields must be filled before the custom channel participates in texture matching.

Example:

```text
Property Name: _DetailMask
Texture Suffixes: _DetailMask _Mask
```

Custom channels are included in Shader JSON presets.

## 10. Texture Import Settings

The plugin adjusts import settings for matched built-in texture types:

- Normal maps are set to `Normal Map`.
- If both GL and DX normal maps are found, GL is preferred.
- If only a DX normal map is found, `Flip Green Channel` is enabled.
- Base Color keeps sRGB enabled and enables alpha transparency.
- Metallic, Roughness, AO, and Normal are treated as data textures with sRGB disabled.

Custom texture properties do not automatically change import settings because the plugin cannot reliably infer whether they are color or data maps.

## 11. FAQ

### Textures were not assigned

Check that the texture filename includes the subject name, uses a supported suffix, and is located beside the model or in a subfolder.

### Multi-material textures are assigned incorrectly

The FBX material slot names probably do not match texture subjects. Rename material slots in your DCC app and export again.

### The normal map looks inverted

Use explicit suffixes like `NormalGL` or `NormalDX`. If only a DirectX normal is found, the plugin flips the green channel automatically.

### My original FBX moved

If the source FBX is already inside the Unity project, the plugin moves it into the target folder. External FBX files are copied.

### Auto-detected shader fields look wrong

Auto detection is heuristic. Review the detected fields, remove unrelated properties, and save a JSON preset once the mapping is correct.
