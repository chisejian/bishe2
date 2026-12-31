// Stylized Water 3 by Staggart Creations (http://staggart.xyz)
// COPYRIGHT PROTECTED UNDER THE UNITY ASSET STORE EULA (https://unity.com/legal/as-terms)
//    • Copying or referencing source code for the production of new asset store, or public, content is strictly prohibited!
//    • Uploading this file to a public repository will subject it to an automated DMCA takedown request.

using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Rendering;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
#if URP
using UnityEngine.Rendering.Universal;
#endif

namespace StylizedWater3
{
    public static partial class UI
    {
        // Chinese display labels only. Property keys, shader identifiers and assets are untouched.
        public static string ChineseLabel(string text)
        {
            switch (text)
            {
                case "A material must be assigned": return "必须指定材质。";
                case "A wave profile must assigned": return "必须指定波浪配置。";
                case "Add": return "添加";
                case "Add foam between a min and max wave height": return "在指定的最小与最大波浪高度间添加泡沫。";
                case "Add new item": return "添加新项";
                case "Add to renderers": return "添加到渲染器";
                case "Additional Light Caustics": return "附加灯光焦散";
                case "Additional Light Translucency": return "附加灯光透光散射";
                case "Additional Passes": return "附加渲染通道";
                case "Adds a uniform amount of foam": return "添加均匀分布的基础泡沫量。";
                case "Allow Directional Caustics": return "允许方向光焦散";
                case "Alpha channel": return "Alpha 通道";
                case "Alpha channel controls the opacity": return "Alpha 通道控制不透明度。";
                case "Amplitude": return "振幅";
                case "Amplitude Curve": return "振幅曲线";
                case "Amplitude Multiplier": return "振幅倍率";
                case "Angle° falloff": return "角度过渡";
                case "Angle° threshold": return "角度阈值";
                case "Animation": return "动画";
                case "Animation Speed": return "动画速度";
                case "Animation direction": return "动画方向";
                case "Appearance": return "外观";
                case "Application": return "应用方式";
                case "Apply": return "应用";
                case "Apply Dynamic Effects": return "应用动态效果";
                case "Assets/Create/Water/Mesh": return "Assets/Create/Water/水面网格";
                case "Assets/Create/Water/Wave Profile": return "Assets/Create/Water/波浪配置";
                case "Assign at least one Water Object": return "至少指定一个水体对象。";
                case "Asynchronous Shader Compilation": return "异步着色器编译";
                case "Attempt fix": return "尝试修复";
                case "Auto Assign Camera": return "自动分配摄像机";
                case "Auto Find": return "自动查找";
                case "Auto-find": return "自动查找";
                case "Automatic detection": return "自动检测";
                case "Available for purchase": return "可购买的扩展";
                case "Base amount": return "基础量";
                case "Base asset": return "基础插件";
                case "Blend distance range": return "混合距离范围";
                case "Blends between grayscale and RGB caustics": return "在灰度和 RGB 彩色焦散之间混合。";
                case "Bounds Padding": return "边界扩展";
                case "Brightness": return "亮度";
                case "Bubbles": return "气泡";
                case "CONTEXT/Transform/Align To Water": return "CONTEXT/Transform/对齐水面";
                case "Camera frustum clipping": return "摄像机视锥裁剪";
                case "Cancel": return "取消";
                case "Caustics": return "焦散";
                case "Caustics ON": return "启用焦散";
                case "Change": return "修改";
                case "Changelog": return "更新日志";
                case "Chromance": return "色彩";
                case "Chromatic Aberration (Max)": return "最大色散";
                case "Clear": return "清空";
                case "Clear cache": return "清除缓存";
                case "Clipping": return "裁剪";
                case "Close": return "关闭";
                case "Color": return "颜色";
                case "Color Absorption": return "颜色吸收";
                case "Compatible": return "兼容";
                case "Copy to clipboard": return "复制到剪贴板";
                case "Create and assign": return "创建并分配";
                case "Culling Mask": return "剔除遮罩";
                case "Curvature mask": return "曲率遮罩";
                case "Custom Include Directives": return "自定义 Include 指令";
                case "Cutoff": return "截断";
                case "Debugger": return "调试器";
                case "Deep": return "深水颜色";
                case "Demo scenes": return "演示场景";
                case "Depth Offset": return "深度偏移";
                case "Depth mode": return "深度渲染模式";
                case "Depth source": return "深度来源";
                case "Depth texture": return "深度纹理";
                case "Depth texture is disabled": return "深度纹理未启用";
                case "Depth writing": return "深度写入";
                case "Depth writing (ZWrite)": return "深度写入（ZWrite）";
                case "Determines how wide the reflection appears": return "控制反射高光的宽度。";
                case "Diffuse lighting": return "漫反射光照";
                case "Direct Light Intensity": return "直射光强度";
                case "Direction": return "方向";
                case "Directional Caustics": return "方向光焦散";
                case "Directional Light": return "方向光";
                case "Directional Projection": return "方向投影";
                case "Disable all": return "全部禁用";
                case "Disable depth texture": return "禁用深度纹理";
                case "Displacement": return "顶点位移";
                case "Display Grid": return "显示水面网格";
                case "Distance": return "距离";
                case "Distance Depth": return "视线深度";
                case "Distance foam": return "远距离泡沫";
                case "Distance foam blend (Start/End)": return "远距泡沫混合（起止）";
                case "Distance foam: Tiling multiplier": return "远距泡沫平铺倍率";
                case "Distance from objects/shore": return "距离物体或岸边的范围。";
                case "Distance normal map": return "远距法线贴图";
                case "Distance normals": return "远距离法线";
                case "Distance normals blend (Start/End)": return "远距法线混合（起止）";
                case "Distance normals: Tiling multiplier": return "远距法线平铺倍率";
                case "Distort the caustics based on the normal map": return "根据法线贴图扭曲焦散。";
                case "Distortion": return "扭曲";
                case "Documentation": return "使用文档";
                case "Dynamic Effects": return "动态效果";
                case "Edge Fade": return "边缘淡化";
                case "Edge fading": return "边缘淡化";
                case "Edit": return "编辑";
                case "Enable": return "启用";
                case "Enable Depth Pre Pass": return "启用深度预通道";
                case "Enable Fog": return "启用雾效";
                case "Enable In Edit Mode": return "编辑模式下启用";
                case "Enable In Scene View": return "场景视图中启用";
                case "Enable all": return "全部启用";
                case "Enable intersection foam": return "启用交界泡沫";
                case "Enable lighting": return "启用光照";
                case "Enable translucency shading": return "启用透光散射";
                case "Enabled": return "已启用";
                case "Enabled in project settings": return "项目设置中已启用";
                case "Enabled on all renderers": return "所有渲染器均已启用";
                case "Enabled on the default renderer": return "默认渲染器已启用";
                case "Environment Reflections": return "环境反射";
                case "Errors may be false-positives due to caching": return "缓存可能导致误报。";
                case "Essentially controls the width/scale of the effect": return "控制效果的宽度和范围。";
                case "Execute suggested action": return "执行建议操作";
                case "Exit play-mode to perform this action": return "退出运行模式后再执行此操作。";
                case "Exponent": return "指数";
                case "Extension assets": return "扩展资产";
                case "Extensions": return "扩展功能";
                case "Fade Distance": return "淡出距离";
                case "Fade start/end": return "淡入淡出起止距离";
                case "Falloff": return "衰减";
                case "Fix": return "修复";
                case "Flat shading": return "平面着色";
                case "Flat/low-poly shading": return "平面/低多边形着色";
                case "Foam": return "泡沫";
                case "Foam (Dynamic)": return "泡沫（动态）";
                case "Foam Mask": return "泡沫遮罩";
                case "Foam bubbles spread": return "泡沫气泡扩散";
                case "Foam ubbles": return "泡沫气泡";
                case "Fog Integration": return "雾效集成";
                case "Fog integrations": return "雾效集成";
                case "Fog post-processing": return "雾效后处理";
                case "Fog source": return "雾效深度来源";
                case "Fog/Density": return "雾效与密度";
                case "Follow Scene Camera": return "跟随场景摄像机";
                case "Follow Target": return "跟随目标";
                case "Force simple shading": return "强制简单着色";
                case "Forced Disable In Edit-mode": return "编辑模式强制禁用";
                case "Frequency": return "频率";
                case "Frustum clipping (ZClip)": return "视锥裁剪（ZClip）";
                case "Functionality support": return "功能支持";
                case "GPU Height Queries": return "GPU 高度查询";
                case "GameObject/3D Object/Water/Grid": return "GameObject/3D Object/Water/水面网格";
                case "GameObject/3D Object/Water/Ocean": return "GameObject/3D Object/Water/海洋";
                case "GameObject/3D Object/Water/Single Object": return "GameObject/3D Object/Water/单个水面";
                case "General": return "常规";
                case "Gradient source": return "渐变来源";
                case "Grid geometry": return "网格几何";
                case "Height": return "高度";
                case "Height Interface": return "高度接口";
                case "Height Offset": return "高度偏移";
                case "Height Pre Pass Settings": return "高度预通道设置";
                case "Height Pre-Pass": return "高度预通道";
                case "Height Query Inspector": return "高度查询检查器";
                case "Height Scale": return "波高倍率";
                case "Hidden": return "隐藏";
                case "Home": return "首页";
                case "Horizon": return "地平线颜色";
                case "Horizon Distance": return "地平线距离";
                case "Include Skybox": return "包含天空盒";
                case "Inspect Queries": return "查看查询";
                case "Inspect the render buffer outputs": return "检查渲染缓冲区输出。";
                case "Install": return "安装";
                case "Installation": return "安装检查";
                case "Installed": return "已安装";
                case "Installed version is the latest": return "已安装最新版本";
                case "Integrations": return "兼容集成";
                case "Intensity": return "强度";
                case "Intersection Foam": return "交界泡沫";
                case "Intersection noise": return "交界噪声";
                case "Intersection source": return "交界来源";
                case "Later": return "稍后";
                case "Legacy River Mode": return "旧版河流模式";
                case "Legacy behaviour": return "旧版模式";
                case "Light Cookies": return "灯光遮罩";
                case "Light Reflections": return "灯光反射";
                case "Lighting": return "光照";
                case "Lighting influence": return "光照影响";
                case "Likely compatible and supported Unity version": return "当前 Unity 版本应该兼容且受支持";
                case "Linear": return "线性";
                case "Lod Level": return "LOD 级别";
                case "Material": return "材质";
                case "Material must use world-projected UV": return "材质必须使用世界空间投影 UV。";
                case "Maximum LOD Level": return "最大 LOD 级别";
                case "Maximum Layers": return "最大层数";
                case "Mesh Filter": return "网格过滤器";
                case "Mesh Renderer": return "网格渲染器";
                case "Metallic": return "金属度";
                case "Method": return "方法";
                case "Mode": return "模式";
                case "Move bounds with transform": return "边界随 Transform 移动";
                case "Movement": return "移动";
                case "Multipliers": return "倍率";
                case "No ocean is currently present": return "当前没有海洋对象。";
                case "No preset materials found": return "未找到预设材质";
                case "No water height queries are currently enqueued": return "当前没有水面高度查询请求。";
                case "Noise": return "噪声";
                case "Noise Tiling": return "噪声平铺";
                case "Noise Tiling & Speed": return "噪声平铺与速度";
                case "Normal Strength": return "法线强度";
                case "Normal maps": return "法线贴图";
                case "Normals": return "法线";
                case "Normals (Distance)": return "法线（远距）";
                case "Normals (River slopes)": return "法线（河流斜坡）";
                case "Not Installed": return "未安装";
                case "Not rendering (water not in view for any camera)": return "未渲染（没有摄像机看到水体）";
                case "Not supported with VR rendering": return "不支持 VR 渲染。";
                case "OK": return "确定";
                case "Offset": return "偏移";
                case "Offset the texture sample by the normal map": return "通过法线贴图偏移纹理采样。";
                case "Ok": return "确定";
                case "One or more errors were detected in your project": return "项目中检测到一个或多个问题";
                case "Opaque texture is rendering at full resolution": return "不透明纹理正在以全分辨率渲染";
                case "Opaque texture option is enabled on all renderers": return "所有渲染器均已启用不透明纹理";
                case "Opaque texture resolution": return "不透明纹理分辨率";
                case "Open Package Manager": return "打开包管理器";
                case "Open asset window": return "打开插件管理中心";
                case "Open procedural editor": return "打开程序化编辑器";
                case "Open website": return "打开网站";
                case "Origin": return "原点";
                case "Output LUT (visualized)": return "输出查找表（可视化）";
                case "Outputs": return "输出";
                case "Overrides": return "覆盖设置";
                case "Planar Enabled": return "启用平面反射";
                case "Planar Reflections": return "平面反射";
                case "Point & Spot lights": return "点光源与聚光灯";
                case "Point/spot light Sharp": return "点光源/聚光灯锐度";
                case "Point/spot light distortion": return "点光源/聚光灯扭曲";
                case "Point/spot light size": return "点光源/聚光灯大小";
                case "Point/spot light strength": return "点光源/聚光灯强度";
                case "Preview in scene view": return "在场景视图预览";
                case "Preview reflection": return "预览反射";
                case "Probe Blur Factor": return "探针模糊系数";
                case "Procedural Settings": return "程序化设置";
                case "Procedural parameters": return "程序化参数";
                case "Project details": return "项目信息";
                case "Project is free of script compilation errors": return "项目中没有脚本编译错误";
                case "Quality": return "质量";
                case "Quick set up": return "快速设置";
                case "Recalculate": return "重新计算";
                case "Receive Dynamic Effects Foam": return "接收动态效果泡沫";
                case "Receive Dynamic Effects Height": return "接收动态效果高度";
                case "Receive Dynamic Effects Normals": return "接收动态效果法线";
                case "Receive shadows": return "接收阴影";
                case "Recieve Shadows": return "接收阴影";
                case "Recompile": return "重新编译";
                case "References (Read only)": return "引用（只读）";
                case "Reflection": return "反射";
                case "Reflection Probes": return "反射探针";
                case "Reflection Strength": return "反射强度";
                case "Refraction": return "折射";
                case "Refraction Chromatic Aberration)": return "折射色散";
                case "Refraction Strength": return "折射强度";
                case "Refraction offset": return "折射偏移";
                case "Refraction support": return "折射支持";
                case "Refresh": return "刷新";
                case "Remove": return "移除";
                case "Render Feature": return "渲染功能";
                case "Render Graph": return "渲染图（Render Graph）";
                case "Render Graph is enabled": return "渲染图已启用";
                case "Render Scale": return "渲染比例";
                case "Render Shadows": return "渲染阴影";
                case "Render faces": return "渲染面";
                case "Render feature has been set up on all renderers": return "所有渲染器均已配置渲染功能";
                case "Renderer": return "渲染器";
                case "Renderer Index": return "渲染器";
                case "Rendering": return "渲染";
                case "Rendering Integration": return "渲染集成";
                case "Rendering integrations": return "渲染集成";
                case "Reverse": return "反向";
                case "Ripple Speed": return "涟漪速度";
                case "Ripple Strength": return "涟漪强度";
                case "Ripple frequency": return "涟漪频率";
                case "Ripples": return "涟漪";
                case "River Mode": return "河流模式";
                case "River Modeler": return "河流建模器";
                case "River Slopes": return "河流斜坡";
                case "River slope foam": return "河流斜坡泡沫";
                case "Roll Amount": return "滚转幅度";
                case "Rotatable": return "允许旋转";
                case "Rotation": return "旋转";
                case "Rows Columns": return "行列数";
                case "Rows/Columns": return "行列数";
                case "Run in edit-mode (global)": return "编辑模式运行（全局）";
                case "SClipping": return "裁剪";
                case "Scale": return "缩放";
                case "Scales the amount of foam": return "控制泡沫量。";
                case "Scene view animations": return "场景视图动画";
                case "Screen Space Reflection Settings": return "屏幕空间反射设置";
                case "Screen Space Reflections conflict": return "屏幕空间反射冲突";
                case "Screen-space Reflections": return "屏幕空间反射";
                case "Script compilation": return "脚本编译";
                case "Select": return "选择";
                case "Select a texture": return "选择贴图";
                case "Set to render before": return "改为提前渲染";
                case "Settings": return "设置";
                case "Shader Compiler": return "着色器编译";
                case "Shader Name": return "着色器名称";
                case "Shader compiled without any errors": return "着色器编译成功，无错误";
                case "Shading": return "着色";
                case "Shading mode": return "着色模式";
                case "Shadow Strength": return "阴影强度";
                case "Shallow": return "浅水颜色";
                case "Shape": return "形状";
                case "Sharp": return "锐利度";
                case "Show Generated Code": return "查看生成的代码";
                case "Show Wireframe": return "显示线框";
                case "Show help and third-party integrations": return "查看帮助及第三方兼容集成";
                case "Show me": return "查看设置";
                case "Single Caustics Layers": return "单层焦散";
                case "Size": return "大小";
                case "Slope Foam": return "斜坡泡沫";
                case "Slope UV stretch": return "斜坡 UV 拉伸";
                case "Slope speed": return "斜坡流速";
                case "Slope speed multiplier": return "斜坡速度倍率";
                case "Slope stretching": return "斜坡拉伸";
                case "Smoothing": return "平滑";
                case "Smoothness": return "平滑度";
                case "Sparkle Intensity": return "闪烁高光强度";
                case "Sparkle Size": return "闪烁高光大小";
                case "Sparkles": return "闪烁高光";
                case "Specular Reflections": return "镜面高光";
                case "Specular reflection size for point/spot lights": return "点光源或聚光灯的镜面高光大小。";
                case "Speed": return "速度";
                case "Speed at which the ripples move": return "涟漪移动速度。";
                case "Speed multiplier": return "速度倍率";
                case "Speed multiplier (sub-layer)": return "速度倍率（次级层）";
                case "Splines Package": return "样条线（Splines）包";
                case "Spread": return "扩散";
                case "Steepness": return "陡峭度";
                case "Steepness Clamping": return "陡峭度限制";
                case "Steepness Curve": return "陡峭度曲线";
                case "Steepness Multiplier": return "陡峭度倍率";
                case "Strength": return "强度";
                case "Sub-layer (multiplier)": return "次级层（倍率）";
                case "Sun Distortion": return "太阳高光扭曲";
                case "Sun Sharpness": return "太阳高光锐度";
                case "Sun Size": return "太阳高光大小";
                case "Sun Strength": return "太阳高光强度";
                case "Support": return "帮助与支持";
                case "Surface Foam": return "水面泡沫";
                case "Surface Foam Distance": return "远距水面泡沫";
                case "Surface Size": return "表面尺寸";
                case "Surface Smoothness": return "表面平滑度";
                case "Switch to full resolution": return "切换至全分辨率";
                case "Target water objects": return "目标水体对象";
                case "Template": return "模板";
                case "Terrain Height Pre Pass Settings": return "地形高度预通道设置";
                case "Tessellation": return "曲面细分";
                case "Texture": return "贴图";
                case "The Blue vertex color channel flattens waves": return "蓝色顶点色通道用于压平波浪。";
                case "The falloff represents a gradient": return "衰减表示渐变过渡。";
                case "The transform to use to calculate the water level": return "用于计算水面高度的 Transform。";
                case "This package requires the Universal Render Pipeline": return "此插件需要通用渲染管线（URP）";
                case "Tightens the reflection towards a hard edge": return "提高反射边缘的锐利程度。";
                case "Tiling": return "平铺";
                case "Tiling & Offset": return "平铺与偏移";
                case "Tiling (Dynamic)": return "平铺（动态）";
                case "Tiling (sub-layer)": return "平铺（次级层）";
                case "Tiling multiplier": return "平铺倍率";
                case "Toggle tooltips": return "显示/隐藏详细说明";
                case "Transform": return "变换";
                case "Translucency": return "透光散射";
                case "Translucency Curvature mask": return "透光曲率遮罩";
                case "Translucency Exponent": return "散射指数";
                case "Translucency Reflection mask": return "透光反射遮罩";
                case "Translucency Strength": return "透光散射强度";
                case "Translucency Strength (Direct)": return "直射光散射强度";
                case "Try get": return "尝试获取";
                case "Try recompiling": return "尝试重新编译";
                case "Type": return "类型";
                case "UV Coordinates": return "UV 坐标";
                case "UV Tiling": return "UV 平铺";
                case "UVTiling": return "UV 平铺";
                case "Underwater": return "水下效果";
                case "Underwater Reflection Strength": return "水下反射强度";
                case "Underwater Refraction Offset": return "水下折射偏移";
                case "Underwater Rendering": return "水下渲染";
                case "Underwater Surface Rendering": return "水下水面渲染";
                case "Underwater Surface Smoothness": return "水下表面平滑度";
                case "Vertex Distance": return "顶点间距";
                case "Vertex color (A) foam": return "顶点色泡沫（A）";
                case "Vertex color (B) wave flattening": return "顶点色压平波浪（B）";
                case "Vertex color (G) transparency": return "顶点色透明度（G）";
                case "Vertex color flattening (B)": return "顶点色压平波浪（B）";
                case "Vertex color painting (A)": return "顶点色绘制（A）";
                case "Vertex color transparency (G)": return "顶点色透明度（G）";
                case "Vertical Depth": return "垂直深度";
                case "Vertical Height Depth": return "垂直高度深度";
                case "View": return "查看";
                case "View Depth": return "视线深度";
                case "View on Asset Store": return "前往资源商店";
                case "Visibility of the rendered reflections": return "控制渲染反射的可见程度。";
                case "Warning": return "警告";
                case "Water Height Interface": return "水面高度接口";
                case "Water Level": return "水位";
                case "Water Level Source": return "水位来源";
                case "Water Object": return "水体对象";
                case "Water Objects": return "水体对象";
                case "Water Objects with invalid material": return "材质无效的水体对象";
                case "Water Render Buffer Inspector": return "水体渲染缓冲区检查器";
                case "Wave Length": return "波长";
                case "Wave Length Curve": return "波长曲线";
                case "Wave Length Multiplier": return "波长倍率";
                case "Wave Profile": return "波浪配置";
                case "Wave crest min/max height": return "波峰最小/最大高度";
                case "Wave fade distance (Start/End)": return "波浪淡出距离（起止）";
                case "Wave length multiplier": return "波长倍率";
                case "Wave tint": return "波浪色调";
                case "Waves": return "波浪";
                case "Window/Analysis/Stylized Water 3/Render targets": return "Window/Analysis/Stylized Water 3/渲染目标";
                case "Window/Stylized Water 3/Forum": return "Window/Stylized Water 3/论坛";
                case "Window/Stylized Water 3/Hub Window": return "Window/Stylized Water 3/管理中心";
                case "Window/Stylized Water 3/Open demo scene": return "Window/Stylized Water 3/打开演示场景";
                case "Window/Stylized Water 3/Set up render feature": return "Window/Stylized Water 3/配置渲染功能";
                case "With tessellation": return "启用曲面细分";
                case "Without tessellation": return "不启用曲面细分";
                case "World Space Canvas": return "世界空间画布";
                case "reflection": return "反射";
                case "Allow": return "允许";
                case "Amplitude By Length": return "振幅随波长变化";
                case "AtmosphericHeightFog": return "大气高度雾";
                case "Back": return "背面";
                case "Both": return "双面";
                case "COZY3": return "COZY 3";
                case "COZY4": return "COZY 4";
                case "Cells Per Unit": return "单位长度网格数";
                case "Custom Time": return "自定义时间";
                case "Default Unity": return "Unity 默认雾效";
                case "Depth Buffer": return "深度缓冲区";
                case "Depth Texture": return "深度纹理";
                case "Depth Texture and Vertex Color": return "深度纹理与顶点色";
                case "Direction Angle Variation": return "方向角度变化范围";
                case "Direction Base": return "基础方向";
                case "Directive": return "指令";
                case "Disable In Scene View": return "禁用场景视图渲染";
                case "Exposure": return "曝光";
                case "Front": return "正面";
                case "Height Buffer": return "高度缓冲区";
                case "Height Prepass": return "高度预通道";
                case "Height Value": return "高度取值";
                case "Interval": return "更新间隔";
                case "Max Resolution": return "最大分辨率";
                case "Mesh": return "网格";
                case "Mesh UV": return "网格 UV";
                case "Min Max Amplitude": return "最小/最大振幅";
                case "Min Max Steepness": return "最小/最大陡峭度";
                case "Min Max Wave Length": return "最小/最大波长";
                case "Mipmap": return "纹理层级";
                case "Negate": return "取反";
                case "Num Layers": return "波浪层数";
                case "Object Reference": return "对象引用";
                case "Particle System": return "粒子系统";
                case "Performance": return "性能优先";
                case "Range": return "范围";
                case "Reflect Everything": return "反射所有物体";
                case "Render Target": return "渲染目标";
                case "Rigid Body": return "刚体";
                case "SSR": return "屏幕空间反射";
                case "Script": return "脚本";
                case "Seed": return "随机种子";
                case "Spawn Rate Per Unit": return "每单位距离发射量";
                case "Steepness By Length": return "陡峭度随波长变化";
                case "Terrain Height Buffer": return "地形高度缓冲区";
                case "Time Mode": return "时间模式";
                case "Transparency Refraction": return "透明物体折射";
                case "Unity Fog": return "Unity 默认雾效";
                case "UnityFog": return "Unity 默认雾效";
                case "Value": return "值";
                case "Vertex Color (G)": return "顶点色（G）";
                case "Vertex Color (R)": return "顶点色（R）";
                case "Water Depth": return "水面深度";
                case "Water Depth Texture": return "水面深度纹理";
                case "Water geometry depth.": return "水面几何深度。";
                case "Water geometry height (red channel). Height displacement from effects (green channel).\n\nUsed by: Water decals, GPU-based buoyancy": return "水面几何高度（R 通道），动态效果高度位移（G 通道）。\n\n供水面贴花和基于 GPU 的浮力使用。";
                case "Wave length": return "波长";
                case "World XZ projected": return "世界 XZ 投影";
                default: return text;
            }
        }

        private const string AssetIconData = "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";
        [NoAutoStaticsCleanup]
        private static Texture _AssetIcon;
        public static Texture AssetIcon
        {
            get
            {
                if (_AssetIcon == null) _AssetIcon = CreateIcon(AssetIconData);
                return _AssetIcon;
            }
        }

        private const string WarningIconData = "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";
        [NoAutoStaticsCleanup]
        public static Texture WarningIcon;
        private const string ErrorIconData = "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAD9klEQVR4Ae2bz2vUQBTHJ91S7FZ6EH/VY/GuRy8evHoVWnELgl68eBG8eNhfUPoXeOxB6B5WsGAPpZT+ISK46j/Q7MZiy2q75u04a35MkjeTl7fbrQMhmTcv8973k8nM0E2dQbslrIrj6G9rb+ntVNbVNbueBgPtfTNa6wUy/gdA/LCrfn8w1oo8IAZZoRwBVdHeapBlltSRjEEGgQoAj3gFhRACBQBe8cQQ8gIYj3hCCHkAjFc8EQRbADWWCU+JzDrnmBNsANTE+1Y9Kyf2dksIs4aJ2ou//6AlHq/hlq+PH16L/d0XhrmJ4aiUW+Um9l6TEWAvHrIplz2xs93xr9KPg72OWFjoYgXE/AxHAhZAPvHBLHe2g7Xw9cFeuG5bM4CAAUAnXgnSQaASr2IgIWQBoBevEgxCoBavYiAgpAEoTrxKECAUJV7FyICQBKB48SpBjrOEUNOF0gGYLvFKtdy7xCBEAUyn+BQIs/6uTjXDuR6sTOW1HAmjv1uY7gTtmZydRUeb7OvkRNfnZZ2xCBsfgB/eVQMBSwa+uVz5AHS7NwwyNfE16Dbuygeg55qIMvGNqzKw8AFw3SWxGZpwZZq6H1iePWF7BfQTkwFBtOvJMUxsZYT/vJC+CNf8LnwjAHJ1D+HJfslI+1ZGO2kzLwCvdx0BAHzYCi8AOQKyxLG9/5AIL4AuaiVgWwH4AfRQe4EpBuC6N7PGv9+O8UF0g3PhfQW8LmaCw/jg1CG8eAEcHmKWOIwPQhrOhReA17sWSqu6LquNN0Ez6whwBo8eBoPDhw3Flbm5Y387LHeDnheOs7go688rP0W/Px9uJK+NPnDi2wqDBinsr1KtqEUG8aHAvK8AhIaVoFSKPH7fDiPi9JR1BYB0+AF8/3pHLN/+DcFj5VvnbsxWsIF3DihYjEH3Y5oDDDLkcuWdBLlUGcS58ABmxUolyKs+kV9/BDPMe71SqQe7iK4CjSGQIj+Bede+Ekwgdr1e2xWfP92L2SkMUvzoRxHoUvcKAIQ6RTxtH09XXd+uPzaarpgp6ZdIbWcGRo14uFsHAOxFQ4AY4bLRDNcpa6trNeE4Df8Q0SMJAITng1C0eCES6aYBKBbC200hjo7k8fIV5fP+1xc8+RTx4JgFAHzoRwKIjxZqCAjxkAIGAPjRQdCJhwhQqCAgxUPI6DIItqQCEATBPmE5KcDQ/qt/KbU9q9FAPHTlWPzT1OR+RWIoHgBgXwHwVYXudVA9UpwtxEPYmei6iKw3hAxIkXr+PizFSwD24ZsTASGH+LwA4P7xQsgpngLA+CAQiKcCwA+BSDwlAD4IhOIhaZONEPhnlabvAMe5KTb7gHMjDpPohQfwB63ZMyXk5VWPAAAAAElFTkSuQmCC";
        [NoAutoStaticsCleanup]
        public static Texture ErrorIcon;
        private const string InfoIconData = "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";
        [NoAutoStaticsCleanup]
        public static Texture InfoIcon;

        [NoAutoStaticsCleanup]
        public static readonly Color RedColor = new Color(1f, 0.31f, 0.34f);
        [NoAutoStaticsCleanup]
        public static readonly Color OrangeColor= new Color(1f, 0.68f, 0f);
        [NoAutoStaticsCleanup]
        public static readonly Color GreenColor = new Color(0.33f, 1f, 0f);

        private const float ANIM_SPEED = 12f;
        private const float HeaderHeight = 23f;

        public static bool ExpandTooltips
        {
            get => SessionState.GetBool("SW3_UI_TOOLTIPS", false);
            set => SessionState.SetBool("SW3_UI_TOOLTIPS", value);
        }

        static UI()
        {
            WarningIcon = CreateIcon(WarningIconData);
            ErrorIcon = CreateIcon(ErrorIconData);
            InfoIcon = CreateIcon(InfoIconData);
        }
        
        public class Section
        {
            public bool Expanded
            {
                get => SessionState.GetBool(id, false);
                set => SessionState.SetBool(id, value);
            }
            public readonly AnimBool anim;

            private readonly string id;
            private readonly GUIContent content;
            public SectionEditor editor;

            public Section(Editor owner, string id, GUIContent title)
            {
                this.id = $"SW3_{id}_SECTION";
                this.content = title;

                anim = new AnimBool(true);
                anim.valueChanged.AddListener(owner.Repaint);
                anim.speed = 12f;
                anim.target = Expanded;
            }

            public static Section Create<T>(Editor owner, string id, GUIContent title, SerializedProperty settings) where T : SectionEditor, new()
            {
                Section section = new Section(owner, id, title);
                
                section.editor = SectionEditor.Create<T>(owner.target, owner.serializedObject, settings);

                return section;
            }

            public void Draw(ref bool changed, Action clickAction)
            {
                DrawHeader(clickAction);
                EditorGUILayout.BeginFadeGroup(anim.faded);
                {
                    if (Expanded)
                    {
                        DrawUI(ref changed);
                    }
                }
                EditorGUILayout.EndFadeGroup();
            }
                
            public void DrawHeader(Action clickAction)
            {
                DrawSectionHeader(content, Expanded, clickAction);
                anim.target = Expanded;
            }
            
            public static bool DrawSectionHeader(GUIContent content, bool isExpanded, Action clickAction)
            {
#if URP
                CoreEditorUtils.DrawSplitter();
#endif
                
                var e = Event.current;
                Rect backgroundRect = GUILayoutUtility.GetRect(1f, HeaderHeight);
                
                var labelRect = backgroundRect;
                labelRect.xMin += 8f;
                labelRect.xMax -= 20f + 16 + 5;
                
                Texture icon = content.image;
                
                var iconRect = labelRect;
                iconRect.width = 16;
                iconRect.height = 16;
                iconRect.y += 4f;

                if (icon)
                {
                    labelRect.x += iconRect.width + 6;
                }

                var foldoutRect = backgroundRect;
                foldoutRect.xMin -= 8f;
                foldoutRect.y += 0f;
                foldoutRect.width = HeaderHeight;
                foldoutRect.height = HeaderHeight;

                //Background rect should be full-width
                backgroundRect.xMin = 0f;
                backgroundRect.width += 4f;

                bool highlighted = backgroundRect.Contains(e.mousePosition);
                
                //Expand when dragging something over it, user wants access
                if (highlighted)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Generic;

                    if (e.type == EventType.DragUpdated)
                    {
                        if (clickAction != null && !isExpanded) clickAction.Invoke();
                        isExpanded = true;
                        
                        DragAndDrop.AcceptDrag();
                    }
                }
                
                //Background
                float backgroundTint = (EditorGUIUtility.isProSkin ? 0.1f : 1f);
                if (highlighted) backgroundTint *= EditorGUIUtility.isProSkin ? 1.5f : 0.9f;
                
                EditorGUI.DrawRect(backgroundRect, new Color(backgroundTint, backgroundTint, backgroundTint, 0.2f));

                //Icon
                if (icon)
                {
                    GUI.DrawTexture(iconRect, icon);
                }
                
                EditorGUI.LabelField(labelRect, content.text, EditorStyles.boldLabel);

                //Foldout
                GUI.Label(foldoutRect, new GUIContent(isExpanded ? "−" : "≡"), EditorStyles.boldLabel);

                if (backgroundRect.Contains(e.mousePosition))
                {
                    if (e.type == EventType.MouseDown)
                    {
                        if (e.button == 0)
                        {
                            isExpanded = !isExpanded;
                            if(clickAction != null) clickAction.Invoke();
                        }

                        e.Use();
                    }
                    
                }
                
                return isExpanded;
            }

            public void DrawUI(ref bool changed)
            {
                EditorGUILayout.Space();
                editor.OnInspectorGUI(ref changed);
                EditorGUILayout.Space();
            }

            public void DrawSceneGUI()
            {
                editor.OnSceneGUI();
            }

            public void Disable()
            {
                editor.OnDisable();
            }
            
            public class SectionEditor
            {
                protected Object target;
                protected SerializedObject serializedObject;
                protected SerializedProperty settings;

                public static T Create<T>(Object target, SerializedObject serializedObject, SerializedProperty property) where T : SectionEditor, new()
                {
                    T editor = new T();
                    editor.target = target;
                    editor.serializedObject = serializedObject;
                    editor.settings = property;

                    editor.OnEnable();
            
                    return editor;
                }
            
                public virtual void OnEnable() { }

                public virtual void OnInspectorGUI(ref bool changed) { }

                public virtual void OnSceneGUI() { }

                public virtual void OnDisable() { }
            }
            
            public static void SwitchTo(List<Section> sections, Section targetSection, bool accordion = true)
            {
                if (!accordion)
                {
                    targetSection.Expanded = !targetSection.Expanded;
                    return;
                }
                //Accordion behaviour
                foreach (var section in sections)
                {
                    section.Expanded = (targetSection == section) && !section.Expanded;
                    //section.Expanded = true;
                }
            
            }
        }
        
        public static Texture CreateIcon(string data)
        {
            byte[] bytes = System.Convert.FromBase64String(data);

            Texture2D icon = new Texture2D(32, 32, TextureFormat.RGBA32, false, false);
            icon.LoadImage(bytes, true);
            
            return icon;
        }

        public static void DrawHeader()
        {
            EditorGUILayout.LabelField($"{AssetInfo.ASSET_NAME}  - v{AssetInfo.INSTALLED_VERSION}", EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.Space();

            if (Installer.HasError)
            {
                UI.DrawNotification(Installer.HasError, "项目中检测到安装配置问题。", "查看", () => HelpWindow.ShowWindow(true), MessageType.Error);
            }
        }
        
        public static string iconPrefix => EditorGUIUtility.isProSkin ? "d_" : "";

        // Draw only known flat serializable settings groups with localized labels.
        public static void ChineseNestedPropertyField(SerializedProperty prop)
        {
            EditorGUILayout.PropertyField(prop, new GUIContent(ChineseLabel(prop.displayName), prop.tooltip), false);
            if (!prop.isExpanded) return;
            SerializedProperty entry = prop.Copy();
            SerializedProperty end = entry.GetEndProperty();
            int oldIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = oldIndent + 1;
            try
            {
                if (!entry.NextVisible(true)) return;
                while (!SerializedProperty.EqualContents(entry, end) && entry.depth > prop.depth)
                {
                    EditorGUILayout.PropertyField(entry, new GUIContent(ChineseLabel(entry.displayName), entry.tooltip), true);
                    if (!entry.NextVisible(false)) break;
                }
            }
            finally { EditorGUI.indentLevel = oldIndent; }
        }

        public static void PropertyField(SerializedProperty prop, string label = null)
        {
            EditorGUILayout.PropertyField(prop, new GUIContent(ChineseLabel(label == null ? prop.displayName : label), prop.tooltip));
            
            if (ExpandTooltips && prop.tooltip != string.Empty) EditorGUILayout.HelpBox(prop.tooltip, MessageType.None);
        }

        public static bool MaterialPropertyField(SerializedProperty prop, string label = null, StylizedWaterEditor.MaterialSelector selector = null, Action onChanged = null)
        {
            bool changed = false;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();

                EditorGUILayout.PropertyField(prop, new GUIContent(ChineseLabel(label == null ? prop.displayName : label), prop.tooltip));

                if (EditorGUI.EndChangeCheck())
                {
                    changed = true;
                    onChanged?.Invoke();
                }

                if (GUILayout.Button("编辑", EditorStyles.miniButtonLeft, GUILayout.Width(45f)))
                {
                    Selection.activeObject = prop.objectReferenceValue;
                }

                void SelectMaterial(UnityEngine.Material material)
                {
                    if (prop.objectReferenceValue == material)
                    {
                        return;
                    }

                    prop.objectReferenceValue = material;
                    prop.serializedObject.ApplyModifiedProperties();

                    foreach (UnityEngine.Object targetObject in prop.serializedObject.targetObjects)
                    {
                        EditorUtility.SetDirty(targetObject);
                    }

                    GUI.changed = true;
                    onChanged?.Invoke();

                    foreach (UnityEngine.Object targetObject in prop.serializedObject.targetObjects)
                    {
                        if (targetObject)
                        {
                            EditorUtility.SetDirty(targetObject);
                        }
                    }

                    InternalEditorUtility.RepaintAllViews();
                }

                if (selector != null)
                {
                    if (GUILayout.Button("▼", EditorStyles.miniButtonRight, GUILayout.Width(35f)))
                    {
                        selector.ShowDropDown(SelectMaterial);
                    }
                }
            }

            return changed;
        }
        
        public static void DrawRendererProperty(SerializedProperty property)
        {
            #if URP
            property.serializedObject.Update();
            int selectedRendererOption = property.intValue;
            EditorGUI.BeginChangeCheck();
            
            Rect controlRect = EditorGUILayout.GetControlRect(true);
            EditorGUI.BeginProperty(controlRect, new GUIContent(ChineseLabel(property.displayName), null, tooltip:property.tooltip), property);
            
            selectedRendererOption = EditorGUI.IntPopup(controlRect, new GUIContent(ChineseLabel(property.displayName), null, tooltip:property.tooltip), selectedRendererOption, PipelineUtilities.rendererDisplayList,PipelineUtilities.rendererIndexList);
            
            if (EditorGUI.EndChangeCheck())
            {
                //Clamp to valid index
                selectedRendererOption = PipelineUtilities.ValidateRenderer(selectedRendererOption);

                property.intValue = selectedRendererOption;
                property.serializedObject.ApplyModifiedProperties();
            }
            #else
            EditorGUILayout.PropertyField(property);
            #endif
        }

        private static float Sin(float offset = 0f)
        {
            return Mathf.Sin(offset + (float)EditorApplication.timeSinceStartup * Mathf.PI * 2f) * 0.5f + 0.5f;
        }
        
        public static void DrawNotification(string text, MessageType messageType = MessageType.None)
        {
            DrawHelpbox(text, messageType);
        }
        
        public static void DrawNotification(bool condition, string text, string buttonLabel, Action action, MessageType messageType = MessageType.None)
        {
            DrawHelpbox(text, messageType, condition, buttonLabel, action);
        }
        
        public static void DrawNotification(bool condition, string text, MessageType messageType = MessageType.None)
        {
            DrawHelpbox(text, messageType, condition, null, null);
        }

        public static void DrawRenderFeatureSetupError(ref bool isSetup)
        {
            using (new EditorGUI.DisabledGroupScope(Application.isPlaying))
            {
                bool state = isSetup;
                UI.DrawNotification(!isSetup, "当前渲染器尚未配置所需的 Stylized Water 渲染功能。", "修复", () =>
                {
                    StylizedWaterEditor.SetupRenderFeature();
                    state = true;
                }, MessageType.Error);

                isSetup = state;
            }
            if (isSetup == false && Application.isPlaying)
            {
                EditorGUILayout.HelpBox("退出运行模式后再执行此操作。", MessageType.Warning);
            }
        }
        
        private static void DrawHelpbox(string text, MessageType messageType = MessageType.None, bool condition = true, string buttonLabel = "", Action action = null)
        {
            if (!condition) return;
            
            Rect r = EditorGUILayout.GetControlRect();
            r.width -= 10f;

            Color sideColor = Color.gray;
            Texture icon = null;
            switch (messageType)
            {
                case (MessageType.None):
                    {
                        sideColor = Color.gray;
                    }
                    break;
                case (MessageType.Warning): //Warning
                    {
                        sideColor = Color.Lerp(OrangeColor, OrangeColor * 1.20f, Sin(r.y));
                        icon = WarningIcon;
                    }
                    break;
                case (MessageType.Error): //Error
                    {
                        sideColor = Color.Lerp(RedColor, RedColor * 1.33f, Sin(r.y));
                        icon = ErrorIcon;
                    }
                    break;
                case (MessageType.Info): //Info
                    {
                        sideColor = Color.Lerp(new Color(1f, 1f, 1f), new Color(0.9f, 0.9f, 0.9f), Sin(r.y));
                        icon = InfoIcon;
                    }
                    break;
            }
            
            float width = r.width;
            //float rightPadding = 
            float height = EditorStyles.helpBox.CalcHeight(new GUIContent(text), EditorGUIUtility.currentViewWidth) + (EditorStyles.label.lineHeight * 2f);
            r.height = height;

            Rect btnRect = r;
            GUIContent btnContent = null;
            //Showing a button instead
            if (action != null)
            {
                icon = null;

                btnContent = new GUIContent(" " + buttonLabel, EditorGUIUtility.IconContent("SceneLoadIn").image, "执行建议操作");
                float size = EditorStyles.toolbarButton.CalcSize(btnContent).x + 5f;
                btnRect.width = size;
                btnRect.x = width - size;
                btnRect.height = EditorStyles.miniButtonMid.fixedHeight+5f;
                //Vertical center
                btnRect.y += (height * 0.5f) - (btnRect.height * 0.5f);
            }

            Rect iconRect = r;
            if (icon != null) 
            {
                float size = Mathf.Min(height * 0.75f, 50f);
                iconRect = r;
                iconRect.x = r.width - size;
                iconRect.width = size;
                iconRect.height = iconRect.width;
                //Vertical center
                iconRect.y += (height * 0.5f) - (iconRect.height * 0.5f);
                
                //Recalculate text height
                height = EditorStyles.helpBox.CalcHeight(new GUIContent(text),
                    EditorGUIUtility.currentViewWidth - size) + (EditorStyles.label.lineHeight * 2f);
                r.height = height;
            }

            float backgroundTint = EditorGUIUtility.isProSkin ? 0.4f : 1f;
            EditorGUI.DrawRect(r, new Color(backgroundTint, backgroundTint, backgroundTint, 0.2f));

            Rect colorRect = r;
            colorRect.width = 7f;

            EditorGUI.DrawRect(colorRect, sideColor);

            Rect textRect = r;
            textRect.x += colorRect.width + 10f;

            //Shrink text area on right side to make room
            if (icon != null) textRect.width -= iconRect.width * 2f;
            if(action != null) textRect.width -= btnRect.width + 50f;

            GUI.Label(textRect, new GUIContent(text), Styles.NotificationArea);

            if (icon != null)
            {
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            }

            if (action != null)
            {
                if (GUI.Button(btnRect, btnContent))
                {
                    action?.Invoke();
                }
            }

            GUILayout.Space(height - EditorStyles.label.lineHeight); //17=default line height
        }

        public static void DrawStatusBox(string prefix, string statusText, MessageType messageType = MessageType.None)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(prefix, GUILayout.MaxWidth(EditorGUIUtility.labelWidth));

                Color defaultColor = GUI.contentColor;
                
                using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                {
                    switch (messageType)
                    {
                        case MessageType.Error: GUI.contentColor = RedColor;
                            break;
                        case MessageType.Warning : GUI.contentColor = OrangeColor;
                            break;
                        case MessageType.Info: GUI.contentColor = GreenColor;
                            break;
                    }

                    EditorGUILayout.LabelField(statusText);
                    GUI.contentColor = defaultColor;
                }
            }
        }
        
        public static void DrawExtension(string name, string description, bool installed, int assetID, Texture icon)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            {
                GUILayout.Label(icon, GUILayout.MaxHeight(100f));

                EditorGUILayout.BeginVertical();
                {
                    EditorGUILayout.LabelField(name, Styles.BoldLabel, GUILayout.Height(20));

                    GUILayout.Space(5);
                    EditorGUILayout.LabelField(description, Styles.WordWrapLabel);

                    if (installed == false)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            //GUILayout.FlexibleSpace();

                            if (GUILayout.Button(UI.Styles.AssetStoreBtnContent))
                            {
                                Application.OpenURL($"https://assetstore.unity.com/packages/slug/{assetID}?aid=1011l7Uk8&pubref=sw3editor_extensions");
                            }
                        }
                    }
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
        }

        public static void DrawIntegration<TAsset>(Integrations.Integration<TAsset> integration) where TAsset : Enum
        {
            EditorGUILayout.LabelField(integration.name, EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            {
                Color defaultColor = GUI.contentColor;

                GUILayout.Label(integration.thumbnail, GUILayout.Height(50f), GUILayout.Width(50f));

                EditorGUILayout.BeginVertical();
                {
                    GUILayout.Space(5);

                    using (new EditorGUILayout.HorizontalScope(EditorStyles.textField))
                    {
                        if (integration.installed) GUI.contentColor = GreenColor;
                        if (!integration.installed) GUI.contentColor = UI.OrangeColor;
                        EditorGUILayout.LabelField(integration.installed ? "已安装" : "未安装", GUILayout.MaxWidth((75f)));
                        GUI.contentColor = defaultColor;

                        GUILayout.FlexibleSpace();
                        
                        if (GUILayout.Button(UI.Styles.AssetStoreBtnContent))
                        {
                            AssetInfo.OpenAssetStore(integration.url);
                        }
                    }

                    GUILayout.Space(5);
                    

                    if (!integration.installed)
                    {
                        //UI.DrawNotification("Shader library for asset not found in project", MessageType.Error);
                    }
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
        }

        public static bool DrawSetupItem(Installer.SetupItem item)
        {
            Texture icon = Styles.CheckMark;

            switch (item.state)
            {
                case MessageType.Error: icon = Styles.ErrorIcon; break;
                case MessageType.Warning: icon = Styles.WarningIcon; break;
                case MessageType.None: icon = Styles.CheckMark; break;
                case MessageType.Info: icon = Styles.InfoIcon; break;
            }
            
            
            using (new EditorGUILayout.HorizontalScope(EditorStyles.label))
            {
                Color defaultColor = GUI.contentColor;

                switch (item.state)
                {
                    case MessageType.Error: GUI.contentColor = UI.RedColor;
                        break;                    
                    case MessageType.Warning: GUI.contentColor = UI.OrangeColor;
                        break;
                    case MessageType.None: GUI.contentColor = UI.GreenColor;
                        break;
                }
                
                EditorGUILayout.LabelField(new GUIContent("  " + ChineseLabel(item.name), icon), EditorStyles.boldLabel);
                
                GUI.contentColor = defaultColor;
                
                if (item.action != null)
                {
                    if (GUILayout.Button(item.actionName))
                    {
                        item.ExecuteAction();
                        return true;
                    }
                }
            }

            GUILayout.Space(-3f);
            
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(25f);
                EditorGUILayout.LabelField(item.description, Styles.WordWrapLabel);
            }
            
            GUILayout.Space(-7f);
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider, GUILayout.Height(12f));
            
            GUILayout.Space(-3f);
            
            //No action clicked
            return false;
        }
        
        public static void DrawH2(string text)
        {
            Rect backgroundRect = EditorGUILayout.GetControlRect();
            backgroundRect.height = 25f;
            
            var labelRect = backgroundRect;

            // Background rect should be full-width
            backgroundRect.xMin = 0f;

            // Background
            float backgroundTint = (EditorGUIUtility.isProSkin ? 0.1f : 1f);
            EditorGUI.DrawRect(backgroundRect, new Color(backgroundTint, backgroundTint, backgroundTint, 0.2f));

            // Title
            EditorGUI.LabelField(labelRect, new GUIContent(text), Styles.H2);
            
            EditorGUILayout.Space(backgroundRect.height * 0.5f);
        }
        
        public static void DrawFooter()
        {
            GUILayout.Space(5f);

            Rect rect = EditorGUILayout.GetControlRect();
            
            if (rect.Contains(Event.current.mousePosition))
            {
                EditorGUIUtility.AddCursorRect(new Rect(Event.current.mousePosition.x, Event.current.mousePosition.y, 27, 27), MouseCursor.Link);
                EditorGUI.DrawRect(rect, Color.gray * (EditorGUIUtility.isProSkin ? 0.66f : 0.20f));
            }
            
            if (GUI.Button(rect,new GUIContent("- Staggart Creations -", "打开网站"), EditorStyles.centeredGreyMiniLabel))
            {
                Application.OpenURL("http://staggart.xyz");
            }
        }
        
        public static class Icons
        {
            public static string prefix => EditorGUIUtility.isProSkin ? "d_" : string.Empty;
            
            public static Texture2D LoadFromResources(string path)
            {
                Texture2D icon = Resources.Load<Texture2D>(path);

                if (!icon)
                {
                    #if SWS_DEV
                    Debug.LogWarning($"Icon not found: {path}");
                    #endif
                    return EditorGUIUtility.IconContent("_Help").image as Texture2D;
                }

                return icon;
            }

            private static Texture2D LoadNative(string path) => EditorGUIUtility.IconContent(path).image as Texture2D;

            public static Texture2D LoadFromData(string data, int size = 32)
            {
                byte[] bytes = Convert.FromBase64String(data);

                Texture2D icon = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                icon.LoadImage(bytes, true);
        
                return icon;
            }
            
            [NoAutoStaticsCleanup]
            private static Texture2D _General;
            public static Texture2D General => _General ??= LoadNative(prefix + "ProceduralMaterial Icon");

            [NoAutoStaticsCleanup]
            private static Texture2D _Prefab;
            public static Texture2D Prefab => _Prefab ??= LoadNative(prefix + "Prefab Icon");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Event;
            public static Texture2D Event => _Event ??= LoadNative("EventSystem Icon");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Scene;
            public static Texture2D Scene => _Scene ??= LoadNative(prefix + "SceneAsset Icon");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Rendering;
            //public static Texture2D Rendering => _Rendering ??= LoadFromResources("material-rendering-icon-32px");
            public static Texture2D Rendering => _Rendering ??= LoadNative(prefix + "RenderTexture Icon");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Lighting;
            //public static Texture2D Lighting => _Lighting ??= LoadFromResources("material-lighting-icon-32px");
            public static Texture2D Lighting => _Lighting ??= LoadNative("DirectionalLight Icon");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Color;
            public static Texture2D Color => _Color ??= LoadFromResources("material-color-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Normals;
            public static Texture2D Normals => _Normals ??= LoadFromResources("material-normal-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _Underwater;
            public static Texture2D Underwater => _Underwater ??= LoadFromResources("material-underwater-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _SurfaceFoam;
            public static Texture2D SurfaceFoam => _SurfaceFoam ??= LoadFromResources("material-surface-foam-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _IntersectionFoam;
            public static Texture2D IntersectionFoam => _IntersectionFoam ??= LoadFromResources("material-intersection-foam-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _LightReflections;
            public static Texture2D LightReflections => _LightReflections ??= LoadFromResources("material-light-reflections-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static Texture2D _EnvironmentReflections;
            public static Texture2D EnvironmentReflections => _EnvironmentReflections ??= LoadFromResources("material-environment-reflections-icon-32px");
                        
            [NoAutoStaticsCleanup]
            private static Texture2D _Waves;
            public static Texture2D Waves => _Waves ??= LoadFromResources("material-waves-icon-32px");
            
            [NoAutoStaticsCleanup]
            private static readonly Dictionary<int, Texture2D> DownloadedAssetIcons = new();
            [NoAutoStaticsCleanup]
            private static readonly HashSet<int> AssetIconsBeingDownloaded = new();
            [NoAutoStaticsCleanup]
            private static Texture2D TemporaryAssetIcon;
            
            public static Texture2D DownloadAssetIcon(int id)
            {
                //if(Application.internetReachability == NetworkReachability.NotReachable) return TemporaryAssetIcon;
                
                if (DownloadedAssetIcons.TryGetValue(id, out Texture2D cachedIcon) && cachedIcon)
                {
                    return cachedIcon;
                }

                if (!AssetIconsBeingDownloaded.Contains(id))
                {
                    AssetIconsBeingDownloaded.Add(id);
                    DownloadAssetIconAsync(id);
                }

                return TemporaryAssetIcon;
            }
            
            private static async void DownloadAssetIconAsync(int id)
            {
                try
                {
                    string url = $"https://api.assetstore.unity3d.com/affiliate/embed/package/{id}/icon";

                    using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);

                    UnityWebRequestAsyncOperation operation = request.SendWebRequest();

                    while (!operation.isDone)
                    {
                        await System.Threading.Tasks.Task.Yield();
                    }

                    AssetIconsBeingDownloaded.Remove(id);

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        //Debug.LogWarning($"Failed to download Asset Store icon for package {id}: {request.error}");
                        DownloadedAssetIcons[id] = TemporaryAssetIcon;
                        InternalEditorUtility.RepaintAllViews();
                        
                        return;
                    }

                    Texture2D icon = DownloadHandlerTexture.GetContent(request);

                    if (icon)
                    {
                        DownloadedAssetIcons[id] = icon;
                        InternalEditorUtility.RepaintAllViews();
                    }
                }
                catch (Exception e)
                {
                    throw new Exception($"Failed to download Asset Store icon for package {id}: {e.Message}");
                }
            }
        }

        public static class Styles
        {
            [NoAutoStaticsCleanup]
            public static GUIStyle _NotificationArea;
            public static GUIStyle NotificationArea
            {
                get
                {
                    if (_NotificationArea == null)
                    {
                        _NotificationArea = new GUIStyle(EditorStyles.label)
                        {
                            //margin = new RectOffset(15, 0, 15, 0),
                            //padding = new RectOffset(5, 5, 5, 5),
                            richText = true,
                            wordWrap = true,
                            clipping = TextClipping.Overflow,
                        };
                    }

                    return _NotificationArea;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static Texture _CheckMark;
            public static Texture CheckMark
            {
                get
                {
                    if (_CheckMark == null)
                    {
                        _CheckMark = EditorGUIUtility.IconContent("TestPassed").image;

                    }
                    return _CheckMark;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static Texture _InfoIcon;
            public static Texture InfoIcon
            {
                get
                {
                    if (_InfoIcon == null)
                    {
                        _InfoIcon = EditorGUIUtility.IconContent("console.infoicon.sml").image;
                    }
                    return _InfoIcon;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static Texture _ErrorIcon;
            public static Texture ErrorIcon
            {
                get
                {
                    if (_ErrorIcon == null)
                    {
                        _ErrorIcon = EditorGUIUtility.IconContent("console.erroricon.sml").image;
                    }
                    return _ErrorIcon;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static Texture _WarningIcon;
            public static Texture WarningIcon
            {
                get
                {
                    if (_WarningIcon == null)
                    {
                        _WarningIcon = EditorGUIUtility.IconContent("console.warnicon.sml").image;
                    }
                    return _WarningIcon;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle _UpdateText;
            public static GUIStyle UpdateText
            {
                get
                {
                    if (_UpdateText == null)
                    {
                        _UpdateText = new GUIStyle("Button")
                        {
                            //fontSize = 10,
                            alignment = TextAnchor.MiddleLeft,
                            stretchWidth = false,
                        };
                    }

                    return _UpdateText;
                }
            }

            [NoAutoStaticsCleanup]
            private static GUIStyle _Footer;
            public static GUIStyle Footer
            {
                get
                {
                    if (_Footer == null)
                    {
                        _Footer = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
                        {
                            richText = true,
                            alignment = TextAnchor.MiddleCenter,
                            wordWrap = true,
                            fontSize = 12
                        };
                    }

                    return _Footer;
                }
            }

            [NoAutoStaticsCleanup]
            private static GUIStyle _Button;
            public static GUIStyle Button
            {
                get
                {
                    if (_Button == null)
                    {
                        _Button = new GUIStyle(GUI.skin.button)
                        {
                            alignment = TextAnchor.MiddleLeft,
                            stretchWidth = true,
                            richText = true,
                            wordWrap = true,
                            fixedHeight = 45f,
                            padding = new RectOffset()
                            {
                                left = 7,
                                right = 0,
                                top = 5,
                                bottom = 5
                            },
                            imagePosition = ImagePosition.ImageLeft,
                        };
                    }

                    return _Button;
                }
            }

            [NoAutoStaticsCleanup]
            private static GUIContent _AssetStoreBtnContent;
            public static GUIContent AssetStoreBtnContent
            {
                get
                {
                    if (_AssetStoreBtnContent == null)
                    {
                        _AssetStoreBtnContent = new GUIContent("  前往资源商店 ", EditorGUIUtility.IconContent("Asset Store").image, "打开网页。\n\n链接可能包含推广 ID，佣金用于购买新资产并研究和开发兼容集成。");
                    }

                    return _AssetStoreBtnContent;
                }
            }

            [NoAutoStaticsCleanup]
            private static GUIStyle _H1;
            public static GUIStyle H1
            {
                get
                {
                    if (_H1 == null)
                    {
                        _H1 = new GUIStyle(GUI.skin.label)
                        {
                            richText = true,
                            alignment = TextAnchor.MiddleCenter,
                            wordWrap = true,
                            fontSize = 18,
                            fontStyle = FontStyle.Normal
                        };
                    }

                    return _H1;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle _H2;
            public static GUIStyle H2
            {
                get
                {
                    if (_H2 == null)
                    {
                        _H2 = new GUIStyle(GUI.skin.label)
                        {
                            richText = true,
                            alignment = TextAnchor.MiddleLeft,
                            wordWrap = true,
                            fontSize = 14,
                            fontStyle = FontStyle.Bold
                        };
                    }

                    return _H2;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle _Section;
            public static GUIStyle Section
            {
                get
                {
                    if (_Section == null)
                    {
                        _Section = new GUIStyle(EditorStyles.helpBox)
                        {
                            margin = new RectOffset(0, 0, -5, 5),
                            padding = new RectOffset(10, 10, 5, 5),
                            clipping = TextClipping.Clip,
                        };
                    }

                    return _Section;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle _WordWrapLabel;
            public static GUIStyle WordWrapLabel
            {
                get
                {
                    if (_WordWrapLabel == null) 
                    {
                        _WordWrapLabel = new GUIStyle(EditorStyles.label);
                        _WordWrapLabel.wordWrap = true;
                        _WordWrapLabel.richText = true;
                    }
                    
                    return _WordWrapLabel;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle _BoldLabel;
            public static GUIStyle BoldLabel
            {
                get
                {
                    if (_BoldLabel == null) 
                    {
                        _BoldLabel = new GUIStyle(EditorStyles.largeLabel);
                        _BoldLabel.fontStyle = FontStyle.Bold;
                    }
                    
                    return _BoldLabel;
                }
            }

            [NoAutoStaticsCleanup]
            private static GUIStyle _Tab;
            public static GUIStyle Tab
            {
                get
                {
                    if (_Tab == null)
                    {
                        _Tab = new GUIStyle(EditorStyles.miniButtonMid)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            stretchWidth = true,
                            richText = true,
                            wordWrap = true,
                            fontSize = 16,
                            fixedHeight = 27.5f,
                            fontStyle = FontStyle.Bold,
                            padding = new RectOffset()
                            {
                                left = 14,
                                right = 14,
                                top = 3,
                                bottom = 3
                            }
                        };
                    }

                    return _Tab;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle s_CenterBoldLabel;
            public static GUIStyle CenterBoldLabel
            {
                get
                {
                    if (s_CenterBoldLabel == null) {
                        s_CenterBoldLabel = new GUIStyle(EditorStyles.largeLabel);
                        s_CenterBoldLabel.alignment = TextAnchor.UpperCenter;
                        s_CenterBoldLabel.padding = new RectOffset();
                        s_CenterBoldLabel.fontStyle = FontStyle.Bold;
                    }
                    return s_CenterBoldLabel;
                }
            }
            
            [NoAutoStaticsCleanup]
            private static GUIStyle s_AddOnTitle;
            private static GUIStyle AddOnTitle
            {
                get
                {
                    if (s_AddOnTitle == null) {
                        s_AddOnTitle = new GUIStyle(CenterBoldLabel);
                        s_AddOnTitle.fontSize = 14;
                        s_AddOnTitle.alignment = TextAnchor.MiddleLeft;
                    }
                    return s_AddOnTitle;
                }
            }
            
        }
    }


    // These components do not have an original custom inspector.
    // Keep script reference read-only and all property drawers/serialization intact.
    public abstract class SW3ChineseDefaultEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty p = serializedObject.GetIterator();
            bool enterChildren = true;
            while (p.NextVisible(enterChildren))
            {
                using (new EditorGUI.DisabledScope(p.propertyPath == "m_Script"))
                    EditorGUILayout.PropertyField(p, new GUIContent(UI.ChineseLabel(p.displayName), p.tooltip), true);
                enterChildren = false;
            }
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(SetCustomWaterTime)), CanEditMultipleObjects]
    public sealed class SW3ChineseWaterTimeEditor : SW3ChineseDefaultEditor { }

    [CustomEditor(typeof(SetWaterPositionOffset)), CanEditMultipleObjects]
    public sealed class SW3ChineseWaterOffsetEditor : SW3ChineseDefaultEditor { }

    [CustomEditor(typeof(ParticleTrailEmitter)), CanEditMultipleObjects]
    public sealed class SW3ChineseParticleTrailEditor : SW3ChineseDefaultEditor { }

}
