using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    // The hierarchy and rows are authored in a prefab; only binding data changes at runtime.
    public sealed class KeyboardBindingsPanel : MonoBehaviour
    {
        private static readonly string[] ActionNames =
        {
            "向左移动", "向右移动", "向上移动", "向下移动",
            "攻击", "冲刺", "暂停", "切换小地图", "按住展开小地图"
        };
        private static readonly string[] GamepadActionNames = { "攻击", "冲刺", "暂停", "切换小地图", "按住展开小地图" };
        private static readonly KeyCode[] Keys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        [SerializeField] private Button[] bindingButtons;
        [SerializeField] private TMP_Text[] bindingLabels;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button deviceButton;
        [SerializeField] private TMP_Text title;
        [SerializeField] private KeyboardBindingsPaperViewRefs paperRefs;

        private int waitingFor = -1;
        private int captureAfterFrame;
        private bool gamepadMode;
        private readonly float[] axisRest = new float[GameplayGamepadBindings.HoldAxes.Length];
        private readonly List<RaycastResult> pointerRaycastResults = new List<RaycastResult>(16);
        private Vector2 navigationRest;
        public bool IsOpen => gameObject.activeSelf;
        public bool IsCapturing => waitingFor >= 0;
        public event Action Closed;

        private void Awake()
        {
            for (int i = 0; i < bindingButtons.Length; i++)
            {
                int index = i;
                bindingButtons[i].onClick.AddListener(() => BeginCapture(index));
            }
            resetButton.onClick.AddListener(ResetBindings);
            closeButton.onClick.AddListener(Close);
            if (paperRefs != null && paperRefs.HasDualDeviceTabs)
            {
                paperRefs.KeyboardTabButton.onClick.AddListener(SelectKeyboardDevice);
                deviceButton.onClick.AddListener(SelectGamepadDevice);
            }
            else
            {
                deviceButton.onClick.AddListener(SwitchDevice);
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            waitingFor = -1;
            gamepadMode = false;
            SetMessage("选择操作后按下新按键；Esc 取消。", false, false);
            RefreshRows();
            GamepadNavigation.Configure(gameObject);
        }

        public void Back()
        {
            if (waitingFor >= 0)
            {
                waitingFor = -1;
                SetMessage("已取消修改。", false, false);
                RefreshRows();
            }
            else Close();
        }

        public void Close()
        {
            waitingFor = -1;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void BeginCapture(int index)
        {
            if (index < 0 || index >= (gamepadMode ? GamepadActionNames.Length : ActionNames.Length)) return;
            waitingFor = index;
            captureAfterFrame = Time.frameCount;
            if (gamepadMode)
            {
                for (int i = 0; i < axisRest.Length; i++) axisRest[i] = Input.GetAxisRaw(GameplayGamepadBindings.HoldAxes[i]);
                navigationRest = new Vector2(Input.GetAxisRaw("GamepadLeftHorizontal"), Input.GetAxisRaw("GamepadLeftVertical"));
            }
            SetMessage(gamepadMode ? "请按手柄按键；展开地图也可按扳机。B 取消。" : "请按下新按键；Esc 取消。", false, false);
            RefreshRows();
        }

        private void Update()
        {
            if (waitingFor < 0 || Time.frameCount <= captureAfterFrame) return;
            if (gamepadMode)
            {
                CaptureGamepad();
                return;
            }
            if (!Input.anyKeyDown) return;
            for (int i = 0; i < Keys.Length; i++)
            {
                KeyCode key = Keys[i];
                // Mouse buttons are valid bindings now that attack defaults to the left button.
                if (key <= KeyCode.None || key > KeyCode.Mouse2 || key == KeyCode.Escape || !Input.GetKeyDown(key)) continue;
                if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse2 && IsPointerOverPanelSelectable()) continue;
                KeyboardAction action = (KeyboardAction)waitingFor;
                if (!GameplayKeyBindings.TrySetKey(action, key, out KeyboardAction conflict))
                {
                    SetMessage("该按键已用于：" + ActionNames[(int)conflict], true, false);
                    return;
                }
                waitingFor = -1;
                SetMessage("按键已保存。", false, true);
                RefreshRows();
                return;
            }
        }

        private bool IsPointerOverPanelSelectable()
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            var pointerData = new PointerEventData(events) { position = Input.mousePosition };
            pointerRaycastResults.Clear();
            events.RaycastAll(pointerData, pointerRaycastResults);
            for (int i = 0; i < pointerRaycastResults.Count; i++)
            {
                GameObject hit = pointerRaycastResults[i].gameObject;
                if (hit == null || !hit.transform.IsChildOf(transform)) continue;
                var selectable = hit.GetComponentInParent<Selectable>();
                if (selectable != null && selectable.transform.IsChildOf(transform) && selectable.IsInteractable())
                    return true;
            }
            return false;
        }

        private void CaptureGamepad()
        {
            for (int i = 2; i < 20; i++)
            {
                var key = KeyCode.JoystickButton0 + i;
                if (!Input.GetKeyDown(key)) continue;
                if (!GameplayGamepadBindings.TrySetButton((GamepadAction)waitingFor, key, out GamepadAction conflict))
                {
                    SetMessage("该按键已用于：" + GamepadActionNames[(int)conflict], true, false);
                    return;
                }
                CompleteCapture();
                return;
            }
            if (waitingFor != (int)GamepadAction.MinimapHold) return;
            var navigation = new Vector2(Input.GetAxisRaw("GamepadLeftHorizontal"), Input.GetAxisRaw("GamepadLeftVertical"));
            if ((navigation - navigationRest).sqrMagnitude > 0.0625f) return;
            for (int i = 0; i < axisRest.Length; i++)
            {
                float delta = Input.GetAxisRaw(GameplayGamepadBindings.HoldAxes[i]) - axisRest[i];
                if (Mathf.Abs(delta) < 0.6f) continue;
                if (GameplayGamepadBindings.TrySetHoldAxis(i, axisRest[i], delta > 0f ? 1 : -1)) CompleteCapture();
                return;
            }
        }

        private void CompleteCapture()
        {
            waitingFor = -1;
            SetMessage("按键已保存。", false, true);
            RefreshRows();
        }

        private void SelectKeyboardDevice()
        {
            if (!gamepadMode && waitingFor < 0) return;
            SetDeviceMode(false);
        }

        private void SelectGamepadDevice()
        {
            if (gamepadMode && waitingFor < 0) return;
            SetDeviceMode(true);
        }

        private void SwitchDevice()
        {
            SetDeviceMode(!gamepadMode);
        }

        private void SetDeviceMode(bool useGamepad)
        {
            waitingFor = -1;
            gamepadMode = useGamepad;
            SetMessage(gamepadMode ? "A/B 保留用于菜单；左摇杆导航不可修改。" : "选择操作后按下新按键；Esc 取消。", false, false);
            RefreshRows();
            GamepadNavigation.Configure(gameObject);
        }

        private void ResetBindings()
        {
            waitingFor = -1;
            if (gamepadMode) GameplayGamepadBindings.ResetToDefaults();
            else GameplayKeyBindings.ResetToDefaults();
            SetMessage(gamepadMode ? "已恢复默认手柄键位。" : "已恢复默认键盘键位。", false, true);
            RefreshRows();
        }

        private void SetMessage(string text, bool isError, bool isSuccess)
        {
            if (message != null) message.text = text;
            if (paperRefs != null) paperRefs.ApplyMessageTone(message, isError, isSuccess);
        }

        private void RefreshRows()
        {
            bool dualTabs = paperRefs != null && paperRefs.HasDualDeviceTabs;
            bool separateLabels = paperRefs != null && paperRefs.HasSeparateActionLabels;

            if (dualTabs)
            {
                title.text = "按键设置";
                paperRefs.ApplyDeviceTabState(gamepadMode);
            }
            else
            {
                title.text = gamepadMode ? "手柄按键设置" : "键盘按键设置";
                var devLabel = deviceButton.GetComponentInChildren<TMP_Text>(true);
                if (devLabel != null) devLabel.text = gamepadMode ? "切换到键盘" : "切换到手柄";
            }

            for (int i = 0; i < bindingLabels.Length && i < ActionNames.Length; i++)
            {
                bool visible = !gamepadMode || i < GamepadActionNames.Length;
                bindingButtons[i].gameObject.SetActive(visible);
                if (!visible) continue;
                string actionName = gamepadMode ? GamepadActionNames[i] : ActionNames[i];
                string value;
                if (waitingFor == i) value = separateLabels ? "按新键…" : "按下新按键…";
                else if (!gamepadMode) value = GameplayKeyBindings.FormatKey(GameplayKeyBindings.GetKey((KeyboardAction)i));
                else if (i != (int)GamepadAction.MinimapHold) value = GameplayGamepadBindings.FormatButton(GameplayGamepadBindings.GetButton((GamepadAction)i));
                else value = GameplayGamepadBindings.FormatHoldBinding();

                if (separateLabels)
                {
                    paperRefs.SetActionLabel(i, actionName);
                    bindingLabels[i].text = value;
                }
                else
                {
                    bindingLabels[i].text = actionName + "：" + value;
                }
            }
            if (paperRefs != null) paperRefs.ApplyRowStates(waitingFor, gamepadMode ? GamepadActionNames.Length : ActionNames.Length);
        }
    }
}
