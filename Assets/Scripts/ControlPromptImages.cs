using TMPro;
using EachOneCoin.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public class ControlPromptImages : MonoBehaviour
{
    [SerializeField] private Texture2D keyboardW;
    [SerializeField] private Texture2D keyboardA;
    [SerializeField] private Texture2D keyboardS;
    [SerializeField] private Texture2D keyboardD;
    [SerializeField] private Texture2D keyboardArrows;
    [SerializeField] private Texture2D keyboardEnter;
    [SerializeField] private Texture2D keyboardEscape;
    [SerializeField] private Texture2D mouseMove;
    [SerializeField] private Texture2D mouseLeft;
    [SerializeField] private Texture2D xboxStick;
    [SerializeField] private Texture2D xboxA;
    [SerializeField] private Texture2D xboxB;
    [SerializeField] private Texture2D xboxMenu;
    [SerializeField] private Texture2D keyboardM;
    [SerializeField] private Texture2D xboxView;
    [SerializeField] private Texture2D keyboardSpace, keyboardShift, keyboardCapsLock;
    [SerializeField] private Texture2D xboxX, xboxLB, xboxRT;

    [SerializeField] private RawImage[] movementIcons;
    [SerializeField] private RawImage actionIcon;
    [SerializeField] private RawImage backIcon;
    [SerializeField] private RawImage minimapIcon;
    [SerializeField] private TMP_Text movementLabel;
    [SerializeField] private TMP_Text actionLabel;
    [SerializeField] private TMP_Text backLabel;
    [SerializeField] private TMP_Text minimapLabel;
    [SerializeField] private RawImage attackIcon, aimIcon, sprintIcon, minimapHoldIcon;
    [SerializeField] private TMP_Text attackLabel, sprintLabel, minimapHoldLabel;

    public void Refresh(bool visible, bool gamepad, bool playing, bool canGoBack)
    {
        gameObject.SetActive(visible);
        if (!visible) return;

        Texture2D[] keyboardMovement = { keyboardW, keyboardA, keyboardS, keyboardD, keyboardArrows };
        bool customMovement = !gamepad && playing &&
            (GameplayKeyBindings.GetKey(KeyboardAction.MoveUp) != KeyCode.W || GameplayKeyBindings.GetKey(KeyboardAction.MoveLeft) != KeyCode.A ||
             GameplayKeyBindings.GetKey(KeyboardAction.MoveDown) != KeyCode.S || GameplayKeyBindings.GetKey(KeyboardAction.MoveRight) != KeyCode.D);
        for (int i = 0; i < movementIcons.Length; i++)
        {
            bool active = !customMovement && (gamepad || !playing ? i == 0 : true);
            movementIcons[i].gameObject.SetActive(active);
            if (active) movementIcons[i].texture = gamepad ? xboxStick : playing ? keyboardMovement[i] : mouseMove;
        }
        movementLabel.text = customMovement
            ? $"移动 [{GameplayKeyBindings.GetKey(KeyboardAction.MoveUp)}/{GameplayKeyBindings.GetKey(KeyboardAction.MoveLeft)}/{GameplayKeyBindings.GetKey(KeyboardAction.MoveDown)}/{GameplayKeyBindings.GetKey(KeyboardAction.MoveRight)}]"
            : playing ? "移动" : "选择";
        bool customPause = playing && (gamepad ? GameplayGamepadBindings.GetButton(GamepadAction.Pause) != KeyCode.JoystickButton7 : GameplayKeyBindings.GetKey(KeyboardAction.Pause) != KeyCode.Escape);
        actionIcon.gameObject.SetActive(!customPause);
        actionIcon.texture = gamepad ? (playing ? xboxMenu : xboxA) : (playing ? keyboardEscape : mouseLeft);
        string pauseName = gamepad ? GameplayGamepadBindings.FormatButton(GameplayGamepadBindings.GetButton(GamepadAction.Pause)) : GameplayKeyBindings.GetKey(KeyboardAction.Pause).ToString();
        actionLabel.text = customPause ? $"暂停 [{pauseName}]" : playing ? "暂停" : "确认";
        if (minimapIcon != null)
        {
            minimapIcon.gameObject.SetActive(playing && (gamepad ? GameplayGamepadBindings.GetButton(GamepadAction.MinimapToggle) == KeyCode.JoystickButton6 : GameplayKeyBindings.GetKey(KeyboardAction.MinimapToggle) == KeyCode.M));
            if (playing) minimapIcon.texture = gamepad ? xboxView : keyboardM;
        }
        if (minimapLabel != null)
        {
            minimapLabel.gameObject.SetActive(playing);
            if (playing)
            {
                KeyCode key = gamepad ? GameplayGamepadBindings.GetButton(GamepadAction.MinimapToggle) : GameplayKeyBindings.GetKey(KeyboardAction.MinimapToggle);
                bool custom = gamepad ? key != KeyCode.JoystickButton6 : key != KeyCode.M;
                minimapLabel.text = custom ? $"切换地图 [{(gamepad ? GameplayGamepadBindings.FormatButton(key) : key.ToString())}]" : "切换地图";
            }
        }
        KeyCode attack = gamepad ? GameplayGamepadBindings.GetButton(GamepadAction.Attack) : GameplayKeyBindings.GetKey(KeyboardAction.Attack);
        KeyCode sprint = gamepad ? GameplayGamepadBindings.GetButton(GamepadAction.Sprint) : GameplayKeyBindings.GetKey(KeyboardAction.Sprint);
        bool customAttack = gamepad ? attack != KeyCode.JoystickButton2 : attack != GameplayKeyBindings.GetDefault(KeyboardAction.Attack);
        bool customSprint = gamepad ? sprint != KeyCode.JoystickButton5 : sprint != KeyCode.LeftShift;
        bool customHold = gamepad ? !GameplayGamepadBindings.HoldUsesAxis || GameplayGamepadBindings.HoldAxisName != "GamepadAxis3" || GameplayGamepadBindings.HoldRest != 0f || GameplayGamepadBindings.HoldSign != 1 : GameplayKeyBindings.GetKey(KeyboardAction.MinimapHold) != KeyCode.CapsLock;
        string holdName = gamepad ? GameplayGamepadBindings.FormatHoldBinding() : GameplayKeyBindings.GetKey(KeyboardAction.MinimapHold).ToString();
        string attackName = gamepad ? GameplayGamepadBindings.FormatButton(attack) : GameplayKeyBindings.FormatKey(attack);
        // keyboardSpace stays as the fallback so an unassigned mouse icon never hides the attack prompt.
        SetGameplayPrompt(attackIcon, playing && !customAttack, gamepad ? xboxX : (mouseLeft != null ? mouseLeft : keyboardSpace));
        SetGameplayPrompt(aimIcon, playing, gamepad ? xboxStick : mouseMove);
        SetGameplayPrompt(sprintIcon, playing && !customSprint, gamepad ? xboxLB : keyboardShift);
        SetGameplayPrompt(minimapHoldIcon, playing && !customHold, gamepad ? xboxRT : keyboardCapsLock);
        if (attackLabel != null) { attackLabel.gameObject.SetActive(playing); attackLabel.text = customAttack ? $"按住 {attackName} 蓄力，松开攻击" : "按住蓄力，松开攻击"; }
        if (sprintLabel != null) { sprintLabel.gameObject.SetActive(playing); sprintLabel.text = customSprint ? $"按住 {(gamepad ? GameplayGamepadBindings.FormatButton(sprint) : sprint.ToString())} 冲刺" : "按住冲刺"; }
        if (minimapHoldLabel != null) { minimapHoldLabel.gameObject.SetActive(playing); minimapHoldLabel.text = customHold ? $"按住 {holdName} 展开" : "按住展开"; }
        backIcon.gameObject.SetActive(canGoBack);
        backLabel.gameObject.SetActive(canGoBack);
        backIcon.texture = gamepad ? xboxB : keyboardEscape;
    }

    private static void SetGameplayPrompt(RawImage image, bool playing, Texture2D texture)
    {
        if (image == null) return;
        image.gameObject.SetActive(playing);
        if (playing) image.texture = texture;
    }

}
