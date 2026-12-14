using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using System.Collections.Generic;

namespace DistantLands.Cozy.EditorScripts
{
    [CustomEditor(typeof(CozySaveLoadModule))]
    public class CozySaveLoadModuleEditor : CozyModuleEditor
    {

        CozySaveLoadModule saveLoadModule;
        public override ModuleCategory Category => ModuleCategory.utility;
        public override string ModuleTitle => "保存与读取";
        public override string ModuleSubtitle => "存档管理模块";
        public override string ModuleTooltip => "保存和读取 COZY 的天气状态。";

        public VisualElement Container => root.Q<VisualElement>("current-settings-container");
        Button widget;
        VisualElement root;

        void OnEnable()
        {
            if (!target)
                return;

            saveLoadModule = (CozySaveLoadModule)target;
        }

        public override Button DisplayWidget()
        {
            widget = SmallWidget();
            Label status = widget.Q<Label>("dynamic-status");
            status.text = "";

            return widget;

        }

        public override void AddContextMenuItems(GenericMenu menu)
        {
            menu.AddItem(new GUIContent("保存"), false, saveLoadModule.Save);
            menu.AddItem(new GUIContent("读取"), false, saveLoadModule.Load);
            menu.AddSeparator("");
        }

        public override VisualElement DisplayUI()
        {
            root = new VisualElement();

            Label label = new Label("操作");
            label.AddToClassList("h1");
            root.Add(label);

            VisualElement container = new VisualElement();
            container.AddToClassList("section-bg");
            PopupField<int> popup = new PopupField<int>("Save Slot", new List<int>() { 0, 1, 2, 3, 4 }, 0);
            container.Add(popup);

            VisualElement buttonHolder = new VisualElement();
            // buttonHolder.AddToClassList("flex-row");
            Button saveButton = new Button();
            saveButton.text = "保存";
            saveButton.RegisterCallback<ClickEvent>((ClickEvent) => { 
                saveLoadModule.Save(popup.value);
             });
            Button loadButton = new Button();
            loadButton.text = "读取";
            loadButton.RegisterCallback<ClickEvent>((ClickEvent) => { 
                saveLoadModule.Load(popup.value);
             });
            buttonHolder.Add(saveButton);
            buttonHolder.Add(loadButton);
            container.Add(buttonHolder);

            root.Add(container);


            return root;

        }

        public override void OpenDocumentationURL()
        {
            Application.OpenURL("https://distant-lands.gitbook.io/cozy-stylized-weather-documentation/how-it-works/modules/save-and-load-module");
        }


    }
}