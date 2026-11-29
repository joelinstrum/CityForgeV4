using System;
using UnityEngine;
namespace CityForge.World
{
    [CreateAssetMenu(menuName="CityForge/Interiors/Actor library")]
    public sealed class InteriorActorLibrary : ScriptableObject
    {
        public GameObject actorPrefab;
        // Seated idle, stand up, walking, standing idle, in-place turn, sitting down.
        public AnimationClip[] clips = new AnimationClip[6];
        // Optional shared atlases can vary clothing, hair and skin without per-person materials.
        public Texture2D[] appearanceMaps;
        public InteriorRoomActivityPreset[] rooms;
        [Range(0,1)] public float occupancyProbability = .65f;
        [Min(0)] public int maximumActiveActors = 24;
        public float maximumDistance = 65, minimumWindowPixels = 22;
        public Color nightTint = new Color(1,.65f,.30f), dayTint = Color.white;
        public float nightEmission = .32f;
    }
    [Serializable] public struct InteriorActivityAnchor
    {
        public Vector3 position;
        public float heading;
        public InteriorActivityAnchor(Vector3 p,float yaw){position=p;heading=yaw;}
    }
    [Serializable] public sealed class InteriorRoomActivityPreset
    {
        public string buildingAssetId, roomId;
        public bool curtainsConcealActor;
        public float selectionWeight = 1;
        public Bounds roomBounds;
        public InteriorActivityAnchor couchSeat, couchApproach, standing, windowObservation;
        public InteriorActivityAnchor[] walkingWaypoints;
        public Vector3 windowCenter, windowOutward = Vector3.forward;
        public Vector2 windowSize = new Vector2(1.8f,1.8f);
        public string roomRendererName;
        public float seatedSeconds=40, outwardSeconds=8, standingSeconds=10, returnSeconds=8;
        public bool Compatible => !curtainsConcealActor && walkingWaypoints != null && walkingWaypoints.Length > 1;
    }
}
