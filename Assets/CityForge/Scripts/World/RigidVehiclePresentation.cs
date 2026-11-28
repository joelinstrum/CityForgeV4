using System.Collections.Generic;
using CityForge.Lots;
using UnityEngine;

namespace CityForge.World
{
    // Presentation only. Existing route controllers retain ownership of the vehicle root.
    public sealed class RigidVehiclePresentation : MonoBehaviour
    {
        sealed class Wheel
        {
            public Transform transform, steer;
            public Quaternion steerRest;
            public Vector3 axis, steerAxis;
            public float radius;
        }
        readonly List<Wheel> wheels = new();
        readonly List<Light> headlights = new();
        Renderer[] surfaces;
        Camera view;
        Vector3 previous;
        Quaternion previousRotation;
        float steering, wheelbase = 3f;
        bool tracked, lit;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;

        internal static void Attach(GameObject root, LotAssetCatalogEntry asset, Camera camera)
        {
            var profile = VehicleProfile.Find(asset.id);
            if (profile?.rigidWheels != true || root.GetComponent<RigidVehiclePresentation>()) return;
            var component = root.AddComponent<RigidVehiclePresentation>();
            component.block = new MaterialPropertyBlock();
            component.view = camera ? camera : Camera.main;
            component.surfaces = root.GetComponentsInChildren<Renderer>(true);
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "Glass_Vent" && !string.IsNullOrEmpty(profile.glassMaterialResource) &&
                    part.TryGetComponent<Renderer>(out var pane) && Resources.Load<Material>(profile.glassMaterialResource) is { } glass)
                {
                    pane.sharedMaterial = glass;
                    pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (part.name.StartsWith("Wheel_", System.StringComparison.Ordinal) && part.TryGetComponent<MeshFilter>(out var mesh))
                {
                    var front = part.parent && part.parent.name.StartsWith("Steer_", System.StringComparison.Ordinal);
                    var renderer = part.GetComponent<Renderer>();
                    component.wheels.Add(new Wheel { transform = part,
                        axis = part.InverseTransformDirection(root.transform.right).normalized,
                        radius = Mathf.Max(.05f, renderer.bounds.size.y * .5f),
                        steer = front ? part.parent : null,
                        steerRest = front ? part.parent.localRotation : Quaternion.identity,
                        steerAxis = front ? part.parent.InverseTransformDirection(root.transform.up).normalized : Vector3.up });
                }
                if (part.name.StartsWith("Headlight_", System.StringComparison.Ordinal) && component.headlights.Count < 2)
                {
                    var lamp = new GameObject("Headlight beam").AddComponent<Light>();
                    lamp.transform.SetParent(part, false);
                    lamp.transform.rotation = root.transform.rotation * Quaternion.Euler(7, 0, 0);
                    lamp.type = LightType.Spot; lamp.spotAngle = 58; lamp.innerSpotAngle = 32;
                    lamp.range = 16; lamp.intensity = 3; lamp.color = new Color(1f, .84f, .57f);
                    lamp.shadows = LightShadows.None; lamp.enabled = false;
                    component.headlights.Add(lamp);
                }
            }
            if (component.wheels.Count >= 4)
            {
                float front = 0, rear = 0; int nf = 0, nr = 0;
                foreach (var w in component.wheels)
                    if (w.steer) { front += root.transform.InverseTransformPoint(w.transform.position).z; nf++; }
                    else { rear += root.transform.InverseTransformPoint(w.transform.position).z; nr++; }
                if (nf > 0 && nr > 0) component.wheelbase = Mathf.Abs(front / nf - rear / nr) * root.transform.lossyScale.z;
            }
            component.ResetTracking();
            component.SetTime(RegionTimeOfDay.Noon);
        }

        public void ResetTracking() { previous = transform.position; previousRotation = transform.rotation; tracked = true; }

        // Exposed for deterministic preview/validation; normal play calls this after root movement.
        public void UpdatePose(float delta)
        {
            if (!tracked) ResetTracking();
            var offset = transform.position - previous;
            float distance = Vector3.Dot(offset, (transform.forward + previousRotation * Vector3.forward).normalized);
            float yaw = Mathf.DeltaAngle(previousRotation.eulerAngles.y, transform.eulerAngles.y);
            bool teleport = offset.magnitude > Mathf.Max(2f, delta * 60f);
            if (!teleport && delta > 0)
            {
                float target = Mathf.Abs(distance) > .001f ? Mathf.Clamp(Mathf.Atan(wheelbase * yaw * Mathf.Deg2Rad / distance) * Mathf.Rad2Deg, -35, 35) : 0;
                steering = Mathf.MoveTowards(steering, target, delta * 160);
                // Each authored wheel retains its own radius; no fixed-rate idle wheel animation.
                foreach (var wheel in wheels)
                {
                    if (wheel.steer) wheel.steer.localRotation = wheel.steerRest * Quaternion.AngleAxis(steering, wheel.steerAxis);
                    wheel.transform.localRotation *= Quaternion.AngleAxis(distance / wheel.radius * Mathf.Rad2Deg, wheel.axis);
                }
            }
            previous = transform.position; previousRotation = transform.rotation;
            RefreshBeams();
        }

        internal void SetTime(RegionTimeOfDay time, int? mask = null)
        {
            lit = time is RegionTimeOfDay.Evening or RegionTimeOfDay.Night;
            foreach (var renderer in surfaces)
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(Emission, lit ? Color.white * (time == RegionTimeOfDay.Night ? 2.2f : 1.2f) : Color.black);
                renderer.SetPropertyBlock(block);
            }
            if (mask.HasValue) foreach (var lamp in headlights) lamp.cullingMask = mask.Value;
            RefreshBeams();
        }

        internal void SetCamera(Camera camera) { view = camera; RefreshBeams(); }

        void RefreshBeams()
        {
            // Lens emission survives at distance; unshadowed road illumination is close-view only.
            bool near = lit && view && (view.transform.position - transform.position).sqrMagnitude < 35f * 35f;
            foreach (var lamp in headlights) lamp.enabled = near;
        }
        internal static void ApplyTime(Transform root, RegionTimeOfDay time)
        {
            if (root) foreach (var car in root.GetComponentsInChildren<RigidVehiclePresentation>(true)) car.SetTime(time);
        }
        void LateUpdate()
        {
            if (PrototypeRegionView.ZoningSimulationPaused) { ResetTracking(); RefreshBeams(); return; }
            UpdatePose(Time.deltaTime);
        }
        void OnEnable() { tracked = false; }
    }
}
