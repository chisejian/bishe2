using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace DistantLands.Cozy.EditorScripts
{
    // Translate visible text only. Element names, binding paths and resource names stay intact.
    public static class CozyChineseTree
    {
        static readonly ConditionalWeakTable<VisualElement, object> Attached = new ConditionalWeakTable<VisualElement, object>();
        static readonly ConditionalWeakTable<VisualElement, object> Popups = new ConditionalWeakTable<VisualElement, object>();

        public static void Attach(VisualElement root)
        {
            if (root == null || Attached.TryGetValue(root, out _)) return;
            Attached.Add(root, new object());
            Apply(root);
            var task = root.schedule.Execute(() => Apply(root)).Every(500);
            root.RegisterCallback<DetachFromPanelEvent>(evt => task.Pause());
            root.RegisterCallback<AttachToPanelEvent>(evt => task.Resume());
        }

        static void Apply(VisualElement root)
        {
            root.Query<VisualElement>().ForEach(element =>
            {
                var popup = element as PopupField<string>;
                if (popup != null && !Popups.TryGetValue(popup, out _))
                {
                    Popups.Add(popup, new object());
                    popup.formatListItemCallback = CozyChineseText.T;
                    popup.formatSelectedValueCallback = CozyChineseText.T;
                }
                if (!string.IsNullOrEmpty(element.tooltip))
                {
                    string translated = CozyChineseText.T(element.tooltip);
                    if (translated != element.tooltip) element.tooltip = translated;
                }
                Label label = element as Label;
                if (label != null)
                {
                    // An editable text field is user data, not a UI label.
                    if (label.GetFirstAncestorOfType<TextField>() != null) return;
                    string translated = CozyChineseText.T(label.text);
                    if (translated != label.text) label.text = translated;
                }
                Button button = element as Button;
                if (button != null && !string.IsNullOrEmpty(button.text))
                {
                    string translated = CozyChineseText.T(button.text);
                    if (translated != button.text) button.text = translated;
                }
            });
        }
    }
}
