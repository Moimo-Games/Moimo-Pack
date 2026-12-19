using System;
using UnityEngine;

namespace Moimo.Utility
{
    public static class GAMETIME
    {
        public static void SlowMotion(Action onComplete)
        {
            Time.timeScale = 0.2f;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            
            LeanTween.delayedCall(0.5f, () =>
            {
                LeanTween.value(Time.timeScale, 1f, 1f)
                    .setIgnoreTimeScale(true)
                    .setOnUpdate((float val) =>
                    {
                        Time.timeScale = val;
                        Time.fixedDeltaTime = 0.02f * Time.timeScale;
                    }).setOnComplete(onComplete);
            }).setIgnoreTimeScale(true);
        }
    }
}