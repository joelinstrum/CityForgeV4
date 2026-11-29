using System;
using System.Collections.Generic;
using CityForge.CameraSystem;
using CityForge.Lots;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CityForge.World;

namespace CityForge.UI
{
    internal sealed partial class LotEditorViewport : MonoBehaviour, IPointerClickHandler, IDragHandler,
        IPointerDownHandler, IScrollHandler, IBeginDragHandler, IEndDragHandler, IPointerMoveHandler, IPointerExitHandler, IPointerEnterHandler
    {
        private const int PreviewLayer = 31;
        private static readonly Vector3 Origin = new Vector3(0f, -4000f, 0f);
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Mesh> pathMeshes = new List<Mesh>();
        private readonly List<(LotPathDefinition path, Vector3[] vertices)> pathTargets =
            new List<(LotPathDefinition, Vector3[])>();
        private Transform stage, content;
        internal string PlacedLotId { get; set; }
        internal bool ShowResidentialGroundFootprint { get; set; }
        private Camera cameraView;
        private Light previewLight;
        private MeadowRuntimeBaseline previewBaseline;
        private Volume previewCalibration;
        private VolumeProfile previewProfile;
        private ColorAdjustments previewGrade;
        public RegionTimeOfDay PreviewTime { get; private set; }
        private PrototypeRegionView districtView;
        private float baselineSunIntensity;
        private SphericalHarmonicsL2 daylightProbe;
        private Material draftingMaterial;
        private Transform overlayPreview;
        private Material overlayPreviewMaterial;
        private bool night;
        private bool animationsPaused;
        private InteriorActorManager interiorActors;
        private readonly LotCharacterPreview characterPreview = new LotCharacterPreview();
        private string draggedObject, selectedObject;
        private bool movingSelection, characterFocus;
        private readonly Dictionary<Animator, float> pausedSpeeds = new Dictionary<Animator, float>();
        private RawImage image;
        private RenderTexture target;
        private Vector3 focus;
        private const float DefaultYaw = 315f;
        private float yaw = DefaultYaw, pitch = CityForgeCameraController.IsometricPitch, zoom = 1f, span;
        private Texture2D draftingTexture;
        private readonly Dictionary<string, Transform> instances = new Dictionary<string, Transform>();
        private readonly List<(string id, Renderer renderer)> pickTargets = new List<(string, Renderer)>();
        private readonly List<(string id, Renderer renderer)> treeCanopyTargets = new();
        private readonly List<(string id, Transform trunk)> treePickTargets = new();
        private readonly Dictionary<string, Transform> selectionFootprints = new();
        private Action<Vector2, string, LotPathDefinition> click;
        private Action<string, Vector2> beginMove;
        private Action<Vector2> updateMove;
        private Action endMove;
        private PointWirePath repeatPath;
        private PointWireGraphic repeatGuide;
        private Func<Vector2, Vector2> snapRepeatPoint;
        private PointWirePath fencePath;
        private PointWireGraphic fenceGuide;
        private PointWirePath groundPath;
        private PointWireGraphic groundGuide;
        private PointWireGraphic pathSelectionGuide;
        internal Action<int> CommitPathWidth;
        private int selectedPathWidth, draggedPathWidth;
        private bool draggingPathWidth;
        private Vector2 pathResizeCenter, pathResizeAxis;
        private Vector3[] selectedPathEdges;
        private bool selectedPathClosed;
        private MeshRenderer selectedPathRenderer;
        private int selectedPathOrder;
        private float groundPathWidth;
        private bool curveGroundPath;
        private readonly List<Vector2> roundedGuide = new List<Vector2>();
        private Func<Vector2, Vector2?> snapGroundPoint;
        private Vector2? guidePointer;
        private Camera guideEventCamera;
        private LotAssetCatalogEntry ghostAsset;
        private LotDefinition previewLot;
        private readonly HashSet<string> previewCharacters = new();
        private GameObject placementGhost, ghostFootprint;
        private Material ghostFootprintMaterial;
        private Func<Vector2,bool> ghostFits;
        private string hiddenItem;
        internal bool HandTool {get;set;}
        private bool panningHand;
        internal void ToggleHiddenItem(string selected)
        {
            if(hiddenItem!=null){hiddenItem=null;ApplyHiddenItem();return;}
            if(selected!=null&&instances.ContainsKey(selected)){hiddenItem=selected;ApplyHiddenItem();}
        }
        private void ApplyHiddenItem()
        {
            foreach(var pair in instances)if(pair.Value)pair.Value.gameObject.SetActive(pair.Key!=hiddenItem);
            foreach(var pair in selectionFootprints)if(pair.Value)pair.Value.gameObject.SetActive(pair.Key!=hiddenItem);
        }
        internal bool PanWithArrows()
        {
            float x=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
            float y=(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
            if(x==0&&y==0)return false;
            PanView(new Vector2(-x,-y)*Time.unscaledDeltaTime*200);return true;
        }
        private void PanView(Vector2 delta)
        {
            float step=2*cameraView.orthographicSize/Mathf.Max(1,target?target.height:Screen.height);
            focus-=(cameraView.transform.right*delta.x+cameraView.transform.up*delta.y)*step;ApplyPose();
        }
        private readonly Dictionary<Material, Material> ghostMaterials = new Dictionary<Material, Material>();
        private Func<Vector2, Vector2?> ghostPosition;
        private Vector2? ghostPointer;
        private Camera ghostEventCamera;

        public void Initialize(RawImage surface, Action<Vector2, string, LotPathDefinition> handleClick,
            Action<string, Vector2> beginDrag, Action<Vector2> drag, Action endDrag)
        {
            image = surface;
            surface.gameObject.AddComponent<RectMask2D>();
            pathSelectionGuide = CreateGuide("Selected path outline", new Color32(255, 179, 68, 255));
            groundGuide = CreateGuide("Ground path guide", new Color32(255, 179, 68, 255));
            repeatGuide = CreateGuide("Asset repeat guide", new Color32(199, 118, 255, 255));
            fenceGuide = CreateGuide("Fence path guide", new Color32(199, 118, 255, 255));
            click = handleClick;
            beginMove = beginDrag;
            updateMove = drag;
            endMove = endDrag;
            stage = new GameObject("Lot preview stage").transform;
            stage.position = Origin;
            cameraView = new GameObject("Lot preview camera").AddComponent<Camera>();
            cameraView.transform.SetParent(stage, false);
            cameraView.orthographic = true;
            cameraView.clearFlags = CameraClearFlags.SolidColor;
            cameraView.backgroundColor = new Color32(28, 37, 46, 255);
            cameraView.cullingMask = 1 << PreviewLayer;
            cameraView.allowHDR = true;
            if(Application.isPlaying){
                var actorLibrary=Resources.Load<InteriorActorLibrary>("Interiors/ActorMale001/Library");
                if(actorLibrary){interiorActors=cameraView.gameObject.AddComponent<InteriorActorManager>();interiorActors.library=actorLibrary;interiorActors.viewCamera=cameraView;interiorActors.previewMode=true;interiorActors.previewLighting=renderer=>ApplyPreviewProbe(renderer,daylightProbe);}
            }
            var cameraData = cameraView.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            cameraData.volumeLayerMask = 1 << PreviewLayer;
            districtView = GetComponentInParent<PrototypeRegionView>();
            if (!districtView) districtView = FindFirstObjectByType<PrototypeRegionView>();
            PreviewTime = districtView && districtView.SelectedDistrict >= 0
                ? districtView.TimeOfDay : RegionTimeOfDay.Afternoon;
            night = PreviewTime == RegionTimeOfDay.Night;
            previewBaseline = Resources.Load<MeadowRuntimeBaseline>("Region/MeadowRuntimeBaseline");
            var template = previewBaseline && previewBaseline.sunTemplate
                ? previewBaseline.sunTemplate.GetComponentInChildren<Light>() : null;
            baselineSunIntensity = (template ? template.intensity : 1.55f) * PrototypeRegionView.DistrictSunScale;
            // Inspect materials with the editor profile, independent of the landscape colour grade.
            previewProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            previewProfile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            previewGrade = previewProfile.Add<ColorAdjustments>(false);
            previewCalibration = CreatePreviewVolume("Lot daylight grade", previewProfile, 31f);
            previewLight = new GameObject("Lot preview light").AddComponent<Light>();
            previewLight.transform.SetParent(stage, false);
            previewLight.type = LightType.Directional;
            previewLight.cullingMask = 1 << PreviewLayer;
            previewLight.shadows = LightShadows.Hard;
            previewLight.shadowBias = .015f;
            previewLight.shadowNormalBias = .035f;
            ApplyLighting();
            draftingTexture = DraftingTexture();
        }

        private Volume CreatePreviewVolume(string label, VolumeProfile profile, float priority)
        {
            var volume = new GameObject(label).AddComponent<Volume>();
            volume.gameObject.layer = PreviewLayer;
            volume.transform.SetParent(stage, false);
            volume.isGlobal = true;
            volume.priority = priority;
            volume.sharedProfile = profile;
            return volume;
        }

        public void CyclePreviewTime()
        {
            var times = PrototypeRegionView.DaylightChoices;
            PreviewTime = times[(Array.IndexOf(times, PreviewTime) + 1) % times.Length];
            night = PreviewTime == RegionTimeOfDay.Night;
            ApplyLighting();
        }

        public bool ToggleAnimations()
        {
            animationsPaused = !animationsPaused;
            if(interiorActors)interiorActors.previewPaused=animationsPaused;
            if (animationsPaused)
            {
                characterPreview.ShowShopkeepersForEditing();
                PauseAnimations(content);
                if (placementGhost) PauseAnimations(placementGhost.transform);
            }
            else
            {
                foreach (var pair in pausedSpeeds)
                    if (pair.Key) pair.Key.speed = pair.Value;
                pausedSpeeds.Clear();
            }
            return animationsPaused;
        }

        private void PauseAnimations(Transform root)
        {
            if (!animationsPaused || !root) return;
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (pausedSpeeds.ContainsKey(animator)) continue;
                pausedSpeeds.Add(animator, animator.speed);
                animator.speed = 0;
            }
        }

        private void ForgetAnimations(Transform root)
        {
            if (!animationsPaused) return;
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                pausedSpeeds.Remove(animator);
        }

        private Dictionary<string, (float speed, AnimatorStateInfo[] states)[]> CapturePausedPoses()
        {
            if (!animationsPaused) return null;
            var poses = new Dictionary<string, (float, AnimatorStateInfo[])[]>();
            foreach (var pair in instances)
            {
                var animators = pair.Value.GetComponentsInChildren<Animator>(true);
                if (animators.Length == 0) continue;
                var modelPoses = new (float, AnimatorStateInfo[])[animators.Length];
                for (int i = 0; i < animators.Length; i++)
                {
                    var animator = animators[i];
                    var states = new AnimatorStateInfo[animator.layerCount];
                    for (int layer = 0; layer < states.Length; layer++)
                        states[layer] = animator.GetCurrentAnimatorStateInfo(layer);
                    modelPoses[i] = (pausedSpeeds.TryGetValue(animator, out float speed) ? speed : animator.speed, states);
                }
                poses.Add(pair.Key, modelPoses);
            }
            return poses;
        }

        private static void RestorePausedPose(Transform model, (float speed, AnimatorStateInfo[] states)[] poses)
        {
            var animators = model.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < Mathf.Min(animators.Length, poses.Length); i++)
            {
                var animator = animators[i];
                var (speed, states) = poses[i];
                animator.speed = speed;
                if (!animator.isActiveAndEnabled || !animator.runtimeAnimatorController) continue;
                for (int layer = 0; layer < Mathf.Min(animator.layerCount, states.Length); layer++)
                {
                    var state = states[layer];
                    if (state.fullPathHash != 0 && animator.HasState(layer, state.fullPathHash))
                        animator.Play(state.fullPathHash, layer, state.normalizedTime);
                }
                animator.Update(0);
            }
        }

        private readonly List<Renderer> previewLitSurfaces = new();
        private MaterialPropertyBlock previewLighting;
        private readonly UnityEngine.Rendering.SphericalHarmonicsL2[] previewProbe = new UnityEngine.Rendering.SphericalHarmonicsL2[1];

        private void RegisterLitSurface(Renderer renderer)
        {
            previewLitSurfaces.Add(renderer);
            ApplyPreviewProbe(renderer, daylightProbe);
        }

        private void ApplyPreviewProbe(Renderer renderer, UnityEngine.Rendering.SphericalHarmonicsL2 probe)
        {
            previewProbe[0] = probe;
            previewLighting ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(previewLighting);
            previewLighting.CopySHCoefficientArraysFrom(previewProbe);
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.CustomProvided;
            renderer.SetPropertyBlock(previewLighting);

            // Window emission uses material-slot overrides, which take precedence over the renderer block.
            if (renderer.HasPropertyBlock())
                for (int slot = 0; slot < renderer.sharedMaterials.Length; slot++)
                {
                    renderer.GetPropertyBlock(previewLighting, slot);
                    if (previewLighting.isEmpty) continue;
                    previewLighting.CopySHCoefficientArraysFrom(previewProbe);
                    renderer.SetPropertyBlock(previewLighting, slot);
                }
        }

        private void ApplyLighting()
        {
            var time = PreviewTime;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            bool calibrated = time == RegionTimeOfDay.Noon || time == RegionTimeOfDay.Afternoon;
            var defaults = linear ? PrototypeRegionView.LinearAfternoonDefaults : PrototypeRegionView.AfternoonDefaults;
            float elevation = districtView ? districtView.AfternoonElevation : defaults[0];
            float sunlight = districtView ? districtView.AfternoonSunlight : defaults[1];
            float ambient = districtView ? districtView.AfternoonAmbient : defaults[2];
            PrototypeRegionView.ApplySun(previewLight, time, Quaternion.Euler(36f, 65f, 0f),
                baselineSunIntensity, new Color(1f, .98f, .93f));
            if (calibrated)
                PrototypeRegionView.ApplyCalibratedSun(previewLight, time, baselineSunIntensity, elevation, sunlight, linear);
            previewLight.shadows = calibrated ? LightShadows.Soft : LightShadows.Hard;
            previewLight.shadowStrength = calibrated && districtView ? districtView.AfternoonShadowStrength : defaults[3];
            var lightData = previewLight.GetUniversalAdditionalLightData();
            lightData.usePipelineSettings = false;
            lightData.softShadowQuality = SoftShadowQuality.High;
            previewCalibration.enabled = true;
            ConfigureSignGlow();
            float exposure = districtView ? districtView.AfternoonExposure : defaults[4];
            PrototypeRegionView.ApplyCalibratedGrade(previewGrade, time, exposure, linear);
            previewGrade.colorFilter.Override(Color.white);
            previewGrade.postExposure.Override(calibrated ? 0f : .25f);

            var probe = PrototypeRegionView.LotDaylightProbe();
            if (previewBaseline && previewBaseline.ambientSH?.Length == 27)
                for (int channel = 0; channel < 3; channel++)
                for (int coefficient = 0; coefficient < 9; coefficient++)
                    probe[channel, coefficient] = previewBaseline.ambientSH[channel * 9 + coefficient] *
                        (channel == 2 ? 1.28f : 1.20f);
            var tint = calibrated ? PrototypeRegionView.CalibratedAmbientTint(time) : Color.white;
            daylightProbe = PrototypeRegionView.TintDistrictProbe(probe, time, calibrated ? ambient : 1f, tint) * .90f;
            if (calibrated && linear)
                daylightProbe.AddDirectionalLight(MeadowDistrictLandscape.AfternoonSkyDirection,
                    new Color(.80f, .89f, 1f), .49f * ambient / 1.096f);
            if (calibrated)
            {
                previewLight.intensity = (linear ? 1.3f : 1.0f) *
                    (time == RegionTimeOfDay.Noon ? PrototypeRegionView.NoonSunScale : 1f);
                previewLight.color = new Color(1f, .975f, .94f);
                previewLight.transform.rotation = Quaternion.Euler(40f, yaw - 25f, 0);
                previewLight.shadowStrength = .8f;
                daylightProbe = new SphericalHarmonicsL2();
                daylightProbe.AddAmbientLight(new Color(.16f, .18f, .21f));
                daylightProbe.AddDirectionalLight(Vector3.up, new Color(.8f, .87f, 1f), .12f);
                if (time == RegionTimeOfDay.Noon)
                    daylightProbe *= PrototypeRegionView.NoonAmbientFillScale;
                previewGrade.postExposure.Override(-.25f);
                previewGrade.contrast.Override(4f);
                previewGrade.saturation.Override(0f);
            }
            if(interiorActors)interiorActors.previewTime=time;
            cameraView.backgroundColor = night ? new Color32(10, 16, 27, 255) : new Color32(28, 37, 46, 255);
            UpdateDraftingLighting();
            foreach (var renderer in previewLitSurfaces)
                if (renderer) ApplyPreviewProbe(renderer, daylightProbe);
            LamppostLight.ApplyTime(content, time);
            if (content)
                foreach (var windows in content.GetComponentsInChildren<ResidentialWindowLights>())
                    windows.SetTime(time);
            if (content)
                foreach (var authored in content.GetComponentsInChildren<AuthoredBuildingLighting>())
                    authored.SetPreviewTime(time, 1 << PreviewLayer);
        }

        private void ConfigureSignGlow()
        {
            // The sign's authored HDR emission needs the same glow used in its approved preview.
            // Keep other lot previews and the district/world lighting profile unchanged.
            bool hasSign = content && content.GetComponentInChildren<AuthoredSignLighting>(true);
            if (hasSign && !previewProfile.TryGet<Bloom>(out _))
            {
                var glow = previewProfile.Add<Bloom>();
                glow.threshold.Override(1f); glow.intensity.Override(.12f);
                glow.scatter.Override(.45f); glow.highQualityFiltering.Override(true);
            }
            if (previewProfile.TryGet<Bloom>(out var signGlow)) signGlow.active = hasSign;
        }

        private void UpdateDraftingLighting()
        {
            if (!draftingMaterial) return;
            bool grid = draftingMaterial.GetTexture("_BaseMap") == draftingTexture;
            var color = grid ? Color.white : (Color)new Color32(33, 40, 47, 255);
            if (night) color *= new Color(.30f, .37f, .52f, 1f);
            draftingMaterial.SetColor("_BaseColor", color);
        }

        private string previewAppearanceEra;
        public void Refresh(LotDefinition lot, LotAssetCatalog catalog, string selected, HashSet<string> selectedGroup,
            LotPathDefinition selectedPath, bool grid, Rect? selectedTile, LotObjectDefinition growablePreview, LotObjectDefinition[] rowPreview = null, string appearanceEra = null)
        {
            previewAppearanceEra = appearanceEra ?? ResidentialGround.LotEra(lot);
            selectedObject = selected;
            if(hiddenItem!=null&&!lot.objects.Exists(o=>o.id==hiddenItem))hiddenItem=null;
            footprintRoot = null;
            footprintPreviews.Clear();
            previewLot = lot;
            previewCharacters.Clear();
            characterPreview.BeginRefresh(lot, catalog, growablePreview);
            var pausedPoses = CapturePausedPoses();
            if(interiorActors)interiorActors.ClearBuildings();
            ClearOverlayPreview();
            if (content)
            {
                ForgetAnimations(content);
                content.gameObject.SetActive(false);
                DestroyPreviewObject(content.gameObject);
            }
            foreach (var material in materials) DestroyPreviewObject(material);
            materials.Clear();
            foreach (var mesh in pathMeshes) DestroyPreviewObject(mesh);
            pathMeshes.Clear();
            pathTargets.Clear();
            selectedPathEdges = null;
            selectedPathRenderer = null;
            pathSelectionGuide.gameObject.SetActive(false);
            instances.Clear();
            pickTargets.Clear();
            treePickTargets.Clear();
            treeCanopyTargets.Clear();
            previewLitSurfaces.Clear();
            selectionFootprints.Clear();
            entryMarker = null;
            draggingEntryMarker = false;

            content = new GameObject("Lot preview contents").transform;
            content.SetParent(stage, false);
            content.localPosition=Vector3.up*lot.elevation;
            content.gameObject.layer = PreviewLayer;
            var size = lot.Size;
            var ground = LotGroundTexture.Find(false, lot.baseTexture) ?? LotGroundTexture.Base[0];
            var groundTexture = ground.Texture;
            var groundSize = lot.SizeForRotation(lot.baseTextureRotation);
            var groundMaterial = Material(groundTexture ? Color.white : ground.Fallback, groundTexture,
                LotGroundTexture.Repeat(groundSize, lot.baseTextureSpan));
            var surroundings = Material(new Color32(108, 108, 108, 255));
            draftingMaterial = grid
                ? Material(Color.white, draftingTexture, Vector2.one * 96f, true)
                : Material(new Color32(33, 40, 47, 255), unlit: true);
            UpdateDraftingLighting();
            var border = Material(new Color32(234, 215, 154, 255), unlit: true);
            Box("Drafting surface", new Vector3(0, -.92f, 0), new Vector3(768, .1f, 768), draftingMaterial);
            var surround = Box("Gray surroundings", new Vector3(0, -.38f, 0),
                new Vector3(size.x + 8, .35f, size.y + 8), surroundings);
            var groundBox = Box("Ground", new Vector3(0, -.2f, 0),
                new Vector3(groundSize.x, .4f, groundSize.y), groundMaterial);
            groundBox.transform.localRotation = Quaternion.Euler(0, lot.baseTextureRotation * 90f, 0);
            RegisterLitSurface(surround.GetComponent<Renderer>());
            RegisterLitSurface(groundBox.GetComponent<Renderer>());
            if (lot.IsWaterfront)
            {
                var water = lot.WaterfrontBounds;
                Box("Waterfront rows", new Vector3(water.center.x, .009f, water.center.y),
                    new Vector3(water.width, .01f, water.height), Material(new Color32(54, 112, 150, 255), unlit: true));
            }
            var residentialGround = content.gameObject.AddComponent<ResidentialGroundBatches>();
            residentialGround.Add(lot, PlacedLotId ?? lot.id, ResidentialGround.LotEra(lot), content,
                _ => content.position.y, ShowResidentialGroundFootprint, lift: .008f);
            residentialGround.Build();
            var wholeLot = new Rect(-size * .5f, size);
            DrawGroundOverlay(lot.overlayTexture, lot.overlayTextureSpan, wholeLot, 0, rotation: lot.overlayTextureRotation,
                visibleArea: lot.IsWaterfront ? lot.LandBounds : null);
            for (int i = 0; i < lot.overlays.Count; i++)
            {
                var overlay = lot.overlays[i];
                DrawGroundOverlay(overlay.texture, overlay.span, overlay.Bounds, i + 1, overlay.TextureCenter, overlay.rotation, lot.IsWaterfront ? lot.LandBounds : null);
            }

            if (lot.groundPaint != null && lot.groundPaint.tiles.Count > 0)
            {
                var paintRoot = new GameObject("Lot texture paint"); paintRoot.layer = PreviewLayer; paintRoot.transform.SetParent(content, false);
                paintRoot.AddComponent<GroundPaintRenderer>().Initialize(lot.groundPaint, _ => 0, lot.LandBounds);
            }
            if (grid)
            {
                var sidewalkGuide = Material(new Color32(183, 202, 217, 125), unlit: true);
                LotGroundTexture.ConfigureTransparentLayer(sidewalkGuide, LotGroundOverlay.MaxCount + 2);
                int front = (int)lot.zoningLayout.frontage;
                AddSidewalkGuide(front, false);
                if (lot.SideStreetTurn != 0) AddSidewalkGuide((front + lot.SideStreetTurn + 4) % 4, true);

                void AddSidewalkGuide(int edge, bool trimFront)
                {
                    const float width = LotPathSurface.ResidentialSidewalkWidth;
                    var normal = LotGroundOverlay.QuarterTurn(Vector2.down, edge);
                    var frontNormal = LotGroundOverlay.QuarterTurn(Vector2.down, front);
                    bool vertical = normal.x != 0;
                    var center = Vector2.Scale(normal, (size - Vector2.one * width) * .5f);
                    if (trimFront) center -= frontNormal * (width * .5f);
                    float length = (vertical ? size.y : size.x) - (trimFront ? width : 0f);
                    Box("Sidewalk guide", new Vector3(center.x, .014f, center.y),
                        new Vector3(vertical ? width : length, .006f, vertical ? length : width), sidewalkGuide);
                }
                var line = Material(new Color32(150, 160, 119, 255), unlit: true);
                var minor = Material(new Color32(136, 152, 104, 128), unlit: true);
                LotGroundTexture.ConfigureTransparentLayer(minor, LotGroundOverlay.MaxCount + 2);
                for (int x = 1; x < lot.width * 2; x++)
                    Box("Width line", new Vector3(x * LotDefinition.TileMeters / 2 - size.x / 2, .045f, 0),
                        new Vector3(x % 2 == 0 ? .12f : .065f, .018f, size.y), x % 2 == 0 ? line : minor);
                for (int z = 1; z < lot.length * 2; z++)
                    Box("Length line", new Vector3(0, .048f, z * LotDefinition.TileMeters / 2 - size.y / 2),
                        new Vector3(size.x, .018f, z % 2 == 0 ? .12f : .065f), z % 2 == 0 ? line : minor);
            }
            if (selectedTile.HasValue)
                DrawTileOutline(selectedTile.Value, Material(Color.white, unlit: true), content);

            var zoning = lot.zoningLayout;
            if (zoning.Configured)
            {
                footprintMaterial = Material(new Color32(96, 219, 241, 255), unlit: true);
                DrawBuildingFootprint(zoning.BuildingSlot);
                var building = growablePreview != null && catalog ? catalog.Find(growablePreview.assetId) : null;
                if (building != null) DrawBuildingPreview(growablePreview, building);
                if(zoning.buildingRow){
                    var front=LotRowBuildings.FrontBounds(lot);float line=LotRowBuildings.FrontLine(lot);
                    var a=LotGroundOverlay.QuarterTurn(new Vector2(front.xMin,line),(int)zoning.frontage);
                    var b=LotGroundOverlay.QuarterTurn(new Vector2(front.xMax,line),(int)zoning.frontage);
                    var marker=Box("Row frontage · front steps",new Vector3((a.x+b.x)*.5f,.23f,(a.y+b.y)*.5f),
                        new Vector3(Vector2.Distance(a,b),.08f,.12f),Material(new Color32(255,211,109,255),unlit:true));
                    marker.transform.SetParent(content,false);marker.transform.localRotation=Quaternion.Euler(0,90*(int)zoning.frontage,0);
                    if(rowPreview!=null)foreach(var placement in rowPreview){var rowAsset=catalog.Find(placement.assetId);if(rowAsset!=null)DrawBuildingPreview(placement,rowAsset);}
                }

                void DrawBuildingPreview(LotObjectDefinition placement, LotAssetCatalogEntry building)
                {
                    var preview = LotRuntimeLoader.InstantiateObject(placement, building, content);
                    footprintPreviews.Add((preview.transform, preview.transform.localPosition));
                    foreach (var child in preview.GetComponentsInChildren<Transform>(true))
                        child.gameObject.layer = PreviewLayer;
                    foreach (var collider in preview.GetComponentsInChildren<Collider>(true))
                        collider.enabled = false;
                    foreach (var renderer in preview.GetComponentsInChildren<Renderer>())
                    {
                        // Keep authored self shadows: they define window recesses and facade relief.
                        RegisterLitSurface(renderer);
                    }
                    ResidentialWindowLights.Attach(preview, building, PreviewTime);
                    LamppostLight.Attach(preview, building, PreviewTime, 1 << PreviewLayer);
                    foreach (var authored in preview.GetComponentsInChildren<AuthoredBuildingLighting>()) authored.SetPreviewTime(PreviewTime, 1 << PreviewLayer);
                }
                if (zoning.hasEntrance)
                    entryMarker = DrawAnchor("House entrance", zoning.entrance, new Color32(255, 211, 109, 255));
                if (zoning.hasDriveway)
                    DrawAnchor("Driveway entrance", zoning.driveway, new Color32(202, 158, 255, 255));
            }

            Transform DrawAnchor(string name, Vector2 point, Color color)
            {
                var marker = Box(name, new Vector3(point.x, .21f, point.y), new Vector3(.55f, .12f, .55f),
                    Material(color, unlit: true));
                marker.transform.SetParent(content, false);
                return marker.transform;
            }

            foreach (var item in lot.objects)
            {
                var asset = catalog ? catalog.Find(item.assetId) : null;
                if (asset == null || !asset.prefab || LotAssetCatalog.IsRetiredTree(asset.id) ||
                    !EraAppearance.Allows(lot, asset, previewAppearanceEra)) continue;
                var instance = LotRuntimeLoader.InstantiateObject(item, asset, content);
                if(interiorActors && asset.category=="Buildings" && instance.transform.childCount>0)
                    interiorActors.Register(instance,instance.transform.GetChild(0),asset.id,lot.id+":"+item.id);
                PrototypeRegionView.SetVehicleMotion(instance.transform, asset.id, false);
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = PreviewLayer;
                instances.Add(item.id, instance.transform);
                if (pausedPoses != null && pausedPoses.TryGetValue(item.id, out var pose))
                    RestorePausedPose(instance.transform, pose);
                if (asset.IsCharacter)
                {
                    previewCharacters.Add(item.id);
                    characterPreview.Bind(item, asset, instance.transform, animationsPaused);
                }
                bool tree = asset.category == "Trees";
                if (tree) treePickTargets.Add((item.id, instance.transform));
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    RegisterLitSurface(renderer);
                    if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer || renderer is BillboardRenderer)
                        (tree ? treeCanopyTargets : pickTargets).Add((item.id, renderer));
                }
                ResidentialWindowLights.Attach(instance, asset, PreviewTime);
                LamppostLight.Attach(instance, asset, PreviewTime, 1 << PreviewLayer);
                foreach (var authored in instance.GetComponentsInChildren<AuthoredBuildingLighting>()) authored.SetPreviewTime(PreviewTime, 1 << PreviewLayer);
                if (instance.TryGetComponent<RigidVehiclePresentation>(out var vehicleView)) vehicleView.SetCamera(cameraView);
                if (item.id != selected && !selectedGroup.Contains(item.id)) continue;
                var footprint = tree ? new Rect(Vector2.zero, Vector2.one * TreePickWidth(instance.transform)) : LotRuntimeLoader.Footprint(item, asset);
                var position = instance.transform.localPosition;
                selectionFootprints[item.id] = Box("Selected footprint", new Vector3(position.x, position.y + .075f, position.z),
                    new Vector3(footprint.width, .025f, footprint.height), border).transform;
            }

            for (int i = 0; i < lot.paths.Count; i++)
            {
                var path = lot.paths[i];
                var style = LotPathMaterial.Find(EraAppearance.MaterialId(lot, path, previewAppearanceEra));
                var mesh = LotPathSurface.BuildMesh(path, style.TileSize, .085f + i * .0005f);
                pathMeshes.Add(mesh);
                var edges = mesh.vertices;
                pathTargets.Add((path, edges));
                if (path == selectedPath)
                {
                    selectedPathEdges = edges;
                    selectedPathWidth = draggedPathWidth = path.width;
                    selectedPathClosed = path.closed;
                    pathSelectionGuide.gameObject.SetActive(true);
                }
                var surface = new GameObject(style.Label + " path", typeof(MeshFilter), typeof(MeshRenderer));
                surface.layer = PreviewLayer;
                surface.transform.SetParent(content, false);
                surface.GetComponent<MeshFilter>().sharedMesh = mesh;
                var material = style.CreateMaterial();
                if (path.edgeBlend > 0 || path.HasRecess) LotPathMaterial.ApplyEdgeTreatment(material, path, path.edgeBlend, i);
                materials.Add(material);
                var renderer = surface.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                if (path == selectedPath)
                {
                    selectedPathRenderer = renderer;
                    selectedPathOrder = i;
                }
                RegisterLitSurface(renderer);
            }

            ConfigureSignGlow();
            characterPreview.EndRefresh();
            PauseAnimations(content);
            span = Mathf.Max(size.x, size.y);
            ApplyPose();
        }

        internal void PreviewPathEdgeBlend(LotPathDefinition path, int value)
        {
            if (!selectedPathRenderer) return;
            var material = selectedPathRenderer.sharedMaterial;
            if (value > 0 || path.HasRecess)
            {
                LotPathMaterial.ApplyEdgeTreatment(material, path, value, selectedPathOrder);
            }
            else if (material.HasProperty("_EdgeBlend"))
            {
                var opaque = LotPathMaterial.Find(EraAppearance.MaterialId(previewLot, path, previewAppearanceEra)).CreateMaterial();
                selectedPathRenderer.sharedMaterial = opaque;
                materials.Remove(material);
                materials.Add(opaque);
                DestroyPreviewObject(material);
            }
        }

        private void DrawGroundOverlay(string id, int span, Rect bounds, int order, Vector2? textureCenter = null,
            int rotation = 0, Rect? visibleArea = null)
        {
            var texture = LotGroundTexture.Find(true, id)?.Texture;
            if (!texture) return;
            if (visibleArea is Rect land)
            {
                var clipped = Rect.MinMaxRect(Mathf.Max(land.xMin, bounds.xMin), Mathf.Max(land.yMin, bounds.yMin),
                    Mathf.Min(land.xMax, bounds.xMax), Mathf.Min(land.yMax, bounds.yMax));
                if (clipped.width <= 0 || clipped.height <= 0) return;
                if (clipped != bounds)
                {
                    textureCenter ??= bounds.center + LotGroundOverlay.FullTextureAnchor(bounds.size, span, rotation);
                    bounds = clipped;
                }
            }
            var localSize = rotation % 2 == 0 ? bounds.size : new Vector2(bounds.height, bounds.width);
            var repeat = LotGroundTexture.Repeat(localSize, span);
            var material = Material(Color.white, texture, repeat);
            if (textureCenter.HasValue)
                material.SetTextureOffset("_BaseMap", (Vector2.one - repeat) * .5f +
                    LotGroundTexture.Repeat(LotGroundOverlay.QuarterTurn(bounds.center - textureCenter.Value, -rotation), span));
            LotGroundTexture.ConfigureTransparentLayer(material, order);
            var overlay = Box("Ground overlay", new Vector3(bounds.center.x, .01f, bounds.center.y),
                new Vector3(localSize.x, .005f, localSize.y), material).GetComponent<Renderer>();
            overlay.transform.localRotation = Quaternion.Euler(0, rotation * 90, 0);
            overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            RegisterLitSurface(overlay);
        }

        public void PreviewOverlayTile(Rect tile)
        {
            if (!overlayPreview)
            {
                overlayPreview = new GameObject("Overlay drag preview").transform;
                overlayPreview.SetParent(content, false);
                overlayPreviewMaterial = Material(new Color32(255, 194, 83, 255), unlit: true);
            }
            DrawTileOutline(tile, overlayPreviewMaterial, overlayPreview);
        }

        public void ClearOverlayPreview()
        {
            if (!overlayPreview) return;
            overlayPreview.gameObject.SetActive(false);
            materials.Remove(overlayPreviewMaterial);
            DestroyPreviewObject(overlayPreviewMaterial);
            DestroyPreviewObject(overlayPreview.gameObject);
            overlayPreview = null;
            overlayPreviewMaterial = null;
        }

        private void DrawTileOutline(Rect bounds, Material material, Transform parent, string name = "Tile outline")
        {
            const float height = .16f;
            const float width = .12f;
            Line(bounds.center.x, bounds.yMin, bounds.width, width);
            Line(bounds.center.x, bounds.yMax, bounds.width, width);
            Line(bounds.xMin, bounds.center.y, width, bounds.height);
            Line(bounds.xMax, bounds.center.y, width, bounds.height);

            void Line(float x, float z, float sizeX, float sizeZ)
            {
                var line = Box(name, new Vector3(x, height, z), new Vector3(sizeX, .01f, sizeZ), material);
                line.transform.SetParent(parent, false);
            }
        }

        private Material Material(Color color, Texture2D texture = null, Vector2 tiling = default, bool unlit = false)
        {
            var material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            if (texture)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", tiling);
            }
            if (!unlit) material.SetFloat("_Smoothness", .08f);
            materials.Add(material);
            return material;
        }

        private static Texture2D DraftingTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true) { name = "Lot drafting grid" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = x == 0 || y == 0 ? new Color32(49, 57, 63, 255) : new Color32(33, 40, 47, 255);
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private GameObject Box(string name, Vector3 center, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = PreviewLayer;
            box.transform.SetParent(content, false);
            box.transform.localPosition = center;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            DestroyPreviewObject(box.GetComponent<Collider>());
            return box;
        }

        private PointWireGraphic CreateGuide(string name, Color color)
        {
            var overlay = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            overlay.transform.SetParent(image.transform, false);
            var guide = overlay.AddComponent<PointWireGraphic>();
            guide.rectTransform.anchorMin = Vector2.zero;
            guide.rectTransform.anchorMax = Vector2.one;
            guide.rectTransform.offsetMin = guide.rectTransform.offsetMax = Vector2.zero;
            guide.raycastTarget = false;
            guide.color = color;
            overlay.SetActive(false);
            return guide;
        }

        public void ShowRepeatPath(PointWirePath path, Func<Vector2, Vector2> snapPoint)
        {
            repeatPath = path;
            snapRepeatPoint = snapPoint;
            repeatGuide.gameObject.SetActive(path != null);
            DrawGuide(repeatPath, repeatGuide, .36f, false, snapRepeatPoint);
        }

        public void ShowFencePath(PointWirePath path)
        {
            fencePath = path;
            guidePointer = null;
            fenceGuide.gameObject.SetActive(path != null);
            DrawGuide(fencePath, fenceGuide, .36f, false);
        }

        public void ShowGroundPath(PointWirePath path, float width, bool curved, Func<Vector2, Vector2?> snapPoint)
        {
            if (groundPath != path) guidePointer = null;
            groundPath = path;
            groundPathWidth = width;
            curveGroundPath = curved;
            snapGroundPoint = snapPoint;
            groundGuide.gameObject.SetActive(path != null);
        }

        public bool NearFenceStart(Vector2 point) => NearStart(fencePath, fenceGuide, point);
        public bool NearGroundPathStart(Vector2 point) => NearStart(groundPath, groundGuide, point);

        private bool NearStart(PointWirePath path, PointWireGraphic guide, Vector2 point)
        {
            return path != null && path.Points.Count >= 3 &&
                Vector2.Distance(ProjectGuidePoint(guide, point), ProjectGuidePoint(guide, path.Points[0])) *
                image.canvas.scaleFactor <= 24;
        }

        public void SetPlacementGhost(LotAssetCatalogEntry asset, Func<Vector2, Vector2?> position, float yaw = 0f, float scale = 1f, Func<Vector2,bool> fits = null)
        {
            ghostFits = fits;
            ghostPosition = position;
            if (ghostAsset == asset)
            {
                if (placementGhost)
                {
                    placementGhost.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                    placementGhost.transform.localScale = Vector3.one * scale;
                    UpdatePlacementGhost();
                }
                return;
            }
            ClearPlacementGhost();
            if (asset == null) return;
            ghostAsset = asset;
            placementGhost = LotRuntimeLoader.InstantiateObject(new LotObjectDefinition { assetId = asset.id, yaw = yaw, scale = scale, fenceLength = asset.FencePlacementLength, fenceEndPost = asset.fenceSpan > 0 }, asset, stage);
            placementGhost.name = asset.label + " placement preview";
            foreach (var child in placementGhost.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = PreviewLayer;
            foreach (var collider in placementGhost.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var renderer in placementGhost.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    var original = slots[i];
                    if (!original) continue;
                    if (!ghostMaterials.TryGetValue(original, out var transparent))
                    {
                        if (!original.HasColor("_BaseColor") || !original.HasProperty("_Surface"))
                        {
                            // Native meadow shaders own their cutout and render state.
                            // Keep those slots intact in the preview.
                            continue;
                        }
                        transparent = new Material(original);
                        var color = transparent.GetColor("_BaseColor");
                        color.a = .5f;
                        transparent.SetColor("_BaseColor", color);
                        transparent.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                        LotGroundTexture.ConfigureTransparentLayer(transparent, LotGroundOverlay.MaxCount + 3);
                        ghostMaterials.Add(original, transparent);
                    }
                    slots[i] = transparent;
                }
                renderer.sharedMaterials = slots;
            }
            ghostFootprint=GameObject.CreatePrimitive(PrimitiveType.Cube);ghostFootprint.name="Placement fit indicator";ghostFootprint.transform.SetParent(stage,false);ghostFootprint.layer=PreviewLayer;DestroyPreviewObject(ghostFootprint.GetComponent<Collider>());
            ghostFootprintMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));LotGroundTexture.ConfigureTransparentLayer(ghostFootprintMaterial,LotGroundOverlay.MaxCount+2);ghostFootprint.GetComponent<Renderer>().sharedMaterial=ghostFootprintMaterial;ghostFootprint.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;ghostFootprint.SetActive(false);
            PauseAnimations(placementGhost.transform);
            placementGhost.SetActive(false);
        }

        private void ClearPlacementGhost()
        {
            if (placementGhost)
            {
                ForgetAnimations(placementGhost.transform);
                placementGhost.SetActive(false);
                DestroyPreviewObject(placementGhost);
            }
            if(ghostFootprint)DestroyPreviewObject(ghostFootprint);if(ghostFootprintMaterial)DestroyPreviewObject(ghostFootprintMaterial);ghostFootprint=null;ghostFootprintMaterial=null;
            placementGhost = null;
            ghostAsset = null;
            ghostPointer = null;
            foreach (var material in ghostMaterials.Values) DestroyPreviewObject(material);
            ghostMaterials.Clear();
        }

        private void UpdatePlacementGhost()
        {
            if (!placementGhost) return;
            Vector2? position = null;
            if (ghostPointer.HasValue && TryRay(ghostPointer.Value, ghostEventCamera, out var ray) &&
                TryPlacementPoint(ray, ghostAsset?.IsCharacter == true, out var point)) position = ghostPosition(point);
            if (position.HasValue)
            {
                float height = ghostAsset?.IsCharacter == true ? CharacterDeckHeight(position.Value) : 0;
                placementGhost.transform.localPosition = new Vector3(position.Value.x, height, position.Value.y);
            }
            placementGhost.SetActive(position.HasValue);
            if(ghostFootprint){ghostFootprint.SetActive(position.HasValue);if(position.HasValue){var size=LotRuntimeLoader.PlacementFootprint(ghostAsset)*placementGhost.transform.localScale.x;ghostFootprint.transform.localPosition=new Vector3(position.Value.x,.025f,position.Value.y);ghostFootprint.transform.localRotation=placementGhost.transform.localRotation;ghostFootprint.transform.localScale=new Vector3(size.x,.035f,size.y);bool valid=ghostFits?.Invoke(position.Value)??true;ghostFootprintMaterial.SetColor("_BaseColor",valid?new Color(.12f,.9f,.28f,.35f):new Color(1,.08f,.06f,.4f));}}

        }

        public void OnPointerEnter(PointerEventData eventData) => OnPointerMove(eventData);

        public void OnPointerMove(PointerEventData eventData)
        {
            footprintPointerInside = true;
            footprintPointer = eventData.position;
            footprintEventCamera = eventData.enterEventCamera;
            UpdateFootprintCursor();
            if (placementGhost)
            {
                ghostPointer = eventData.position;
                ghostEventCamera = eventData.enterEventCamera;
                UpdatePlacementGhost();
            }
            guidePointer = eventData.position;
            guideEventCamera = eventData.enterEventCamera;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            footprintPointerInside = false;
            if (!footprintDragging) SetFootprintCursor(-1);
            guidePointer = null;
            ghostPointer = null;
            UpdatePlacementGhost();
        }

        private Vector2 ProjectGuidePoint(PointWireGraphic guide, Vector2 point) =>
            ProjectGuidePoint(guide, new Vector3(point.x, .1f, point.y));

        private Vector2 ProjectGuidePoint(PointWireGraphic guide, Vector3 point)
        {
            var projected = cameraView.WorldToViewportPoint(Origin + point);
            var rect = guide.rectTransform.rect;
            return rect.min + Vector2.Scale(rect.size, new Vector2(projected.x, projected.y));
        }

        public bool TryGetGuidePoint(out Vector2 point)
        {
            point = default;
            return guidePointer.HasValue &&
                TryRay(guidePointer.Value, guideEventCamera, out var ray) && TryPoint(ray, out point);
        }

        private void DrawGuide(PointWirePath path, PointWireGraphic guide, float width, bool ground,
            Func<Vector2, Vector2> snapEnd = null)
        {
            if (path == null) return;
            guide.Clear();
            var points = path.Points;
            Vector2? end = null;
            bool loop = path.Closed;
            if (!path.Finished && TryGetGuidePoint(out var hover))
            {
                end = ground ? snapGroundPoint(hover) : snapEnd?.Invoke(hover) ?? hover;
                if (points.Count == 0)
                {
                    if (ground && end.HasValue) DrawPathStart(guide, end.Value, width);
                    return;
                }
                if (end.HasValue && NearStart(path, guide, hover)) loop = true;
                if (loop || end.HasValue && (end.Value - points[points.Count - 1]).sqrMagnitude < .0001f)
                    end = null;
            }
            if (points.Count == 0) return;
            if ((ground || snapEnd != null) && end.HasValue) DrawGuideMarker(guide, end.Value, 4f);

            IReadOnlyList<Vector2> ribbon = points;
            if (ground && curveGroundPath)
            {
                LotPathSurface.RoundCorners(points, end, loop, width, roundedGuide);
                ribbon = roundedGuide;
                end = null;
            }

            int count = ribbon.Count + (end.HasValue ? 1 : 0);
            int segments = loop ? count : count - 1;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % count;
                var a = PointAt(i);
                var b = PointAt(next);
                var side = Vector2.Perpendicular((b - a).normalized);
                var sideA = ground ? LotPathSurface.RibbonSide(ribbon, end, loop, i, width) : side * (width * .5f);
                var sideB = ground ? LotPathSurface.RibbonSide(ribbon, end, loop, next, width) : side * (width * .5f);
                var leftA = ProjectGuidePoint(guide, a - sideA);
                var leftB = ProjectGuidePoint(guide, b - sideB);
                var rightA = ProjectGuidePoint(guide, a + sideA);
                var rightB = ProjectGuidePoint(guide, b + sideB);
                if (ground)
                {
                    guide.AddFill(leftA, rightA, rightB, leftB);
                    if (!loop && i == 0) guide.Add(leftA, rightA);
                    if (!loop && i == segments - 1) guide.Add(leftB, rightB);
                }
                guide.Add(leftA, leftB);
                guide.Add(rightA, rightB);
            }

            for (int i = 0; i < points.Count; i++)
                DrawGuideMarker(guide, points[i], i == 0 ? 5f : 3f);

            Vector2 PointAt(int i) => i < ribbon.Count ? ribbon[i] : end.GetValueOrDefault();
        }

        private void DrawPathStart(PointWireGraphic guide, Vector2 point, float width)
        {
            // The initial gauge spans the lot X axis until the second point defines a heading.
            var halfWidth = Vector2.right * (width * .5f);
            var left = ProjectGuidePoint(guide, point - halfWidth);
            var right = ProjectGuidePoint(guide, point + halfWidth);
            var tick = Vector2.Perpendicular((right - left).normalized) * 5f;
            guide.Add(left, right);
            guide.Add(left - tick, left + tick);
            guide.Add(right - tick, right + tick);
            DrawGuideMarker(guide, point, 5f);
        }

        private void DrawGuideMarker(PointWireGraphic guide, Vector2 point, float radius)
        {
            var center = ProjectGuidePoint(guide, point);
            var x = Vector2.right * radius;
            var y = Vector2.up * radius;
            guide.Add(center - x, center + y);
            guide.Add(center + y, center + x);
            guide.Add(center + x, center - y);
            guide.Add(center - y, center - x);
        }

        private void DrawSelectedPathOutline()
        {
            if (selectedPathEdges == null || selectedPathEdges.Length < 4) return;
            var guide = pathSelectionGuide;
            guide.Clear();
            int count = selectedPathEdges.Length;
            int end = selectedPathClosed ? count : count - 2;
            for (int i = 0; i < end; i += 2)
            {
                int next = (i + 2) % count;
                guide.Add(Project(i), Project(next));
                guide.Add(Project(i + 1), Project(next + 1));
            }
            if (!selectedPathClosed)
            {
                guide.Add(Project(0), Project(1));
                guide.Add(Project(count - 2), Project(count - 1));
            }

            if (CommitPathWidth != null)
            {
                var (left, right) = PathResizeEdges();
                var middle = (left + right) * .5f;
                float scale = draggingPathWidth ? draggedPathWidth / (float)selectedPathWidth : 1f;
                Handle(ProjectGuidePoint(guide, middle + (left - middle) * scale));
                Handle(ProjectGuidePoint(guide, middle + (right - middle) * scale));
            }

            void Handle(Vector2 center)
            {
                const float radius = 6f;
                var x = Vector2.right * radius;
                var y = Vector2.up * radius;
                guide.Add(center - x, center + y);
                guide.Add(center + y, center + x);
                guide.Add(center + x, center - y);
                guide.Add(center - y, center - x);
            }

            Vector2 Project(int index)
            {
                var point = selectedPathEdges[index];
                if (draggingPathWidth)
                {
                    var middle = (point + selectedPathEdges[index ^ 1]) * .5f;
                    point = middle + (point - middle) * (draggedPathWidth / (float)selectedPathWidth);
                }
                return ProjectGuidePoint(guide, point);
            }
        }

        private void LateUpdate()
        {
            if (!image) return;
            ApplyHiddenItem();
            if (!animationsPaused)
            {
                characterPreview.Tick(Time.unscaledDeltaTime, draggedObject == null ? null : selectionFootprints.Keys, PreviewTime == RegionTimeOfDay.Evening);
                foreach (var pair in selectionFootprints)
                    if (instances.TryGetValue(pair.Key, out var selectedView))
                        pair.Value.localPosition = selectedView.localPosition + Vector3.up * .075f;
            }
            UpdatePlacementGhost();
            var rect = image.rectTransform.rect;
            var canvasScale = image.canvas.scaleFactor;
            float displayWidth = Mathf.Max(1f, rect.width * canvasScale);
            float displayHeight = Mathf.Max(1f, rect.height * canvasScale);
            float previewScale = Mathf.Min(1.5f, 4096f / Mathf.Max(displayWidth, displayHeight));
            int width = Mathf.Max(1, Mathf.RoundToInt(displayWidth * previewScale));
            int height = Mathf.Max(1, Mathf.RoundToInt(displayHeight * previewScale));
            if (!target || target.width != width || target.height != height)
            {
                ReleaseTarget();
                target = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR) { name = "Lot editor viewport", filterMode = FilterMode.Bilinear };
                cameraView.targetTexture = target;
                cameraView.aspect = (float)width / height;
                image.texture = target;
                ApplyPose();
            }
            UpdateFootprintCursor();
            DrawSelectedPathOutline();
            DrawGuide(repeatPath, repeatGuide, .36f, false, snapRepeatPoint);
            DrawGuide(fencePath, fenceGuide, .36f, false);
            DrawGuide(groundPath, groundGuide, groundPathWidth, true);
        }

        private void ApplyPose()
        {
            if (previewLight && PreviewTime is RegionTimeOfDay.Noon or RegionTimeOfDay.Afternoon)
                previewLight.transform.rotation = Quaternion.Euler(40f, yaw - 25f, 0);
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            cameraView.orthographicSize = (span * .60f + 3f) * zoom / Mathf.Min(1, cameraView.aspect);
            // Fit the depth range around the visible ground so shadow cascades resolve small models.
            float depth = Mathf.Max(12f, cameraView.orthographicSize / Mathf.Sin(pitch * Mathf.Deg2Rad) + 8f);
            float distance = depth + 16f;
            cameraView.nearClipPlane = distance - depth;
            cameraView.farClipPlane = distance + depth;
            cameraView.transform.SetPositionAndRotation(Origin + focus - rotation * Vector3.forward * distance, rotation);
        }

        public bool OrbitWithArrows()
        {
            int horizontal = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            int vertical = (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            if (horizontal == 0 && vertical == 0) return false;
            yaw = Mathf.Repeat(yaw + horizontal * 90f * Time.unscaledDeltaTime, 360f);
            pitch = Mathf.Clamp(pitch + vertical * 60f * Time.unscaledDeltaTime, 18f, 90f);
            ApplyPose();
            return true;
        }

        public void ResetOrbit()
        {
            yaw = DefaultYaw;
            pitch = CityForgeCameraController.IsometricPitch;
            focus = Vector3.zero;
            ApplyPose();
        }

        public void TopDown()
        {
            pitch = pitch == 90f ? CityForgeCameraController.IsometricPitch : 90f;
            focus = Vector3.zero;
            ApplyPose();
        }

        internal bool PickingEntryMarker { get; set; }

        internal Func<bool> CanMarquee;
        internal Action<HashSet<string>> CommitMarquee;
        private RectTransform marquee;
        private Vector2 marqueeStart;

        private void DrawMarquee(Vector2 end)
        {
            var min = Vector2.Min(marqueeStart, end);
            var max = Vector2.Max(marqueeStart, end);
            marquee.anchoredPosition = min - image.rectTransform.rect.min;
            marquee.sizeDelta = max - min;
        }

        private (Vector3 left, Vector3 right) PathResizeEdges()
        {
            int pair = ((selectedPathEdges.Length / 2 - 2) / 2) * 2;
            return ((selectedPathEdges[pair] + selectedPathEdges[pair + 2]) * .5f,
                (selectedPathEdges[pair + 1] + selectedPathEdges[pair + 3]) * .5f);
        }

        private bool TryBeginPathWidthDrag(PointerEventData pointer)
        {
            if (CommitPathWidth == null || selectedPathEdges == null || selectedPathEdges.Length < 4 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(pathSelectionGuide.rectTransform,
                    pointer.pressPosition, pointer.pressEventCamera, out var pressed)) return false;
            var (a, b) = PathResizeEdges();
            if ((ProjectGuidePoint(pathSelectionGuide, a) - pressed).sqrMagnitude > 144f &&
                (ProjectGuidePoint(pathSelectionGuide, b) - pressed).sqrMagnitude > 144f) return false;
            pathResizeCenter = new Vector2(a.x + b.x, a.z + b.z) * .5f;
            pathResizeAxis = new Vector2(b.x - a.x, b.z - a.z).normalized;
            draggedPathWidth = selectedPathWidth;
            draggingPathWidth = true;
            pointer.eligibleForClick = false;
            return true;
        }

        internal Action FocusViewport;
        private bool orbitingPointer;
        public void OnPointerDown(PointerEventData eventData)
        {
            // The viewport takes focus from inspector fields and keyboard navigation.
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            FocusViewport?.Invoke();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (texturePaintTool) return;
            if (eventData.button == PointerEventData.InputButton.Left &&
                (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            {
                orbitingPointer = true;
                eventData.eligibleForClick = false;
                return;
            }
            if (HandTool && eventData.button == PointerEventData.InputButton.Left){panningHand=true;eventData.eligibleForClick=false;return;}
            if (PickingEntryMarker || eventData.button != PointerEventData.InputButton.Left ||
                !TryRay(eventData.pressPosition, eventData.pressEventCamera, out var ray)) return;
            if (TryBeginPathWidthDrag(eventData)) return;
            if (HitsEntryMarker(eventData.pressPosition, eventData.pressEventCamera))
            {
                draggingEntryMarker = true;
                entryDragStart = previewLot.zoningLayout.entrance;
                entryDragOffset = TryPoint(ray, out var pressed) ? entryDragStart - pressed : Vector2.zero;
                eventData.eligibleForClick = false;
                SetFootprintCursor(EntryMarkerCursor);
                return;
            }
            var hit = Pick(ray);
            if (TryBeginFootprintDrag(eventData, ray, hit)) return;
            if (hit == null && CanMarquee?.Invoke() == true &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform,
                    eventData.pressPosition, eventData.pressEventCamera, out marqueeStart))
            {
                var box = new GameObject("Selection rectangle", typeof(RectTransform), typeof(Image), typeof(Outline));
                marquee = (RectTransform)box.transform;
                marquee.SetParent(image.rectTransform, false);
                marquee.anchorMin = marquee.anchorMax = marquee.pivot = Vector2.zero;
                var fill = box.GetComponent<Image>();
                fill.raycastTarget = false;
                fill.color = new Color(.34f, .65f, 1f, .24f);
                box.GetComponent<Outline>().effectColor = new Color(.48f, .74f, 1f, .8f);
                DrawMarquee(marqueeStart);
                eventData.eligibleForClick = false;
                return;
            }
            footprintSelected = false;
            if (previewLot.zoningLayout.Configured) DrawBuildingFootprint(previewLot.zoningLayout.BuildingSlot);
            if (!TryPlacementPoint(ray, hit != null && previewCharacters.Contains(hit), out var point)) return;
            eventData.eligibleForClick = false;
            beginMove(hit, point);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (orbitingPointer) { orbitingPointer = false; return; }
            if(panningHand){panningHand=false;return;}
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (draggingPathWidth)
            {
                draggingPathWidth = false;
                CommitPathWidth?.Invoke(draggedPathWidth);
                return;
            }
            if (marquee)
            {
                var bounds = new Rect(marquee.anchoredPosition + image.rectTransform.rect.min, marquee.sizeDelta);
                DestroyPreviewObject(marquee.gameObject);
                marquee = null;
                var ids = new HashSet<string>();
                var view = image.rectTransform.rect;
                foreach (var pair in instances)
                {
                    var point = cameraView.WorldToViewportPoint(pair.Value.position);
                    if (point.z > 0 && bounds.Contains(view.min + Vector2.Scale(view.size, new Vector2(point.x, point.y))))
                        ids.Add(pair.Key);
                }
                CommitMarquee?.Invoke(ids);
                return;
            }
            if (draggingEntryMarker)
            {
                draggingEntryMarker = false;
                var point = entryMarker.localPosition;
                var position = new Vector2(point.x, point.z);
                if ((position - entryDragStart).sqrMagnitude > .000001f)
                    CommitEntryMarker?.Invoke(position);
                UpdateFootprintCursor();
                return;
            }
            if (footprintDragging)
            {
                footprintDragging = false;
                commitFootprint(footprintDraft);
                UpdateFootprintCursor();
                return;
            }
            endMove();
        }

        public void SetMoveState(string id, bool moving)
        {
            draggedObject = id;
            movingSelection = moving;
        }

        public Vector2? PreviewPosition(string id)
        {
            if (id == null || !instances.TryGetValue(id, out var instance)) return null;
            var point = instance.localPosition;
            return new Vector2(point.x, point.z);
        }

        public void RestartCharacterPreview(string id) => characterPreview.Restart(id);

        public void PreviewMove(string id, Vector2 point)
        {
            if (!instances.TryGetValue(id, out var instance)) return;
            float height = previewCharacters.Contains(id) ? CharacterDeckHeight(point) : 0;
            instance.localPosition = new Vector3(point.x, height, point.y);
            if (selectionFootprints.TryGetValue(id, out var selectionFootprint))
                selectionFootprint.localPosition = new Vector3(point.x, height + .075f, point.y);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (texturePaintTool && eventData.button == PointerEventData.InputButton.Left) return;
            if (orbitingPointer && eventData.button == PointerEventData.InputButton.Left)
            {
                yaw = Mathf.Repeat(yaw + eventData.delta.x * .3f, 360f);
                pitch = Mathf.Clamp(pitch - eventData.delta.y * .25f, 18f, 90f);
                ApplyPose();
                return;
            }
            if(panningHand&&eventData.button==PointerEventData.InputButton.Left){PanView(eventData.delta);return;}
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (draggingPathWidth)
                {
                    if (TryRay(eventData.position, eventData.pressEventCamera, out var widthRay) && TryPoint(widthRay, out var widthPoint))
                    {
                        float width = 2f * Mathf.Abs(Vector2.Dot(widthPoint - pathResizeCenter, pathResizeAxis));
                        int closest = LotPathSurface.Widths[0];
                        foreach (int candidate in LotPathSurface.Widths)
                            if (Mathf.Abs(candidate - width) < Mathf.Abs(closest - width)) closest = candidate;
                        draggedPathWidth = closest;
                    }
                    return;
                }
                if (marquee)
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform,
                        eventData.position, eventData.pressEventCamera, out var end)) DrawMarquee(end);
                    return;
                }
                if (draggingEntryMarker)
                {
                    if (TryRay(eventData.position, eventData.pressEventCamera, out var entryRay) &&
                        TryPoint(entryRay, out var entryPoint))
                    {
                        var slot = previewLot.zoningLayout.BuildingSlot;
                        entryPoint += entryDragOffset;
                        entryMarker.localPosition = new Vector3(Mathf.Clamp(entryPoint.x, slot.xMin, slot.xMax),
                            entryMarker.localPosition.y, Mathf.Clamp(entryPoint.y, slot.yMin, slot.yMax));
                    }
                    return;
                }
                if (footprintDragging)
                {
                    if (TryRay(eventData.position, eventData.pressEventCamera, out var footprintRay) &&
                        TryPoint(footprintRay, out var footprintPoint)) DragBuildingFootprint(footprintPoint);
                    return;
                }
                if (TryRay(eventData.position, eventData.pressEventCamera, out var ray) &&
                    TryPlacementPoint(ray, draggedObject != null && previewCharacters.Contains(draggedObject), out var point))
                    updateMove(point);
                return;
            }
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                yaw += eventData.delta.x * .3f;
                pitch = Mathf.Clamp(pitch - eventData.delta.y * .25f, 18f, 90f);
            }
            else if (eventData.button == PointerEventData.InputButton.Middle)
            {
                float step = 2 * cameraView.orthographicSize / Mathf.Max(1, target ? target.height : Screen.height);
                var right = cameraView.transform.right;
                var forward = Vector3.Cross(right, Vector3.up);
                focus -= (right * eventData.delta.x + forward * eventData.delta.y) * step;
            }
            ApplyPose();
        }

        public void OnScroll(PointerEventData eventData) => ZoomBy(eventData.scrollDelta.y);

        public void ZoomBy(float steps)
        {
            zoom = Mathf.Clamp(zoom * Mathf.Pow(.88f, steps), .22f, 3f);
            ApplyPose();
        }

        public bool TryScreenNudge(Vector2 pixels, out Vector2 offset)
        {
            offset = default;
            var canvas = image.canvas;
            var eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var center = RectTransformUtility.WorldToScreenPoint(eventCamera,
                image.rectTransform.TransformPoint(image.rectTransform.rect.center));
            if (!TryRay(center, eventCamera, out var startRay) ||
                !TryRay(center + pixels, eventCamera, out var endRay) ||
                !TryPoint(startRay, out var start) || !TryPoint(endRay, out var end)) return false;
            offset = end - start;
            return true;
        }

        private bool TryRay(Vector2 screenPoint, Camera eventCamera, out Ray ray)
        {
            ray = default;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, screenPoint,
                    eventCamera, out var local)) return false;
            var rect = image.rectTransform.rect;
            var normalized = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
            ray = cameraView.ViewportPointToRay(normalized);
            return true;
        }

        private float CharacterDeckHeight(Vector2 point) =>
            LotCharacterDeck.TryHeight(previewLot, point, out float height) ? height : 0;

        private bool TryPlacementPoint(Ray ray, bool character, out Vector2 point) =>
            (character && LotCharacterDeck.TryPick(previewLot, ray, Origin, out point)) || TryPoint(ray, out point);

        private bool TryPoint(Ray ray, out Vector2 point)
        {
            point = default;
            if (!new Plane(Vector3.up, content ? content.position : Origin).Raycast(ray, out var distance)) return false;
            var hit = content ? content.InverseTransformPoint(ray.GetPoint(distance)) : ray.GetPoint(distance) - Origin;
            point = new Vector2(hit.x, hit.z);
            return true;
        }

        public void SetCharacterFocus(bool enabled)
        {
            characterFocus = enabled;
        }

        // Center a small hit volume on the tree's planting point and lower trunk.
        private static float TreePickWidth(Transform tree) => Mathf.Clamp(1.1f * tree.lossyScale.x, .85f, 1.6f);

        private string Pick(Ray ray)
        {
            string id = null;
            float nearest = float.PositiveInfinity;
            bool pickedCharacter = false;
            foreach (var target in pickTargets)
            {
                if (!target.renderer || !target.renderer.enabled || !target.renderer.gameObject.activeInHierarchy) continue;
                bool character = characterFocus && previewCharacters.Contains(target.id);
                if (pickedCharacter && !character) continue;
                var matrix = target.renderer.transform.worldToLocalMatrix;
                var direction = matrix.MultiplyVector(ray.direction);
                float scale = direction.magnitude;
                if (scale <= Mathf.Epsilon) continue;
                var local = new Ray(matrix.MultiplyPoint3x4(ray.origin), direction / scale);
                if (!target.renderer.localBounds.IntersectRay(local, out var distance) ||
                    (character == pickedCharacter && distance / scale >= nearest)) continue;
                nearest = distance / scale;
                id = target.id;
                pickedCharacter = character;
            }
            if (!pickedCharacter)
            {
                foreach (var (treeId, trunk) in treePickTargets)
                {
                    if (!trunk || !trunk.gameObject.activeInHierarchy) continue;
                    float width = TreePickWidth(trunk);
                    var bounds = new Bounds(trunk.position + Vector3.up * .55f, new Vector3(width, 1.1f, width));
                    if (!bounds.IntersectRay(ray, out var distance) || distance >= nearest) continue;
                    nearest = distance;
                    id = treeId;
                }
            }
            return id;
        }

        private string PickTreeCanopy(Ray ray)
        {
            string id = null;
            float nearest = float.PositiveInfinity;
            foreach (var (treeId, renderer) in treeCanopyTargets)
            {
                if (!renderer || !renderer.enabled || !renderer.bounds.IntersectRay(ray, out float distance) ||
                    distance >= nearest) continue;
                id = treeId;
                nearest = distance;
            }
            return id;
        }

        private LotPathDefinition PickPath(Ray ray)
        {
            // Paths are layered in draw order. Test the same triangles used for the visible surface.
            for (int i = pathTargets.Count - 1; i >= 0; i--)
            {
                var (path, vertices) = pathTargets[i];
                var plane = new Plane(Vector3.up, Origin + Vector3.up * vertices[0].y);
                if (!plane.Raycast(ray, out var distance)) continue;
                var point = ray.GetPoint(distance) - Origin;
                int segments = vertices.Length / 2 - (path.closed ? 0 : 1);
                for (int j = 0; j < segments; j++)
                {
                    int a = j * 2;
                    int b = (a + 2) % vertices.Length;
                    if (Inside(vertices[a], vertices[a + 1], vertices[b + 1], point) ||
                        Inside(vertices[a], vertices[b + 1], vertices[b], point))
                        return path;
                }
            }
            return null;

            static bool Inside(Vector3 a, Vector3 b, Vector3 c, Vector3 p)
            {
                return Side(a, b, c) < -.0001f &&
                    Side(a, b, p) <= 0 && Side(b, c, p) <= 0 && Side(c, a, p) <= 0;
            }

            static float Side(Vector3 a, Vector3 b, Vector3 p) =>
                (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x);
        }

        private LineRenderer scaleFigure;

        internal void ToggleScaleFigure()
        {
            if (scaleFigure)
            {
                scaleFigure.gameObject.SetActive(!scaleFigure.gameObject.activeSelf);
                return;
            }

            scaleFigure = new GameObject("1.75 m scale figure").AddComponent<LineRenderer>();
            scaleFigure.gameObject.layer = PreviewLayer;
            scaleFigure.transform.SetParent(stage, false);
            scaleFigure.useWorldSpace = false;
            scaleFigure.loop = true;
            scaleFigure.widthMultiplier = .028f;
            scaleFigure.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            scaleFigure.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            scaleFigure.sharedMaterial.SetColor("_BaseColor", new Color(1f, .79f, .32f));
            var outline = new Vector3[]
            {
                new(0,1.75f), new(.09f,1.71f), new(.12f,1.60f), new(.08f,1.48f),
                new(.22f,1.43f), new(.31f,1.03f), new(.23f,.99f), new(.15f,1.25f),
                new(.13f,.88f), new(.19f,.02f), new(.05f,.02f), new(0,.72f),
                new(-.05f,.02f), new(-.19f,.02f), new(-.13f,.88f), new(-.15f,1.25f),
                new(-.23f,.99f), new(-.31f,1.03f), new(-.22f,1.43f), new(-.08f,1.48f),
                new(-.12f,1.60f), new(-.09f,1.71f)
            };
            scaleFigure.positionCount = outline.Length;
            scaleFigure.SetPositions(outline);
            scaleFigure.transform.localPosition = new Vector3(0, .04f, -previewLot.Size.y * .4f);
            scaleFigure.transform.rotation = Quaternion.Euler(0, cameraView.transform.eulerAngles.y, 0);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (HandTool || texturePaintTool) return;
            if (scaleFigure && scaleFigure.gameObject.activeSelf && eventData.button == PointerEventData.InputButton.Left)
            {
                if (TryRay(eventData.position, eventData.pressEventCamera, out var figureRay) &&
                    TryPoint(figureRay, out var figurePoint))
                {
                    scaleFigure.transform.localPosition = new Vector3(figurePoint.x, .04f, figurePoint.y);
                    scaleFigure.transform.rotation = Quaternion.Euler(0, cameraView.transform.eulerAngles.y, 0);
                }
                return;
            }

            bool character = ghostAsset?.IsCharacter == true ||
                (movingSelection && selectedObject != null && previewCharacters.Contains(selectedObject));
            if (eventData.button == PointerEventData.InputButton.Left &&
                TryRay(eventData.position, eventData.pressEventCamera, out var ray) &&
                TryPlacementPoint(ray, character, out var point))
            {
                if (PickingEntryMarker || ghostAsset != null || fencePath is { Finished: false } || groundPath is { Finished: false })
                {
                    click(point, null, null);
                    return;
                }
                if (HitsEntryMarker(eventData.position, eventData.pressEventCamera)) return;
                var objectHit = Pick(ray);
                if (CanEditFootprint && TryHitFootprint(eventData.position, eventData.pressEventCamera, point, objectHit, out _))
                {
                    if (footprintSelected) { DeselectBuildingFootprint(); return; }
                    footprintSelected = true;
                    selectFootprint();
                    DrawBuildingFootprint(previewLot.zoningLayout.BuildingSlot);
                    return;
                }
                footprintSelected = false;
                var pathHit = objectHit == null ? PickPath(ray) : null;
                if (objectHit == null && pathHit == null) objectHit = PickTreeCanopy(ray);
                click(point, objectHit, pathHit);
            }
        }

        // The same viewport is used by isolated asset QA without entering Play mode.
        private static void DestroyPreviewObject(UnityEngine.Object owned)
        {
            if(!owned)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(owned);
            else UnityEngine.Object.DestroyImmediate(owned);
        }

        private void ReleaseTarget()
        {
            if (!target) return;
            if (cameraView) cameraView.targetTexture = null;
            target.Release();
            DestroyPreviewObject(target);
        }

        private void OnEnable()
        {
            if (stage) stage.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            footprintPointerInside = false;
            orbitingPointer = panningHand = footprintDragging = draggingEntryMarker = false;
            SetFootprintCursor(-1);
            if (stage) stage.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            SetFootprintCursor(-1);
            foreach (var cursor in footprintCursors)
                if (cursor) DestroyPreviewObject(cursor);
            ReleaseTarget();
            ClearPlacementGhost();
            if (scaleFigure) DestroyPreviewObject(scaleFigure.sharedMaterial);
            if (stage) DestroyPreviewObject(stage.gameObject);
            if (previewProfile) DestroyPreviewObject(previewProfile);
            DestroyPreviewObject(draftingTexture);
            foreach (var mesh in pathMeshes) DestroyPreviewObject(mesh);
            foreach (var material in materials) DestroyPreviewObject(material);
        }
    }
}
