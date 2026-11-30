using UnityEngine;

[CreateAssetMenu(fileName = "AudioDefinition", menuName = "Each One Coin/Audio Definition")]
public class AudioDefinition : ScriptableObject
{
    [SerializeField] private string key;
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    public string Key => key;
    public AudioClip Clip => clip;
    public float Volume => Mathf.Clamp01(volume);
}
