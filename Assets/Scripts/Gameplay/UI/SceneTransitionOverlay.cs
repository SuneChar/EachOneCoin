using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Gameplay
{
    /// <summary>A prefab-backed, persistent overlay for local arena scene transitions.</summary>
    public sealed class SceneTransitionOverlay : MonoBehaviour
    {
        private const string ResourcePath = "UI/SceneTransitionOverlay";
        private const float MaxNetworkRevealWaitSeconds = 6f;
        private static SceneTransitionOverlay instance;
        [SerializeField] private RectTransform paper;
        [SerializeField] private RectTransform scrollViewport;
        [SerializeField] private RectTransform scrollRoller;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField, Min(0.05f)] private float coverDuration = 0.4f;
        [SerializeField, Min(0.05f)] private float revealDuration = 0.65f;
        [SerializeField, Min(0.05f)] private float cameraIntroDuration = 1f;
        [SerializeField, Min(1f)] private float cameraDistanceMultiplier = 1.5f;
        private Transform introCamera;
        private Vector3 cameraRestPosition;
        private bool arenaInitialized;
        private bool enteringArena;
        private bool networkManaged;
        private bool networkPrepared;
        private bool revealing;
        private bool restoreTimeScaleSubscribed;
        private Coroutine coverCoroutine;
        private Coroutine revealCoroutine;
        private int lastPercent = -1;
        private string lastStatus;
        public static bool BlocksGameplay => instance != null;
        public static float CameraDistanceMultiplier
        {
            get
            {
                var view = instance != null ? instance : Resources.Load<SceneTransitionOverlay>(ResourcePath);
                return view != null ? Mathf.Max(1f, view.cameraDistanceMultiplier) : 1.5f;
            }
        }

        public static float CoverSeconds
        {
            get
            {
                var view = instance != null ? instance : Resources.Load<SceneTransitionOverlay>(ResourcePath);
                return view != null ? Mathf.Max(0.05f, view.coverDuration) : 0.4f;
            }
        }

        public static bool Load(string sceneName)
        {
            if (!Application.isPlaying || instance != null || string.IsNullOrWhiteSpace(sceneName)) return false;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("无法加载场景：" + sceneName);
                return false;
            }
            var prefab = Resources.Load<SceneTransitionOverlay>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError("场景转场预制体缺失，无法切换场景。");
                return false;
            }
            instance = Instantiate(prefab);
            DontDestroyOnLoad(instance.gameObject);
            Canvas.ForceUpdateCanvases();
            instance.StartCoroutine(instance.LoadRoutine(sceneName));
            return true;
        }

        public static void BeginNetwork(string sceneName, bool animateCover = false)
        {
            if (instance != null) return;
            var prefab = Resources.Load<SceneTransitionOverlay>(ResourcePath);
            if (prefab == null) { Debug.LogError("联机场景转场预制体缺失。"); return; }
            instance = Instantiate(prefab);
            DontDestroyOnLoad(instance.gameObject);
            Canvas.ForceUpdateCanvases();
            instance.networkManaged = true;
            instance.enteringArena = sceneName == "ArenaScene";
            instance.SetUnrolled(animateCover ? 0f : 1f);
            instance.SetStatus("正在加载", 0f);
            if (animateCover) instance.coverCoroutine = instance.StartCoroutine(instance.NetworkCoverRoutine());
        }

        public static IEnumerator PrepareNetworkReveal()
        {
            var view = instance;
            if (view == null || !view.networkManaged || !view.enteringArena || view.networkPrepared) yield break;
            yield return view.WaitForStableFrames();
            if (instance != view) yield break;
            view.PrepareCameraIntro();
            view.networkPrepared = true;
        }

        public static void RevealNetwork(System.Action onComplete = null) => RevealNetworkAt(0d, onComplete);

        public static void RevealNetworkAt(double revealAt, System.Action onComplete = null)
        {
            if (instance == null || !instance.networkManaged) { onComplete?.Invoke(); return; }
            if (double.IsNaN(revealAt) || double.IsInfinity(revealAt))
            {
                Debug.LogWarning("无效的联机揭幕时间，立即执行安全撤幕。");
                revealAt = 0d;
            }
            if (instance.revealing) return;
            instance.StopCoverCoroutine();
            instance.revealCoroutine = instance.StartCoroutine(instance.NetworkRevealRoutine(revealAt, onComplete));
        }

        public static void CancelNetwork()
        {
            if (instance != null && instance.networkManaged) Cancel();
        }

        public static void Cancel()
        {
            if (instance == null) return;
            var previous = instance;
            instance = null;
            previous.StopActiveTransitionCoroutines();
            Destroy(previous.gameObject);
        }

        public static void NotifyArenaInitialized()
        {
            if (instance != null && instance.enteringArena)
            {
                instance.arenaInitialized = true;
                if (instance.networkManaged) instance.SetStatus("等待其他玩家", 1f);
            }
        }

        private void StopCoverCoroutine()
        {
            if (coverCoroutine != null)
            {
                StopCoroutine(coverCoroutine);
                coverCoroutine = null;
            }
        }

        private void StopActiveTransitionCoroutines()
        {
            StopCoverCoroutine();
            if (revealCoroutine != null)
            {
                StopCoroutine(revealCoroutine);
                revealCoroutine = null;
            }
            revealing = false;
        }

        private IEnumerator NetworkCoverRoutine()
        {
            yield return AnimateScroll(0f, 1f, coverDuration);
            coverCoroutine = null;
        }

        private IEnumerator NetworkRevealRoutine(double revealAt, System.Action onComplete)
        {
            revealing = true;
            if (double.IsNaN(revealAt) || double.IsInfinity(revealAt)) revealAt = 0d;
            SetUnrolled(1f);
            float deadline = Time.realtimeSinceStartup + 20f;
            while (enteringArena && !arenaInitialized && Time.realtimeSinceStartup < deadline) yield return null;
            if (!networkPrepared)
            {
                yield return WaitForStableFrames();
                if (enteringArena && arenaInitialized) PrepareCameraIntro();
            }
            if (revealAt > 0d)
            {
                float syncDeadline = Time.realtimeSinceStartup + MaxNetworkRevealWaitSeconds;
                while (Mirror.NetworkTime.time < revealAt && Mirror.NetworkClient.isConnected && Time.realtimeSinceStartup < syncDeadline) yield return null;
                if (Mirror.NetworkTime.time < revealAt && Mirror.NetworkClient.isConnected)
                    Debug.LogWarning("联机揭幕时间等待超时，自动揭幕。");
            }
            yield return AnimateScroll(1f, 0f, revealDuration);
            if (introCamera != null) yield return AnimateCameraIntro();
            revealCoroutine = null;
            if (instance == this) instance = null;
            Destroy(gameObject);
            onComplete?.Invoke();
        }

        private void OnSceneLoadedRestoreTimeScale(Scene _, LoadSceneMode __)
        {
            if (restoreTimeScaleSubscribed)
            {
                SceneManager.sceneLoaded -= OnSceneLoadedRestoreTimeScale;
                restoreTimeScaleSubscribed = false;
            }
            if (Time.timeScale == 0f) Time.timeScale = 1f;
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            enteringArena = sceneName == "ArenaScene";
            SetStatus("正在加载", 0f);
            yield return AnimateScroll(0f, 1f, coverDuration);
            if (!restoreTimeScaleSubscribed)
            {
                SceneManager.sceneLoaded += OnSceneLoadedRestoreTimeScale;
                restoreTimeScaleSubscribed = true;
            }
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(sceneName); }
            catch (System.Exception error) { Debug.LogException(error); }
            if (operation == null)
            {
                if (restoreTimeScaleSubscribed)
                {
                    SceneManager.sceneLoaded -= OnSceneLoadedRestoreTimeScale;
                    restoreTimeScaleSubscribed = false;
                }
                Destroy(gameObject);
                yield break;
            }
            while (!operation.isDone)
            {
                SetStatus("正在加载", Mathf.Clamp01(operation.progress / 0.9f));
                yield return null;
            }
            if (restoreTimeScaleSubscribed)
            {
                SceneManager.sceneLoaded -= OnSceneLoadedRestoreTimeScale;
                restoreTimeScaleSubscribed = false;
            }
            SetStatus("正在准备", 1f);
            float deadline = Time.realtimeSinceStartup + 20f;
            while (enteringArena && !arenaInitialized && Time.realtimeSinceStartup < deadline) yield return null;
            if (enteringArena && !arenaInitialized) Debug.LogWarning("竞技场初始化未在时限内完成，关闭加载画面。");
            yield return WaitForStableFrames();
            if (enteringArena && arenaInitialized) PrepareCameraIntro();
            yield return AnimateScroll(1f, 0f, revealDuration);
            if (introCamera != null) yield return AnimateCameraIntro();
            Destroy(gameObject);
        }

        private void PrepareCameraIntro()
        {
            // A configured match intro owns the camera before the scroll reveals the arena.
            var mapIntro = FindObjectOfType<MatchIntroCameraView>();
            if (mapIntro != null && mapIntro.PrepareForReveal()) return;
            var match = FindObjectOfType<MatchCoordinator>();
            if (match == null || match.Characters == null || match.CurrentViewSlot < 0 || match.CurrentViewSlot >= match.Characters.Length) return;
            var character = match.Characters[match.CurrentViewSlot];
            if (character == null) return;
            foreach (var camera in character.GetComponentsInChildren<Camera>(true))
            {
                if (!camera.gameObject.activeInHierarchy) continue;
                introCamera = camera.transform;
                cameraRestPosition = introCamera.localPosition;
                introCamera.localPosition = cameraRestPosition * cameraDistanceMultiplier;
                break;
            }
        }

        private IEnumerator AnimateCameraIntro()
        {
            float elapsed = 0f;
            while (introCamera != null && elapsed < cameraIntroDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / cameraIntroDuration));
                introCamera.localPosition = Vector3.Lerp(cameraRestPosition * cameraDistanceMultiplier, cameraRestPosition, t);
                yield return null;
            }
            if (introCamera != null) introCamera.localPosition = cameraRestPosition;
            introCamera = null;
        }

        private IEnumerator WaitForStableFrames()
        {
            float deadline = Time.realtimeSinceStartup + 0.5f;
            int stableFrames = 0;
            while (stableFrames < 2 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                stableFrames = Time.unscaledDeltaTime <= 0.05f ? stableFrames + 1 : 0;
            }
        }

        private IEnumerator AnimateScroll(float from, float to, float duration)
        {
            SetUnrolled(from);
            // Establish a fresh clock after the loading frame, so its stall is not used as animation time.
            yield return null;
            float previous = Time.realtimeSinceStartup;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                elapsed += Mathf.Max(0f, now - previous);
                previous = now;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetUnrolled(Mathf.Lerp(from, to, t));
            }
            SetUnrolled(to);
            if (to <= 0f && scrollRoller != null)
            {
                // The roller is centered on the top edge after the paper closes; move its lower half off-screen too.
                float distance = scrollRoller.rect.height * scrollRoller.pivot.y + 2f;
                float exitDuration = Mathf.Max(0.01f, Mathf.Min(0.12f, duration * 0.25f));
                float start = Time.realtimeSinceStartup;
                while (scrollRoller != null)
                {
                    float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / exitDuration);
                    scrollRoller.anchoredPosition = new Vector2(0f, Mathf.SmoothStep(0f, distance, t));
                    if (t >= 1f) break;
                    yield return null;
                }
            }
        }

        private void SetUnrolled(float amount)
        {
            if (scrollViewport == null || paper == null || scrollRoller == null) return;
            var canvasRect = transform as RectTransform;
            float height = canvasRect != null ? canvasRect.rect.height : Screen.height;
            height = Mathf.Max(1f, height);
            amount = Mathf.Clamp01(amount);
            var viewSize = scrollViewport.sizeDelta;
            viewSize.y = height * amount;
            scrollViewport.sizeDelta = viewSize;
            var paperSize = paper.sizeDelta;
            paperSize.y = height;
            paper.sizeDelta = paperSize;
            scrollRoller.anchoredPosition = new Vector2(0f, -height * amount);
        }

        private void SetStatus(string status, float progress)
        {
            if (lastStatus != status)
            {
                lastStatus = status;
                if (statusText != null) statusText.text = status;
            }
            int percent = Mathf.RoundToInt(progress * 100f);
            if (lastPercent != percent)
            {
                lastPercent = percent;
                if (progressText != null) progressText.text = $"{percent}%";
            }
        }

        private void Update()
        {
            if (!networkManaged || arenaInitialized || revealing) return;
            var operation = Mirror.NetworkManager.loadingSceneAsync;
            if (operation != null) SetStatus("正在加载", Mathf.Clamp01(operation.progress / 0.9f));
        }

        private void OnDestroy()
        {
            if (restoreTimeScaleSubscribed)
            {
                SceneManager.sceneLoaded -= OnSceneLoadedRestoreTimeScale;
                restoreTimeScaleSubscribed = false;
            }
            if (introCamera != null) introCamera.localPosition = cameraRestPosition;
            if (instance == this) instance = null;
        }
    }
}
