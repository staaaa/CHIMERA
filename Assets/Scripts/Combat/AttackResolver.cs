using System.Collections.Generic;
using UnityEngine;

namespace Character.Combat
{
    public static class AttackResolver
    {
        // Tracks temporary gizmos for drawing (only used for debug)
        public static List<GizmoData> debugGizmos = new List<GizmoData>();

        public struct GizmoData
        {
            public float expireTime;
            public TypeOfDamage type;
            public Vector3 start;
            public Vector3 end;
            public Vector3 boxCenter;
            public Vector3 boxSize;
            public Quaternion boxRotation;
        }

        public static void ResolveMeleeAttack(Transform originTransform, Transform attackerRoot, Vector3 hitboxSize, float range, float damage, LayerMask hitMask)
        {
            Vector3 center = originTransform.position + originTransform.forward * (range / 2f);
            Vector3 halfExtents = hitboxSize / 2f;
            Quaternion rotation = originTransform.rotation;

            // Draw Debug Gizmo
            debugGizmos.Add(new GizmoData
            {
                expireTime = Time.time + 1f,
                type = TypeOfDamage.MELEE,
                boxCenter = center,
                boxSize = hitboxSize,
                boxRotation = rotation
            });

            Collider[] hits = Physics.OverlapBox(center, halfExtents, rotation, hitMask);
            foreach (Collider hit in hits)
            {
                // Prevent hitting ourselves
                if (hit.transform.root == attackerRoot) continue;

                IDamagable damagable = hit.GetComponentInParent<IDamagable>();
                if (damagable != null)
                {
                    damagable.TakeDamage(damage, TypeOfDamage.MELEE);
                }
            }
        }

        public static void ResolveRangedAttack(Transform originTransform, Transform attackerRoot, Vector3 direction, float range, float damage, LayerMask hitMask)
        {
            Vector3 startPos = originTransform.position;
            Vector3 endPos = startPos + direction.normalized * range;

            // Draw Debug Gizmo
            debugGizmos.Add(new GizmoData
            {
                expireTime = Time.time + 1f,
                type = TypeOfDamage.RANGED,
                start = startPos,
                end = endPos
            });

            if (Physics.Raycast(startPos, direction, out RaycastHit hit, range, hitMask))
            {
                // Prevent hitting ourselves
                if (hit.transform.root == attackerRoot) return;

                IDamagable damagable = hit.collider.GetComponentInParent<IDamagable>();
                if (damagable != null)
                {
                    damagable.TakeDamage(damage, TypeOfDamage.RANGED);
                }
            }
        }
    }

    // A simple helper MonoBehaviour just to hook into Unity's OnDrawGizmos loop
    public class AttackGizmoDrawer : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            for (int i = AttackResolver.debugGizmos.Count - 1; i >= 0; i--)
            {
                var g = AttackResolver.debugGizmos[i];
                if (Time.time > g.expireTime)
                {
                    AttackResolver.debugGizmos.RemoveAt(i);
                    continue;
                }

                if (g.type == TypeOfDamage.MELEE)
                {
                    Gizmos.color = Color.red;
                    Gizmos.matrix = Matrix4x4.TRS(g.boxCenter, g.boxRotation, g.boxSize);
                    Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
                    Gizmos.matrix = Matrix4x4.identity;
                }
                else if (g.type == TypeOfDamage.RANGED)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(g.start, g.end);
                }
            }
        }
    }
}
