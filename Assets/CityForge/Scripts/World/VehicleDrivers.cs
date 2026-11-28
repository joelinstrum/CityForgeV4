using System;
using System.Collections.Generic;
using CityForge.Lots;
using UnityEngine;

namespace CityForge.World
{
    // Seated poses are fitted and baked offline. Traffic pays for one static occupant,
    // with no character Animator, per-frame IK, or scene discovery.
    internal static class VehicleDrivers
    {
        [Serializable] internal sealed class Character { public string id, label, folder; }
        [Serializable] private sealed class Pack { public Character[] characters; }
        private static Character[] characters;
        private static readonly Dictionary<string, GameObject> prefabs = new(StringComparer.Ordinal);
        internal static Character[] Characters
        {
            get
            {
                if (characters != null) return characters;
                var file = Resources.Load<TextAsset>("Config/ArtDecoCharacters");
                return characters = file ? JsonUtility.FromJson<Pack>(file.text)?.characters ?? Array.Empty<Character>() : Array.Empty<Character>();
            }
        }

        internal static int VariantIndex(string objectId, string assetId)
        {
            uint hash = 2166136261;
            foreach (char c in (objectId ?? "") + "|" + assetId) hash = unchecked((hash ^ c) * 16777619);
            return Characters.Length == 0 ? -1 : (int)(hash % (uint)Characters.Length);
        }

        internal static void Attach(GameObject vehicle, LotObjectDefinition item, LotAssetCatalogEntry asset)
        {
            string folder = VehicleProfile.Find(asset.id)?.driverPoseFolder;
            if (string.IsNullOrEmpty(folder)) return;
            int index = VariantIndex(item.id, asset.id);
            if (index < 0) return;
            var character = Characters[index];
            string path = "Lots/ArtDecoDrivers/Poses/" + folder + "/" + character.folder + "/Driver";
            if (!prefabs.TryGetValue(path, out var prefab))
            {
                prefab = Resources.Load<GameObject>(path);
                prefabs[path] = prefab;
                if (!prefab) Debug.LogWarning("Missing fitted vehicle driver: " + path + ". Install the private vehicle/driver pack.");
            }
            if (!prefab) return;
            var driver = UnityEngine.Object.Instantiate(prefab, vehicle.transform, false);
            driver.name = "Driver · " + character.id;
        }
    }
}
