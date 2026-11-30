using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Serializable]
    public struct SoundEntry
    {
        public string key;
        public AudioClip clip;
        [Range(0f, 1.5f)] public float volumeScale;
    }

    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;

    [Header("Sonidos fijos")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip runningSound;
    [SerializeField] private AudioClip interactSound;
    [SerializeField] private AudioClip fanfareSound;
    [SerializeField] private AudioClip acceptSound;
    [SerializeField] private AudioClip cancelSound;
    [SerializeField] private AudioClip sighSound;

    [Header("Sonidos dinámicos (Inspector)")]
    [SerializeField] private List<SoundEntry> customSounds = new List<SoundEntry>();

    private readonly Dictionary<string, SoundEntry> _soundLookup = new Dictionary<string, SoundEntry>(StringComparer.OrdinalIgnoreCase);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        RebuildLookup();
    }

    private void OnValidate()
    {
        // Asegura un volumen por defecto válido al añadir un elemento nuevo en el Inspector
        for (int i = 0; i < customSounds.Count; i++)
        {
            if (customSounds[i].volumeScale <= 0f && customSounds[i].clip == null)
            {
                SoundEntry entry = customSounds[i];
                entry.volumeScale = 1f;
                customSounds[i] = entry;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void RebuildLookup()
    {
        _soundLookup.Clear();

        foreach (SoundEntry entry in customSounds)
        {
            if (string.IsNullOrWhiteSpace(entry.key) || entry.clip == null)
                continue;

            string normalizedKey = entry.key.Trim();
            if (!_soundLookup.ContainsKey(normalizedKey))
            {
                _soundLookup.Add(normalizedKey, entry);
            }
            else
            {
                Debug.LogWarning($"[SFXManager] Clave duplicada ignorada: '{normalizedKey}'", this);
            }
        }
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip, volumeScale);
        }
    }

    public void PlaySFX(string soundKey, float volumeScale = 1f)
    {
        if (string.IsNullOrWhiteSpace(soundKey))
            return;

        if (_soundLookup.TryGetValue(soundKey.Trim(), out SoundEntry entry))
        {
            float baseVolume = entry.volumeScale > 0f ? entry.volumeScale : 1f;
            PlaySFX(entry.clip, baseVolume * volumeScale);
        }
        else
        {
            Debug.LogWarning($"[SFXManager] No se encontró el sonido con clave: '{soundKey}'", this);
        }
    }

    public void PlayJumpSound() => PlaySFX(jumpSound);
    public void PlayRunningSound() => PlaySFX(runningSound);
    public void PlayInteractSound() => PlaySFX(interactSound);
    public void PlayFanfareSound() => PlaySFX(fanfareSound);
    public void PlayAcceptSound() => PlaySFX(acceptSound);
    public void PlayCancelSound() => PlaySFX(cancelSound);
    public void PlaySighSound() => PlaySFX(sighSound);
}