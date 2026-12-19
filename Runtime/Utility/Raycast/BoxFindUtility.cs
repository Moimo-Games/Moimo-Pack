using System.Collections.Generic;
using UnityEngine;
using Moimo.Utility;

namespace Moimo.Utility
{
    public static class BoxFindUtility
    {
        private const QueryTriggerInteraction TriggerInteraction = QueryTriggerInteraction.Ignore;
        private static readonly Collider[] BoxBuffer = new Collider[128];

        public static bool TryGetAllInBox<T>(this TransformField field, LayerMask layer, out T[] results) where T : Component
            => TryGetAllInBoxInternal(field, layer, null, out results);

        public static bool TryGetAllInBox<T>(this TransformField field, LayerMask layer, string tag, out T[] results) where T : Component
            => TryGetAllInBoxInternal(field, layer, tag, out results);

        public static bool TryGetAllInBox<T>(this TransformField field, LayerTag target, out T[] results) where T : Component
            => TryGetAllInBoxInternal(field, target.layer, target.tag, out results);

        public static bool TryGetAllInBox<T>(this Transform origin, TransformField field, LayerMask layer, out T[] results) where T : Component
            => TryGetAllInBoxInternal(field, layer, null, out results);

        public static bool TryGetAllInBox<T>(this Transform origin, TransformField field, LayerMask layer, string tag, out T[] results) where T : Component
            => TryGetAllInBoxInternal(field, layer, tag, out results);

        public static bool TryGetAllInBox<T>(this Transform origin, TransformField field, LayerTag target, out T[] results) where T : Component
            => TryGetAllInBoxInternal(field, target.layer, target.tag, out results);

        private static bool TryGetAllInBoxInternal<T>(TransformField field, LayerMask layer, string tag, out T[] results) where T : Component
        {
            results = null;

#if UNITY_EDITOR
            DrawWireBox(field, Color.yellow, 0.5f);
#endif

            var halfExtents = field.scale * 0.5f;

            int hitCount = Physics.OverlapBoxNonAlloc(field.position, halfExtents, BoxBuffer, field.rotation, layer, TriggerInteraction);

            if (hitCount == 0)
                return false;

#if UNITY_EDITOR
            if (hitCount == BoxBuffer.Length)
                Debug.LogWarning("BoxBuffer penuh, ada collider yang mungkin terlewat.");
#endif

            var list = new List<T>(hitCount);

            for (int i = 0; i < hitCount; i++)
            {
                var hit = BoxBuffer[i];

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

        public static bool TryGetInBox<T>(this TransformField field, LayerMask layer, out T result) where T : Component
            => TryGetInBoxInternal(field, layer, null, out result);

        public static bool TryGetInBox<T>(this TransformField field, LayerMask layer, string tag, out T result) where T : Component
            => TryGetInBoxInternal(field, layer, tag, out result);

        public static bool TryGetInBox<T>(this TransformField field, LayerTag target, out T result) where T : Component
            => TryGetInBoxInternal(field, target.layer, target.tag, out result);

        public static bool TryGetInBox<T>(this Transform origin, TransformField field, LayerMask layer, out T result) where T : Component
            => TryGetInBoxInternal(field, layer, null, out result);

        public static bool TryGetInBox<T>(this Transform origin, TransformField field, LayerMask layer, string tag, out T result) where T : Component
            => TryGetInBoxInternal(field, layer, tag, out result);

        public static bool TryGetInBox<T>(this Transform origin, TransformField field, LayerTag target, out T result) where T : Component
            => TryGetInBoxInternal(field, target.layer, target.tag, out result);

        private static bool TryGetInBoxInternal<T>(TransformField field, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryGetAllInBoxInternal(field, layer, tag, out T[] results))
                return false;

            result = results[0];
            return true;
        }

        public static bool TryGetNearestInBox<T>(this TransformField field, LayerMask layer, out T result) where T : Component
            => TryGetNearestInBoxInternal(field, layer, null, out result);

        public static bool TryGetNearestInBox<T>(this TransformField field, LayerMask layer, string tag, out T result) where T : Component
            => TryGetNearestInBoxInternal(field, layer, tag, out result);

        public static bool TryGetNearestInBox<T>(this TransformField field, LayerTag target, out T result) where T : Component
            => TryGetNearestInBoxInternal(field, target.layer, target.tag, out result);

        public static bool TryGetNearestInBox<T>(this Transform origin, TransformField field, LayerMask layer, out T result) where T : Component
            => TryGetNearestInBoxInternal(field, layer, null, out result);

        public static bool TryGetNearestInBox<T>(this Transform origin, TransformField field, LayerMask layer, string tag, out T result) where T : Component
            => TryGetNearestInBoxInternal(field, layer, tag, out result);

        public static bool TryGetNearestInBox<T>(this Transform origin, TransformField field, LayerTag target, out T result) where T : Component
            => TryGetNearestInBoxInternal(field, target.layer, target.tag, out result);

        private static bool TryGetNearestInBoxInternal<T>(TransformField field, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryGetAllInBoxInternal(field, layer, tag, out T[] results))
                return false;

            var originPos = field.position;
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

        public static bool TryCanSeeAllInBox<T>(this Transform origin, TransformField field, LayerMask layer, out T[] results) where T : Component
            => TryCanSeeAllInBoxInternal(origin, field, layer, null, out results);

        public static bool TryCanSeeAllInBox<T>(this Transform origin, TransformField field, LayerMask layer, string tag, out T[] results) where T : Component
            => TryCanSeeAllInBoxInternal(origin, field, layer, tag, out results);

        public static bool TryCanSeeAllInBox<T>(this Transform origin, TransformField field, LayerTag target, out T[] results) where T : Component
            => TryCanSeeAllInBoxInternal(origin, field, target.layer, target.tag, out results);

        private static bool TryCanSeeAllInBoxInternal<T>(Transform origin, TransformField field, LayerMask layer, string tag, out T[] results) where T : Component
        {
            results = null;

            if (!TryGetAllInBoxInternal(field, layer, tag, out T[] targets))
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

        public static bool TryCanSeeInBox<T>(this Transform origin, TransformField field, LayerMask layer, out T result) where T : Component
            => TryCanSeeInBoxInternal(origin, field, layer, null, out result);

        public static bool TryCanSeeInBox<T>(this Transform origin, TransformField field, LayerMask layer, string tag, out T result) where T : Component
            => TryCanSeeInBoxInternal(origin, field, layer, tag, out result);

        public static bool TryCanSeeInBox<T>(this Transform origin, TransformField field, LayerTag target, out T result) where T : Component
            => TryCanSeeInBoxInternal(origin, field, target.layer, target.tag, out result);

        private static bool TryCanSeeInBoxInternal<T>(Transform origin, TransformField field, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryCanSeeAllInBoxInternal(origin, field, layer, tag, out T[] results))
                return false;

            result = results[0];
            return true;
        }

        public static bool TryCanSeeNearestInBox<T>(this Transform origin, TransformField field, LayerMask layer, out T result) where T : Component
            => TryCanSeeNearestInBoxInternal(origin, field, layer, null, out result);

        public static bool TryCanSeeNearestInBox<T>(this Transform origin, TransformField field, LayerMask layer, string tag, out T result) where T : Component
            => TryCanSeeNearestInBoxInternal(origin, field, layer, tag, out result);

        public static bool TryCanSeeNearestInBox<T>(this Transform origin, TransformField field, LayerTag target, out T result) where T : Component
            => TryCanSeeNearestInBoxInternal(origin, field, target.layer, target.tag, out result);

        private static bool TryCanSeeNearestInBoxInternal<T>(Transform origin, TransformField field, LayerMask layer, string tag, out T result) where T : Component
        {
            result = null;

            if (!TryCanSeeAllInBoxInternal(origin, field, layer, tag, out T[] results))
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
        private static void DrawWireBox(TransformField field, Color color, float duration)
        {
            var half = field.scale * 0.5f;
            var corners = new Vector3[8];

            corners[0] = field.position + field.rotation * new Vector3(-half.x, -half.y, -half.z);
            corners[1] = field.position + field.rotation * new Vector3(half.x, -half.y, -half.z);
            corners[2] = field.position + field.rotation * new Vector3(half.x, -half.y, half.z);
            corners[3] = field.position + field.rotation * new Vector3(-half.x, -half.y, half.z);
            corners[4] = field.position + field.rotation * new Vector3(-half.x, half.y, -half.z);
            corners[5] = field.position + field.rotation * new Vector3(half.x, half.y, -half.z);
            corners[6] = field.position + field.rotation * new Vector3(half.x, half.y, half.z);
            corners[7] = field.position + field.rotation * new Vector3(-half.x, half.y, half.z);

            const bool depthTest = false;

            Debug.DrawLine(corners[0], corners[1], color, duration, depthTest);
            Debug.DrawLine(corners[1], corners[2], color, duration, depthTest);
            Debug.DrawLine(corners[2], corners[3], color, duration, depthTest);
            Debug.DrawLine(corners[3], corners[0], color, duration, depthTest);

            Debug.DrawLine(corners[4], corners[5], color, duration, depthTest);
            Debug.DrawLine(corners[5], corners[6], color, duration, depthTest);
            Debug.DrawLine(corners[6], corners[7], color, duration, depthTest);
            Debug.DrawLine(corners[7], corners[4], color, duration, depthTest);

            Debug.DrawLine(corners[0], corners[4], color, duration, depthTest);
            Debug.DrawLine(corners[1], corners[5], color, duration, depthTest);
            Debug.DrawLine(corners[2], corners[6], color, duration, depthTest);
            Debug.DrawLine(corners[3], corners[7], color, duration, depthTest);
            
            Debug.DrawLine(field.position - field.rotation * Vector3.right * 0.3f, field.position + field.rotation * Vector3.right * 0.3f, color, duration, depthTest);
            Debug.DrawLine(field.position - field.rotation * Vector3.up * 0.3f, field.position + field.rotation * Vector3.up * 0.3f, color, duration, depthTest);
            Debug.DrawLine(field.position - field.rotation * Vector3.forward * 0.3f, field.position + field.rotation * Vector3.forward * 0.3f, color, duration, depthTest);
        }
#endif
    }
}