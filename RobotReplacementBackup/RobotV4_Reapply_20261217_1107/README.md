# 再次替换 RobotV4

新版可视模型使用原路径 `Assets/BellyRobot/BellyRobot.prefab`，原 GUID `f604dd50021f7534694575f2f9cd51c7` 保持不变。模型根物体名称仍为 `BellyRobot`，因此现有开舱动画及遮罩路径继续有效。

新版 FBX、贴图、材质、粒子与运行脚本在 `Assets/BellyRobot/RobotV4`；描边着色器和渲染功能在 `Assets/BellyRobot/FlatKit`。用户指定的源项目未修改。

正式场景中更新的是 `j机器人玩家/PlayerArmature/BellyRobot`。保留当前玩家的出生位置、缩放、相机、控制器与原动画状态机。Avatar 使用新版骨架重新校准，并保留原 Avatar 资源标识。PC / Mobile 渲染器已注册 10 个风格化描边材质。

`before-replacement-live.unity` 是替换前含编辑器未保存修改的完整场景快照。`Assets` 子文件夹内是原预制体、Avatar、磁盘场景和主要渲染器的备份。

`runtime-validation.txt` 是最终独立运行验证结果，所有项目通过：移动、行走、停止、站姿、开舱、三组粒子、五组花朵摇摆、Bloom、材质与描边。`RobotV4-front.png` / `RobotV4-back.png` 是运行预览。

一次性迁移和检查代码保存在 `Tools/*.cs.txt`，没有加入游戏运行组件。
