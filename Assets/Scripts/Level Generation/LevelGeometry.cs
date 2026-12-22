using UnityEngine;

namespace Level_Generation
{
    public static class LevelGeometry
    {
        public static bool ContainsPoint(BoxCollider box, Vector3 worldPoint)
        {
            Vector3 local = box.transform.InverseTransformPoint(worldPoint) - box.center;
            Vector3 half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>World bounds of a prefab's box after placing it. Exact for rotations by a multiple of 90 degrees.</summary>
        public static Bounds PlacedBounds(BoxCollider box, Vector3 position, Quaternion rotation)
        {
            Vector3 size = rotation * box.size;
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            return new Bounds(position + rotation * box.center, size);
        }

        public static bool Overlap(Bounds a, Bounds b, float tolerance)
        {
            Vector3 distance = a.center - b.center;
            Vector3 reach = a.extents + b.extents - Vector3.one * tolerance;
            return Mathf.Abs(distance.x) < reach.x && Mathf.Abs(distance.y) < reach.y && Mathf.Abs(distance.z) < reach.z;
        }
    }
}
