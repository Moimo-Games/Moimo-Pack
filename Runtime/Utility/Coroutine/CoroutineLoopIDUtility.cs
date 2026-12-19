using System;
using System.Collections;
using Moimo.Core;
using UnityEngine;

namespace Moimo.Utility
{
    public static partial class CoroutineUtility
    {
        public static void StartCoroutineLoop(this GameObject key, string id, Func<IEnumerator> routineFunc)
        {
            if (key == null || string.IsNullOrEmpty(id) || routineFunc == null || GAME.Manager == null) return;
            var _coroutine = ExecuteCoroutine(key, id, LoopCoroutine(key, routineFunc));
            TryAddCoroutine(key, id, _coroutine);
        }

        public static void StartCoroutineLoop(this GameObject key, string id, float startDelay, Func<IEnumerator> routineFunc)
        {
            if (key == null || string.IsNullOrEmpty(id) || routineFunc == null || GAME.Manager == null) return;
            var _coroutine = ExecuteCoroutine(key, id, StartCoroutineDelayed(startDelay, LoopCoroutine(key, routineFunc)));
            TryAddCoroutine(key, id, _coroutine);
        }

        public static void StartCoroutineLoop(this GameObject key, string id, float repeating, Action callBack)
        {
            if (key == null || string.IsNullOrEmpty(id) || callBack == null || GAME.Manager == null) return;
            var _coroutine = ExecuteCoroutine(key, id, LoopCallbackCoroutine(key, repeating, callBack));
            TryAddCoroutine(key, id, _coroutine);
        }

        public static void StartCoroutineLoop(this GameObject key, string id, float repeating, float startDelay, Action callBack)
        {
            if (key == null || string.IsNullOrEmpty(id) || callBack == null || GAME.Manager == null) return;
            var _coroutine = ExecuteCoroutine(key, id, StartCoroutineDelayed(startDelay, LoopCallbackCoroutine(key, repeating, callBack)));
            TryAddCoroutine(key, id, _coroutine);
        }
    }
}
