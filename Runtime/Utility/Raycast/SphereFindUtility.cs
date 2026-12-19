using System.Collections.Generic;
using UnityEngine;

namespace Moimo.Utility
{
    public static class SphereFindUtility
    {
        private const QueryTriggerInteraction TriggerInteraction = QueryTriggerInteraction.Ignore;
        private static readonly Collider[] SphereBuffer = new Collider[128];

        public static bool TryGetAllInRadius<T>(this Transform origin, float radius, LayerMask layer, out T[] results) where T : Component
            => TryGetAllInternal(origin, radius, layer, null, out results);

        public static bool TryGetAllInRadius<T>(this Transform origin, float radius, LayerMask layer, string tag, out T[] results) where T : Component
            => TryGetAllInternal(origin, radius, layer, tag, out results);

        public static bool TryGetAllInRadius<T>(this Transform origin, float radius, LayerTag target, out T[] results) where T : Component
            => TryGetAllInternal(origin, radius, target.layer, target.tag, out results);

        private static bool TryGetAllInternal<T>(Transform origin, float radius, LayerMask layer, string tag, out T[] results) where T : Component
        {
            results = null;

    #if UNITY_EDITOR
            DrawWireSphere(origin.position, radius, Color.cyan, 0.5f);
    #endif

            int hitCount = Physics.OverlapSphereNonAlloc(origin.position, radius, SphereBuffer, layer, TriggerInteraction);

            if (hitCount == 0)
                return false;

    #if UNITY_EDITOR
            if (hitCount == SphereBuffer.Length)
                Debug.LogWarning("SphereBuffer penuh, ada collider yang mungkin terlewat.");
    #endif

            var list = new List<T>(hitCount);

            for (int i = 0; i < hitCount; i++)
            {
                var hit = SphereBuffer[i];

                if (!string.IsNullOrEmpty(tag) && !hit.CompareTag(tag))
                    continue;

                if (hit.TryGetComponent(out T component))
                    list.Add(component);
            }

            if (list.Count == 0)
                return false;

            results = list.ToArray();
            return true;
        }

        public static bool TryGetInRadius<T>(this Transform origin, float radius, LayerMask layer, out T result) where T : Component
            => TryGetInternal(origin, radius, layer, null, out result);

        public static bool TryGetInRadius<T>(this Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
            => TryGetInternal(origin, radius, layer, tag, out result);

        public static bool TryGetInRadius<T>(this Transform origin, float radius, LayerTag target, out T result) where T : Component
            => TryGetInternal(origin, radius, target.layer, target.tag, out result);

        private static bool TryGetInternal<T>(Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryGetAllInternal(origin, radius, layer, tag, out T[] results))
                return false;

            result = results[0];
            return true;
        }

        public static bool TryGetNearestInRadius<T>(this Transform origin, float radius, LayerMask layer, out T result) where T : Component
            => TryGetNearestInternal(origin, radius, layer, null, out result);

        public static bool TryGetNearestInRadius<T>(this Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
            => TryGetNearestInternal(origin, radius, layer, tag, out result);

        public static bool TryGetNearestInRadius<T>(this Transform origin, float radius, LayerTag target, out T result) where T : Component
            => TryGetNearestInternal(origin, radius, target.layer, target.tag, out result);

        private static bool TryGetNearestInternal<T>(Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryGetAllInternal(origin, radius, layer, tag, out T[] results))
                return false;

            var originPos = origin.position;
            float nearestDistance = float.MaxValue;
            T nearest = null;

            foreach (var res in results)
            {
                float distance = (res.transform.position - originPos).sqrMagnitude;

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = res;
                }
            }

            if (nearest == null)
                return false;

            result = nearest;
            return true;
        }

        public static bool TryCanSeeAllInRadius<T>(this Transform origin, float radius, LayerMask layer, out T[] results) where T : Component
            => TryCanSeeAllInternal(origin, radius, layer, null, out results);

        public static bool TryCanSeeAllInRadius<T>(this Transform origin, float radius, LayerMask layer, string tag, out T[] results) where T : Component
            => TryCanSeeAllInternal(origin, radius, layer, tag, out results);

        public static bool TryCanSeeAllInRadius<T>(this Transform origin, float radius, LayerTag target, out T[] results) where T : Component
            => TryCanSeeAllInternal(origin, radius, target.layer, target.tag, out results);

        private static bool TryCanSeeAllInternal<T>(Transform origin, float radius, LayerMask layer, string tag, out T[] results) where T : Component
        {
            results = null;

            if (!TryGetAllInternal(origin, radius, layer, tag, out T[] targets))
                return false;

            var list = new List<T>(targets.Length);

            foreach (var target in targets)
            {
                if (!origin.CanSee(target.transform))
                    continue;

                list.Add(target);
            }

            if (list.Count == 0)
                return false;

            results = list.ToArray();
            return true;
        }

        public static bool TryCanSeeInRadius<T>(this Transform origin, float radius, LayerMask layer, out T result) where T : Component
            => TryCanSeeInternal(origin, radius, layer, null, out result);

        public static bool TryCanSeeInRadius<T>(this Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
            => TryCanSeeInternal(origin, radius, layer, tag, out result);

        public static bool TryCanSeeInRadius<T>(this Transform origin, float radius, LayerTag target, out T result) where T : Component
            => TryCanSeeInternal(origin, radius, target.layer, target.tag, out result);

        private static bool TryCanSeeInternal<T>(Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryCanSeeAllInternal(origin, radius, layer, tag, out T[] results))
                return false;

            result = results[0];
            return true;
        }

        public static bool TryCanSeeNearestInRadius<T>(this Transform origin, float radius, LayerMask layer, out T result) where T : Component
            => TryCanSeeNearestInternal(origin, radius, layer, null, out result);

        public static bool TryCanSeeNearestInRadius<T>(this Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
            => TryCanSeeNearestInternal(origin, radius, layer, tag, out result);

        public static bool TryCanSeeNearestInRadius<T>(this Transform origin, float radius, LayerTag target, out T result) where T : Component
            => TryCanSeeNearestInternal(origin, radius, target.layer, target.tag, out result);

        private static bool TryCanSeeNearestInternal<T>(Transform origin, float radius, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryCanSeeAllInternal(origin, radius, layer, tag, out T[] results))
                return false;

            var originPos = origin.position;
            float nearestDistance = float.MaxValue;
            T nearest = null;

            foreach (var res in results)
            {
                float distance = (res.transform.position - originPos).sqrMagnitude;

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = res;
                }
            }

            if (nearest == null)
                return false;

            result = nearest;
            return true;
        }

    #if UNITY_EDITOR
        private static void DrawWireSphere(Vector3 center, float radius, Color color, float duration)
        {
            const int segments = 24;
            DrawCircle(center, radius, Vector3.up, color, duration, segments);
            DrawCircle(center, radius, Vector3.right, color, duration, segments);
            DrawCircle(center, radius, Vector3.forward, color, duration, segments);
        }

        private static void DrawCircle(Vector3 center, float radius, Vector3 normal, Color color, float duration, int segments)
        {
            var rotation = Quaternion.LookRotation(normal);
            var prevPoint = center + rotation * new Vector3(radius, 0f, 0f);

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var nextPoint = center + rotation * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Debug.DrawLine(prevPoint, nextPoint, color, duration);
                prevPoint = nextPoint;
            }
        }
    #endif
    }
}
    