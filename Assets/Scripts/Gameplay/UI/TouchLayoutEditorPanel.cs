using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    // Both settings pages use this static prefab. Changes remain a draft until Save is pressed.
    public sealed class TouchLayoutEditorPanel : MonoBehaviour
    {
        private static readonly string[] Names = { "移动摇杆", "攻击摇杆", "冲刺", "观战切换", "暂停" };
        [SerializeField] private TouchLayoutHandle[] handles;
        [SerializeField] private Button[] selectors;
        [SerializeField] private Slider sizeSlider;
        [SerializeField] private TMP_Text selectedLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Button resetButton, saveButton, cancelButton;
        [SerializeField] private Toggle joystickModeToggle;
        [SerializeField] private TMP_Text joystickModeLabel;
        [SerializeField, Range(0f, 1f)] private float unselectedAlpha = 0.35f;

        private TouchJoystickMode draftJoystickMode;

        private TouchLayoutData draft;
        private int selected;
        private Rect previousSafeArea;
        private Vector2Int previousScreenSize;
        public bool IsOpen => gameObject.activeSelf;
        public event Action<bool> Closed;

        private void Awake()
        {
            for (int i = 0; i < handles.Length; i++)
            {
                handles[i].Initialize(this);
                int index = i;
                selectors[i].onClick.AddListener(() => Select(index));
            }
            sizeSlider.onValueChanged.AddListener(SetScale);
            resetButton.onClick.AddListener(ResetDraft);
            saveButton.onClick.AddListener(Save);
            cancelButton.onClick.AddListener(Cancel);
            if (joystickModeToggle != null) joystickModeToggle.onValueChanged.AddListener(SetJoystickMode);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            draft = TouchLayoutSettings.LoadOverrides();
            draftJoystickMode = TouchSettings.JoystickMode;
            selected = 0;
            statusLabel.text = "选择控件并拖动；浮动摇杆位置由触点决定。";
            Canvas.ForceUpdateCanvases();
            Refresh();
            GamepadNavigation.Configure(gameObject);
        }

        public void Cancel() { Close(false); }

        public void MoveHandle(TouchLayoutControl control, Vector2 screenPosition)
        {
            int index = (int)control;
            if (draft == null || index != selected) return;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) return;
            var entry = EntryForPreview(index);
            Vector2 normalized = new Vector2((screenPosition.x - safe.xMin) / safe.width, (screenPosition.y - safe.yMin) / safe.height);
            entry.normalizedPosition = TouchLayoutSettings.ClampToSafeArea(normalized, safe, PixelSize(index, entry.scale));
            entry.configured = true;
            draft.controls[index] = entry;
            PositionHandle(index, entry);
        }

        private void Select(int index)
        {
            if (draft == null || index < 0 || index >= handles.Length) return;
            selected = index;
            Refresh();
        }

        private void SetScale(float value)
        {
            if (draft == null) return;
            var entry = EntryForPreview(selected);
            entry.configured = true;
            entry.scale = Mathf.Clamp(value, TouchLayoutSettings.MinimumScale, TouchLayoutSettings.MaximumScale);
            entry.normalizedPosition = TouchLayoutSettings.ClampToSafeArea(entry.normalizedPosition, Screen.safeArea, PixelSize(selected, entry.scale));
            draft.controls[selected] = entry;
            Refresh();
        }

        private void SetJoystickMode(bool floating)
        {
            if (draft == null) return;
            draftJoystickMode = floating ? TouchJoystickMode.Floating : TouchJoystickMode.Fixed;
            Refresh();
        }

        private void ResetDraft()
        {
            draft = new TouchLayoutData();
            draftJoystickMode = TouchSettings.DefaultJoystickMode;
            statusLabel.text = "已恢复默认预览；保存后生效。";
            Refresh();
        }

        private void Save()
        {
            if (!TouchLayoutSettings.Save(draft)) { statusLabel.text = "布局无效，未保存。"; return; }
            TouchSettings.JoystickMode = draftJoystickMode;
            Close(true);
        }

        private void Close(bool saved)
        {
            draft = null;
            gameObject.SetActive(false);
            Closed?.Invoke(saved);
        }

        private void Update()
        {
            if (draft == null) return;
            if (previousSafeArea != Screen.safeArea || previousScreenSize.x != Screen.width || previousScreenSize.y != Screen.height)
            {
                Canvas.ForceUpdateCanvases();
                Refresh();
            }
        }

        private void Refresh()
        {
            if (draft == null) return;
            var entry = EntryForPreview(selected);
            selectedLabel.text = Names[selected] + "  " + Mathf.RoundToInt(entry.scale * 100f) + "%";
            sizeSlider.SetValueWithoutNotify(entry.scale);
            if (joystickModeToggle != null) joystickModeToggle.SetIsOnWithoutNotify(draftJoystickMode == TouchJoystickMode.Floating);
            if (joystickModeLabel != null) joystickModeLabel.text = TouchSettings.JoystickModeLabel(draftJoystickMode);
            for (int i = 0; i < handles.Length; i++)
            {
                handles[i].gameObject.SetActive(true);
                handles[i].SetPreviewAlpha(i == selected ? 1f : unselectedAlpha);
                PositionHandle(i, EntryForPreview(i));
            }
            previousSafeArea = Screen.safeArea;
            previousScreenSize = new Vector2Int(Screen.width, Screen.height);
        }

        private void PositionHandle(int index, TouchLayoutEntry entry)
        {
            entry.configured = true;
            TouchLayoutPositioner.Apply((RectTransform)handles[index].transform, entry, Vector3.one);
        }

        private TouchLayoutEntry EntryForPreview(int index)
        {
            var entry = draft.controls[index];
            if (entry.configured) return entry;
            var control = (TouchLayoutControl)index;
            entry = TouchLayoutSettings.GetDefaultEntry(control);
            if (entry.configured) return entry;

            entry.scale = 1f;
            Rect safe = Screen.safeArea;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            float factor = canvas.scaleFactor;
            Vector2 screen = control == TouchLayoutControl.Spectator ? new Vector2(Screen.width - 145f * factor, 145f * factor)
                : new Vector2(Screen.width - 376f * factor, Screen.height - 65f * factor);
            entry.normalizedPosition = safe.width > 0f && safe.height > 0f
                ? new Vector2((screen.x - safe.xMin) / safe.width, (screen.y - safe.yMin) / safe.height)
                : new Vector2(0.5f, 0.5f);
            entry.normalizedPosition = TouchLayoutSettings.ClampToSafeArea(entry.normalizedPosition, safe, PixelSize(index, 1f));
            return entry;
        }

        private Vector2 PixelSize(int index, float scale)
        {
            var rect = (RectTransform)handles[index].transform;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            return Vector2.Scale(rect.rect.size, new Vector2(canvas.scaleFactor * scale, canvas.scaleFactor * scale));
        }
    }
}
