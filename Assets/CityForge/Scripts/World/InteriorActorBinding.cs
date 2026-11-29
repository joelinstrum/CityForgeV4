using UnityEngine;
namespace CityForge.World
{
    // Optional per-building activity/outfit selection; scheduling stays on the shared camera manager.
    public sealed class InteriorActorBinding : MonoBehaviour
    {
        public InteriorActorLibrary library;
    }
}
