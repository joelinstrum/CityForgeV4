using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityForge.Lots
{
    // One saved choice, applied to Near and hidden Medium. Shared materials remain immutable.
    internal sealed class BuildingPalettePaint : MonoBehaviour
    {
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");
        readonly List<(Renderer Renderer, int Slot, Texture Original, Color Color, BuildingPaletteProfile Profile, BuildingPaletteBinding Binding)> slots = new();
        BuildingAppearanceSettings current;
        bool initialized, reapply;
        internal void Initialize(GameObject root)
        {
            foreach (var profile in root.GetComponentsInChildren<BuildingPaletteProfile>(true))
                foreach (var renderer in profile.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var binding = profile.bindings.FirstOrDefault(b => b.material == materials[i]);
                        if (binding == null) continue;
                        slots.Add((renderer, i, materials[i].GetTexture(BaseMap), materials[i].GetColor(BaseColor), profile, binding));
                    }
                }
            initialized = true;
        }
        internal void Set(BuildingAppearanceSettings state)
        {
            BuildingAppearance.Validate(state); current = BuildingAppearance.Copy(state);
            var block = new MaterialPropertyBlock();
            foreach (var slot in slots)
            {
                if (!slot.Renderer) continue;
                var id = state.paletteId;
                var finish = string.IsNullOrEmpty(id) ? null : slot.Binding.finishes.FirstOrDefault(f => f.id == id);
                // A missing installed palette keeps its saved ID, but renders the authored original.
                slot.Renderer.GetPropertyBlock(block, slot.Slot);
                block.SetTexture(BaseMap, finish != null ? finish.albedo : slot.Original);
                block.SetColor(BaseColor, finish != null ? Color.white : slot.Color);
                slot.Renderer.SetPropertyBlock(block, slot.Slot);
            }
        }
        void OnEnable() => reapply = true;
        void LateUpdate() { if (reapply && initialized) { reapply = false; Set(current); } }
    }
}
