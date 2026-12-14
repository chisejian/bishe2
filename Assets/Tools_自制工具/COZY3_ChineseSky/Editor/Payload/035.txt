using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using DistantLands.Cozy.Data;

namespace DistantLands.Cozy.EditorScripts
{
    [CustomEditor(typeof(SystemTimeModule))]
    public class CozySystemTimeModuleEditor : CozyModuleEditor
    {

        SystemTimeModule timeModule;
        public override ModuleCategory Category => ModuleCategory.time;
        public override string ModuleTitle => "系统时间";
        public override string ModuleSubtitle => "时间管理模块";
        public override string ModuleTooltip => "根据电脑的系统时间驱动游戏时间。";
        public VisualElement ProfileContainer => root.Q<VisualElement>("profile-container");
        public VisualElement Container => root.Q<VisualElement>("current-settings-container");
        VisualElement root;

        void OnEnable()
        {
            if (!target)
                return;

            timeModule = (SystemTimeModule)target;
        }

        public override Button DisplayWidget()
        {
            Button widget = LargeWidget();
            Label status = widget.Q<Label>("dynamic-status");
            status.text = timeModule.currentTime;
            VisualElement lowerContainer = widget.Q<VisualElement>("lower-container");

            lowerContainer.Add(new Label()
            {
                text = $"Currently it is {timeModule.currentTime.ToString()}"
            });
            Label dayYearLabel = new Label()
            {
                text = $"Day {timeModule.currentDay} of year {timeModule.currentYear}"
            };
            lowerContainer.Add(dayYearLabel);

            return widget;

        }

        public override VisualElement DisplayUI()
        {
            root = new VisualElement();

            VisualTreeAsset asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Packages/com.distantlands.cozy.core/Editor/UI/Modules/UXML/system-time-module-editor.uxml"
            );

            asset.CloneTree(root);
            root.Bind(serializedObject);

            return root;

        }

        public void PauseTime(object check)
        {
            timeModule.pauseTime = (bool)check;
        }

        public override void AddContextMenuItems(GenericMenu menu)
        {
            menu.AddItem(new GUIContent("暂停时间"), false, PauseTime, true);
            menu.AddItem(new GUIContent("继续时间"), false, PauseTime, false);
            menu.AddSeparator("");
        }

        public override void OpenDocumentationURL()
        {
            Application.OpenURL("https://distant-lands.gitbook.io/cozy-stylized-weather-documentation/how-it-works/modules/system-time-module");
        }


    }
}