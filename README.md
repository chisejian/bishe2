# bishe2

Unity 毕设项目，包含机器人探索场景、肩膀小鸟、粒子发光和坐姿开场菜单。

## 同伴首次打开

1. 安装 **Unity 6000.3.7f1**，使用与项目一致的版本。
2. 安装 Git LFS，执行 `git lfs install`，然后克隆仓库。已有克隆执行 `git pull` 和 `git lfs pull`。
3. 在 Unity Hub 中添加克隆后的项目根目录，等待首次资源导入和 Package Manager 下载完成。不要只复制 Assets。
4. 打开 `Assets/Scenes_场景/Main_正式场景/正式场景.unity`，点击播放。

开始菜单中机器人坐在地上，点击“开始”后起身、运镜并进入第三人称控制。

## 检查场景光影

工程已内嵌适配 COZY 的 URP，无需重新安装光影补丁。已有项目请先保存工作并关闭 Unity，拉取完整的 `main` 分支更新后重新打开工程，等 Unity 完成包解析和着色器编译。

正式场景从午夜开始，夜间预设的阴影染色和光晕强度均为 0。想看明显的冷暖对比，可以在播放时选中 `Cozy Weather Sphere`，在时间模块里把当前时间临时调到中午 12 点。树影应呈蓝紫色，受光处偏暖。停止播放后仍从午夜开场。

## 常用编辑位置

- 机器人预制体位于 `Assets/BellyRobot/BellyRobot.prefab`。机器人和小鸟使用 URP Lit，随场景光照变化。角色自带的全局泛光已关闭，渲染器已移除机器人描边。
- 在正式场景选中 `COZY · 受光与阴影色彩`，或打开 `Tools → COZY → 受光与阴影色彩` 调整昼夜光影。同步项目时请一起保留 `Packages/com.unity.render-pipelines.universal` 和 `Packages/com.unity.render-pipelines.universal-config`。前者的 `ShaderLibrary/Lighting.hlsl` 包含配套的调色代码，缺失时即使控制器已启用也看不到对应效果。
- 开场坐姿和镜头：Hierarchy 选择 `Opening_坐姿菜单与运镜`，使用中文 Inspector。运行中调好后点击“保留当前参数”，停止运行，再按 Ctrl+S。
- 开场详细说明：`Assets/Gameplay_游戏功能/Opening_开场/使用说明.md`。
- 天气汉化和天空工具：菜单 `Tools → COZY → 中文与天空渐变`；工具位于 `Assets/Tools_自制工具/COZY3_ChineseSky`。
- COZY 实际包位于 `Packages/com.distantlands.cozy.core`，它是项目内嵌包，必须随仓库保留。

## 提交规则

提交 `Assets`、`Packages`、`ProjectSettings` 和对应 `.meta` 文件；资源移动或删除时同时提交其 `.meta`。资源 GUID 是场景、材质和脚本之间的引用标识，不要重新生成已有资源的 `.meta`。

Library、Temp、Logs、UserSettings、IDE 自动文件、本机修复备份和 `.local-cleanup` 归档不上传。Unity 会重新生成缓存。天气补丁的本机回滚备份不共享，当前已安装的包和汉化工具会共享。

避免两人同时修改正式场景；先约定场景编辑人，再各自在分支处理独立预制体、脚本或美术资源。

## 本次清理

已核实无引用的恢复场景、旧设置和迁移遗留文件移入本机 `.local-cleanup/Archive_20261217`，原始路径和恢复方法记录在该目录。正式场景、测试场景、当前资源包及功能工具保留。归档不随仓库上传。

本次清理只改变当前文件集，没有改写 Git 历史；过去提交里的备份和大文件仍可能影响首次克隆的大小。

具体清单和检查范围见 [项目清理说明](项目清理说明.md)。
