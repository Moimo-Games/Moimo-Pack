using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Moimo.Core;

namespace Moimo.Modules
{
    public class AudioManager : GlobalBehaviour
    {
        public AudioSource BGMSource { get; private set; }
        public AudioSource SFXSource { get; private set; }

        public AssetReferenceT<AudioClip> CurrentBGM { get; set; }
        public AsyncOperationHandle<AudioClip> BGMHandle { get; set; }

        private readonly Dictionary<(GameObject, AudioClip), AudioSource>
            sfxLoopSources = new();

        public override void Initialize()
        {
            BGMSource = CreateSource("BGMSource");
            BGMSource.loop = true;
            BGMSource.volume = AUDIO.BGMVolume;

            SFXSource = CreateSource("SFXSource");
            SFXSource.volume = AUDIO.SFXVolume;

            AUDIO.Initialize();
        }

        private AudioSource CreateSource(string name)
        {
            var _source = new GameObject(name).AddComponent<AudioSource>();

            _source.transform.SetParent(GAME.Manager.transform);
            _source.playOnAwake = false;

            return _source;
        }

        private void LateUpdate()
        {
            CleanupInvalidSFXLoops();
        }

        internal void SetSFXVolume(float volume)
        {
            SFXSource.volume = volume;

            CleanupInvalidSFXLoops();

            foreach (var _source in sfxLoopSources.Values)
            {
                if (_source == null) continue;

                _source.volume = volume;
            }
        }

        #region SFX Loop

        internal void PlaySFXLoop(GameObject key, AudioClip clip)
        {
            if (key == null || clip == null) return;
            if (!key.activeInHierarchy) return;

            var _key = (key, clip);

            if (sfxLoopSources.TryGetValue(_key, out var _existing))
            {
                if (_existing != null)
                {
                    if (!_existing.isPlaying)
                        _existing.Play();

                    return;
                }

                sfxLoopSources.Remove(_key);
            }

            CleanupInvalidSFXLoops();

            var _source = CreateSource(
                $"SFXLoop_{key.name}_{clip.name}"
            );

            _source.clip = clip;
            _source.loop = true;
            _source.volume = SFXSource.volume;
            _source.pitch = SFXSource.pitch;
            _source.spatialBlend = SFXSource.spatialBlend;
            _source.outputAudioMixerGroup = SFXSource.outputAudioMixerGroup;

            sfxLoopSources.Add(_key, _source);

            _source.Play();
        }

        internal void StopSFXLoop(GameObject key, AudioClip clip)
        {
            if (key == null || clip == null) return;

            RemoveSFXLoop((key, clip));
        }

        internal void StopAllSFXLoops(GameObject key)
        {
            if (key == null) return;

            var _keys = new List<(GameObject, AudioClip)>();

            foreach (var _pair in sfxLoopSources)
            {
                if (_pair.Key.Item1 != key) continue;

                _keys.Add(_pair.Key);
            }

            foreach (var _key in _keys)
            {
                RemoveSFXLoop(_key);
            }
        }

        internal bool IsSFXLoopPlaying(GameObject key, AudioClip clip)
        {
            if (key == null || clip == null) return false;

            return sfxLoopSources.TryGetValue(
                       (key, clip), out var _source)
                   && _source != null
                   && _source.isPlaying;
        }

        private void RemoveSFXLoop((GameObject, AudioClip) key)
        {
            if (!sfxLoopSources.TryGetValue(key, out var _source))
                return;

            sfxLoopSources.Remove(key);

            if (_source == null) return;

            _source.Stop();

            UnityEngine.Object.Destroy(_source.gameObject);
        }

        private void CleanupInvalidSFXLoops()
        {
            if (sfxLoopSources.Count == 0) return;

            List<(GameObject, AudioClip)> _keys = null;

            foreach (var _pair in sfxLoopSources)
            {
                var _key = _pair.Key.Item1;
                var _clip = _pair.Key.Item2;
                var _source = _pair.Value;

                if (_key != null &&
                    _key.activeInHierarchy &&
                    _clip != null &&
                    _source != null)
                    continue;

                _keys ??= new List<(GameObject, AudioClip)>();

                _keys.Add(_pair.Key);
            }

            if (_keys == null) return;

            foreach (var _key in _keys)
            {
                RemoveSFXLoop(_key);
            }
        }

        #endregion
    }
}