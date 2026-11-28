using UnityEngine;
using UnityEngine.EventSystems;

namespace CityForge.World
{
    // A local, optional entrance interaction; it does not change lot selection or placement.
    public sealed class AuthoredBuildingDoor : MonoBehaviour
    {
        public float openAngle = 82f;
        public float degreesPerSecond = 140f;
        public bool IsOpen { get; private set; }
        Quaternion closedRotation;
        bool initialized;

        void Awake() => Initialize();
        void Initialize()
        {
            if (initialized) return;
            closedRotation = transform.localRotation;
            initialized = true;
        }
        public void SetOpen(bool open, bool immediate = false)
        {
            Initialize();
            IsOpen = open;
            if (immediate) transform.localRotation = TargetRotation;
        }
        Quaternion TargetRotation => closedRotation * Quaternion.Euler(0, IsOpen ? openAngle : 0, 0);
        public void Toggle()
        {
            bool next = !IsOpen;
            var building = GetComponentInParent<DistrictBuildingDetail>();
            if (building)
                foreach (var door in building.GetComponentsInChildren<AuthoredBuildingDoor>(true)) door.SetOpen(next);
            else SetOpen(next);
        }
        void OnMouseUpAsButton()
        {
            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return;
            Toggle();
        }
        void Update()
        {
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, TargetRotation,
                degreesPerSecond * Time.unscaledDeltaTime);
        }
    }
}
