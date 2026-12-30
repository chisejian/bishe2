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
        GameObject overlay, pausePanel;
        Button resumeButton;
        float previousScale;
        bool paused, returnToPause;
        bool[] enabledControls;
#if ENABLE_INPUT_SYSTEM
        PlayerInput playerInput;
#endif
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
            // Older scenes parent the speaker under the opening-only CanvasGroup.
            menuButton.transform.SetParent(opening.menuCanvas.transform, false);
#if ENABLE_INPUT_SYSTEM
            playerInput = opening.playerInputs.GetComponent<PlayerInput>();
#endif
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
            if (overlay && overlay.activeSelf) { Close(); return; }
            returnToPause = paused;
            if (returnToPause) pausePanel.SetActive(false);
            if (opening.IsGameplayReady) PauseGameplay();
            if (!overlay) BuildPanel();
            if (opening.State == RobotOpeningSequence.OpeningState.Menu)
                opening.menuContent.interactable = opening.menuContent.blocksRaycasts = false;
            overlay.SetActive(true);
            firstSlider.Select();
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (overlay && overlay.activeSelf)
            {
                if (opening.IsGameplayReady && !paused) PauseGameplay();
                if (escape) Close();
                return;
            }
            if (!opening.IsGameplayReady) return;
            if (escape)
            {
                if (paused) Resume();
                else ShowPause();
                return;
            }
            if (paused) return;
#if ENABLE_INPUT_SYSTEM
            bool drag = Mouse.current != null && Mouse.current.rightButton.isPressed;
            bool mouseLook = !playerInput || string.IsNullOrEmpty(playerInput.currentControlScheme)
                || playerInput.currentControlScheme == "KeyboardMouse";
#else
            bool drag = Input.GetMouseButton(1);
            bool mouseLook = true;
#endif
            SetPointer(drag && mouseLook && Application.isFocused);
            if (mouseLook && !drag) opening.playerInputs.look = Vector2.zero;
        }

        void SetPointer(bool locked)
        {
            var input = opening.playerInputs;
            input.cursorLocked = locked;
            if ((Cursor.lockState == CursorLockMode.Locked) != locked || Cursor.visible == locked)
                input.SetCursorState(locked);
        }

        void PauseGameplay()
        {
            if (paused) return;
            paused = true;
            previousScale = Time.timeScale;
            Time.timeScale = 0;
            SetPointer(false);
            var controls = opening.controlsToGate;
            enabledControls = new bool[controls.Length];
            for (int i = 0; i < controls.Length; i++)
            {
                if (!controls[i]) continue;
                enabledControls[i] = controls[i].enabled;
                controls[i].enabled = false;
            }
            ResetInput();
        }

        void ResetInput()
        {
            var input = opening.playerInputs;
            if (!input) return;
            input.move = input.look = Vector2.zero;
            input.jump = input.sprint = false;
        }

        void ShowPause()
        {
            PauseGameplay();
            if (!pausePanel)
            {
                var shade = Shade("PauseMenu");
                pausePanel = shade.gameObject;
                resumeButton = ActionButton(shade, "Resume", 0, 40);
                resumeButton.onClick.AddListener(Resume);
                ActionButton(shade, "Quit", 0, -40).onClick.AddListener(Quit);
            }
            pausePanel.SetActive(true);
            resumeButton.Select();
        }

        void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = previousScale;
            if (pausePanel) pausePanel.SetActive(false);
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events) events.SetSelectedGameObject(null);
            if (!opening) return;
            ResetInput();
            var controls = opening.controlsToGate;
            for (int i = 0; i < enabledControls.Length; i++)
                if (enabledControls[i] && controls[i]) controls[i].enabled = true;
        }

        void Close()
        {
            PlayerPrefs.Save();
            overlay.SetActive(false);
            if (returnToPause) ShowPause();
            else if (paused) Resume();
            else if (opening.State == RobotOpeningSequence.OpeningState.Menu)
            {
                opening.menuContent.interactable = opening.menuContent.blocksRaycasts = true;
                menuButton.Select();
            }
        }

        void OnDisable()
        {
            if (overlay) overlay.SetActive(false);
            Resume();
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
            if (pausePanel) Destroy(pausePanel);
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

        RectTransform Shade(string name)
        {
            var shade = Rect(opening.menuCanvas.transform, name, 0, 0, 0, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            Paint(shade, new Color(0.02f, 0.04f, 0.08f, 0.62f), true);
            menuButton.transform.SetAsLastSibling();
            return shade;
        }

        void BuildPanel()
        {
            var shade = Shade("AudioSettings");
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
