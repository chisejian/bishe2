# bishe2

Unity 毕设项目：机器人探索场景、肩膀小鸟、粒子发光、风格化描边和坐姿开场菜单。

## 同伴首次打开

1. 安装 **Unity 6000.3.7f1**，使用与项目一致的版本。
2. 安装 Git LFS，执行 `git lfs install`，然后克隆仓库。已有克隆执行 `git pull` 和 `git lfs pull`。
3. 在 Unity Hub 中添加克隆后的项目根目录，等待首次资源导入和 Package Manager 下载完成。不要只复制 Assets。
4. 打开 `Assets/Scenes_场景/Main_正式场景/正式场景.unity`，点击播放。

开始菜单中机器人坐在地上，点击“开始”后起身、运镜并进入第三人称控制。

## 常用编辑位置

- 机器人预制体：`Assets/BellyRobot/BellyRobot.prefab`；模型和效果依赖位于同目录下的 `RobotV4`、`FlatKit`、`Bird`。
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
