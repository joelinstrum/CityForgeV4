#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using CityForge.Lots;
using Object = UnityEngine.Object;

namespace CityForge.EditorTools
{
    // Publishes private, pre-fitted seated meshes using the original character materials.
    // Walking character prefabs/controllers and pedestrian behavior are never rewritten.
    internal static class ArtDecoDriverPreparation
    {
        const string Root = "Assets/CityForge/Resources/Lots/ArtDecoDrivers/";
        const string CharactersRoot = "Assets/CityForge/Resources/Lots/ArtDecoCharacters/";
        [Serializable] sealed class Character { public string id, label, folder; }
        [Serializable] sealed class Pack { public Character[] characters; }

        [MenuItem("CityForge/Import/Prepare Art Deco Vehicle Drivers")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode before preparing drivers.");
            var file = Resources.Load<TextAsset>("Config/ArtDecoCharacters");
            if (!file) throw new InvalidOperationException("Install the Art Deco character metadata and private driver assets.");
            var characters = JsonUtility.FromJson<Pack>(file.text).characters;
            foreach (var c in characters)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(CharactersRoot + c.folder + "/Character.mat");
                if (!material) throw new InvalidOperationException("Missing original character material: " + c.id);
                string rigPath = Root + "Rigs/" + c.folder + "/DriverRig.fbx";
                if (AssetImporter.GetAtPath(rigPath) is ModelImporter rigImporter)
                {
                    rigImporter.importCameras = false; rigImporter.importLights = false;
                    rigImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                    rigImporter.animationType = ModelImporterAnimationType.Generic;
                    rigImporter.importAnimation = true; rigImporter.SaveAndReimport();
                    var clips = rigImporter.defaultClipAnimations;
                    foreach (var clip in clips) { clip.loopTime = true; clip.loopPose = true; }
                    if (clips.Length > 0) { rigImporter.clipAnimations = clips; rigImporter.SaveAndReimport(); }
                    PublishRig(c, material, rigPath);
                }
                foreach (var profile in VehicleProfile.All.Where(p => !string.IsNullOrEmpty(p.driverPoseFolder)))
                {
                    string folder = Root + "Poses/" + profile.driverPoseFolder + "/" + c.folder + "/";
                    string path = folder + "Driver.fbx";
                    if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                        throw new InvalidOperationException("Missing fitted driver mesh: " + path);
                    importer.importCameras = false; importer.importLights = false;
                    importer.importAnimation = false; importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.SaveAndReimport();
                    var root = new GameObject(c.label + " · seated driver");
                    try
                    {
                        var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform, false);
                        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                        PrefabUtility.SaveAsPrefabAsset(root, folder + "Driver.prefab");
                    }
                    finally { Object.DestroyImmediate(root); }
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("ART DECO DRIVERS PREPARED: rigged seated authoring variants and static fitted vehicle occupants.");
        }

        static void PublishRig(Character c, Material material, string rigPath)
        {
            string folder = Path.GetDirectoryName(rigPath).Replace('\\', '/') + "/";
            var clip = AssetDatabase.LoadAllAssetsAtPath(rigPath).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__"));
            if (!clip) throw new InvalidOperationException("Missing baked seated pose: " + c.id);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "Driver.controller");
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "Driver.controller");
            if (controller.layers.Length == 0) controller.AddLayer("Base Layer");
            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states) machine.RemoveState(state.state);
            var driving = machine.AddState("Driving"); driving.motion = clip; machine.defaultState = driving;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            var root = new GameObject(c.label + " · rigged seated authoring");
            try
            {
                var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(rigPath), root.transform, false);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                var animator = model.GetComponent<Animator>();
                if (!animator) animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                clip.SampleAnimation(model, 0);
                PrefabUtility.SaveAsPrefabAsset(root, folder + "DriverRig.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
#endif
