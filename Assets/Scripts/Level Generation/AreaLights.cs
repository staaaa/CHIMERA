using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Level_Generation
{
    /// <summary>Lamps of one room or corridor. Tools/CHIMERA/Rebuild lamps places them.</summary>
    public class AreaLights : MonoBehaviour
    {
        // The first rendering layer is for everything that moves, it is lit by all lamps
        private const uint SharedLayer = 1;

        [SerializeField] private List<Light> lamps = new List<Light>();

        public IReadOnlyList<Light> Lamps => lamps;

        /// <summary>From now on the lamps light only their own area, so nothing leaks through walls.</summary>
        /// <param name="index">Different for areas that are next to each other.</param>
        public uint Separate(int index)
        {
            // URP ignores layers without a name in Project Settings, Tags and Layers
            int areaLayers = Mathf.Max(1, RenderingLayerMask.GetDefinedRenderingLayerCount() - 1);
            uint layer = SharedLayer << (1 + index % areaLayers);
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true)) part.renderingLayerMask = layer;
            foreach (Light lamp in lamps) lamp.GetUniversalAdditionalLightData().renderingLayers = layer | SharedLayer;
            return layer;
        }

        public void SetShadows(bool areOn)
        {
            foreach (Light lamp in lamps) lamp.shadows = areOn ? LightShadows.Soft : LightShadows.None;
        }
    }
}
