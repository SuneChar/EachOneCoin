using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootPointerParallaxController : MonoBehaviour
    {
        [SerializeField] private RectTransform bgDecorationsRect;
        [SerializeField] private BootDynamicBackdropExtrasGraphic dynamicExtras;
        [SerializeField] private BootSandboardBackgroundView sandboardView;
        [SerializeField] private BootOrbitApparatusView orbitApparatus;
        [SerializeField] private BootCoinWidgetView coinWidget;
        [SerializeField] private BootScreenFxGraphic screenFx;

        private readonly List<RaycastResult> _raycastScratch = new List<RaycastResult>(12);
        private IBootUiAudioService _audioService;
        private Vector2 _smoothPointer;
        private Vector2 _targetPointer;
        private Vector3 _lastMousePos;
        private bool _hasMousePos;
        private Vector2 _bgBasePos;
        private bool _bgBaseCaptured;
        private bool _hasAppliedParallax;
        private bool _mainVisible = true;

        public void ConfigureAudio(IBootUiAudioService audioService)
        {
            _audioService = audioService;
        }

        public void SetMainVisible(bool visible)
        {
            _mainVisible = visible;
            if (dynamicExtras != null) dynamicExtras.SetPaused(!visible);
            if (!visible)
            {
                _smoothPointer = Vector2.zero;
                _targetPointer = Vector2.zero;
                _hasMousePos = false;
                ApplyParallax(Vector2.zero);
                _hasAppliedParallax = true;
            }
        }

        private void Awake()
        {
            if (_audioService == null)
            {
                _audioService = GetComponent<IBootUiAudioService>() ?? GetComponentInParent<IBootUiAudioService>();
            }
            CaptureBgBase();
        }

        private void CaptureBgBase()
        {
            if (_bgBaseCaptured || bgDecorationsRect == null) return;
            _bgBasePos = bgDecorationsRect.anchoredPosition;
            _bgBaseCaptured = true;
        }

        private void Update()
        {
            if (!_mainVisible || !Application.isFocused) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);

            if (Screen.width > 0 && Screen.height > 0)
            {
                Vector3 mp = Input.mousePosition;
                if (!_hasMousePos || (mp - _lastMousePos).sqrMagnitude >= 2.25f)
                {
                    _lastMousePos = mp;
                    _hasMousePos = true;
                    if (mp.x >= 0f && mp.x <= Screen.width && mp.y >= 0f && mp.y <= Screen.height)
                    {
                        _targetPointer.x = Mathf.Clamp((mp.x / Screen.width - 0.5f) * 2f, -1f, 1f);
                        // Unity 屏幕 Y 向上，翻转使其与 CSS pointer.y (向下为正) 对齐便于直觉倾斜
                        _targetPointer.y = Mathf.Clamp((0.5f - mp.y / Screen.height) * 2f, -1f, 1f);
                    }
                    else
                    {
                        _targetPointer = Vector2.zero;
                    }
                }
            }
            else
            {
                _targetPointer = Vector2.zero;
            }

            Vector2 prevPointer = _smoothPointer;
            if ((_smoothPointer - _targetPointer).sqrMagnitude < 2.5e-5f)
            {
                _smoothPointer = _targetPointer;
            }
            else
            {
                float k = Mathf.Min(1f, dt * 6.5f);
                _smoothPointer = Vector2.Lerp(_smoothPointer, _targetPointer, k);
                if ((_smoothPointer - _targetPointer).sqrMagnitude < 2.5e-5f)
                {
                    _smoothPointer = _targetPointer;
                }
            }

            if (!_hasAppliedParallax || (_smoothPointer - prevPointer).sqrMagnitude > 1e-5f)
            {
                ApplyParallax(_smoothPointer);
                _hasAppliedParallax = true;
            }

            // 主界面空白纸面点击彩蛋
            if (Input.GetMouseButtonDown(0) && screenFx != null && !IsPointerOverInteractiveUi(Input.mousePosition))
            {
                screenFx.SpawnEmptyPaperClickBurst(Input.mousePosition);
                _audioService?.PlayUiSound(BootAudioKeys.PaperPop);
            }
        }

        private void ApplyParallax(Vector2 p)
        {
            CaptureBgBase();
            if (bgDecorationsRect != null)
            {
                bgDecorationsRect.anchoredPosition = _bgBasePos + new Vector2(-p.x * 5f, p.y * 4f);
            }
            if (dynamicExtras != null) dynamicExtras.SetPointer(p);
            if (sandboardView != null) sandboardView.SetParallaxOffset(new Vector2(p.x * 3.5f, -p.y * 3.5f));
            if (orbitApparatus != null) orbitApparatus.SetPointerParallax(p);
            if (coinWidget != null) coinWidget.SetPointerParallax(p);
        }

        private bool IsPointerOverInteractiveUi(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            _raycastScratch.Clear();
            EventSystem.current.RaycastAll(ped, _raycastScratch);
            for (int i = 0; i < _raycastScratch.Count; i++)
            {
                var go = _raycastScratch[i].gameObject;
                if (go == null) continue;
                if (go.GetComponentInParent<Selectable>() != null) return true;
            }
            return false;
        }
    }
}
