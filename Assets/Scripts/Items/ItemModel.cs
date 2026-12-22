using UnityEngine;

/// <summary>The 3D model of an item, without its logic and colliders.</summary>
public static class ItemModel
{
    public static bool Exists(Item item)
    {
        foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh != null) return true;
        }
        return false;
    }

    /// <summary>Copies the meshes of an item. The item itself can be inactive.</summary>
    public static GameObject CreateCopy(Item item, Transform parent)
    {
        var model = new GameObject($"{item.name} Model");
        model.transform.SetParent(parent, false);

        foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled) continue;

            var part = new GameObject(filter.name);
            part.transform.SetParent(model.transform, false);
            Matrix4x4 matrix = item.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            part.transform.localPosition = matrix.GetPosition();
            part.transform.localRotation = matrix.rotation;
            part.transform.localScale = matrix.lossyScale;

            part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var copy = part.AddComponent<MeshRenderer>();
            copy.sharedMaterials = renderer.sharedMaterials;
            copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return model;
    }

    /// <summary>Bounds of all meshes under the root, in the space given by the matrix.</summary>
    public static Bounds GetBounds(Transform root, Matrix4x4 worldToSpace)
    {
        var bounds = new Bounds();
        bool isEmpty = true;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;

            Matrix4x4 matrix = worldToSpace * filter.transform.localToWorldMatrix;
            Bounds mesh = filter.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                Vector3 point = matrix.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, corner));
                if (isEmpty) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
                isEmpty = false;
            }
        }
        return bounds;
    }
}
