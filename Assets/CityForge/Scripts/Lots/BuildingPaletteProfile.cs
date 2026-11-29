using System;
using UnityEngine;

namespace CityForge.Lots
{
    [Serializable] public sealed class BuildingPaletteOption
    {
        public string id, label;
        public Color accentSwatch = Color.white, wallSwatch = Color.white;
    }
    [Serializable] public sealed class BuildingPaletteFinish
    {
        public string id;
        public Texture2D albedo;
    }
    [Serializable] public sealed class BuildingPaletteBinding
    {
        public string region;
        public Material material;
        public BuildingPaletteFinish[] finishes = Array.Empty<BuildingPaletteFinish>();
    }
    // Reviewed material references, shared by all instances. Never infer regions from a mesh name.
    public sealed class BuildingPaletteProfile : MonoBehaviour
    {
        public string defaultId;
        public BuildingPaletteOption[] options = Array.Empty<BuildingPaletteOption>();
        public BuildingPaletteBinding[] bindings = Array.Empty<BuildingPaletteBinding>();
    }
}
