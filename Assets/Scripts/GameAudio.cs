using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioSource[] spatialSources;
    [SerializeField, Min(0f)] private float spatialMinDistance = 10f;
    [SerializeField, Min(0.01f)] private float spatialMaxDistance = 30f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
    [SerializeField] private AudioClip confirmClip;
    [SerializeField] private AudioClip coinClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;
    [SerializeField] private AudioClip countdownClip;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;
    [SerializeField] private AudioClip obstacleHitClip;
    [SerializeField, Range(0f, 1f)] private float obstacleHitVolume = 0.8f;

    private const string VolumePreference = "GameAudio.Volume";
    private int nextSpatialSource;
    private float[] spatialOriginalPitch;
    public float Volume => volume;

    private void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, volume));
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

    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        if (source != null) source.volume = volume;
        if (spatialSources != null) foreach (var voice in spatialSources) if (voice != null) voice.volume = volume;
        PlayerPrefs.SetFloat(VolumePreference, volume);
        PlayerPrefs.Save();
    }

    private void Play(AudioClip clip, float scale = 1f)
    {
        if (source != null && clip != null) source.PlayOneShot(clip, scale);
    }

    private void PlaySpatial(AudioClip clip, Vector3 position, float scale)
    {
        if (clip == null) return;
        if (spatialSources == null || spatialSources.Length == 0) { Play(clip, scale); return; }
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
        selected.PlayOneShot(clip, scale);
    }

    public void PlayCoinAt(Vector3 position) => PlaySpatial(coinClip, position, 1f);
    public void PlayObstacleHitAt(Vector3 position) => PlaySpatial(obstacleHitClip, position, obstacleHitVolume);
    public void PlayFootstepAt(Vector3 position)
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        PlaySpatial(footstepClips[Random.Range(0, footstepClips.Length)], position, footstepVolume);
    }

    public event System.Action<int, int> SoundPlayed;

    public void PlayReplaySound(int sound, int variant)
    {
        switch (sound)
        {
            case 0: Play(confirmClip); break;
            case 1: Play(coinClip); break;
            case 2: Play(winClip); break;
            case 3: Play(loseClip); break;
            case 4: Play(countdownClip); break;
            case 5: Play(obstacleHitClip, obstacleHitVolume); break;
            case 6:
                if (footstepClips != null && variant >= 0 && variant < footstepClips.Length)
                    Play(footstepClips[variant], footstepVolume);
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

    private void PlayRecorded(AudioClip clip, int sound, int variant = 0, float scale = 1f)
    {
        if (source == null || clip == null) return;
        Play(clip, scale);
        SoundPlayed?.Invoke(sound, variant);
    }

    public void PlayConfirm() => PlayRecorded(confirmClip, 0);
    public void PlayCoin() => PlayRecorded(coinClip, 1);
    public void PlayWin() => PlayRecorded(winClip, 2);
    public void PlayLose() => PlayRecorded(loseClip, 3);
    public void PlayCountdown() => PlayRecorded(countdownClip, 4);
    public void PlayObstacleHit() => PlayRecorded(obstacleHitClip, 5, 0, obstacleHitVolume);

    public void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        int index = Random.Range(0, footstepClips.Length);
        PlayRecorded(footstepClips[index], 6, index, footstepVolume);
    }

    public void PlayRestart()
    {
        if (confirmClip == null) return;
        var holder = new GameObject("Restart Sound");
        DontDestroyOnLoad(holder);
        var restartSource = holder.AddComponent<AudioSource>();
        restartSource.playOnAwake = false;
        restartSource.spatialBlend = 0f;
        restartSource.volume = volume;
        restartSource.clip = confirmClip;
        restartSource.Play();
        Destroy(holder, confirmClip.length + 0.1f);
    }
}
