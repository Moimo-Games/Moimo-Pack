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

            foreach (var _source in sfxLoopSources.Values)
            {
                if (_source == null) continue;

                _source.volume = volume;
            }
        }

        #region SFX Loop

        internal void PlaySFXLoop(GameObject target, AudioClip clip)
        {
            if (target == null || clip == null) return;
            if (!target.activeInHierarchy) return;

            var _key = (target, clip);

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

            var _source = CreateSource(
                $"SFXLoop:{target.name}-{clip.name}"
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

        internal void StopSFXLoop(GameObject target, AudioClip clip)
        {
            if (target == null || clip == null) return;

            RemoveSFXLoop((target, clip));
        }

        internal void StopAllSFXLoops(GameObject target)
        {
            if (target == null) return;

            var _keys = new List<(GameObject, AudioClip)>();

            foreach (var _pair in sfxLoopSources)
            {
                if (_pair.Key.Item1 != target) continue;

                _keys.Add(_pair.Key);
            }

            foreach (var _key in _keys)
            {
                RemoveSFXLoop(_key);
            }
        }

        internal bool IsSFXLoopPlaying(GameObject target, AudioClip clip)
        {
            if (target == null || clip == null) return false;

            return sfxLoopSources.TryGetValue((target, clip), out var _source)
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
                var _target = _pair.Key.Item1;
                var _clip = _pair.Key.Item2;
                var _source = _pair.Value;

                if (_target != null &&
                    _target.activeInHierarchy &&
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