using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioSource[] spatialSources;
    [SerializeField, Min(0f)] private float spatialMinDistance = 10f;
    [SerializeField, Min(0.01f)] private float spatialMaxDistance = 30f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
    [SerializeField] private AudioDefinition confirm, coin, win, lose, countdown, obstacleHit;
    [SerializeField] private AudioDefinition[] footsteps;
    [SerializeField] private AudioDefinition chargeLoop, chargeFull, attackSwing, attackHitLight, attackHitHeavy, knockout;
    [SerializeField] private AudioSource chargeSource;
    private bool chargeActive, chargeFullPlayed;
    [SerializeField] private AudioSource musicSource;
    [SerializeField, Tooltip("Optional music played when this scene starts.")] private AudioDefinition startupMusic;
    [SerializeField] private AudioDefinition[] music;
    [SerializeField] private AudioDefinition[] uiSounds;
    private readonly Dictionary<string, AudioDefinition> definitions = new Dictionary<string, AudioDefinition>();
    private float currentMusicVolume = 1f;
    private float musicVolume;

    private const string VolumePreference = "GameAudio.Volume";
    private const string MusicVolumePreference = "GameAudio.MusicVolume";
    private int nextSpatialSource;
    private float[] spatialOriginalPitch;
    public float Volume => volume;
    public float MusicVolume => musicVolume;

    private void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, volume));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePreference, volume));
        if (!PlayerPrefs.HasKey(MusicVolumePreference)) PlayerPrefs.SetFloat(MusicVolumePreference, musicVolume);
        RegisterDefinition(confirm); RegisterDefinition(coin); RegisterDefinition(win);
        RegisterDefinition(lose); RegisterDefinition(countdown); RegisterDefinition(obstacleHit);
        if (footsteps != null) foreach (var item in footsteps) RegisterDefinition(item);
        RegisterDefinition(chargeLoop); RegisterDefinition(chargeFull); RegisterDefinition(attackSwing);
        RegisterDefinition(attackHitLight); RegisterDefinition(attackHitHeavy); RegisterDefinition(knockout);
        if (chargeSource != null) { chargeSource.playOnAwake = false; chargeSource.loop = true; }
        if (music != null) foreach (var item in music) RegisterDefinition(item);
        if (uiSounds != null) foreach (var item in uiSounds) RegisterDefinition(item);
        if (musicSource != null) { musicSource.playOnAwake = false; musicSource.loop = true; }
        if (source != null) source.volume = volume;
        if (spatialSources != null)
        {
            spatialOriginalPitch = new float[spatialSources.Length];
            for (int i = 0; i < spatialSources.Length; i++)
            {
                var voice = spatialSources[i];
                if (voice == null) continue;
                spatialOriginalPitch[i] = voice.pitch;
                voice.minDistance = Mathf.Max(0f, spatialMinDistance);
                voice.maxDistance = Mathf.Max(voice.minDistance + 0.01f, spatialMaxDistance);
                voice.volume = volume;
            }
        }
    }

    private void Start()
    {
        if (startupMusic != null) PlayMusicDefinition(startupMusic);
    }

    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        if (source != null) source.volume = volume;
        if (spatialSources != null) foreach (var voice in spatialSources) if (voice != null) voice.volume = volume;
        if (chargeSource != null && chargeActive && chargeLoop != null) chargeSource.volume = volume * chargeLoop.Volume;
        PlayerPrefs.SetFloat(VolumePreference, volume);
        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        if (musicSource != null && musicSource.clip != null) musicSource.volume = musicVolume * currentMusicVolume;
        PlayerPrefs.SetFloat(MusicVolumePreference, musicVolume);
        PlayerPrefs.Save();
    }

    private void RegisterDefinition(AudioDefinition definition)
    {
        if (definition == null) return;
        if (string.IsNullOrWhiteSpace(definition.Key)) { Debug.LogWarning($"Audio definition '{definition.name}' has an empty key.", definition); return; }
        if (definitions.TryGetValue(definition.Key, out var existing))
        {
            if (existing != definition) Debug.LogWarning($"Duplicate audio key '{definition.Key}'.", definition);
            return;
        }
        definitions.Add(definition.Key, definition);
    }

    public bool PlaySound(string key)
    {
        if (string.IsNullOrEmpty(key) || !definitions.TryGetValue(key, out var definition) ||
            definition.Clip == null || source == null) return false;
        Play(definition);
        return true;
    }

    public bool PlayMusic(string key)
    {
        if (musicSource == null || string.IsNullOrEmpty(key) || music == null) return false;
        AudioDefinition definition = null;
        foreach (var item in music) if (item != null && item.Key == key) { definition = item; break; }
        if (definition == null || definition.Clip == null) return false;
        return PlayMusicDefinition(definition);
    }

    public bool PlayMusicDefinition(AudioDefinition definition) => PlayMusicSegment(definition, true);

    public bool PlayMusicSegment(AudioDefinition definition, bool loop)
    {
        if (musicSource == null) return false;
        if (definition == null || definition.Clip == null)
        {
            musicSource.Stop();
            musicSource.clip = null;
            return false;
        }
        currentMusicVolume = definition.Volume;
        musicSource.clip = definition.Clip;
        musicSource.volume = musicVolume * currentMusicVolume;
        musicSource.loop = loop;
        musicSource.Play();
        return true;
    }

    public void StopMusic() { if (musicSource != null) musicSource.Stop(); }
    public void PauseMusic() { if (musicSource != null) musicSource.Pause(); }
    public void ResumeMusic() { if (musicSource != null) musicSource.UnPause(); }

    private void Play(AudioDefinition definition)
    {
        if (source != null && definition != null && definition.Clip != null) source.PlayOneShot(definition.Clip, definition.Volume);
    }

    private void PlaySpatial(AudioDefinition definition, Vector3 position)
    {
        if (definition == null || definition.Clip == null) return;
        if (spatialSources == null || spatialSources.Length == 0) { Play(definition); return; }
        AudioSource selected = null;
        for (int i = 0; i < spatialSources.Length; i++)
        {
            int index = (nextSpatialSource + i) % spatialSources.Length;
            var voice = spatialSources[index];
            if (voice == null || voice.isPlaying) continue;
            selected = voice;
            nextSpatialSource = (index + 1) % spatialSources.Length;
            break;
        }
        if (selected == null)
        {
            selected = spatialSources[nextSpatialSource];
            nextSpatialSource = (nextSpatialSource + 1) % spatialSources.Length;
            if (selected == null) return;
            selected.Stop();
        }
        selected.transform.position = position;
        selected.PlayOneShot(definition.Clip, definition.Volume);
    }

    public void BeginCharge()
    {
        if (chargeActive) return;
        chargeActive = true;
        chargeFullPlayed = false;
        if (chargeSource == null || chargeLoop == null || chargeLoop.Clip == null) return;
        chargeSource.clip = chargeLoop.Clip;
        chargeSource.volume = volume * chargeLoop.Volume;
        chargeSource.loop = true;
        chargeSource.Play();
    }

    public void UpdateCharge(float ratio)
    {
        if (!chargeActive || chargeFullPlayed || float.IsNaN(ratio) || ratio < 0.999f) return;
        chargeFullPlayed = true;
        Play(chargeFull);
    }

    public void StopCharge()
    {
        chargeActive = false;
        chargeFullPlayed = false;
        if (chargeSource != null) chargeSource.Stop();
    }

    private void OnDisable() => StopCharge();

    public void PlayAttackSwingAt(Vector3 position) => PlaySpatial(attackSwing, position);
    public void PlayAttackHitAt(Vector3 position, bool heavy) => PlaySpatial(heavy ? attackHitHeavy : attackHitLight, position);
    public void PlayKnockoutAt(Vector3 position) => PlaySpatial(knockout, position);

    public void PlayCoinAt(Vector3 position) => PlaySpatial(coin, position);
    public void PlayObstacleHitAt(Vector3 position) => PlaySpatial(obstacleHit, position);
    public void PlayFootstepAt(Vector3 position)
    {
        if (footsteps == null || footsteps.Length == 0) return;
        PlaySpatial(footsteps[Random.Range(0, footsteps.Length)], position);
    }

    public event System.Action<int, int> SoundPlayed;

    public void PlayReplaySound(int sound, int variant)
    {
        switch (sound)
        {
            case 0: Play(confirm); break;
            case 1: Play(coin); break;
            case 2: Play(win); break;
            case 3: Play(lose); break;
            case 4: Play(countdown); break;
            case 5: Play(obstacleHit); break;
            case 6:
                if (footsteps != null && variant >= 0 && variant < footsteps.Length)
                    Play(footsteps[variant]);
                break;
        }
    }

    private float replayOriginalPitch = 1f;
    private bool replayPitchCaptured;

    public void SetReplaySpeed(float speed)
    {
        if (source == null) return;
        if (!replayPitchCaptured) { replayOriginalPitch = source.pitch; replayPitchCaptured = true; }
        source.pitch = Mathf.Clamp(replayOriginalPitch * speed, -3f, 3f);
        if (spatialSources != null) for (int i = 0; i < spatialSources.Length; i++)
            if (spatialSources[i] != null) spatialSources[i].pitch = Mathf.Clamp((spatialOriginalPitch != null && i < spatialOriginalPitch.Length ? spatialOriginalPitch[i] : 1f) * speed, -3f, 3f);
    }

    public void StopReplaySounds()
    {
        if (source != null) source.Stop();
        if (spatialSources != null) foreach (var voice in spatialSources) if (voice != null) voice.Stop();
    }

    public void RestoreReplayAudio()
    {
        if (source == null) return;
        source.Stop();
        if (spatialSources != null) for (int i = 0; i < spatialSources.Length; i++)
        {
            if (spatialSources[i] == null) continue;
            spatialSources[i].Stop();
            if (spatialOriginalPitch != null && i < spatialOriginalPitch.Length) spatialSources[i].pitch = spatialOriginalPitch[i];
        }
        if (replayPitchCaptured) source.pitch = replayOriginalPitch;
        replayPitchCaptured = false;
    }

    public void SetReplayPaused(bool paused)
    {
        if (source == null) return;
        if (paused) source.Pause(); else source.UnPause();
        if (spatialSources != null) foreach (var voice in spatialSources)
            if (voice != null) { if (paused) voice.Pause(); else voice.UnPause(); }
    }

    private void PlayRecorded(AudioDefinition definition, int sound, int variant = 0)
    {
        if (source == null || definition == null || definition.Clip == null) return;
        Play(definition);
        SoundPlayed?.Invoke(sound, variant);
    }

    public void PlayConfirm() => PlayRecorded(confirm, 0);
    public void PlayCoin() => PlayRecorded(coin, 1);
    public void PlayWin() => PlayRecorded(win, 2);
    public void PlayLose() => PlayRecorded(lose, 3);
    public void PlayCountdown() => PlayRecorded(countdown, 4);
    public void PlayMatchStartTick() => Play(countdown);
    public void PlayMatchStartSignal() => Play(confirm);
    public void PlayObstacleHit() => PlayRecorded(obstacleHit, 5);

    public void PlayFootstep()
    {
        if (footsteps == null || footsteps.Length == 0) return;
        int index = Random.Range(0, footsteps.Length);
        PlayRecorded(footsteps[index], 6, index);
    }

    public void PlayRestart()
    {
        if (confirm == null || confirm.Clip == null) return;
        var holder = new GameObject("Restart Sound");
        DontDestroyOnLoad(holder);
        var restartSource = holder.AddComponent<AudioSource>();
        restartSource.playOnAwake = false;
        restartSource.spatialBlend = 0f;
        restartSource.volume = volume * confirm.Volume;
        restartSource.clip = confirm.Clip;
        restartSource.Play();
        Destroy(holder, confirm.Clip.length + 0.1f);
    }
}
