using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RobotOpening.EditorTools
{
    [CustomEditor(typeof(RobotOpeningSequence))]
    public sealed class RobotOpeningSequenceEditor : UnityEditor.Editor
    {
        bool showReferences;
        public override void OnInspectorGUI()
        {
            var opening=(RobotOpeningSequence)target;
            serializedObject.Update();
            using(new EditorGUI.DisabledScope(Application.isPlaying)) Draw("playOpening");
            if(!Application.isPlaying)
                EditorGUILayout.HelpBox("点击“运行预览”，停留在开始菜单后调滑块，即可实时查看坐姿和镜头。退出运行前点击“保留当前参数”。",MessageType.Info);
            else if(opening.State==RobotOpeningSequence.OpeningState.Menu)
                EditorGUILayout.HelpBox("正在实时预览。调整满意后，点击“保留当前参数”，停止运行后按 Ctrl+S 保存场景。",MessageType.Info);
            else
                EditorGUILayout.HelpBox("坐姿和菜单镜头仅在开始菜单阶段预览。重新运行可回到菜单。",MessageType.Info);

            using(new EditorGUILayout.HorizontalScope())
            {
                if(!Application.isPlaying)
                {
                    using(new EditorGUI.DisabledScope(!opening.playOpening))
                        if(GUILayout.Button("运行预览",GUILayout.Height(28))){serializedObject.ApplyModifiedProperties();EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                }
                if(GUILayout.Button(Application.isPlaying?"保留当前参数":"保存场景参数",GUILayout.Height(28)))
                {
                    serializedObject.ApplyModifiedProperties();
                    if(Application.isPlaying) OpeningTuningPersistence.KeepCurrentParameters(opening);
                    else if(!string.IsNullOrEmpty(opening.gameObject.scene.path)) EditorSceneManager.SaveScene(opening.gameObject.scene);
                }
            }
            if(OpeningTuningPersistence.HasPendingParameters)
                EditorGUILayout.HelpBox("已暂存：停止运行时会自动写回这些参数。之后按 Ctrl+S 保存场景。",MessageType.Info);
            else if(!Application.isPlaying&&!string.IsNullOrEmpty(OpeningTuningPersistence.LastMessage))
                EditorGUILayout.HelpBox(OpeningTuningPersistence.LastMessage,MessageType.Info);

            bool editingLocked=Application.isPlaying&&opening.State!=RobotOpeningSequence.OpeningState.Menu;
            using(new EditorGUI.DisabledScope(editingLocked))
            {
                Section("腿部：张开与屈折");
                Draw("thighSpreadAngle","thighPitchAngle","shinSpreadAngle","shinPitchAngle");
                Section("手臂：张开与支撑方向");
                Draw("upperArmSpreadAngle","upperArmForwardAngle","forearmSpreadAngle","forearmForwardAngle");
                Section("身体：前后倾、侧倾与扭转");
                Draw("torsoForwardLean","torsoSideLean","torsoTwist");
                Section("坐姿高度");
                Draw("autoGroundSeatedFeet");
                using(new EditorGUI.DisabledScope(opening.autoGroundSeatedFeet)) Draw("seatedPelvisHeight");
                Draw("seatedHeightOffset");
                EditorGUILayout.HelpBox("自动贴地会随腿部姿势修正身体高度。要整体升降，请调“坐姿整体高度微调”；要直接指定骨盆高度，请关闭自动贴地。",MessageType.None);
                if(GUILayout.Button("恢复默认坐姿"))
                {
                    serializedObject.ApplyModifiedProperties();Undo.RecordObject(opening,"恢复默认坐姿");opening.ResetSeatedPoseParameters();
                    EditorUtility.SetDirty(opening);if(!Application.isPlaying)EditorSceneManager.MarkSceneDirty(opening.gameObject.scene);serializedObject.Update();
                }
                Section("开场镜头：菜单阶段可实时预览");
                Draw("menuCameraOffset","menuLookHeight","menuFieldOfView","cameraArcWidth");
                Section("起身与运镜时长");Draw("standDuration","cameraDuration","gameTitle");
            }
            EditorGUILayout.Space();showReferences=EditorGUILayout.Foldout(showReferences,"角色与界面引用（通常无需修改）",true);
            if(showReferences)using(new EditorGUI.DisabledScope(Application.isPlaying))
                Draw("playerAnimator","visualRoot","gameplayCamera","characterController","playerInputs","controlsToGate","menuCanvas","menuContent","openingFade","startButton","startButtonRect","continueLabelRect","startAnchor","continueAnchor","titleText");
            serializedObject.ApplyModifiedProperties();
        }
        void Draw(params string[] names)
        {
            foreach(string name in names)
            {
                var p=serializedObject.FindProperty(name);if(p==null)continue;
                var field=typeof(RobotOpeningSequence).GetField(name);
                var range=field?.GetCustomAttributes(typeof(RangeAttribute),true).FirstOrDefault() as RangeAttribute;
                var label=new GUIContent(p.displayName,p.tooltip);
                if(p.propertyType==SerializedPropertyType.Float&&range!=null)p.floatValue=EditorGUILayout.Slider(label,p.floatValue,range.min,range.max);
                else if(p.propertyType==SerializedPropertyType.Vector3)p.vector3Value=EditorGUILayout.Vector3Field(label,p.vector3Value);
                else EditorGUILayout.PropertyField(p,true);
            }
        }
        static void Section(string title){EditorGUILayout.Space(7);EditorGUILayout.LabelField(title,EditorStyles.boldLabel);}
    }

    [InitializeOnLoad]
    public static class OpeningTuningPersistence
    {
        const string PendingKey="RobotOpening.PendingTuning";
        const string MessageKey="RobotOpening.TuningMessage";
        public static bool HasPendingParameters=>!string.IsNullOrEmpty(SessionState.GetString(PendingKey,""));
        public static string LastMessage=>SessionState.GetString(MessageKey,"");
        static readonly string[] ParameterNames={
            "playOpening","seatedPelvisHeight","autoGroundSeatedFeet","seatedHeightOffset",
            "thighSpreadAngle","thighPitchAngle","shinSpreadAngle","shinPitchAngle",
            "upperArmSpreadAngle","upperArmForwardAngle","forearmSpreadAngle","forearmForwardAngle",
            "torsoForwardLean","torsoSideLean","torsoTwist","standDuration","cameraDuration",
            "menuCameraOffset","menuLookHeight","menuFieldOfView","cameraArcWidth","gameTitle"};
        [Serializable] class Value {public string name;public int kind;public float number;public bool boolean;public Vector3 vector;public string text;}
        [Serializable] class Snapshot {public string scenePath;public string objectPath;public List<Value> values=new List<Value>();}
        static OpeningTuningPersistence(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode&&HasPendingParameters)EditorApplication.delayCall+=ApplyPending;};}

        public static string ExportParameters(RobotOpeningSequence target)
        {
            var snapshot=new Snapshot{scenePath=target.gameObject.scene.path,objectPath=ObjectPath(target.transform)};
            var so=new SerializedObject(target);
            foreach(string name in ParameterNames){var p=so.FindProperty(name);if(p==null)continue;var value=new Value{name=name,kind=(int)p.propertyType};
                switch(p.propertyType){case SerializedPropertyType.Float:value.number=p.floatValue;break;case SerializedPropertyType.Boolean:value.boolean=p.boolValue;break;case SerializedPropertyType.Vector3:value.vector=p.vector3Value;break;case SerializedPropertyType.String:value.text=p.stringValue;break;default:continue;}snapshot.values.Add(value);}
            return JsonUtility.ToJson(snapshot);
        }
        public static void KeepCurrentParameters(RobotOpeningSequence target)
        {
            if(string.IsNullOrEmpty(target.gameObject.scene.path)){Debug.LogWarning("请先保存当前场景，再保留开场参数。",target);return;}
            SessionState.SetString(PendingKey,ExportParameters(target));SessionState.SetString(MessageKey,"");
        }
        public static void RestoreParameters(RobotOpeningSequence target,string json)
        {
            var snapshot=JsonUtility.FromJson<Snapshot>(json);Undo.RecordObject(target,"写回开场调节参数");var so=new SerializedObject(target);
            foreach(var value in snapshot.values){if(!ParameterNames.Contains(value.name))continue;var p=so.FindProperty(value.name);if(p==null||((int)p.propertyType)!=value.kind)continue;
                switch(p.propertyType){case SerializedPropertyType.Float:p.floatValue=value.number;break;case SerializedPropertyType.Boolean:p.boolValue=value.boolean;break;case SerializedPropertyType.Vector3:p.vector3Value=value.vector;break;case SerializedPropertyType.String:p.stringValue=value.text;break;}}
            so.ApplyModifiedProperties();EditorUtility.SetDirty(target);if(!Application.isPlaying)EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        }
        static void ApplyPending()
        {
            string json=SessionState.GetString(PendingKey,"");if(string.IsNullOrEmpty(json))return;
            var snapshot=JsonUtility.FromJson<Snapshot>(json);
            var target=Resources.FindObjectsOfTypeAll<RobotOpeningSequence>().FirstOrDefault(o=>!EditorUtility.IsPersistent(o)&&o.gameObject.scene.IsValid()&&o.gameObject.scene.path==snapshot.scenePath&&ObjectPath(o.transform)==snapshot.objectPath);
            if(!target){SessionState.SetString(MessageKey,"未找到原开场对象，已保留暂存参数。请打开原场景后再停止一次运行。");return;}
            RestoreParameters(target,json);SessionState.EraseString(PendingKey);SessionState.SetString(MessageKey,"参数已写回。请按 Ctrl+S 保存当前场景。");Selection.activeGameObject=target.gameObject;
        }
        static string ObjectPath(Transform t)=>t.parent?ObjectPath(t.parent)+"/"+t.name:t.name;
    }
}
