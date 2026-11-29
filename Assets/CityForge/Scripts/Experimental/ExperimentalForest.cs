using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CityForge.Experimental
{
    // Deliberately isolated from region generation, saves and district gameplay.
    public sealed class ExperimentalForest : MonoBehaviour
    {
        public Material sky;
        public Light sunlight;
        private Scene previousScene;
        private GameObject menu;
        private Camera menuCamera;
        private Action onClose;
        private bool closing;
        private SphericalHarmonicsL2 previousAmbient;

        public static ExperimentalForest Open(GameObject menu, Action onClose)
        {
#if UNITY_EDITOR
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/CityForge/Art/Experimental/ForestRiver/ForestRiver.prefab");
#else
            GameObject source = null;
#endif
            if (!source) throw new InvalidOperationException("Experimental forest has not been prepared.");
            var previous = SceneManager.GetActiveScene();
            var previousAmbient = RenderSettings.ambientProbe;
            var scene = SceneManager.CreateScene("Experimental — Forest River");
            var root = Instantiate(source);
            SceneManager.MoveGameObjectToScene(root, scene);
            SceneManager.SetActiveScene(scene);
            var forest = root.GetComponent<ExperimentalForest>();
            forest.previousScene = previous;
            forest.previousAmbient = previousAmbient;
            forest.menu = menu;
            forest.onClose = onClose;
            var canvas = menu.GetComponent<Canvas>();
            forest.menuCamera = canvas ? canvas.worldCamera : null;
            menu.SetActive(false);
            if (forest.menuCamera) forest.menuCamera.gameObject.SetActive(false);
            forest.ApplyEnvironment();
            return forest;
        }

        public void ApplyEnvironment()
        {
            RenderSettings.skybox = sky;
            RenderSettings.sun = sunlight;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.40f,.47f,.48f);
            RenderSettings.ambientEquatorColor = new Color(.24f,.29f,.25f);
            RenderSettings.ambientGroundColor = new Color(.13f,.115f,.09f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.43f,.49f,.45f);
            RenderSettings.fogDensity = .0125f;
            RenderSettings.reflectionIntensity = .65f;
            var ambient = new SphericalHarmonicsL2();
            ambient.AddAmbientLight(new Color(.29f,.34f,.28f));
            RenderSettings.ambientProbe = ambient;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Close()
        {
            if (closing) return;
            closing = true;
            var scene = gameObject.scene;
            if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
            RenderSettings.ambientProbe = previousAmbient;
            if (menuCamera) menuCamera.gameObject.SetActive(true);
            if (menu) menu.SetActive(true);
            onClose?.Invoke();
            SceneManager.UnloadSceneAsync(scene);
        }
    }
}
