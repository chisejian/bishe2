using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RobotOpening
{
    [RequireComponent(typeof(RobotOpeningSequence))]
    public sealed class OpeningAudioMenu : MonoBehaviour
    {
        [SerializeField] Button menuButton, quitButton;
        [SerializeField] Font panelFont;
        [Tooltip("拖入背景音乐，开场和游戏中循环播放。")]
        [SerializeField] AudioClip backgroundMusic;

        RobotOpeningSequence opening;
        AudioSource music;
        GameObject overlay;
        Slider firstSlider;
        float originalVolume;
        readonly Channel soundtrack = new Channel("Music");
        readonly Channel effects = new Channel("Effects");

        sealed class Channel
        {
            readonly string key;
            public float volume;
            public bool muted;
            public float Level => muted ? 0 : volume;
            public Channel(string name) { key = "NOYA.Audio." + name; }
            public void Load()
            {
                volume = Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1));
                muted = PlayerPrefs.GetInt(key + ".Muted", 0) != 0;
            }
            public void Store()
            {
                PlayerPrefs.SetFloat(key, volume);
                PlayerPrefs.SetInt(key + ".Muted", muted ? 1 : 0);
            }
        }

        void Awake()
        {
            opening = GetComponent<RobotOpeningSequence>();
            originalVolume = AudioListener.volume;
            soundtrack.Load();
            effects.Load();
            // PlayClipAtPoint and weather sources follow the listener. Music bypasses it.
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.ignoreListenerVolume = true;
            music.loop = true;
            music.clip = backgroundMusic;
            ApplyLevels();
            if (music.clip) music.Play();
            menuButton.onClick.AddListener(Open);
            quitButton.onClick.AddListener(Quit);
        }

        void ApplyLevels()
        {
            music.volume = soundtrack.Level;
            AudioListener.volume = originalVolume * effects.Level;
        }

        void Open()
        {
            if (opening.State != RobotOpeningSequence.OpeningState.Menu) return;
            if (!overlay) BuildPanel();
            opening.menuContent.interactable = false;
            opening.menuContent.blocksRaycasts = false;
            overlay.SetActive(true);
            firstSlider.Select();
        }

        void Update()
        {
            if (!overlay || !overlay.activeSelf) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
#else
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
        }

        void Close()
        {
            PlayerPrefs.Save();
            overlay.SetActive(false);
            opening.menuContent.interactable = true;
            opening.menuContent.blocksRaycasts = true;
            menuButton.Select();
        }

        void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            AudioListener.volume = originalVolume;
            if (menuButton) menuButton.onClick.RemoveListener(Open);
            if (quitButton) quitButton.onClick.RemoveListener(Quit);
            if (overlay) Destroy(overlay);
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        static Image Paint(RectTransform rect, Color color, bool hit = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }

        Text Caption(Transform parent, string value, float x, float y, float width, int size)
        {
            var text = Rect(parent, value, x, y, width, 58).gameObject.AddComponent<Text>();
            text.text = value;
            text.font = panelFont;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        Button ActionButton(Transform parent, string label, float x, float y)
        {
            var rect = Rect(parent, label, x, y, 152, 54);
            var frame = Paint(rect, Color.white, true);
            frame.sprite = quitButton.image.sprite;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            Caption(rect, label, 0, 0, 144, 24);
            return button;
        }

        void BuildPanel()
        {
            var shade = Rect(opening.menuCanvas.transform, "AudioSettings", 0, 0, 0, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            Paint(shade, new Color(0.02f, 0.04f, 0.08f, 0.62f), true);
            overlay = shade.gameObject;
            var panel = Rect(shade, "Panel", 0, 0, 850, 420);
            Paint(panel, new Color(0.055f, 0.105f, 0.14f, 0.96f));
            Caption(panel, "AUDIO", 0, 146, 400, 38);
            firstSlider = AddRow(panel, "Music", 52, soundtrack);
            AddRow(panel, "Sound FX", -38, effects);
            ActionButton(panel, "Back", 0, -144).onClick.AddListener(Close);
        }

        Slider AddRow(Transform panel, string title, float y, Channel channel)
        {
            Caption(panel, title, -310, y, 160, 28);
            var percent = Caption(panel, "Volume", 154, y, 100, 24);
            var toggle = ActionButton(panel, "Mute", 302, y);
            var label = toggle.GetComponentInChildren<Text>();
            var track = Rect(panel, title + " Volume", -60, y, 316, 56);
            Paint(track, Color.clear, true);
            var rail = Rect(track, "Track", 0, 0, 316, 6);
            Paint(rail, new Color(1, 1, 1, .24f));
            var fill = Paint(Rect(rail, "Fill", 0, 0, 0, 0), Color.white);
            var travel = Rect(track, "Handle Area", 0, 0, 316, 32);
            var knob = Paint(Rect(travel, "Handle", 0, 0, 16, 0), Color.white, true);
            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.SetValueWithoutNotify(channel.volume);

            void Refresh()
            {
                label.text = channel.muted ? "Unmute" : "Mute";
                percent.text = Mathf.RoundToInt(channel.Level * 100) + "%";
                fill.color = new Color(1, 1, 1, channel.muted ? .25f : 1);
            }
            Refresh();
            slider.onValueChanged.AddListener(value =>
            {
                channel.volume = value;
                channel.muted = false;
                channel.Store();
                ApplyLevels();
                Refresh();
            });
            toggle.onClick.AddListener(() =>
            {
                channel.muted = !channel.muted;
                channel.Store();
                ApplyLevels();
                Refresh();
            });
            return slider;
        }
    }
}
