using System;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay
{
    // Both settings pages use this static prefab. Changes remain a draft until Save is pressed.
    public sealed class TouchLayoutEditorPanel : MonoBehaviour
    {
        private static readonly string[] Names = { "移动摇杆", "攻击摇杆", "冲刺", "观战切换", "暂停" };
        private static readonly Color TransparentTabBackground = new Color(1f, 1f, 1f, 0f);
        private static readonly Color CobaltAccentColor = new Color(0.10980392f, 0.36862746f, 0.8901961f, 1f);
        private static readonly Color UnselectedTabLabelColor = new Color(0.12156863f, 0.13333334f, 0.15686275f, 0.52f);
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
        private TouchLayoutToolbarPaperViewRefs paperRefs;
        private int selected;
        private Rect previousSafeArea;
        private Vector2Int previousScreenSize;
        public bool IsOpen => gameObject.activeSelf;
        public event Action<bool> Closed;

        private void Awake()
        {
            paperRefs = GetComponent<TouchLayoutToolbarPaperViewRefs>();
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
            if (paperRefs == null) paperRefs = GetComponent<TouchLayoutToolbarPaperViewRefs>();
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
            ApplyPaperSelectionVisuals();
        }

        private void ApplyPaperSelectionVisuals()
        {
            if (paperRefs == null) paperRefs = GetComponent<TouchLayoutToolbarPaperViewRefs>();
            if (paperRefs == null) return;

            var backgrounds = paperRefs.SelectorBackgrounds;
            if (backgrounds != null)
            {
                for (int i = 0; i < backgrounds.Length; i++)
                {
                    if (backgrounds[i] != null)
                    {
                        backgrounds[i].color = TransparentTabBackground;
                    }
                }
            }

            var accentBars = paperRefs.SelectorAccentBars;
            if (accentBars != null)
            {
                for (int i = 0; i < accentBars.Length; i++)
                {
                    if (accentBars[i] != null)
                    {
                        bool isSelected = i == selected;
                        accentBars[i].gameObject.SetActive(isSelected);
                        if (isSelected)
                        {
                            accentBars[i].color = CobaltAccentColor;
                        }
                    }
                }
            }

            var labels = paperRefs.SelectorLabels;
            if (labels != null)
            {
                for (int i = 0; i < labels.Length; i++)
                {
                    if (labels[i] != null)
                    {
                        labels[i].color = i == selected ? CobaltAccentColor : UnselectedTabLabelColor;
                    }
                }
            }

            var borders = paperRefs.HandleBorders;
            if (borders != null)
            {
                for (int i = 0; i < borders.Length; i++)
                {
                    if (borders[i] != null)
                    {
                        bool isSelected = i == selected;
                        borders[i].gameObject.SetActive(isSelected);
                        if (isSelected)
                        {
                            // TouchRing_Selected / TouchRect_Selected 已内置钴蓝与柔光晕，保持 Color.white 防双重变暗
                            borders[i].color = Color.white;
                        }
                    }
                }
            }

            if (paperRefs.MoveRingBorderImage != null)
            {
                bool floating = draftJoystickMode == TouchJoystickMode.Floating;
                Sprite targetSprite = floating ? paperRefs.RingBorderDashedSprite : paperRefs.RingBorderSolidSprite;
                if (targetSprite != null)
                {
                    paperRefs.MoveRingBorderImage.sprite = targetSprite;
                }
            }

            if (paperRefs.ToolbarStageBox != null)
            {
                var rootRt = transform as RectTransform;
                if (rootRt != null && rootRt.rect.height > 1f)
                {
                    BootProportionalStageFitter.ComputeSafeAreaInsets(
                        rootRt.rect.size,
                        Screen.safeArea,
                        Screen.width,
                        Screen.height,
                        out _,
                        out _,
                        out _,
                        out float insetTop);
                    paperRefs.ToolbarStageBox.anchoredPosition = new Vector2(0f, -paperRefs.ToolbarTopMargin - insetTop);
                }
            }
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
