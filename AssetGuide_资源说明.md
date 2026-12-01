# Assets 资源说明

更新：2026-12-01 · Unity 6000.3.7f1 · bishe2

本版替代前版目录说明。此次在已有记录基础上完成剩余一级目录归类，并修正迁移所需的路径字符串；没有重新做全项目依赖审计。

## 实际一级目录

```text
Assets/
├─ Art_游戏美术/
├─ Characters_角色/
├─ Gameplay_游戏功能/
├─ Legacy_历史资源/
├─ Scenes_场景/
├─ Shared_共享资源/
├─ ThirdParty_第三方资源/
├─ Tools_自制工具/
├─ Settings/                 # 按用户要求原位保留
├─ Settings_from_bishe/      # 按用户要求原位保留
└─ URPDefaultResources/      # 按用户要求原位保留
```

根目录另保留已知加载失败的 `New Terrain_from_bishe.asset` 及其 `.meta`，沿用“不处理该地形”的要求。其余原一级目录均已实际迁移；普通资源引用不再是原位保留理由。

## 本轮边界与验证

- 用户已明确允许列出的老师及组员受保护资源仅迁移路径；文件内容、GUID、`.meta` 均校验未变，没有修改受保护代码。
- Settings 和渲染管线配置保持原位。构建场景移动后，`EditorBuildSettings` 仅同步了场景路径，启用状态、GUID、输入配置等未变。
- 31 次文件路径修正涉及工具代码、Shader 路径和生成资产中保存的资源路径；修改明细已保存。没有更改算法、Shader 名称、资源文件名或导入设置。
- 7,577 个资源/元数据文件校验通过；4,095 项 GUID 映射校验通过；最后一次增量编译退出码 0。
- 无资源删除、包内容合并或 Library 重建。空目录通过 MoveAsset 归档，原目录 `.meta` 也被保留。

## 原一级目录逐项去向

下列路径均相对于 `Assets/`。

| 原目录 | 当前实际归属 | 处理说明 |
|---|---|---|
| `机器人` | `Characters_角色/Robot_机器人/Main_主体与动画` | 模型、动画、预制体、材质、玻璃 Shader、测试控制脚本整体保留；受保护文件仅移动 |
| `脚本` | `Gameplay_游戏功能/Player_玩家功能` | 按相机、移动、抓取、瞄准拆分；README 放入 Documentation_来源说明；外层空壳归 Legacy |
| `bishe` | `Scenes_场景/Test_测试场景`、`Legacy_历史资源/Bishe_旧工程` | 测试抓取场景归测试；xiexie 场景放入 Scenes_待确认场景；残留目录壳归 DirectoryRemnants_目录遗留 |
| `BougainvilleaStudio` | `Tools_自制工具/Bougainvillea_三角梅/Generated_生成资源` | 生成材质与工具本体集中管理，代码输出路径同步修改 |
| `StylizedTreeStudio` | `Tools_自制工具/StylizedTrees_风格化植物/Data_资源与成果` | Generated、UserDefaults 保持内部结构，工具路径及保存的来源路径同步修改 |
| `GAFA` | `Tools_自制工具/GAFA_场景美术` | 编辑器、运行脚本、模型、贴图、材质、Shader、导出资源整套迁移，固定路径已修正 |
| `GeneratedRoadMeshes` | `Tools_自制工具/Roads_道路生成/Generated_生成网格` | 网格与道路工具集中，输出路径已修正 |
| `DeathStrandingScan` | `Gameplay_游戏功能/Scan_扫描/DeathStrandingScan` | 数据、脚本、预制体、Shader、视觉资源整套迁移，受保护代码不改内容 |
| `MyVegetation` | `ThirdParty_第三方资源/Modified_改造素材包/GaiaVegetation_盖亚植被` | 原 Procedural Worlds 素材分支放入 Source_源素材，保留内部结构；Repaired 放入 Repaired_修复成果；外层空壳归 Legacy |
| `TerrainGrassRepair` | 上述 GaiaVegetation 下 `TerrainGrass_地形草成果` | 原 Generated 内容整体保留，不混并到其他成果 |
| `NavMeshProject` | 见下方旧工程拆分表 | 真正素材包保持整体，示例脚本、地形、材质和旧工程配置分别归类 |
| `PolygonNatureBiomes` | `ThirdParty_第三方资源/ArtPacks_美术素材包/PolygonNatureBiomes` | 本轮迁移成功，PNB_Core 与 PNB_Meadow_Forest 内部结构保持不变 |
| `Procedural Worlds` | `ThirdParty_第三方资源/Functional_功能插件/ProceduralWorlds_程序世界` | Frameworks 与 Packages - Install 整体迁移，源码固定路径同步修正 |
| `Starter Assets` | `ThirdParty_第三方资源/Functional_功能插件/StarterAssets_角色控制` | 保持包内 Editor、Runtime、Sample、TutorialInfo 结构，受保护输入和控制脚本内容未改 |
| `VolumetricLightBeamPackage` | `ThirdParty_第三方资源/Functional_功能插件/VolumetricLight_体积光` | 整包迁移；安装器寻找其他体积光安装位置的字符串不属于本包自身路径，未擅自更改 |
| `Scenes` | `Scenes_场景/Main_正式场景` | SampleScene 是当前构建入口，构建场景路径已同步 |
| `TutorialInfo` | `Legacy_历史资源/Templates_工程模板/Current_当前模板/TutorialInfo` | 与同组 Readme.asset 配套，布局和说明资源路径同步修改 |
| `TutorialInfo_from_bishe` | `Legacy_历史资源/Templates_工程模板/Imported_旧工程模板/TutorialInfo_from_bishe` | 与 Readme_from_bishe.asset 配套，原有布局目标关系不变 |
| `Editor` | `Legacy_历史资源/DirectoryShells_保留目录/Editor` | 原目录为空，仅归档目录及元数据，没有删除 |
| `Settings` | 原位 | 用户明确要求保留，包含 PC_Renderer 等当前渲染配置 |
| `Settings_from_bishe` | 原位 | 用户明确要求渲染配置原位保留，未混入当前配置 |
| `URPDefaultResources` | 原位 | 用户明确要求原位保留 |
| `Art_游戏美术` | 原分类目录 | 继续收纳拆分出的旧地形和材质 |
| `Characters_角色` | 原分类目录 | 机器人主体与既有 BodyUpdate_体型修正集中到 Robot_机器人 |
| `Tools_自制工具` | 原分类目录 | 植物插件、道路、GAFA 本体与配套成果集中 |
| `ThirdParty_第三方资源` | 原分类目录 | 美术素材、改造素材、功能插件按内容分组，包内结构保持 |
| `Scenes_场景` | 原分类目录 | 增加正式构建场景与获准迁移的测试场景 |

### NavMeshProject 的实际拆分

| 原内容 | 当前路径 |
|---|---|
| `Assets/PureNature` 整套素材及配套环境脚本 | `ThirdParty_第三方资源/ArtPacks_美术素材包/PureNature_自然环境/Package_素材包` |
| `Assets/Tree_Textures` | 同一 PureNature_自然环境 下的 `Textures_配套贴图` |
| `Assets/Scripts` 中 Player、PlayerController | `Gameplay_游戏功能/Movement_移动/LegacyNav_旧工程移动` |
| `Assets/ArtRes` 中材质 | `Art_游戏美术/Materials_公共材质/LegacyNav_旧工程材质` |
| Assets 下 TerrainData、New Terrain、NewBrush 等散文件 | `Art_游戏美术/Terrain_地形/LegacyNav_旧工程地形` |
| 嵌套 Packages、ProjectSettings、UserSettings 及剩余目录结构 | `Legacy_历史资源/NavMeshProject_旧工程` |

Legacy 中的嵌套配置仅作为历史文件保留，没有应用到当前项目。PureNature 的 15 个近期修改材质按授权仅移动，内容与 `.meta` 未改。

## 模块内容、关联与卸载边界

以下仅供以后评估卸载，不是可直接执行的删除清单。本轮没有重做全项目反向引用审计；未来卸载前仍须检查场景、预制体及其他模块的实际使用方。

### 玩家与扫描功能

`Gameplay_游戏功能/Player_玩家功能` 内：

- `Camera_相机`：CameraPlane、MoveCamera。
- `Movement_移动`：PlayerMovement。
- `Interaction_交互`：DragRigidbody。
- `Aim_瞄准`：ThirdPersonAimController、ThirdPersonAimCrosshair。
- `Documentation_来源说明`：原 FPS_Base 的 README，保留来源与署名说明。

瞄准模块关联 StarterAssetsInputs、ThirdPersonController、Cinemachine、抓取脚本和机器人姿态组件；不能只删除瞄准控制器而忽略场景组件及准星。扫描模块在 `Scan_扫描/DeathStrandingScan`，需共同检查其数据、预制体、Shader 和视觉资源，不能只处理 Scripts。`Movement_移动/LegacyNav_旧工程移动` 是旧工程示例，不与玩家主模块强行合并。

### 角色

- `Characters_角色/Robot_机器人/Main_主体与动画` 与 `BodyUpdate_体型修正` 集中保存主体、动画、材质、修正网格、Avatar 和 RobotArmPoseGuard。卸载须共同核查这些资源与玩家控制器的使用方。
- `Girl_女孩` 保存女孩 FBX、纹理及控制器；`Cat_猫` 保存模型与图集。各自整套核查，不以文件少就判定可删。
- 第三方 Cute Robot 05 仍在 `ThirdParty_第三方资源/ArtPacks_美术素材包/Simiyaworks`，它与自制机器人、Starter Assets 示例角色不是同一套资源。包内 Shared Resources 不等于全项目公共资源。
- 本次仍未确认大鹅的具体资源入口，不建立猜测性分类。

### 自制工具与成果

| 工具目录 | 本体、配套、成果 | 未来卸载时必须区分 |
|---|---|---|
| `Tools_自制工具/Bougainvillea_三角梅` | Editor；Runtime_运行与配套 中的 BGS 类型、Shader、纹理；Generated_生成资源 下的 GeneratedMaterials | 卸载编辑器不等于可以删除运行类型、Shader 和材质；已有植物预制体/网格可能继续依赖它们 |
| `Tools_自制工具/StylizedTrees_风格化植物` | Editor；Runtime_运行与配套 中的运行类型、Shader、模板；Data_资源与成果 下的 Generated 和 UserDefaults | 已生成植物可能依赖 STS 类型、网格容器、Shader；生成数据里的资源路径已随本轮迁移更新 |
| `Tools_自制工具/Roads_道路生成` | Editor 与 Generated_生成网格 | 场景道路仍使用的网格和材质须保留；Unity Splines 不作为工具私有依赖自动卸载 |
| `Tools_自制工具/Buildings_建筑碰撞` | 碰撞生成 Editor 工具 | 建筑模型、预制体和已有碰撞体不是工具安装文件 |
| `Tools_自制工具/Vegetation_植被工具` | 批量植被工具、GaiaVegetationAutoFixV2 | 输出改为 ThirdParty 下的 GaiaVegetation/Repaired_修复成果；原始素材、修复成果、地形原型引用须分别核查 |
| `Tools_自制工具/GAFA_场景美术` | Editor、Scripts、Materials、Meshes、Shaders、Textures、Exports_导出资源 | 同模块集中管理；其他场景使用的模型、贴图、材质不能随编辑器一起删除 |

历史上默认纹理/模板的某些字符串目标与旧工程实际资源位置不一致，本轮只按迁移映射修正路径前缀，没有扩展为历史缺失资源修复或改变默认行为。

### 第三方与改造素材

- `ArtPacks_美术素材包` 中 Ruins、PostApo、Polytope Studio、BK、GabrielAguiarProductions、Simiyaworks、PolygonNatureBiomes、PureNature 按各自内容管理。Resources、Editor、示例代码、材质与纹理保留包内结构。
- `Imported_原工程导入/Polytope Studio` 是独立旧工程副本，未与同名包合并；不能按名字相同直接去重。
- `Modified_改造素材包/GaiaVegetation_盖亚植被` 区分 Source_源素材、Repaired_修复成果、TerrainGrass_地形草成果；Source 内部的第三方目录结构未拆散。
- `Functional_功能插件` 中 ProceduralWorlds、StarterAssets、VolumetricLight 各自整体管理。程序世界框架与 Gaia 植被美术是不同模块，不能按相同厂商名称一并卸载。
- 已有依赖抽样确认自制资产会使用 BK Shader/苔藓法线、PureNature 树干贴图、Gaia 植被素材及 BGS/STS Shader。归类成功不意味着这些来源包已无外部使用方。

### Art、Shared、Scenes、Legacy

- Art 中建筑、雕塑、石头、道具按已有分类保留；自制植物的专属材质、贴图、预制体和生成网格集中在 `Vegetation_植物/Custom_自制植物`。同名网格不同 GUID 的版本不合并。
- Art 剩余 UnityMaterials、KapokierLeaves 等材质未确认完整反向引用，保留既有分组；不把专属材质或来源不明资源强行标为 Shared。
- `Shared_共享资源/Input_输入/InputSystem_Actions.inputactions` 是当前项目输入配置，继续由原 GUID 引用。旧输入动作位于 `Legacy_历史资源/Bishe_旧工程/Input_输入`，两者不合并。
- `Scenes_场景/Main_正式场景/SampleScene.unity` 保持原构建入口语义；Test_测试场景 包含获准迁移的测试抓取场景；History_历史场景 保留已有内容。
- `Legacy_历史资源/Bishe_旧工程/Scenes_待确认场景/xiexie.unity` 用途尚未确认，只做历史工程归档，不据此认定可以卸载。
- Legacy 的 Templates_工程模板 把当前/旧工程 TutorialInfo 与对应 Readme 分组；DirectoryShells_保留目录 和 DirectoryRemnants_目录遗留 保留原空目录及元数据，不是游戏功能模块。

## 留存项与记录

未遗留待确认迁移的一级功能/素材目录。仅三套渲染配置按用户明确要求原位保留；加载失败地形按此前要求不处理。

此前几个目录返回“目标父目录不存在”，实际父目录在磁盘和 AssetDatabase 中均存在。经备份后解除本次施加的资源读锁，目录迁移全部成功；最终内容校验没有差异。

本次记录：`../bishe2_RootOrganization_20261201/`。

- `RootTree_实际一级目录树.txt`：最终实际一级目录。
- `AllMoves_完整实际迁移清单.txt`：57 次成功 MoveAsset 操作，含两套渲染配置按后续要求迁回原位的记录。
- `PathChanges_路径修改.txt`：必要路径替换逐行记录。
- `FinalVerification_最终验证.json`：文件、GUID、保护内容、场景设置与最终编译结果。
- `PreviousGuide.md`：本轮开始前的说明书；各阶段 Result、日志、快照和保护备份均保留。

历史 CleanUp7 DLL 引用、Cinemachine 等已有提示未修复。验证期间对项目设置使用保护锁，相关保存被阻止的日志不代表最终设置发生变化；已核对除构建场景路径外的设置内容不变。
