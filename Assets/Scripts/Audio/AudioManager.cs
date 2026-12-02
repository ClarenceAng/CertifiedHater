using System.Collections.Generic;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Plays sound effects and music. Picks a random clip variation (never the same one twice in a row)
    /// and random pitch to avoid repetitive audio. Volumes follow GameSettings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] AudioLibrary library;
        [SerializeField] bool isMenuScene;
        [SerializeField] int poolSize = 12;

        readonly List<AudioSource> pool2D = new List<AudioSource>();
        readonly List<AudioSource> pool3D = new List<AudioSource>();
        readonly Dictionary<SfxId, int> lastClip = new Dictionary<SfxId, int>();
        AudioSource musicSource;
        AudioSource uiSource;
        int next2D, next3D;

        public static float SfxVolume => GameSettings.SfxVolume;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < poolSize; i++)
            {
                pool2D.Add(CreateSource("Sfx2D_" + i, false));
                pool3D.Add(CreateSource("Sfx3D_" + i, true));
            }
            uiSource = CreateSource("UI", false);
            uiSource.ignoreListenerPause = true;

            musicSource = CreateSource("Music", false);
            musicSource.loop = true;
            musicSource.ignoreListenerPause = true;
            musicSource.priority = 0;
            var clip = library != null ? (isMenuScene && library.menuMusic != null ? library.menuMusic : library.gameMusic) : null;
            if (clip != null)
            {
                musicSource.clip = clip;
                musicSource.Play();
            }
            ApplyVolumes();
            GameSettings.Changed += ApplyVolumes;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= ApplyVolumes;
            if (Instance == this) Instance = null;
        }

        AudioSource CreateSource(string sourceName, bool spatial)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = spatial ? 1f : 0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1f;
            src.maxDistance = 14f;
            return src;
        }

        void ApplyVolumes()
        {
            if (musicSource != null && library != null)
                musicSource.volume = library.musicBaseVolume * GameSettings.MusicVolume;
        }

        public static void Play(SfxId id, float volumeScale = 1f)
        {
            if (Instance != null) Instance.PlayInternal(id, null, volumeScale, false);
        }

        /// <summary>UI sounds keep playing while the game is paused.</summary>
        public static void PlayUI(SfxId id, float volumeScale = 1f)
        {
            if (Instance != null) Instance.PlayInternal(id, null, volumeScale, true);
        }

        public static void PlayAt(SfxId id, Vector3 position, float volumeScale = 1f)
        {
            if (Instance != null) Instance.PlayInternal(id, position, volumeScale, false);
        }

        void PlayInternal(SfxId id, Vector3? position, float volumeScale, bool ui)
        {
            if (id == SfxId.None || library == null) return;
            var entry = library.Find(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return;

            int index = 0;
            if (entry.clips.Length > 1)
            {
                lastClip.TryGetValue(id, out int last);
                index = Random.Range(0, entry.clips.Length - 1);
                if (index >= last) index++;
                lastClip[id] = index;
            }
            var clip = entry.clips[index];
            if (clip == null) return;

            AudioSource src;
            if (ui) src = uiSource;
            else if (position.HasValue)
            {
                src = pool3D[next3D];
                next3D = (next3D + 1) % pool3D.Count;
                src.transform.position = position.Value;
            }
            else
            {
                src = pool2D[next2D];
                next2D = (next2D + 1) % pool2D.Count;
            }

            float vol = entry.volume * volumeScale * GameSettings.SfxVolume;
            if (ui)
            {
                src.PlayOneShot(clip, vol);
                return;
            }
            src.pitch = Random.Range(entry.pitchRange.x, entry.pitchRange.y);
            src.clip = clip;
            src.volume = vol;
            src.Play();
        }
    }
}
