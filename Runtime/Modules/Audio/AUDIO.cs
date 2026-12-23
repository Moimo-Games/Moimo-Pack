using System;
using Moimo.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Moimo.Modules
{
    public static class AUDIO
    {
        private static AudioManager manager;

        internal static void Initialize()
        {
            manager = GAME.Get<AudioManager>();
        }

        #region Volume

        public static float BGMVolume
        {
            get => PlayerPrefs.GetFloat("BGMVolume", 0.7f);
            set
            {
                manager.BGMSource.volume = value;
                PlayerPrefs.SetFloat("BGMVolume", value);
            }
        }

        public static float SFXVolume
        {
            get => PlayerPrefs.GetFloat("SFXVolume", 1f);
            set
            {
                manager.SetSFXVolume(value);
                PlayerPrefs.SetFloat("SFXVolume", value);
            }
        }

        #endregion

        #region BGM

        public static void PlayBGM()
        {
            var _source = manager.BGMSource;
            var _clip = _source.clip;

            if (_clip == null) return;

            StopBGM(onComplete: () =>
            {
                _source.clip = _clip;
                _source.Play();

                _source.gameObject.LeanCancel();
                _source.gameObject.LeanValue(
                    value => _source.volume = value,
                    0,
                    BGMVolume,
                    0.5f
                );
            });
        }

        public static void PlayBGM(this AudioClip clip)
        {
            if (clip == null) return;

            var _source = manager.BGMSource;

            if (_source.clip == clip && _source.isPlaying)
                return;

            StopBGM(onComplete: () =>
            {
                _source.clip = clip;
                _source.Play();

                _source.gameObject.LeanCancel();
                _source.gameObject.LeanValue(
                    value => _source.volume = value,
                    0,
                    BGMVolume,
                    0.5f
                );
            });
        }

        public static void PlayBGM(this AssetReferenceT<AudioClip> bgm)
        {
            if (bgm == null || !bgm.RuntimeKeyIsValid()) return;

            if (manager.CurrentBGM == bgm && manager.BGMHandle.IsValid())
                return;

            ReleaseBGM();

            manager.CurrentBGM = bgm;
            manager.BGMHandle = bgm.LoadAssetAsync();

            manager.BGMHandle.Completed += _handle =>
            {
                if (manager.CurrentBGM != bgm || !_handle.IsValid())
                    return;

                if (_handle.Result == null) return;

                PlayBGM(_handle.Result);
            };
        }

        private static void ReleaseBGM()
        {
            manager.CurrentBGM = null;

            if (manager.BGMHandle.IsValid())
            {
                Addressables.Release(manager.BGMHandle);
            }

            manager.BGMHandle = default;
        }

        public static void StopBGM(Action onComplete = null)
        {
            var _source = manager.BGMSource;

            if (_source.clip == null)
            {
                onComplete?.Invoke();
                return;
            }

            _source.gameObject.LeanCancel();

            _source.gameObject.LeanValue(
                    value => _source.volume = value,
                    _source.volume,
                    0,
                    0.5f
                )
                .setOnComplete(() =>
                {
                    _source.Stop();
                    _source.clip = null;

                    onComplete?.Invoke();
                });
        }

        #endregion

        #region SFX

        public static void PlaySFX(this AudioClip clip)
        {
            if (clip == null) return;

            manager.SFXSource.PlayOneShot(clip);
        }

        public static void PlaySFX(this AudioClip[] clips)
        {
            if (clips == null) return;

            foreach (var _clip in clips)
            {
                if (_clip == null) continue;

                manager.SFXSource.PlayOneShot(_clip);
            }
        }

        #endregion

        #region SFX Loop

        public static void PlaySFXLoop(this GameObject target, AudioClip clip)
        {
            manager.PlaySFXLoop(target, clip);
        }

        public static void StopSFXLoop(this GameObject target, AudioClip clip)
        {
            manager.StopSFXLoop(target, clip);
        }

        public static void StopAllSFXLoops(this GameObject target)
        {
            manager.StopAllSFXLoops(target);
        }

        public static bool IsSFXLoopPlaying(this GameObject target, AudioClip clip)
        {
            return manager.IsSFXLoopPlaying(target, clip);
        }

        #endregion
    }
}