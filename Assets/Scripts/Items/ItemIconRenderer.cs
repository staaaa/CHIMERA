using UnityEngine;

/// <summary>Takes a picture of an item's model from the side, with a transparent background.</summary>
public static class ItemIconRenderer
{
    private const int PixelsPerCell = 192;
    private const float Margin = 1.1f;
    // Far away from every level, so that nothing else gets into the picture
    private static readonly Vector3 StagePosition = new Vector3(0f, -5000f, 0f);

    /// <param name="rotation">Turns the model before the picture. Without it the front (Z axis) points to the right.</param>
    public static Sprite Render(Item item, Vector3 rotation)
    {
        (int columns, int rows) = item.GetBaseDimensions();
        int width = Mathf.Max(1, columns) * PixelsPerCell;
        int height = Mathf.Max(1, rows) * PixelsPerCell;

        var stage = new GameObject("Item Icon Stage");
        stage.transform.position = StagePosition;
        GameObject model = ItemModel.CreateCopy(item, stage.transform);
        model.transform.localRotation = Quaternion.Euler(rotation);

        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(stage.transform, false);
        light.type = LightType.Directional;
        light.transform.localRotation = Quaternion.LookRotation(new Vector3(-1f, -0.8f, 0.4f));

        RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        Camera camera = CreateCamera(stage.transform, model.transform, (float)width / height);
        camera.targetTexture = target;
        camera.Render();

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;

        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        // Destroy waits until the end of the frame, the light would shine on the level until then
        stage.SetActive(false);
        Object.Destroy(stage);

        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), PixelsPerCell);
    }

    private static Camera CreateCamera(Transform stage, Transform model, float aspect)
    {
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.SetParent(stage, false);
        camera.transform.localRotation = Quaternion.LookRotation(Vector3.left);

        Bounds bounds = ItemModel.GetBounds(model, camera.transform.worldToLocalMatrix);
        camera.transform.position = camera.transform.TransformPoint(bounds.center + Vector3.back * (bounds.extents.z + 1f));
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect, 0.01f) * Margin;
        camera.aspect = aspect;
        camera.nearClipPlane = 0.5f;
        camera.farClipPlane = bounds.size.z + 2f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.allowHDR = false;
        return camera;
    }
}
