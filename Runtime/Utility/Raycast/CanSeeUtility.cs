using UnityEngine;

namespace Moimo.Utility
{
    public static class CanSeeUtility
    {
        private static readonly int EnvironmentMask = LayerMask.GetMask("Environment");
        private const QueryTriggerInteraction TriggerInteraction = QueryTriggerInteraction.Ignore;

        public static bool CanSee(this Transform origin, Transform target)
        {
            var originOffset = Vector3.up;
            var targetOffset = Vector3.up;

            if (origin.TryGetComponent(out Collider originCollider))
                originOffset = originCollider.bounds.center - origin.position;

            if (target.TryGetComponent(out Collider targetCollider))
                targetOffset = targetCollider.bounds.center - target.position;

            return CanSee(origin, target, originOffset, targetOffset);
        }

        public static bool CanSee(this Transform origin, Transform target, Vector3 offset)
        {
            return CanSee(origin, target, offset, offset);
        }

        public static bool CanSee(this Transform origin, Transform target, Vector3 offsetOrigin, Vector3 offsetTarget)
        {
            var originPos = origin.position + offsetOrigin;
            var targetPos = target.position + offsetTarget;

            var direction = targetPos - originPos;
            var distance = direction.magnitude;

#if UNITY_EDITOR
            Debug.DrawLine(originPos, targetPos, Color.red, 0.5f);
#endif

            if (Physics.Raycast(originPos, direction.normalized, out var hit, distance, EnvironmentMask, TriggerInteraction))
                return hit.transform == target || hit.transform.root == target;

            return true;
        }
    }
}
    