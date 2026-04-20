# Unity FBX PBR Importer

[English](README.md) | **中文**

一个自动（批量）导入 FBX 模型和贴图，并自动配置对应材质的 Unity 插件。

## 0. 该插件能帮你做什么

这个插件会自动完成你平时最花时间的重复工作：

- 批量或单个导入 FBX。
- 自动查找同名（或规则匹配）的贴图。
- 自动创建材质球，并把贴图塞进对应通道。
- 自动把 FBX 的材质槽重定向到新建材质。
- 自动处理贴图导入设置（法线、sRGB、Alpha 等）。

简单理解：你把资源准备好，插件帮你“收纳 + 绑材质 + 连贴图”。

## 1. 安装插件

打包下载这个 Repo，把 `Editor` 文件夹放入项目 `Assets` 目录中的任意位置，等待编译完成。

建议把此插件的所有文件置于一个独立的文件夹。

## 2. 开始前必须做的准备（最重要）

导入成功率主要取决于命名是否规范。先做这 3 件事：

### 2.1 模型命名要清晰

推荐：`SM_主体名.fbx`  
例如：`SM_Small_House.fbx`

插件默认会忽略模型文件名中的特定前缀（如 `SM_`、`SKM_`），并把 `Small_House` 当作主体名。

### 2.2 贴图命名要带“主体名 + 类型后缀”

推荐格式：`T_主体名_类型后缀.png`

例如（以 `Small_House` 为主体）：

- `T_Small_House_BaseColor.png`
- `T_Small_House_Metallic.png`
- `T_Small_House_Roughness.png`
- `T_Small_House_NormalGL.png`
- `T_Small_House_AO.png`
- `T_Small_House_Emissive.png`

提示：文件名大小写不敏感；`2K/4K` 这类分辨率后缀会被自动忽略。

### 2.3 在 3D 软件里把材质名命名好（多材质模型必看）

如果一个 FBX 有多个材质槽，插件会优先按“材质槽名称”找贴图。

建议在 Maya/Blender/Max 中把材质命名为：

- `M_Body`
- `M_Glass`
- `M_Tire`

然后贴图对应命名：

- `T_Body_BaseColor`
- `T_Glass_BaseColor`
- `T_Tire_Roughness`

插件默认会忽略特定材质名前缀（`M_`、`MAT_`、`Material_`），用后半段作为匹配主体。

## 3. 模型、贴图导入方法

打开插件面板：`Tools > FBX PBR Importer`

### 3.1 设置导入目标目录（Import Target Folder）

- 作用：指定导入后资源放到哪里。
- 默认：`Assets/ImportedFBX`
- 可点 `Browse` 选择项目内目录。

### 3.2 开始导入

你可以在以下两种导入方式中任选其一：

#### 拖拽导入

直接拖拽到UI上的指定区域：

- 一个 FBX 文件
- 一个包含 FBX 的文件夹

支持拖项目内资源（可用于整理项目内资产），也支持拖入 Windows 资源管理器里的文件。

#### 文件浏览器导入

点击任意按钮：

- `Select FBX File to Process`  
  手动选单个 FBX。
- `Select Folder for Batch Processing`  
  手动选一个目录做批量导入。

> 使用文件夹批量导入时，可通过勾选/取消勾选 `Include Subfolders (Batch Import)` 设置是否扫描子文件夹。

### 3.3 处理日志（Processing Log）

- 会显示每个模型和贴图的处理结果。
- 失败原因（例如找不到贴图）也会在这里看到。
- `Clear Log` 可清空日志。

## 4. 导入后插件具体做了什么

以每个 FBX 为单位，插件会：

1. 在目标目录下创建子文件夹（名称来自模型主体名）。
2. 处理 FBX：
   - 项目内 FBX：移动到目标子文件夹。
   - 外部 FBX：复制到目标子文件夹。
3. 在源目录及子目录搜索贴图并匹配类型。
4. 把匹配到的贴图也移动/复制到目标子文件夹。
5. 创建材质 `M_主体名`（或 `M_材质名`）。
6. 把贴图自动填入 Shader 的对应通道。
7. 若 FBX 有材质槽，自动做 Remap 到新材质。

## 5. 默认支持的贴图类型后缀

- Base Color：`_Color _C _BaseColor _Diffuse _Albedo _D _Main _Diff`
- Metallic：`_Metalness _Metallic _M _Metal`
- Roughness：`_Roughness _R _Rough`
- Normal：`_Normal _N _NormalMap _Norm _NRM`
- Normal(GL)：`_OpenGL _GL _NormalGL`
- Normal(DX)：`_DirectX _D3D _DX _NormalDX`
- AO：`_AO _AmbientOcclusion _Occlusion _A _O`
- Emissive：`_Emissive _Emission _E`

无类型后缀但命中主体名的贴图，会被当作 Base Color 兜底使用。

## 6. 文件名过滤设置（Filename Filter Settings）

如果你的项目有特定的资产命名规则，可以在这个面板改插件识别的前后缀：

- 模型前缀
- 贴图前缀
- 材质前缀
- 各类贴图后缀

多个规则用空格分隔。

## 7. 着色器配置（Shader Configuration）

插件默认使用的 Shader 为 `Universal Render Pipeline/Autodesk Interactive/AntodeskInteractive` 。
如果你不是用默认 Shader，可以在这里改：

- 使用哪个 Shader
- BaseColor/Metallic/Roughness/Normal/AO/Emissive 对应属性名
- 各贴图开关变量名（留空则不设置开关）

支持：

- `Load Shader Preset` 读取预设
- `Save Shader Preset` 保存预设

## 8. 插件自动调整的贴图导入设置

- 法线贴图自动设为 `Normal Map`。
- 若同时找到 GL 和 DX 法线贴图，则优先使用 GL 版本。
- 若只有 DX 法线：自动开启 `Flip Green Channel`。
- BaseColor 保持颜色纹理（sRGB 开），并开启 `Alpha Transparency`。
- BaseColor 以外（Metallic/Roughness/AO/Normal）按数据贴图处理（sRGB 关）。

## 9. 美术资产导出时的实用建议

- 一个模型一个清晰主体名，全套贴图都用同一个主体名。
- 多材质模型时，先在 DCC 里把材质槽命名统一，再导出 FBX。
- 贴图尽量放在模型旁边或其子目录，方便插件搜索。
- 如果法线贴图为 DirectX 标准，则在文件名后缀中标注 `NormalDX`。
- 团队统一一套前后缀规则，避免每个人各写各的。

## 10. 常见问题

### Q1：导入后没自动挂贴图

先检查：

- 贴图文件名里有没有主体名。
- 类型后缀是否在规则里。
- 是否放在模型目录或子目录。

### Q2：多材质模型贴图乱配

通常是材质槽命名和贴图主体名对不上。  
请在 3D 软件里先统一材质名，再重新导出 FBX。

### Q3：法线看起来反了

检查是否用了 DX 法线但没标注后缀。  
建议明确命名 `NormalGL` 或 `NormalDX`。

### Q4：为什么原来项目里的 FBX 不见了

如果 FBX 本来就在 Unity 项目里，插件会“移动”到目标目录，不是复制。
