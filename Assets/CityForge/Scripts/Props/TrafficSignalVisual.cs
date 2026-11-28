using System;
using System.Collections.Generic;
using UnityEngine;
namespace CityForge.Props
{
    [DisallowMultipleComponent]
    public sealed class TrafficSignalVisual : MonoBehaviour
    {
        public const string AssetId = "v3-art-deco-traffic-signal";
        [SerializeField] Renderer[] redLenses = Array.Empty<Renderer>();
        [SerializeField] Renderer[] amberLenses = Array.Empty<Renderer>();
        [SerializeField] Renderer[] greenLenses = Array.Empty<Renderer>();
        [SerializeField] TrafficSignalAspect aspect = TrafficSignalAspect.Red;
        [Min(0)] public float emissionIntensity = 2.5f;
        [Range(0, 1)] public float activeTint = .3f;
        [Range(0, 1)] public float inactiveTint = .08f;
        [Tooltip("Demonstration only: do not enable on independently placed signals at a live junction.")]
        public bool previewCycle;
        [Min(.1f)] public float greenSeconds = 12, amberSeconds = 3, redSeconds = 15;
        MaterialPropertyBlock block;
        double startedAt;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        public TrafficSignalAspect Aspect => aspect;

        void Awake() { BindRenderers(); }
        void OnEnable() { startedAt = Time.timeAsDouble; Apply(); }
        void Update()
        {
            if (previewCycle) SetAspect(TrafficSignalTiming.AspectAt(Time.timeAsDouble - startedAt, greenSeconds, amberSeconds, redSeconds));
        }
        public void SetAspect(TrafficSignalAspect value)
        {
            if (!Enum.IsDefined(typeof(TrafficSignalAspect), value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (aspect == value) return;
            aspect = value; Apply();
        }
        // Call again after adding/replacing LOD children; includes inactive LOD renderers.
        [ContextMenu("Bind lens renderers")]
        public void BindRenderers()
        {
            var red = new List<Renderer>(); var amber = new List<Renderer>(); var green = new List<Renderer>();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith("Lens_Red", StringComparison.Ordinal)) red.Add(renderer);
                else if (renderer.name.StartsWith("Lens_Amber", StringComparison.Ordinal)) amber.Add(renderer);
                else if (renderer.name.StartsWith("Lens_Green", StringComparison.Ordinal)) green.Add(renderer);
            }
            redLenses = red.ToArray(); amberLenses = amber.ToArray(); greenLenses = green.ToArray(); Apply();
        }
        void Apply()
        {
            block ??= new MaterialPropertyBlock();
            Set(redLenses, aspect == TrafficSignalAspect.Red); Set(amberLenses, aspect == TrafficSignalAspect.Amber); Set(greenLenses, aspect == TrafficSignalAspect.Green);
        }
        void Set(Renderer[] renderers, bool lit)
        {
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                renderer.GetPropertyBlock(block);
                float tint = lit ? activeTint : inactiveTint;
                block.SetColor(BaseColor, new Color(tint, tint, tint, 1));
                block.SetColor(EmissionColor, lit ? Color.white * emissionIntensity : Color.black);
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
