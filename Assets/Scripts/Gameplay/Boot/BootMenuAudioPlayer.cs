using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootMenuAudioPlayer : MonoBehaviour
    {
        private const string VolumePreference = "GameAudio.Volume";

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private BootMenuThemeConfig themeConfig;
        [SerializeField] private GameAudio gameAudio;
        [SerializeField, Range(0f, 1.5f)] private float masterScale = 1f;

        private void Awake()
        {
            EnsureAudioSource();
        }

        public void Configure(BootMenuThemeConfig theme, GameAudio sharedAudio)
        {
            themeConfig = theme;
            gameAudio = sharedAudio;
            EnsureAudioSource();
        }

        public void PlayPaperRustle() => PlayClip(themeConfig != null ? themeConfig.sfxPaperRustle : null, 0.85f);
        public void PlayPaperPop() => PlayClip(themeConfig != null ? themeConfig.sfxPaperPop : null, 0.90f);
        public void PlayFoldHop() => PlayClip(themeConfig != null ? themeConfig.sfxFoldHop : null, 0.90f);
        public void PlayCoin() => PlayClip(themeConfig != null ? themeConfig.sfxCoin : null, 1.0f);
        public void PlayStartSolo() => PlayClip(themeConfig != null ? themeConfig.sfxStartSolo : null, 1.0f);
        public void PlayStartLan() => PlayClip(themeConfig != null ? themeConfig.sfxStartLan : null, 1.0f);
        public void PlayWardrobeFaction() => PlayClip(themeConfig != null ? themeConfig.sfxWardrobeFaction : null, 0.95f);
        public void PlayReplay() => PlayClip(themeConfig != null ? themeConfig.sfxReplay : null, 0.95f);
        public void PlaySettings() => PlayClip(themeConfig != null ? themeConfig.sfxSettings : null, 0.95f);
        public void PlayExit() => PlayClip(themeConfig != null ? themeConfig.sfxExit : null, 0.95f);
        public void PlayModeSwitch(bool toLan) => PlayClip(themeConfig != null ? (toLan ? themeConfig.sfxModeToLan : themeConfig.sfxModeToSolo) : null, 0.90f);
        public void PlayPageTurnOpen() => PlayClip(themeConfig != null ? themeConfig.sfxPageTurnOpen : null, 0.95f);
        public void PlayPageTurnClose() => PlayClip(themeConfig != null ? themeConfig.sfxPageTurnClose : null, 0.95f);
        public void PlayTabSwitch() => PlayClip(themeConfig != null ? themeConfig.sfxTabSwitch : null, 0.90f);

        private void EnsureAudioSource()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }

        private float ResolveVolume()
        {
            if (gameAudio != null) return Mathf.Clamp01(gameAudio.Volume);
            return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 0.7f));
        }

        private void PlayClip(AudioClip clip, float scale)
        {
            if (clip == null) return;
            EnsureAudioSource();
            float vol = ResolveVolume() * masterScale * scale;
            if (vol <= 0.001f) return;
            audioSource.PlayOneShot(clip, vol);
        }
    }
}
