# Unity FBX PBR Importer

[English](README.md) | **中文**

一个用于自动导入 FBX 模型和 PBR 贴图、整理文件、创建材质并自动连接贴图通道的 Unity Editor 工具。

## 目录

- [Unity FBX PBR Importer](#unity-fbx-pbr-importer)
  - [目录](#目录)
  - [0. 该插件能帮你做什么](#0-该插件能帮你做什么)
  - [1. 安装插件](#1-安装插件)
  - [2. 导入前准备](#2-导入前准备)
    - [2.1 模型命名](#21-模型命名)
    - [2.2 贴图命名](#22-贴图命名)
    - [2.3 DCC 软件里的材质槽命名](#23-dcc-软件里的材质槽命名)
  - [3. 导入流程](#3-导入流程)
    - [3.1 Import Target Folder](#31-import-target-folder)
    - [3.2 开始导入](#32-开始导入)
    - [3.3 Processing Log](#33-processing-log)
  - [4. 导入后插件会做什么](#4-导入后插件会做什么)
  - [5. 文件名规则](#5-文件名规则)
    - [前缀](#前缀)
    - [Auto Add Missing Prefixes](#auto-add-missing-prefixes)
    - [贴图类型后缀](#贴图类型后缀)
  - [6. 文件名规范化](#6-文件名规范化)
  - [7. JSON 预设](#7-json-预设)
  - [8. Shader Configuration](#8-shader-configuration)
    - [内置通道](#内置通道)
    - [贴图开关变量](#贴图开关变量)
    - [Auto Detect Property Names](#auto-detect-property-names)
  - [9. Custom Texture Properties](#9-custom-texture-properties)
  - [10. 贴图导入设置](#10-贴图导入设置)
  - [11. 常见问题](#11-常见问题)
    - [导入后没有自动挂贴图](#导入后没有自动挂贴图)
    - [多材质模型贴图乱配](#多材质模型贴图乱配)
    - [法线看起来反了](#法线看起来反了)
    - [原来的 FBX 为什么移动了](#原来的-fbx-为什么移动了)
    - [自动检测到的 Shader 字段不准确](#自动检测到的-shader-字段不准确)

## 0. 该插件能帮你做什么

这个插件用于减少美术和 TA 在 Unity 中重复设置资源的时间：

- 单个导入或批量导入 FBX。
- 根据模型名、材质名和后缀规则自动查找贴图。
- 自动创建 Unity 材质。
- 自动把贴图填入 Shader 属性。
- 自动把 FBX 材质槽 remap 到生成的材质。
- 自动调整常见贴图导入设置。
- 自动规范化导入后的资源文件名。
- 使用可读的 JSON 文件保存/读取命名规则和 Shader 配置预设。

## 1. 安装插件

下载本仓库，把 `Editor` 文件夹放到 Unity 项目的 `Assets` 目录下任意位置。

推荐目录结构：

```text
Assets/YourTools/FBX_PBR_Importer/Editor
```

等待 Unity 编译完成后，从这里打开插件：

```text
Tools > FBX PBR Importer
```

## 2. 导入前准备

自动匹配是否准确，主要取决于命名是否清晰。主体名中的多个单词推荐使用 PascalCase，不要用下划线分隔。

### 2.1 模型命名

推荐静态模型：

```text
SM_SmallHouse.fbx
```

推荐骨骼蒙皮模型：

```text
SKM_Character.fbx
```

插件会检测导入后的 FBX 中是否存在 `SkinnedMeshRenderer`。如果存在，则视为 Skeletal Mesh；否则视为 Static Mesh。

### 2.2 贴图命名

推荐格式：

```text
T_主体名_贴图类型.png
```

示例：

```text
T_SmallHouse_BaseColor.png
T_SmallHouse_Metallic.png
T_SmallHouse_Roughness.png
T_SmallHouse_NormalGL.png
T_SmallHouse_AO.png
T_SmallHouse_Emissive.png
```

匹配不区分大小写。文件名末尾的 `2K`、`4K`、`8K` 等分辨率标记会在匹配时自动忽略。

### 2.3 DCC 软件里的材质槽命名

如果 FBX 有多个材质槽，插件会按 FBX 材质槽名查找对应贴图。

建议在 Maya、Blender、3ds Max 中使用这类材质名：

```text
M_Body
M_Glass
M_Tire
M_CarWindow
```

对应贴图命名：

```text
T_Body_BaseColor.png
T_Glass_BaseColor.png
T_Tire_Roughness.png
T_CarWindow_BaseColor.png
```

## 3. 导入流程

打开插件面板：

```text
Tools > FBX PBR Importer
```

### 3.1 Import Target Folder

设置导入后的资源放在哪里。

默认：

```text
Assets/_ImportedFBX
```

每个 FBX 会创建一个独立子文件夹，子文件夹名来自清理后的模型主体名。

### 3.2 开始导入

可以使用任意方式：

- 把一个 FBX 或一个文件夹拖到面板拖拽区域。
- 点击 `Select FBX File to Process`。
- 点击 `Select Folder for Batch Processing`。

批量导入文件夹时，使用 `Include Subfolders (Batch Import)` 控制是否扫描子文件夹。

### 3.3 Processing Log

日志会显示处理了哪些模型、匹配到多少贴图，以及警告和错误信息。

## 4. 导入后插件会做什么

对每个 FBX，插件会：

1. 规范化模型文件名。
2. 创建目标子文件夹。
3. 移动项目内 FBX，或复制项目外 FBX。
4. 判断 Static Mesh / Skeletal Mesh。
5. 若开启自动补前缀，则为缺少前缀的模型补前缀。
6. 在源目录及子目录中搜索贴图。
7. 规范化贴图文件名。
8. 若开启自动补前缀，则为缺少前缀的贴图补前缀。
9. 把匹配到的贴图移动/复制到目标目录。
10. 使用配置中的第一个材质前缀创建材质。
11. 把贴图写入 Shader 属性。
12. 如果 FBX 有材质槽，则 remap 到生成材质。

即使没有匹配到任何贴图，插件也会创建材质，并使用当前配置的 Shader。

## 5. 文件名规则

在 `Filename Filter Settings` 中可以配置命名规则。

### 前缀

默认值：

```text
Static Mesh Prefix: SM_
Skeletal Mesh Prefix: SKM_ SK_
Texture Prefix: T_ TEX_
Material Prefix: M_ MAT_ Material_
```

多个值用空格分隔。当插件需要自动补前缀时，会使用该字段中的第一个值。

### Auto Add Missing Prefixes

`Auto Add Missing Prefixes` 默认开启。

开启后：

- 静态模型缺少模型前缀时，补第一个 Static Mesh 前缀。
- 骨骼蒙皮模型缺少模型前缀时，补第一个 Skeletal Mesh 前缀。
- 贴图缺少贴图前缀时，补第一个 Texture 前缀。
- 创建材质时，使用第一个 Material 前缀。

### 贴图类型后缀

默认值：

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

如果贴图命中了主体名，但没有识别出类型后缀，会作为 Base Color 兜底使用。

## 6. 文件名规范化

导入后的模型、贴图和自动创建的材质文件名都会被规范化。

规则：

- 去掉文件名前后空格。
- 连续多个空格按一个空格处理。
- 全角空格按普通空格处理。
- 移除空格，并把空格后的首个字符转为大写。
- 将高风险字符 `\ / : * ? " < > |` 替换为 `_`。

示例：

```text
Small house.fbx -> SmallHouse.fbx
SM_small house wall.fbx -> SM_smallHouseWall.fbx
T_small house_BaseColor.png -> T_smallHouse_BaseColor.png
M_Body:Glass.mat -> M_Body_Glass.mat
```

## 7. JSON 预设

插件内部仍使用 Unity asset 保存当前配置，但用于分享和编辑的预设是 JSON 文件。

命名规则：

- `Load Filename Rules JSON Preset`
- `Save Filename Rules JSON Preset`

Shader 配置：

- `Load Shader JSON Preset`
- `Save Shader JSON Preset`

JSON 文件可读，适合放进版本库或在项目之间共享。

## 8. Shader Configuration

在 `Shader Configuration` 中可以选择 Shader 并配置属性映射。

### 内置通道

支持的内置通道：

```text
Base Color
Metallic
Roughness
Normal
AO
Emissive
```

每个通道属性字段都可以填写多个 Shader 属性名，用空格分隔。

示例：

```text
_BaseMap _BaseColor _MainTex
```

当匹配到贴图时，插件会把贴图挂到该字段列出的所有有效属性上。

### 贴图开关变量

贴图开关字段同样支持多个空格分隔的属性名。

匹配到贴图后，插件会把所有有效开关属性设置为 `1`。

如果 Shader 不需要开关，留空即可。

### Auto Detect Property Names

`Auto Detect Property Names` 会扫描当前 Shader，并尝试自动填入贴图属性和开关变量。

检测逻辑会：

- 使用 Unity 当前推荐的 Shader 属性 API。
- 为同一个通道收集多个疑似属性。
- 使用 `use`、`enable`、`enabled`、`toggle`、`has`、`is`、`active`、`on` 等词过滤开关变量。
- 把无法识别为内置通道的贴图属性加入自定义属性列表，供用户判断。

自定义 Shader 的自动检测结果仍然需要人工检查。

## 9. Custom Texture Properties

`Custom Texture Properties` 用于配置 PBR 常见通道以外的自定义贴图通道。

每一行包含：

```text
Property Name
Texture Suffixes
```

两项都非空时，该自定义通道才会参与贴图匹配。

示例：

```text
Property Name: _DetailMask
Texture Suffixes: _DetailMask _Mask
```

自定义通道会被保存到 Shader JSON 预设中。

## 10. 贴图导入设置

插件会自动调整已匹配的内置贴图类型：

- 法线贴图设置为 `Normal Map`。
- 同时找到 GL 和 DX 法线时，优先使用 GL。
- 只找到 DX 法线时，自动开启 `Flip Green Channel`。
- Base Color 保持 sRGB 开启，并开启 Alpha Transparency。
- Metallic、Roughness、AO、Normal 按数据贴图处理，关闭 sRGB。

自定义贴图通道不会自动修改 Import Settings，因为插件无法可靠判断它是颜色贴图还是数据贴图。

## 11. 常见问题

### 导入后没有自动挂贴图

检查贴图文件名是否包含主体名、后缀是否在规则里、贴图是否在模型旁边或其子目录中。

### 多材质模型贴图乱配

通常是 FBX 材质槽名和贴图主体名对不上。请在 DCC 软件里统一材质槽命名后重新导出。

### 法线看起来反了

建议明确使用 `NormalGL` 或 `NormalDX` 后缀。若只找到 DirectX 法线，插件会自动翻转绿色通道。

### 原来的 FBX 为什么移动了

如果源 FBX 已经在 Unity 项目内，插件会把它移动到目标目录。项目外 FBX 会被复制。

### 自动检测到的 Shader 字段不准确

自动检测是启发式规则。请手动检查检测结果，移除无关属性，并在确认后保存为 JSON 预设。
