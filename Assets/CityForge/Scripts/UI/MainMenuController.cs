using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CityForge.UI
{
    public enum MenuAction
    {
        OpenRegion,
        CreateRegion,
        LotEditor,
        WaterSystems,
        Mods,
        Settings,
        Exit,
        CloseDialog,
        ToggleFullscreen,
        CycleVolume,
        Experimental
    }

    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject informationPanel;
        [SerializeField] private Text informationTitle;
        [SerializeField] private Text informationBody;
        [SerializeField] private Text fullscreenLabel;
        [SerializeField] private Text volumeLabel;
        [SerializeField] private CityForgeModal largeModal;
        [SerializeField] private Texture2D menuIconSheet;

        private GameObject lotWorkspace;
        private Experimental.ExperimentalForest experimentalForest;
        private GameObject lotMenuSelection;

        private const string VolumeKey = "CityForge.MasterVolume";
        private const string FullscreenKey = "CityForge.Fullscreen";

        public void Configure(GameObject settings, GameObject information, Text title, Text body,
            Text fullscreen, Text volume)
        {
            settingsPanel = settings;
            informationPanel = information;
            informationTitle = title;
            informationBody = body;
            fullscreenLabel = fullscreen;
            volumeLabel = volume;
        }

        public void ConfigureLargeModal(CityForgeModal modal, Texture2D icons)
        {
            largeModal = modal;
            menuIconSheet = icons;
        }

        private void Awake()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (informationPanel != null) informationPanel.SetActive(false);
            if (largeModal != null) largeModal.Close();
#if !UNITY_EDITOR
            var experimentalButton = settingsPanel ? settingsPanel.transform.parent.Find("ExperimentalButton") : null;
            if (experimentalButton) experimentalButton.gameObject.SetActive(false);
#endif
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            if (PlayerPrefs.HasKey(FullscreenKey))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
            RefreshSettingsLabels();
        }

        private void Start() => StartupLoadingScreen.NotifyMenuReady();

        public bool IsOpeningRegion {get;private set;}
        private void Update()
        {
            if (IsOpeningRegion || experimentalForest || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (lotWorkspace) lotWorkspace.GetComponent<LotEditorPanel>().CancelInteraction();
            else CloseDialog();
        }

        public void Handle(MenuAction action)
        {
            if (StartupLoadingScreen.IsLoading || IsOpeningRegion || lotWorkspace || experimentalForest) return;
            switch (action)
            {
                case MenuAction.OpenRegion:
                    ShowRegionModal("OPEN REGION",string.Empty,new Rect(10f,105f,405f,395f));
                    if(largeModal)largeModal.ShowSavedRegions(World.SavedRegionStore.ListRegions(),OpenSavedRegion);
                    break;
                case MenuAction.CreateRegion:
                    ShowRegionModal("CREATE REGION", string.Empty,
                        new Rect(390f, 130f, 465f, 365f), true);
                    break;
                case MenuAction.LotEditor:
                    OpenLotEditor();
                    break;
                case MenuAction.WaterSystems:
                    ShowInformation("WATER SYSTEMS", "Water is a separate V4 rendering and design milestone.");
                    break;
                case MenuAction.Mods:
                    ShowInformation("MODS", "Mod support will be added as V4 content systems take shape.");
                    break;
                case MenuAction.Experimental:
#if UNITY_EDITOR
                    CloseDialog();
                    experimentalForest = Experimental.ExperimentalForest.Open(
                        settingsPanel.GetComponentInParent<Canvas>().gameObject, () => experimentalForest = null);
#endif
                    break;
                case MenuAction.Settings:
                    if (informationPanel != null) informationPanel.SetActive(false);
                    if (largeModal != null) largeModal.Close();
                    if (settingsPanel != null) settingsPanel.SetActive(true);
                    RefreshSettingsLabels();
                    break;
                case MenuAction.Exit:
                    Exit();
                    break;
                case MenuAction.CloseDialog:
                    CloseDialog();
                    break;
                case MenuAction.ToggleFullscreen:
                    Screen.fullScreen = !Screen.fullScreen;
                    PlayerPrefs.SetInt(FullscreenKey, Screen.fullScreen ? 1 : 0);
                    PlayerPrefs.Save();
                    RefreshSettingsLabels();
                    break;
                case MenuAction.CycleVolume:
                    var next = AudioListener.volume >= 0.99f ? 0f : Mathf.Min(1f, AudioListener.volume + 0.25f);
                    AudioListener.volume = next;
                    PlayerPrefs.SetFloat(VolumeKey, next);
                    PlayerPrefs.Save();
                    RefreshSettingsLabels();
                    break;
            }
        }

        private void OpenLotEditor()
        {
            CloseDialog();
            var events = EventSystem.current;
            lotMenuSelection = events ? events.currentSelectedGameObject : null;
            var back = LotEditorWorkspace.Create(informationTitle ? informationTitle.font : null,
                CloseLotEditor);
            lotWorkspace = back.GetComponentInParent<Canvas>().gameObject;
            if (events) events.SetSelectedGameObject(back.gameObject);
        }

        private void OnDisable()
        {
            if (lotWorkspace) CloseLotEditor();
        }

        private void CloseLotEditor()
        {
            lotWorkspace.SetActive(false);
            Destroy(lotWorkspace);
            lotWorkspace = null;
            var events = EventSystem.current;
            if (events) events.SetSelectedGameObject(lotMenuSelection);
            lotMenuSelection = null;
        }

        private void ShowInformation(string title, string body)
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (largeModal != null) largeModal.Close();
            if (informationTitle != null) informationTitle.text = title;
            if (informationBody != null) informationBody.text = body;
            if (informationPanel != null) informationPanel.SetActive(true);
        }

        private void ShowRegionModal(string title, string body, Rect iconCrop,
            bool showCreateNavigation = false)
        {
            if (largeModal == null || menuIconSheet == null)
            {
                ShowInformation(title, body);
                return;
            }

            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (informationPanel != null) informationPanel.SetActive(false);
            var uv = new Rect(iconCrop.x / menuIconSheet.width,
                1f - (iconCrop.y + iconCrop.height) / menuIconSheet.height,
                iconCrop.width / menuIconSheet.width, iconCrop.height / menuIconSheet.height);
            if (showCreateNavigation)
                largeModal.ShowCreateRegion(title, menuIconSheet, uv, "CITYFORGE  /  REGIONS");
            else
                largeModal.Show(title, body, menuIconSheet, uv, "CITYFORGE  /  REGIONS");
        }

        private void CloseDialog()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (informationPanel != null) informationPanel.SetActive(false);
            if (largeModal != null) largeModal.Close();
        }

        private void RefreshSettingsLabels()
        {
            if (fullscreenLabel != null)
                fullscreenLabel.text = Screen.fullScreen ? "DISPLAY  FULL SCREEN" : "DISPLAY  WINDOWED";
            if (volumeLabel != null)
                volumeLabel.text = "AUDIO  " + Mathf.RoundToInt(AudioListener.volume * 100f) + "%";
        }

        public void OpenSavedRegion(World.SavedRegionInfo info)
        {
            if(!Application.isPlaying||IsOpeningRegion)return;
            var canvas=largeModal.GetComponentInParent<Canvas>();
            var label=largeModal.GetComponentInChildren<Text>(true);
            CloseDialog();IsOpeningRegion=true;
            var loading=RegionLoadingOverlay.Show(info.name,label?label.font:null);
            loading.Begin(info,canvas,()=>{IsOpeningRegion=false;if(World.PanningTestDistricts.TryGetPercent(info.id,out _)){var view=FindFirstObjectByType<World.PrototypeRegionView>();if(view)view.RequestDistrict(3);}},error=>{
                Debug.LogException(error);
                ShowRegionModal("OPEN REGION","This saved region could not be opened. Your save file has been kept.",new Rect(10f,105f,405f,395f));
            });
        }

#if UNITY_EDITOR
        // Historical asset-study tools deliberately inspect the result in the same call.
        public void OpenSavedRegionImmediatelyForTools(World.SavedRegionInfo info)
        {
            if(IsOpeningRegion)throw new System.InvalidOperationException("A region is loading.");
            var saved=World.SavedRegionStore.Load(info.path);
            World.PrototypeRegionView.Open(saved.info.name,largeModal.GetComponentInParent<Canvas>(),snapshot:saved);
            CloseDialog();
        }
#endif

        public void CreatePrototypeRegion(string regionName, CityForge.World.RegionSize size = CityForge.World.RegionSize.Medium, World.RegionCreationSettings settings = null)
        {
            if (!Application.isPlaying) return;
            if(IsOpeningRegion)return;
            var menu=largeModal.GetComponentInParent<Canvas>();
            var overlay=RegionLoadingOverlay.Show(regionName,null);IsOpeningRegion=true;
            var importCancellation=settings?.terrainImport?.Active==true?new System.Threading.CancellationTokenSource():null;
            if(importCancellation!=null)overlay.EnableCancellation(importCancellation.Cancel);
            overlay.BeginDistrict(CreateRegionStages(regionName,size,settings??new World.RegionCreationSettings{forestAppearanceVersion=1,treeCoverageVersion=1,treeCoveragePercent=50},menu,overlay.Report,importCancellation?.Token??default),()=>{importCancellation?.Dispose();if(this)IsOpeningRegion=false;},error=>{Debug.LogException(error);ShowRegionModal("CREATE REGION","The region could not be generated. Please try again.",new Rect(10f,105f,405f,395f));},"Preparing new region");
            CloseDialog();
        }
        private System.Collections.IEnumerator CreateRegionStages(string name,World.RegionSize size,World.RegionCreationSettings settings,Canvas menu,System.Action<string,float> progress,System.Threading.CancellationToken cancellation=default)
        {
            if(settings.forestAppearanceVersion==1&&settings.climate==World.RegionClimate.Temperate)World.MixedForestLibrary.Load();
            World.SavedRegionSnapshot snapshot=null;
            yield return World.RegionMapGenerator.GenerateStages(name,size,settings,value=>snapshot=value,progress,cancellation);
            yield return World.PrototypeRegionView.OpenStages(name,menu,snapshot:snapshot,progress:progress);
            FindFirstObjectByType<World.PrototypeRegionView>()?.ShowNewRegionWelcome();
        }

        private static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

}
