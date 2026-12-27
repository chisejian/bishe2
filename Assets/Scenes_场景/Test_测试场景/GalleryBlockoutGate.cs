using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class GalleryBlockoutGate : MonoBehaviour
{
    public Transform player;
    public Transform viewingSpot;
    public Transform exit;
    public Transform door;
    public Light confirmation;
    private bool unlocked;
    private bool finished;
    private bool nearMural;
    private Vector3 closedPosition;

    private void Start() => closedPosition = door.localPosition;

    private void Update()
    {
        nearMural = (player.position - viewingSpot.position).sqrMagnitude < 9f;
#if ENABLE_INPUT_SYSTEM
        bool confirm = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        bool confirm = Input.GetKeyDown(KeyCode.E);
#endif
        if (!unlocked && nearMural && confirm)
        {
            unlocked = true;
            confirmation.enabled = true;
        }

        if (unlocked)
        {
            door.localPosition = Vector3.MoveTowards(door.localPosition,
                closedPosition + Vector3.up * 4.5f, 3f * Time.deltaTime);
            finished |= (player.position - exit.position).sqrMagnitude < 4f;
        }
    }

    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        string label = finished ? "已到达下一关入口" : unlocked ? "出口已打开 · 沿右侧走廊前进" :
            nearMural ? "观察墙上的手势符号 · E 模拟识别" : "W/S 前后移动 · A/D 转向 · 寻找受光的墙";
        GUI.Box(new Rect((Screen.width - 440) / 2f, Screen.height - 66, 440, 40), label, style);
    }
}

