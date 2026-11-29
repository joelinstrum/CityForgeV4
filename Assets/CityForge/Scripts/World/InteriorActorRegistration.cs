using UnityEngine;
namespace CityForge.World
{
    // Lifetime only; deliberately no Update, animation or citizen simulation.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class InteriorActorRegistration : MonoBehaviour
    {
        internal InteriorActorManager manager;
        internal string buildingKey;
        void OnDisable(){if(manager)manager.HideBuilding(buildingKey);}
        void OnDestroy(){if(manager)manager.Unregister(buildingKey);}
    }
}
