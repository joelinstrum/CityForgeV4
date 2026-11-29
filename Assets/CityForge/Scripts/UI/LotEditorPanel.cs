using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using CityForge.Lots;
using CityForge.World;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using static CityForge.UI.LotEditorWorkspace;

namespace CityForge.UI
{
    internal sealed partial class LotEditorPanel : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color32(17, 27, 37, 255);
        private static readonly Color ButtonColor = new Color32(27, 42, 55, 255);
        private static readonly Color Gold = new Color32(232, 186, 99, 255);
        private static readonly Color Accent = new Color32(105, 77, 38, 255);
        private static readonly Color Stroke = new Color32(65, 81, 93, 255);
        private LotLibrary library;
        private readonly LotEditorSession session = new LotEditorSession();
        private LotAssetCatalog catalog;
        private readonly LotAssetThumbnails thumbnails = new LotAssetThumbnails();
        private bool varyPlacementSize, randomizeTreeSpecies;
        private readonly PointWirePath repeatPath = new PointWirePath();
        private LotObjectDefinition repeatSource;
        private int pendingPathShape;
        private bool choosingFenceForPath;
        private LotAssetCatalogEntry chosenPathFence;
        private readonly PointWirePath presetPreview = new();
        private readonly PointWirePath fencePath = new PointWirePath();
        private bool drawingFence;
        private readonly PointWirePath groundPath = new PointWirePath();
        private bool drawingPath;
        private int pathWidth = 3;
        private Button textureTool, terrainTool, handTool;
        private bool terrainMode;
        private Vector2Int? terrainTile;
        private RectTransform terrainInspector;
        private Text terrainTileLabel;
        private Button rotateOverlayLeft, rotateOverlayRight;
        private Text overlayModeLabel;
        private LotGroundTexture overlayBrush;
        private int overlayBrushSpan = 1;
        private Vector2? overlayLast;
        private readonly HashSet<Vector2Int> overlayStroke = new HashSet<Vector2Int>();
        private bool curvePath;
        private Button curveDraftCorners, curveSelectedCorners;
        private LotEdgeBlendSlider edgeBlendSlider;
        private Button flatPathButton, halfFootPathButton, oneFootPathButton, pathBorderButton;
        private Text edgeBlendLabel;
        private RectTransform pathTools;
        private LotPathUse draftPathUse;
        private Button draftPathUseButton, selectedPathUseButton;
        private Button pathTool, finishPath, clearPath, choosePathMaterial;
        private Button varyTreeButton;
        private readonly List<Button> selectedPathWidths = new();
        private readonly List<Button> pathWidthButtons = new List<Button>();
        private Button chooseFence;
        private readonly System.Random placementRandom = new System.Random();
        private LotEditorViewport viewport;
        private Font font;
        private Text waterfrontRowsLabel;
        private RectTransform inspector, assetList, selectionToolbar, pathSelectionToolbar;
        private Button rotateSelectionButton, shrinkSelectionButton, growSelectionButton;
        private GameObject assetPopup, assetPopupOpener;
        private ScrollRect assetScroll;
        private GameObject choices;
        private Text width, length, status, selectedLabel, snapLabel, gridLabel;
        private RectTransform growthPreviewTools;
        private Button rotateGrowthBuilding, removeGrowthBuilding;
        private Button previousGrowthPreview, nextGrowthPreview;
        private Text growthPreviewLabel;
        private LotObjectDefinition[] growthPreviews = Array.Empty<LotObjectDefinition>();
        private string growthPreviewLotId, growthPreviewId;
        private bool rowPreviewVisible;
        private int rowPreviewSeed;
        private Text lotTitle, lotSummary, validation, tooltip;
        private Font headingFont;
        private LotToolDescription tooltipOwner;
        private Button selectTool, moveTool;
        private const string RecentAssetsKey = "CityForge.Lots.RecentAssets";
        private const string RecentPathMaterialsKey = "CityForge.Lots.RecentPathMaterials";
        private readonly List<string> recentAssets = new List<string>();
        private readonly List<string> recentPathMaterials = new List<string>();
        private string category;
        private bool lotOpen, choosingNewLotType;
        private PropBrowserState propBrowserState;
        private RectTransform lotTypeChoices;
        private Button lotGroundButton;
        private Text inspectorHeading, lotEraCaption;
        private readonly Dictionary<RectTransform, float> inspectorBaseY = new();
        private GameObject[] editingUi;
        private readonly System.Collections.Generic.Dictionary<string, Button> categoryButtons =
            new System.Collections.Generic.Dictionary<string, Button>();
        private InputField nameField, costField, monthlyCostField;
        private Button saveLot;
        private Button lotCategory, lotSubcategory, lotWealth, lotEra, growableLayoutButton;
        private Text lotCategoryLabel, lotSubcategoryLabel, lotWealthLabel, lotEraLabel;
        private Button undo, redo, scriptButton;
        private readonly HashSet<string> selectedGroup = new();
        private LotObjectDefinition[] clipboard = Array.Empty<LotObjectDefinition>();
        private string primarySelection, armed, dragged;
        private string selected
        {
            get => primarySelection;
            set
            {
                primarySelection = value;
                selectedGroup.Clear();
            }
        }
        private float placementYaw, placementScale = 1f;
        private LotPathDefinition selectedPath;
        private Vector2 dragStart, dragOrigin, dragPosition;
        private bool moving, grid = true, snap = true;
        private LotDefinition playerLot;
        private Action<LotCustomization> savePlayer;
        private UnityAction goBack;
        private bool confirmDiscard;
        private bool PlayerMode => playerLot != null;

        public void Initialize(Font uiFont, Font serif, LotDefinition original, LotCustomization customization,
            Action<LotCustomization> saveCustomization, UnityAction back, string placedLotId)
        {
            font = uiFont;
            library = LotLibrary.Local;
            headingFont = serif ? serif : uiFont;
            catalog = LotAssetCatalog.Load();
            recentAssets.AddRange(PlayerPrefs.GetString(RecentAssetsKey)
                .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Distinct().Take(32));
            recentPathMaterials.AddRange(PlayerPrefs.GetString(RecentPathMaterialsKey)
                .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Distinct().Take(4));
            playerLot = original;
            savePlayer = saveCustomization;
            goBack = back;
            lotOpen = PlayerMode;
            var existingUi = transform.Cast<Transform>().ToArray();
            if (PlayerMode) session.Open(LotCustomizationService.Apply(original, customization, catalog));
            var surface = new GameObject("3D viewport", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            surface.transform.SetParent(transform, false);
            Place(surface.rectTransform, Vector2.zero, Vector2.one, new Vector2(7, 55), new Vector2(-357, -64));
            AddOutline(surface, Stroke);
            viewport = surface.gameObject.AddComponent<LotEditorViewport>();
            viewport.Initialize(surface, Click, BeginMove, PreviewMove, EndMove);
            if (!PlayerMode) viewport.CommitPathWidth = SetSelectedPathWidth;
            viewport.CanMarquee = () => !assetPopup && !terrainMode && !drawingPath && !drawingFence &&
                repeatSource == null && armed == null && !moving;
            viewport.CommitMarquee = ids =>
            {
                selected = null;
                selectedGroup.Clear();
                foreach (var item in session.Lot.objects)
                    if (ids.Contains(item.id) && CanEdit(item))
                    {
                        selected ??= item.id;
                        selectedGroup.Add(item.id);
                    }
                selectedPath = null;
                Refresh();
            };
            viewport.FocusViewport = CloseChoices;
            viewport.PlacedLotId = placedLotId;
            viewport.CommitEntryMarker = CommitEntryMarker;
            viewport.ConfigureFootprintEditing(CommitBuildingFootprint, SnapPoint, () =>
            {
                PrepareFootprintEditing();
                Refresh("Drag inside to move; drag a cyan edge or corner to resize. Esc or click again to deselect.", rebuildPreview: false);
            });

            lotTitle = Label(transform, "", 22, 72, 610, 27);
            lotTitle.font = headingFont;
            lotSummary = Label(transform, "", 24, 104, 620, 16);
            lotSummary.color = new Color32(194, 202, 206, 255);

            var categories = Tray("Categories", PlayerMode ? 22 : 161, 147, 748, 53);
            AddCategory(categories, "", "All assets", LotGlyph.Catalog, 0);
            AddCategory(categories, "Buildings", "Buildings", LotGlyph.House, 1);
            AddCategory(categories, "Trees", "Trees", LotGlyph.Tree, 2);
            AddCategory(categories, "Fences", "Fences", LotGlyph.Fence, 3);
            pathTool = ToolTile(categories, "Paths", LotGlyph.Path, 4, OpenPathShapePicker, "Draw a path or choose a preset");
            textureTool = ToolTile(categories, "Textures", LotGlyph.Textures, 5, OpenGroundTexturePopup,
                "Choose base and overlay textures for the lot");
            textureTool.gameObject.SetActive(!PlayerMode);
            terrainTool = ToolTile(categories, "Terrain", LotGlyph.Grid, 6, SelectTerrain,
                "Select a terrain tile to remove its overlay");
            terrainTool.gameObject.SetActive(!PlayerMode);
            var overlayBadge = Tray("Overlay mode", 22, 255, 412, 33);
            overlayModeLabel = Label(overlayBadge, "", 8, 2, 395, 16);
            overlayModeLabel.color = Gold;
            AddCategory(categories, "Landscaping", "Landscaping", LotGlyph.Landscaping, 7);
            if (!PlayerMode) AddCategory(categories, "Characters", "Characters", LotGlyph.Character, 8);
            AddCategory(categories, LotAssetCatalog.StreetFurniture, "Props", LotGlyph.StreetFurniture, 9);
            AddCategory(categories, LotAssetCatalog.Transport, "Transport", LotGlyph.Transport, 10);
            pathTools = AddImage("Ground path controls", transform, PanelColor).rectTransform;
            Place(pathTools, Vector2.zero, Vector2.zero, new Vector2(22, 121), new Vector2(770, 167));
            AddOutline(pathTools.GetComponent<Image>(), Stroke);
            Label(pathTools, "Width", 8, 5, 49);
            foreach (int meters in LotPathSurface.Widths)
            {
                pathWidthButtons.Add(Control(pathTools, $"{meters} m", 60 + pathWidthButtons.Count * 42, 5, 39,
                    () => { pathWidth = meters; Refresh(rebuildPreview: false); }, description: $"Set path width to {meters} meters"));
            }
            finishPath = Control(pathTools, "Finish", 318, 5, 66, () => FinishGroundPath(false, commit: true),
                description: "Keep the current path (Enter)");
            clearPath = Control(pathTools, "Clear", 388, 5, 66, () => { ClearGroundPath(); Refresh(rebuildPreview: false); },
                description: "Remove the ground path sketch");
            curveDraftCorners = Control(pathTools, "Curve corners", 458, 5, 134,
                () => { curvePath = !curvePath; Refresh(rebuildPreview: false); },
                description: "Toggle rounded corners for the path sketch");
            draftPathUseButton = Control(pathTools, "Pedestrian", 598, 5, 142,
                () =>
                {
                    draftPathUse = NextPathUse(draftPathUse);
                    Refresh(rebuildPreview: false);
                }, description: "Switch between pedestrian and vehicle paths");
            choosePathMaterial = Control(transform, "Select path material", 22, 207, 220, OpenPathMaterialPopup,
                LotGlyph.Path, "Choose a surface for the amber path");
            pathTool.gameObject.SetActive(!PlayerMode);

            chooseFence = Control(transform, "Choose fence for path", 22, 207, 209,
                () => OpenAssetPopup("Fences", "Choose fence for path"), LotGlyph.Fence,
                "Fill the purple path with a fence style");

            var bar = selectionToolbar = Tray("Tools", 648, 147, 385, 141);
            selectTool = Control(bar, "Select", 6, 8, 42, () => { viewport.HandTool = false; armed = null; moving = false; Refresh(); },
                LotGlyph.Select, "Select an object on the lot", true);
            moveTool = Control(bar, "Move", 53, 8, 42, () => { viewport.HandTool = false; armed = null; moving = CanEdit(Selection); Refresh(); },
                LotGlyph.Move, "Move the selected object", true);
            rotateSelectionButton = Control(bar, "Rotate 45°", 100, 8, 42, RotateSelection,
                LotGlyph.Rotate, "Rotate the selected object 45 degrees", true);
            shrinkSelectionButton = Control(bar, "Scale −", 147, 8, 42, () => ChangeObject(item => item.scale = Mathf.Max(.25f, item.scale - .25f)),
                LotGlyph.Shrink, "Decrease the selected object's scale", true);
            growSelectionButton = Control(bar, "Scale +", 194, 8, 42, () => ChangeObject(item => item.scale = Mathf.Min(3f, item.scale + .25f)),
                LotGlyph.Grow, "Increase the selected object's scale", true);
            Control(bar, "Duplicate", 241, 8, 42, Duplicate, LotGlyph.Copy, "Duplicate the selected object", true);
            Control(bar, "Delete", 288, 8, 42, Delete, LotGlyph.Trash, "Delete the selected object (Delete or Backspace)", true);

            scriptButton = Control(bar, "Script", 335, 8, 42, OpenCharacterScript, LotGlyph.Edit,
                "Script · Configure the selected character or vehicle", true);

            if (!PlayerMode) editBuildingButton = Control(bar, "Building Look", 382, 8, 42, OpenBuildingEditor,
                LotGlyph.House, "Building Look · Change colors and signs on the selected building", true);
            varyTreeButton = Control(bar, "Vary when placed: Off", 6, 48, 222,
                () => ChangeObject(item => item.varyTreeOnPlacement = !item.varyTreeOnPlacement),
                description: "Vary this tree’s species, size and rotation when a lot is placed");

            Control(bar, "Ground Level", 236, 48, 140, () =>
            {
                session.Edit(draft => draft.elevation = 0f);
                Refresh("Lot reset to ground level");
            }, description: "Reset the whole lot to ground level, preserving individual object heights");

            Control(bar,"Object −",6,92,84,()=>ChangeObject(item=>item.elevation=Mathf.Max(-20,item.elevation-.25f)),description:"Lower the selected object 0.25 metres");
            Control(bar,"Object +",98,92,84,()=>ChangeObject(item=>item.elevation=Mathf.Min(20,item.elevation+.25f)),description:"Raise the selected object 0.25 metres");
            Control(bar,"Lot −",194,92,84,()=>{session.Edit(draft=>draft.elevation=Mathf.Max(-20,draft.elevation-.25f));Refresh();},description:"Lower the whole lot 0.25 metres");
            Control(bar,"Lot +",286,92,84,()=>{session.Edit(draft=>draft.elevation=Mathf.Min(20,draft.elevation+.25f));Refresh();},description:"Raise the whole lot 0.25 metres");

            pathSelectionToolbar = Tray("Selected path tools", 22, 207, 358, 218);
            Label(pathSelectionToolbar, "Width", 10, 9, 63);
            foreach (int meters in LotPathSurface.Widths)
                selectedPathWidths.Add(Control(pathSelectionToolbar, $"{meters} m", 76 + selectedPathWidths.Count * 45,
                    8, 42, () =>
                    {
                        var path = selectedPath;
                        if (path == null || PlayerMode) return;
                        session.Edit(_ => path.width = meters);
                        Refresh();
                    }, description: $"Set the selected path to {meters} meters wide"));

            Control(pathSelectionToolbar, "Change material", 6, 50, 158,
                () => OpenPathMaterialPopup(selectedPath), LotGlyph.Path, "Choose a new material for the selected path");
            curveSelectedCorners = Control(pathSelectionToolbar, "Curve corners", 170, 50, 134,
                () =>
                {
                    var path = selectedPath;
                    if (path == null || PlayerMode) return;
                    session.Edit(_ => path.curved = !path.curved);
                    Refresh();
                }, description: "Toggle rounded corners for the selected path");
            Control(pathSelectionToolbar, "Delete path", 310, 50, 42, Delete, LotGlyph.Trash,
                "Delete the entire path (Delete or Backspace)", true);
            edgeBlendLabel = Label(pathSelectionToolbar, "Edge Blending", 10, 91, 150, 15);
            var sliderTrack = AddImage("Edge Blending slider", pathSelectionToolbar, ButtonColor);
            At(sliderTrack.rectTransform, 164, 98, 181, 22);
            sliderTrack.raycastTarget = true;
            var slideArea = new GameObject("Handle area", typeof(RectTransform)).GetComponent<RectTransform>();
            slideArea.SetParent(sliderTrack.transform, false);
            Place(slideArea, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            var thumb = AddImage("Handle", slideArea, Gold);
            thumb.rectTransform.sizeDelta = new Vector2(16, 0);
            thumb.rectTransform.anchorMax = Vector2.up;
            edgeBlendSlider = sliderTrack.gameObject.AddComponent<LotEdgeBlendSlider>();
            edgeBlendSlider.targetGraphic = thumb;
            edgeBlendSlider.handleRect = thumb.rectTransform;
            edgeBlendSlider.maxValue = LotPathDefinition.MaxEdgeBlend;
            edgeBlendSlider.wholeNumbers = true;
            edgeBlendSlider.Commit = CommitEdgeBlend;
            edgeBlendSlider.onValueChanged.AddListener(value =>
            {
                if (selectedPath == null) return;
                int blend = (int)value;
                viewport.PreviewPathEdgeBlend(selectedPath, blend);
                edgeBlendLabel.text = $"Edge Blending {blend}%";
                if (!edgeBlendSlider.PointerHeld) CommitEdgeBlend();
            });

            selectedPathUseButton = Control(pathSelectionToolbar, "Pedestrian", 10, 172, 142,
                () =>
                {
                    var path = selectedPath;
                    if (path == null || PlayerMode) return;
                    session.Edit(_ => path.use = NextPathUse(path.use));
                    Refresh();
                }, description: "Switch between pedestrian and vehicle paths");
            flatPathButton = Control(pathSelectionToolbar, "Flat", 10, 132, 74,
                () => SetSelectedPathDepth(LotPathDepth.Flat), description: "Keep the selected path at ground level");
            halfFootPathButton = Control(pathSelectionToolbar, "Sink 0.5 ft", 92, 132, 122,
                () => SetSelectedPathDepth(LotPathDepth.HalfFoot), description: "Show the selected path half a foot below the ground");
            oneFootPathButton = Control(pathSelectionToolbar, "Sink 1 ft", 222, 132, 123,
                () => SetSelectedPathDepth(LotPathDepth.OneFoot), description: "Show the selected path one foot below the ground");
            pathBorderButton = Control(pathSelectionToolbar, "Border: None", 174, 172, 171,
                () => OpenPathAppearancePopup(selectedPath), description: "Choose the sunken path border texture and sides");

            var viewTools = AddImage("Viewport controls", transform, PanelColor).rectTransform;
            Place(viewTools, Vector2.zero, Vector2.zero, new Vector2(22, 69), new Vector2(1100, 115));
            AddOutline(viewTools.GetComponent<Image>(), Stroke);
            gridLabel = Control(viewTools, "Grid: On", 5, 5, 104, () => { grid = !grid; Refresh(); },
                LotGlyph.Grid, "Show or hide the lot and drafting grids").GetComponentInChildren<Text>();
            snapLabel = Control(viewTools, "Snap: On", 115, 5, 105, () => { snap = !snap; Refresh(); },
                LotGlyph.Snap, "Toggle snapping to one-meter increments").GetComponentInChildren<Text>();
            Control(viewTools, "Top / Iso", 226, 5, 115, viewport.TopDown, LotGlyph.View, "Switch between top-down and isometric views");
            Button lighting = null;
            lighting = Control(viewTools, viewport.PreviewTime.ToString(), 347, 5, 89, () =>
            {
                viewport.CyclePreviewTime();
                lighting.GetComponentInChildren<Text>().text = viewport.PreviewTime.ToString();
            }, description: "Cycle the district lighting presets in the lot preview");
            Control(viewTools, "1.75 m person", 627, 5, 130, viewport.ToggleScaleFigure,
                description: "Show a human outline. Click the lot to move it.");
            Button animation = null;
            animation = Control(viewTools, "Suspend animation", 442, 5, 179, () =>
            {
                bool paused = viewport.ToggleAnimations();
                animation.GetComponentInChildren<Text>().text = paused ? "Resume animation" : "Suspend animation";
                MarkActive(animation, paused);
            }, description: "Pause or resume animations in the lot preview");

            handTool = Control(viewTools, "Pan: Off", 764, 5, 130, ToggleHandTool, LotGlyph.Hand,
                "Pan view · Drag up, down or sideways; arrow keys also pan. The lot stays unchanged.");
            Control(viewTools, "Reset view", 900, 5, 130, viewport.ResetOrbit, description: "Center the lot and reset its inspection view");


            growthPreviewTools = AddImage("Growable building preview", transform, PanelColor).rectTransform;
            Place(growthPreviewTools, Vector2.zero, Vector2.zero, new Vector2(22, 121), new Vector2(632, 167));
            AddOutline(growthPreviewTools.GetComponent<Image>(), Stroke);
            previousGrowthPreview = Control(growthPreviewTools, "←", 5, 5, 38, () => CycleGrowthPreview(-1),
                description: "Previous eligible building");
            nextGrowthPreview = Control(growthPreviewTools, "→", 289, 5, 38, () => CycleGrowthPreview(1),
                description: "Next eligible building");
            growthPreviewLabel = Label(growthPreviewTools, "Preview building", 49, 2, 196, 15);
            At(growthPreviewLabel.rectTransform, 49, 2, 196, 42);
            growthPreviewLabel.alignment = TextAnchor.MiddleCenter;
            removeGrowthBuilding = Control(growthPreviewTools, "Remove preview building", 249, 5, 36,
                () => RemoveGrowthPreview(), LotGlyph.Trash, "Remove this building from the lot’s growable options", true);
            rotateGrowthBuilding = Control(growthPreviewTools, "Rotate building", 331, 5, 114,
                RotateGrowthBuilding, description: "Rotate to the next angle that fits the growable building slot");

            Control(growthPreviewTools, "Edit footprint", 451, 5, 155, () =>
            {
                PrepareFootprintEditing();
                Refresh("Click the cyan outline, then drag its handles to resize.");
                viewport.SelectBuildingFootprint();
            });

            var inspectorPanel = AddImage("Lot inspector", transform, PanelColor);
            var inspectorViewport = inspectorPanel.rectTransform;
            Place(inspectorViewport, Vector2.right, Vector2.one, new Vector2(-350, 55), new Vector2(-7, -64));
            AddOutline(inspectorPanel, Stroke);
            inspectorPanel.gameObject.AddComponent<RectMask2D>();
            var inspectorScroll = inspectorPanel.gameObject.AddComponent<ScrollRect>();
            inspectorScroll.viewport = inspectorViewport;
            inspectorScroll.horizontal = false;
            inspectorScroll.movementType = ScrollRect.MovementType.Clamped;
            inspectorScroll.scrollSensitivity = 28;
            inspector = new GameObject("Inspector contents", typeof(RectTransform)).GetComponent<RectTransform>();
            inspector.SetParent(inspectorViewport, false);
            inspector.pivot = Vector2.up;
            Place(inspector, Vector2.up, Vector2.one, new Vector2(0, -740), Vector2.zero);
            inspectorScroll.content = inspector;
            Section(inspector, PlayerMode ? "Player Mode" : "Single Building Lot", 14);
            inspectorHeading = inspector.GetComponentsInChildren<Text>().First(text => text.text == "›   " + (PlayerMode ? "Player Mode" : "Single Building Lot"));
            Label(inspector, "Lot name", 20, 58, 85, 16);
            nameField = Field(inspector, "Lot name", 110, 58, 217);
            nameField.gameObject.name = "Lot name input";
            AddGlyph(nameField.transform, LotGlyph.Edit, 190, 9, 18);
            nameField.textComponent.rectTransform.offsetMax = new Vector2(-35, 0);
            nameField.characterLimit = 80;
            nameField.onEndEdit.AddListener(value =>
            {
                if (!PlayerMode && !string.IsNullOrWhiteSpace(value)) session.Edit(lot => lot.name = value.Trim());
                Refresh();
            });
            costField = CostField("Cost", 15, (lot, value) => lot.cost = value);
            monthlyCostField = CostField("Monthly cost", 176, (lot, value) => lot.monthlyCost = value);
            lotCategory = LotChoice("Category", 174, () =>
                ShowLotChoices("Category", 210, LotClassification.Categories.Select(item => (item.id, item.name)),
                    (lot, value) =>
                    {
                        if (LotClassification.FindCategory(lot.category)?.id == value || lot.category == value) return;
                        lot.category = value;
                        lot.subcategory = "";
                        if (value == "industrial")
                        {
                            lot.zoningLayout = default;
                            if (lot.type == LotType.Zoning) lot.type = LotType.Playable;
                        }
                    }), out lotCategoryLabel);
            lotSubcategory = LotChoice("Subcategory", 212, () =>
                ShowLotChoices("Subcategory", 248, LotClassification.ForCategory(session.Lot.category).Select(item => (item.id, item.name)),
                    (lot, value) => lot.subcategory = value), out lotSubcategoryLabel);
            lotWealth = LotChoice("Wealth Level", 250, () =>
                ShowLotChoices("Wealth Level", 286,
                    new[] { ("Low", "$"), ("Medium", "$$"), ("High", "$$$") },
                    (lot, value) => lot.wealth = Enum.Parse<LotWealth>(value)), out lotWealthLabel);
            lotEra = LotChoice("First era", 288, () =>
                ShowLotChoices("First era", 324, CityForgeTimeline.Eras.Select(era => (era.id, era.Name)),
                    (lot, value) =>
                    {
                        lot.firstEraId = value;
                        lot.firstEraYear = CityForgeTimeline.Find(value)?.FirstYear ?? 0;
                    }),
                out lotEraLabel);
            Section(inspector, "Lot Dimensions", 330);
            Label(inspector, "Width (tiles)", 20, 366, 150);
            Label(inspector, "Length (tiles)", 20, 405, 150);
            width = Control(inspector, "Width dropdown", 190, 366, 137, () => ShowSizes(true)).GetComponentInChildren<Text>();
            length = Control(inspector, "Length dropdown", 190, 405, 137, () => ShowSizes(false)).GetComponentInChildren<Text>();
            nameField.interactable = !PlayerMode;
            width.GetComponentInParent<Button>().interactable = !PlayerMode;
            length.GetComponentInParent<Button>().interactable = !PlayerMode;
            Section(inspector, "Selection", 445);
            selectedLabel = Label(inspector, "", 20, 482, 308);
            if (!PlayerMode) buildingPropertiesButton = Control(inspector, "Properties…", 213, 482, 114, () =>
            {
                var asset = Selection == null ? null : catalog.Find(Selection.assetId);
                if (asset?.category == "Buildings") OpenBuildingProperties(asset, () => Refresh());
            }, description: "Edit this building’s catalog properties and placement defaults");
            Section(inspector, "Asset Catalog", 527);
            Control(inspector, "Browse assets…", 15, 571, 312, () => OpenAssetPopup("", "All assets"),
                LotGlyph.Catalog, "Open the searchable asset picker");

            if (!PlayerMode)
                Control(inspector, "Requirements & Bonus…", 15, 613, 202, OpenCapitalSettings,
                    description: "Set site requirements and a capital bonus for this lot");

            if (!PlayerMode)
                Control(inspector, "Lot role…", 225, 613, 102, OpenDeliverySettings);

            if (!PlayerMode)
                waterfrontRowsLabel = Control(inspector, "Waterfront rows", 15, 655, 150, OpenWaterfrontRows,
                    description: "Set how many blue rows at the water-facing edge may extend over water").GetComponentInChildren<Text>();
            if (!PlayerMode)
                Control(inspector, "Street frontage…", 177, 655, 150, OpenStreetFrontage,
                    description: "Choose the front and any side street for this lot");
            if (!PlayerMode)
                growableLayoutButton = Control(inspector, "Growable layout…", 15, 697, 150, OpenZoningLayout,
                    description: "Set zone, density, wealth, building slot and entrances");
            if (!PlayerMode)
                lotGroundButton = Control(inspector, "Lot ground…", 177, 697, 150, OpenLotGround);
            if(!PlayerMode)Control(inspector,"Terrain: slope / level…",15,739,312,OpenLotTerrainChoice,
                description:"Keep the original terrain slope or opt into a level platform and retaining walls. Applies to this lot and its growable instances.");
            terrainInspector = AddImage("Terrain tile menu", inspector, ButtonColor).rectTransform;
            At(terrainInspector, 15, PlayerMode ? 621 : 784, 312, 110);
            AddOutline(terrainInspector.GetComponent<Image>(), Stroke);
            Label(terrainInspector, "Overlay orientation", 10, 3, 290, 18).font = headingFont;
            terrainTileLabel = Label(terrainInspector, "", 10, 28, 290, 14);
            rotateOverlayLeft = Control(terrainInspector, "Rotate left 90°", 9, 62, 142,
                () => RotateOverlay(-1), description: "Rotate the selected tile's overlay counterclockwise");
            rotateOverlayRight = Control(terrainInspector, "Rotate right 90°", 158, 62, 145,
                () => RotateOverlay(1), description: "Rotate the selected tile's overlay clockwise");

            foreach (RectTransform child in inspector) inspectorBaseY[child] = child.anchoredPosition.y;

            if (!PlayerMode)
            {
                lotTypeChoices = new GameObject("New lot type choices", typeof(RectTransform)).GetComponent<RectTransform>();
                lotTypeChoices.SetParent(inspectorViewport, false);
                Place(lotTypeChoices, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Control(lotTypeChoices, "Growable Lot", 20, 28, 303, () => OpenZoningLayout());
                var growableBlurb = Label(lotTypeChoices, "Create a lot that develops with zoning. Set its building footprint and choose which buildings can grow here.", 24, 78, 295, 17);
                At(growableBlurb.rectTransform, 24, 78, 295, 110);
                growableBlurb.horizontalOverflow = HorizontalWrapMode.Wrap;
                Control(lotTypeChoices, "Single Building Lot", 20, 220, 303, () =>
                {
                    choosingNewLotType = false;
                    Refresh();
                });
                var singleBlurb = Label(lotTypeChoices, "Create a fixed lot with the building and details you place. Set its name, category, costs and dimensions.", 24, 270, 295, 17);
                At(singleBlurb.rectTransform, 24, 270, 295, 110);
                singleBlurb.horizontalOverflow = HorizontalWrapMode.Wrap;
                lotTypeChoices.gameObject.SetActive(false);
            }

            var footer = AddImage("Status bar", transform, PanelColor).rectTransform;
            Place(footer, Vector2.zero, Vector2.right, new Vector2(7, 5), new Vector2(-7, 50));
            Control(footer, "Era appearance…", 410, 3, 180, OpenEraAppearance);
            undo = Control(footer, "Undo", 8, 3, 72, () => { session.Undo(); Refresh(); }, LotGlyph.Undo, "Undo the last lot edit");
            redo = Control(footer, "Redo", 88, 3, 72, () => { session.Redo(); Refresh(); }, LotGlyph.Redo, "Redo the last undone lot edit");
            if (PlayerMode)
            {
                Control(footer, "Cancel", 168, 3, 72, () => goBack());
                Control(footer, "Reset", 248, 3, 86, ResetCosmetics);
            }
            else
            {
                Control(footer, "Templates", 248, 3, 99, () => OpenSavedLots(LotType.Template),
                    description: "Browse, load, or delete lot templates");
                Control(footer, "Rotate Lot", 355, 3, 42, RotateLot, LotGlyph.RotateLot, "Rotate Lot", iconOnly: true);
                var saveTemplate = Control(footer, "Save as Template", 0, 4, 152, () => Save(LotType.Template),
                    description: "Save this layout as a reusable template");
                PinRight((RectTransform)saveTemplate.transform, 133, 152);
            }
            saveLot = Control(footer, PlayerMode ? "Apply" : "Save Lot", 0, 4, 118, () => Save(!PlayerMode && session.Lot.zoningLayout.Configured ? LotType.Zoning : LotType.Playable), LotGlyph.Save,
                PlayerMode ? "Apply landscaping to this lot" : "Save this lot to the library");
            PinRight((RectTransform)saveLot.transform, 7, 118);
            var validate = Control(footer, "Validate", 0, 4, 103,
                () => Refresh(Validate() ?? "No validation issues."), LotGlyph.Check, "Check asset references and lot boundaries");
            int saveSpace = PlayerMode ? 0 : 160;
            PinRight((RectTransform)validate.transform, 133 + saveSpace, 103);
            validation = Label(footer, "", 0, 4, 170, 15);
            PinRight(validation.rectTransform, 247 + saveSpace, 170);
            int statusLeft = 625;
            status = Label(footer, "", statusLeft, 4, 710, 15);
            Place(status.rectTransform, Vector2.up, Vector2.one, new Vector2(statusLeft, -40), new Vector2(-430 - saveSpace, -4));
            status.horizontalOverflow = HorizontalWrapMode.Wrap;

            var bubble = AddImage("Tool description", transform, new Color32(9, 17, 24, 255));
            AddOutline(bubble, Stroke);
            tooltip = AddText("Description", bubble.transform, "", font, 16, TextAnchor.MiddleCenter);
            Place(tooltip.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            bubble.gameObject.SetActive(false);
            if (!PlayerMode)
            {
                editingUi = transform.Cast<Transform>().Except(existingUi).Select(child => child.gameObject).ToArray();
                var files = Tray("Lot files", 22, 147, 139, 53);
                ToolTile(files, "New", LotGlyph.Edit, 0, NewLot, "Start a new lot");
                ToolTile(files, "Open", LotGlyph.Open, 1, () => OpenSavedLots(LotType.Playable), "Open the lot library");
                foreach (var panel in editingUi) panel.SetActive(false);
            }
            Refresh();
        }

        public void CancelInteraction()
        {
            if (assetPopup)
            {
                CloseAssetPopup();
                if (drawingFence || fencePath.Finished || drawingPath || groundPath.Finished)
                {
                    ClearFencePath();
                    ClearGroundPath();
                    Refresh();
                }
                return;
            }
            if (choices)
            {
                CloseChoices();
                return;
            }
            if (pickingLotEntrance)
            {
                pickingLotEntrance = false;
                Refresh();
                return;
            }
            if (repeatSource != null)
            {
                ClearRepeat();
                Refresh(rebuildPreview: false);
                return;
            }
            if (terrainMode)
            {
                StopOverlay();
                Refresh();
                return;
            }
            if (drawingPath || groundPath.Finished)
            {
                ClearGroundPath();
                Refresh();
                return;
            }
            if (drawingFence)
            {
                ClearFencePath();
                Refresh();
                return;
            }
            if (selectedPath == null && fencePath.Finished)
            {
                ClearFencePath();
                Refresh();
                return;
            }
            if (viewport && viewport.DeselectBuildingFootprint())
            {
                Refresh(rebuildPreview: false);
                return;
            }
            if (selected == null && selectedPath == null && armed == null && !moving) return;
            selected = null;
            selectedPath = null;
            dragged = null;
            armed = null;
            moving = false;
            Refresh();
        }

        public void RequestBack()
        {
            if (assetPopup)
            {
                CloseAssetPopup();
                return;
            }
            if (choices)
            {
                CloseChoices();
                return;
            }
            if (HasUnfinishedLot && !confirmDiscard)
            {
                Refresh("Unsaved changes. Use Back again to discard them.");
                confirmDiscard = true;
                return;
            }
            goBack();
        }

        private void Update()
        {
            if (districtTreeSelection != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseAssetPopup();
                return;
            }
            if (viewport && viewport.TexturePainting) return;
            var active = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (Input.GetKeyDown(KeyCode.Tab) && EventSystem.current)
            {
                var controls = GetComponentsInChildren<Selectable>().Where(control => control.IsInteractable() &&
                    (!choices || control.transform.IsChildOf(choices.transform)) &&
                    (!assetPopup || control.transform.IsChildOf(assetPopup.transform))).ToArray();
                if (controls.Length != 0)
                {
                    int index = Array.FindIndex(controls, control => control.gameObject == active);
                    bool backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    int next = index < 0 ? (backwards ? controls.Length - 1 : 0) :
                        (index + (backwards ? -1 : 1) + controls.Length) % controls.Length;
                    EventSystem.current.SetSelectedGameObject(controls[next].gameObject);
                }
                return;
            }
            if (!lotOpen || assetPopup || dragged != null || overlayStroke.Count != 0 || active && active.GetComponent<InputField>()) return;
            if (pendingPathShape > 0)
            {
                if (viewport.TryGetGuidePoint(out var center)) MakePathPreset(presetPreview, SnapPoint(center));
                else presetPreview.Clear();
            }
            if (!choices && Input.GetKeyDown(KeyCode.H))
            {
                viewport.ToggleHiddenItem(selected);
                return;
            }
            if (!choices && viewport.HandTool && viewport.PanWithArrows()) return;
            if (!choices)
            {
                if (Input.GetKeyDown(KeyCode.Home) || ShiftHeld && Input.GetKeyDown(KeyCode.Alpha0))
                {
                    viewport.ResetOrbit();
                    return;
                }
                if (ShiftHeld && viewport.OrbitWithArrows()) return;
                if (Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.Equals) ||
                    Input.GetKeyDown(KeyCode.KeypadPlus))
                    viewport.ZoomBy(1);
                else if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
                    viewport.ZoomBy(-1);
            }
            if (!choices && !terrainMode && !drawingPath && !drawingFence && repeatSource == null &&
                armed == null && CanEdit(Selection) && NudgeSelection()) return;
            if (!choices && Input.GetKeyDown(KeyCode.R))
            {
                if (repeatSource != null)
                {
                    ClearRepeat();
                    Refresh(rebuildPreview: false);
                    return;
                }
                if (CanRotatePlacement(ArmedPreviewAsset))
                {
                    placementYaw = (placementYaw + 45f) % 360f;
                    Refresh(rebuildPreview: false);
                }
                else if (armed == null && !moving && !terrainMode && !drawingFence && !drawingPath &&
                    !fencePath.Finished && !groundPath.Finished && selectedGroup.Count == 0 &&
                    Selection is { } source && CanEdit(source))
                {
                    if (repeatPath.TryAdd(source.position))
                    {
                        repeatSource = source;
                        viewport.ShowRepeatPath(repeatPath, SnapPoint);
                        Refresh(rebuildPreview: false);
                    }
                    return;
                }
            }
            if (drawingPath && !choices)
            {
                if (Input.GetKeyDown(KeyCode.Backspace))
                {
                    groundPath.Undo();
                    Refresh(rebuildPreview: false);
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    FinishGroundPath(false, commit: true);
                    return;
                }
            }
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (!choices && drawingFence && enter)
            {
                if (fencePath.Points.Count < 2)
                    Refresh("Add at least two fence markers.", rebuildPreview: false);
                else
                {
                    if (active && EventSystem.current)
                        EventSystem.current.SetSelectedGameObject(null);
                    FinishFencePath(false);
                    if (fencePath.Finished) OpenAssetPopup("Fences", "Choose fence for path");
                }
                return;
            }
            if (repeatSource != null)
            {
                if (enter)
                {
                    if (active && EventSystem.current)
                        EventSystem.current.SetSelectedGameObject(null);
                    if (viewport.TryGetGuidePoint(out var destination))
                        RepeatAsset(SnapPoint(destination));
                    else Refresh("Point at the end of the row before pressing Enter.", rebuildPreview: false);
                }
                return;
            }
            if (!choices && !drawingPath && !drawingFence && !fencePath.Finished &&
                !groundPath.Finished && !terrainMode && !pickingLotEntrance && armed == null &&
                !moving && selected == null && selectedPath == null &&
                Input.GetKeyDown(KeyCode.Delete) && RemoveGrowthPreview())
                return;

            if (drawingFence && Input.GetKeyDown(KeyCode.Backspace))
            {
                fencePath.Undo();
                return;
            }
            if (!drawingPath && !drawingFence && !choices &&
                (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)))
            {
                Delete();
                return;
            }
            if (!(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                  Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand))) return;
            if (!choices && !terrainMode && !drawingPath && !drawingFence && repeatSource == null)
            {
                if (Input.GetKeyDown(KeyCode.C))
                {
                    var items = SelectedAssets().Where(CanEdit).ToArray();
                    if (items.Length != 0)
                    {
                        clipboard = items.Select(item => CopyAsset(item, item.position)).ToArray();
                        Refresh($"Copied {items.Length} {(items.Length == 1 ? "asset" : "assets")}.", rebuildPreview: false);
                    }
                    return;
                }
                if (Input.GetKeyDown(KeyCode.V))
                {
                    if (viewport.TryGetGuidePoint(out var cursor))
                        PasteAssets(clipboard, SnapPoint(cursor));
                    else Refresh("Move the pointer over the lot to paste.", rebuildPreview: false);
                    return;
                }
            }
            if (Input.GetKeyDown(KeyCode.S)) Save(session.Lot.type);
            if (Input.GetKeyDown(KeyCode.Z))
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) session.Redo();
                else session.Undo();
                Refresh();
            }
        }

        private void ResetCosmetics()
        {
            var original = LotDefinition.Parse(JsonUtility.ToJson(playerLot));
            session.Edit(lot => lot.objects = original.objects);
            selected = armed = null;
            Refresh();
        }

        private bool CanEdit(LotObjectDefinition item)
        {
            return item != null && (!PlayerMode || LotCustomizationService.IsCosmetic(catalog, item.assetId));
        }

        private Button LotChoice(string label, float y, Action open, out Text value)
        {
            var caption = Label(inspector, label, 20, y, 116, 15);
            if (label == "First era") lotEraCaption = caption;
            var button = Control(inspector, label + " dropdown", 140, y, 187, open,
                description: "Choose the lot's " + label.ToLowerInvariant());
            value = button.GetComponentInChildren<Text>();
            return button;
        }

        private void ShowLotChoices(string label, float y, IEnumerable<(string id, string name)> values, Action<LotDefinition, string> edit,
            bool rebuildPreview = false)
        {
            if (PlayerMode) return;
            if (session.Lot.zoningLayout.Configured) y = label == "First era" ? 184 : y + 96;
            string name = label + " choices";
            bool wasOpen = choices && choices.name == name;
            CloseChoices();
            if (wasOpen) return;
            var options = (label == "Wealth Level"
                ? values : values.Prepend((id: "", name: "Unspecified"))).ToArray();
            var popup = AddImage(name, inspector, new Color32(27, 41, 53, 255));
            popup.raycastTarget = true;
            choices = popup.gameObject;
            float height = options.Length * 38 + 8;
            At(popup.rectTransform, 140, y, 187, Mathf.Min(height, 312));
            AddOutline(popup, Gold);
            inspector.sizeDelta = new Vector2(0, Mathf.Max(inspector.sizeDelta.y, y + Mathf.Min(height, 312) + 10));
            var list = popup.rectTransform;
            if (height > 312)
            {
                popup.gameObject.AddComponent<RectMask2D>();
                var scroll = popup.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.viewport = popup.rectTransform;
                list = AddImage("Choices", popup.transform, Color.clear).rectTransform;
                list.pivot = Vector2.up;
                Place(list, Vector2.up, Vector2.one, new Vector2(0, -height), Vector2.zero);
                scroll.content = list;
            }
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                Control(list, option.name, 4, 4 + i * 38, 179,
                    () =>
                    {
                        session.Edit(lot => edit(lot, option.id));
                        CloseChoices();
                        Refresh(rebuildPreview: rebuildPreview);
                    });
            }
        }

        private void ShowSizes(bool changeWidth)
        {
            bool wasOpen = choices && choices.name == (changeWidth ? "Width choices" : "Length choices");
            CloseChoices();
            if (wasOpen) return;
            var popup = AddImage(changeWidth ? "Width choices" : "Length choices", inspector,
                new Color32(27, 41, 53, 255));
            popup.raycastTarget = true;
            choices = popup.gameObject;
            At(popup.rectTransform, 15, changeWidth ? 406 : 445, 312, 174);
            AddOutline(popup, Gold);
            for (int i = 1; i <= LotDefinition.MaxTiles; i++)
            {
                int value = i;
                Control(popup.rectTransform, value.ToString(), 5 + (i - 1) % 8 * 38, 5 + (i - 1) / 8 * 41, 35,
                    () =>
                    {
                        session.Edit(lot =>
                        {
                            if (changeWidth) lot.width = value;
                            else lot.length = value;
                            lot.waterfrontRows = Mathf.Min(lot.waterfrontRows, lot.WaterfrontDepth - 1);
                        });
                        CloseChoices();
                        Refresh();
                    });
            }
        }

        private void RotateLot()
        {
            if (PlayerMode || assetPopup) return;
            if (drawingPath || drawingFence || groundPath.Finished || fencePath.Finished)
            {
                Refresh("Finish or clear the current sketch before rotating the lot.", rebuildPreview: false);
                return;
            }
            CloseChoices();
            StopOverlay();
            session.Edit(lot => lot.RotateClockwise());
            Refresh("Lot rotated 90° clockwise.");
        }

        private void SeedBuildingFootprint(Vector2 point, LotAssetCatalogEntry asset)
        {
            var lot = session.Lot;
            var layout = lot.zoningLayout;
            if (!asset.CanPreviewGrowable(layout.zone, layout.wealth, lot.firstEraId))
            {
                Refresh("Choose a building matching this growable lot's era, zone and wealth.", rebuildPreview: false);
                return;
            }
            var building = new LotObjectDefinition
            {
                assetId = asset.id, position = SnapPoint(point), yaw = placementYaw, scale = placementScale
            };
            if(layout.buildingRow){armed=null;rowPreviewVisible=true;Refresh("Use building choices to edit the row pool; the footprint stays empty.");return;}
            var next = layout.SeedBuilding(building, asset);
            var problem = next.FitProblem(lot);
            if (problem == null && SlotOverlapsBuilding(lot, next))
                problem = "Keep the building footprint clear of fixed buildings.";
            if (problem != null)
            {
                Refresh(problem, rebuildPreview: false);
                return;
            }
            session.Edit(draft => draft.zoningLayout = next);
            selected = null;
            selectedGroup.Clear();
            selectedPath = null;
            armed = null;
            RememberAsset(asset.id);
            Refresh($"Footprint sized to {asset.label} · {next.buildingSize.x:0.##} × {next.buildingSize.y:0.##} m.");
        }

        private void CommitBuildingFootprint(Rect bounds)
        {
            var layout = session.Lot.zoningLayout;
            if (bounds == layout.BuildingSlot)
            {
                Refresh();
                return;
            }
            var offset = bounds.center - layout.buildingCenter;
            layout.buildingCenter = bounds.center;
            layout.buildingSize = bounds.size;
            if (layout.hasEntrance)
            {
                var entrance = layout.entrance + offset;
                if (layout.buildingRow)
                {
                    int turn = (int)layout.frontage;
                    var before = LotGroundOverlay.QuarterTurn(session.Lot.zoningLayout.BuildingSlot, -turn);
                    var after = LotGroundOverlay.QuarterTurn(bounds, -turn);
                    var original = LotGroundOverlay.QuarterTurn(session.Lot.zoningLayout.entrance, -turn);
                    var local = LotGroundOverlay.QuarterTurn(entrance, -turn);
                    local.y = Mathf.Clamp(after.yMin + original.y - before.yMin, after.yMin, after.yMax);
                    entrance = LotGroundOverlay.QuarterTurn(local, turn);
                }
                layout.entrance = new Vector2(Mathf.Clamp(entrance.x, bounds.xMin, bounds.xMax),
                    Mathf.Clamp(entrance.y, bounds.yMin, bounds.yMax));
            }
            var problem = layout.FitProblem(session.Lot);
            if (problem == null && SlotOverlapsBuilding(session.Lot, layout))
                problem = "Keep the building footprint clear of fixed buildings.";
            if (problem != null)
            {
                Refresh(problem);
                return;
            }
            session.Edit(lot => lot.zoningLayout = layout);
            Refresh("Building footprint updated.");
        }

        private void OpenLotTerrainChoice()
        {
            if(PlayerMode||assetPopup)return;
            var frame=CreateModal("Lot terrain",560,260);
            Label(frame,"Applies when this lot is plopped or grows in a zone.",20,58,520,17);
            Label(frame,"Existing lots follow the slope unless you choose to level them.",20,88,520,16);
            var slope=Control(frame,"Follow ground slope",20,136,250,()=>{session.Edit(l=>l.levelLot=false);CloseAssetPopup();});
            var level=Control(frame,"Level lot",290,136,250,()=>{session.Edit(l=>l.levelLot=true);CloseAssetPopup();});
            MarkActive(slope,!session.Lot.levelLot);MarkActive(level,session.Lot.levelLot);
        }

        private void OpenLotGround()
        {
            if (PlayerMode || assetPopup) return;
            CloseChoices();
            var lot = session.Lot;
            var settings = lot.residentialGround;
            string era = ResidentialGround.LotEra(lot);
            var library = ResidentialGround.FindLibrary(lot, era);
            var variants = library?.variations ?? Array.Empty<ResidentialGround.Variation>();
            var frame = CreateModal("Lot ground", 560, 440 + variants.Length * 30);
            if (library == null)
            {
                Label(frame, "Choose a supported wealth and era in the lot settings.",
                    20, 62, 520, 17);
                return;
            }

            bool industrial = LotClassification.FindCategory(lot.category)?.id == "industrial";
            string groundUse = industrial ? "Industrial · ground appearance" : lot.zoningLayout.Label;
            Label(frame, $"{groundUse} · {CityForgeTimeline.Find(era)?.Name}", 20, 48, 520, 18);
            var enabled = Checkbox(frame, "Overlay enabled", "Enable lot ground", 20, 76, 520,
                settings.mode != ResidentialGroundMode.Disabled);
            var debug = Checkbox(frame, "Show footprint", "Show footprint and texture ID", 20, 108, 520,
                viewport.ShowResidentialGroundFootprint);
            string selectedId = ResidentialGround.TrySelect(lot, lot.id, era, out var selection)
                ? selection.Variation.id : "none";
            Label(frame, $"Current preview · {selectedId}", 20, 145, 520, 16);
            var treatment = Menu("Treatment", 177, new[] { "Automatic treatment", industrial ? "Industrial wear" : lot.zoningLayout.zone == TownZone.Commercial1 ? "Commercial wear" : "Residential wear" },
                string.IsNullOrEmpty(settings.category) ? 0 : 1);
            var fixedChoice = Menu("Variation", 216, variants.Select(variant => variant.label).Prepend("Automatic variation"),
                Array.FindIndex(variants, variant => variant.id == settings.fixedVariation) + 1);
            var rotation = Menu("Rotation", 255, new[] { "Automatic rotation and mirroring", "0°", "90°", "180°", "270°" },
                settings.overrideRotation ? settings.rotation + 1 : 0);
            Label(frame, "Blend strength (%) · blank uses library default", 20, 294, 365, 16);
            var strength = Field(frame, "Blend strength", 390, 294, 150);
            strength.contentType = InputField.ContentType.IntegerNumber;
            if (settings.overrideStrength) strength.SetTextWithoutNotify(Mathf.RoundToInt(settings.strength * 100).ToString());
            Label(frame, "Allowed automatic variations", 20, 335, 520, 16);
            var allowed = variants.Select((variant, index) => Checkbox(frame, variant.id, variant.label, 20,
                360 + index * 30, 520, settings.allowedVariations == null || settings.allowedVariations.Length == 0 ||
                Array.IndexOf(settings.allowedVariations, variant.id) >= 0)).ToArray();
            int bottom = 360 + variants.Length * 30;
            var message = Label(frame, "", 20, bottom + 4, 520, 16);
            Control(frame, "Apply", 390, bottom + 34, 150, () =>
            {
                bool customStrength = !string.IsNullOrWhiteSpace(strength.text);
                int percent = 0;
                if (customStrength && (!int.TryParse(strength.text, out percent) || percent < 0 || percent > 100))
                {
                    message.text = "Enter a blend strength from 0 to 100.";
                    return;
                }
                var allowedIds = variants.Where((_, index) => allowed[index].isOn).Select(variant => variant.id).ToArray();
                if (enabled.isOn && fixedChoice.value == 0 && allowedIds.Length == 0)
                {
                    message.text = "Allow at least one variation for automatic selection.";
                    return;
                }
                session.Edit(definition => definition.residentialGround = new ResidentialGroundSettings
                {
                    mode = enabled.isOn ? ResidentialGroundMode.Automatic : ResidentialGroundMode.Disabled,
                    category = treatment.value == 0 ? "" : library.category,
                    fixedVariation = fixedChoice.value == 0 ? "" : variants[fixedChoice.value - 1].id,
                    allowedVariations = allowedIds.Length == variants.Length ? null : allowedIds,
                    overrideRotation = rotation.value > 0,
                    rotation = Mathf.Max(0, rotation.value - 1),
                    overrideStrength = customStrength,
                    strength = percent / 100f
                });
                viewport.ShowResidentialGroundFootprint = debug.isOn;
                CloseAssetPopup();
                Refresh();
            }, LotGlyph.Check);

            Dropdown Menu(string name, int y, IEnumerable<string> options, int selected)
            {
                var menu = DefaultControls.CreateDropdown(new DefaultControls.Resources());
                menu.name = name;
                menu.transform.SetParent(frame, false);
                At((RectTransform)menu.transform, 20, y, 520, 33);
                foreach (var label in menu.GetComponentsInChildren<Text>(true)) label.font = font;
                var dropdown = menu.GetComponent<Dropdown>();
                dropdown.ClearOptions();
                dropdown.AddOptions(options.ToList());
                dropdown.SetValueWithoutNotify(selected);
                return dropdown;
            }
        }

        private void OpenStreetFrontage()
        {
            if (assetPopup || PlayerMode) return;
            CloseChoices();
            var frame = CreateModal("Street frontage", 560, 245);
            Label(frame, "Left and right are as seen from the street, looking at the lot.", 20, 56, 520, 16);
            var selected = session.Lot.streetFrontage;
            var front = session.Lot.zoningLayout.frontage;
            var labels = new[] { "Front only", "Left corner", "Right corner" };
            var buttons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var choice = (LotStreetFrontage)i;
                buttons[i] = Control(frame, labels[i], 20 + i * 174, 90, 165, () =>
                {
                    selected = choice;
                    for (int j = 0; j < buttons.Length; j++) MarkActive(buttons[j], j == (int)selected);
                });
                MarkActive(buttons[i], choice == selected);
            }
            Label(frame, "Primary street edge", 20, 145, 260, 16);
            var edge = Control(frame, front.ToString(), 289, 140, 251, () => { });
            edge.onClick.AddListener(() =>
            {
                front = (LotFrontage)(((int)front + 1) % 4);
                edge.GetComponentInChildren<Text>().text = front.ToString();
            });
            Control(frame, "Apply", 395, 190, 145, () =>
            {
                session.Edit(lot =>
                {
                    lot.streetFrontage = selected;
                    lot.zoningLayout.frontage = front;
                });
                CloseAssetPopup();
            }, LotGlyph.Check);
        }

        private void OpenGrowthBuildingChoices()
        {
            var lot = session.Lot;
            var layout = lot.zoningLayout;
            var era = CityForgeTimeline.Eras.FirstOrDefault(period => period.id == lot.firstEraId);
            if (!layout.Configured || era == null) return;

            const int modalWidth = 990;
            const int modalHeight = 855;
            const int rowWidth = modalWidth - 52;
            const int rowHeight = 68;
            const int previewSize = 56;
            var frame = CreateModal("Choose which buildings can be placed here", modalWidth, modalHeight);
            string use = (int)layout.zone <= 3 ? "Residential" : (int)layout.zone <= 6 ? "Commercial" : "Industrial";
            Label(frame, $"{era.Name} / {use} / {layout.Label}", 20, 57, modalWidth - 40, 18);
            var eligible = catalog ? catalog.entries
                .Where(asset => asset != null && asset.CanPreviewGrowable(layout.zone, layout.wealth, era.id))
                .OrderBy(asset => asset.label, StringComparer.OrdinalIgnoreCase).ToArray()
                : Array.Empty<LotAssetCatalogEntry>();
            var fit = eligible.ToDictionary(asset => asset.id,
                asset => LotGrowableBuildings.PlacementProblem(lot, asset, catalog, out _, enforceFit: true));
            var overrideFit = Checkbox(frame, "Allow oversized buildings", "Allow oversized buildings", 20, 88, 450,
                layout.overrideBuildingFit);
            if (layout.buildingRow) Label(frame, "Rear overhang allowance · 50% of one tile (2 m)", 490, 92, 480, 16);
            bool CanSelect(string problem) => problem == null || overrideFit.isOn;
            var selectedIds = new HashSet<string>(eligible.Where(asset => CanSelect(fit[asset.id]) &&
                layout.AllowsGrowthBuilding(asset.id)).Select(asset => asset.id));
            var feedback = Label(frame, "", 20, modalHeight - 81, modalWidth - 40, 16);
            void FitBuildings(LotAssetCatalogEntry[] choices)
            {
                if (choices.Length == 0) { feedback.text = "Choose at least one building to fit."; return; }
                if (!LotGrowableFit.TryExpand(lot, choices, catalog, out var expanded, out var problem))
                {
                    feedback.text = problem;
                    return;
                }
                session.Edit(draft =>
                {
                    draft.width = expanded.width;
                    draft.length = expanded.length;
                    draft.zoningLayout = expanded.zoningLayout;
                });
                CloseAssetPopup();
                Refresh("Building footprint fitted to the chosen pool. Lot expanded only where needed.");
            }
            Control(frame, "Fit selected buildings", 20, 124, 450,
                () => FitBuildings(eligible.Where(asset => selectedIds.Contains(asset.id)).ToArray()));
            Control(frame, "Select all and expand lot to fit", 482, 124, 488, () => FitBuildings(eligible));
            CreatePickerResults(frame, 174, 82);

            int y = 6;
            foreach (var asset in eligible)
            {
                string problem = fit[asset.id];
                string overhang = "";
                if (layout.buildingRow && LotRowBuildings.PlacementProblem(lot, asset, catalog, out var measured, ignoreFit: true) == null)
                    overhang = $" · Overhang ({LotRowBuildings.RearOverhang(lot, LotRuntimeLoader.Footprint(measured, asset)) * 100f:0}%)";
                string label = asset.label + overhang + (problem == null ? "" : " · Does not fit");
                var row = Checkbox(assetList, asset.id, label, 6, y, rowWidth, selectedIds.Contains(asset.id),
                    rowHeight: rowHeight, trailingWidth: previewSize + 16);
                row.interactable = CanSelect(problem);
                overrideFit.onValueChanged.AddListener(_ => row.interactable = CanSelect(problem));
                row.onValueChanged.AddListener(value =>
                {
                    if (value) selectedIds.Add(asset.id);
                    else selectedIds.Remove(asset.id);
                    feedback.text = "";
                });
                var thumbnail = new GameObject("Building thumbnail", typeof(RectTransform), typeof(RawImage))
                    .GetComponent<RawImage>();
                thumbnail.transform.SetParent(row.transform, false);
                At(thumbnail.rectTransform, rowWidth - previewSize - 8, (rowHeight - previewSize) / 2,
                    previewSize, previewSize);
                thumbnail.raycastTarget = false;
                thumbnail.texture = thumbnails.Get(asset);
                y += rowHeight + 5;
            }
            assetList.sizeDelta = new Vector2(0, y);
            if (eligible.Length == 0)
                Label(assetList, "No buildings match this era, zoning and wealth.", 8, 6, 590, 16);

            Control(frame, "Back to layout", 20, modalHeight - 46, 175, () =>
            {
                CloseAssetPopup();
                OpenZoningLayout();
            });
            Control(frame, "Apply building choices", modalWidth - 242, modalHeight - 46, 222, () =>
            {
                var choices = eligible.Where(asset => selectedIds.Contains(asset.id) && CanSelect(fit[asset.id]))
                    .Select(asset => asset.id).ToArray();
                if (choices.Length == 0)
                {
                    feedback.text = "Choose at least one building.";
                    return;
                }
                layout.overrideBuildingFit = overrideFit.isOn;
                layout.restrictGrowthBuildings = true;
                layout.growthBuildingIds = choices;
                if (!layout.AllowsGrowthBuilding(layout.previewBuildingId))
                    layout.previewBuildingId = "";
                session.Edit(draft => draft.zoningLayout = layout);
                CloseAssetPopup();
                OpenZoningLayout();
            }, LotGlyph.Check).interactable = eligible.Length > 0;
        }

        private bool SlotOverlapsBuilding(LotDefinition lot, LotZoningLayout layout, LotObjectDefinition except = null)
        {
            if (!catalog) return false;
            foreach (var item in lot.objects)
            {
                if (item == except || PlayerMode && item.generatedRowBuilding) continue;
                var asset = catalog.Find(item.assetId);
                if (asset?.category == "Buildings" && layout.BuildingSlot.Overlaps(LotRuntimeLoader.Footprint(item, asset)))
                    return true;
            }
            return false;
        }

        private void OpenWaterfrontRows()
        {
            if (assetPopup) return;
            CloseChoices();
            var frame = CreateModal("Waterfront rows");
            At(Label(frame, "Choose how many 4 m rows extend over water. Keep at least one row on land.",
                20, 65, 520, 16).rectTransform, 20, 65, 520, 58);
            int depth = session.Lot.IsWaterfront ? session.Lot.WaterfrontDepth : session.Lot.length;
            for (int i = 0; i < depth; i++)
            {
                int rows = i;
                var option = Control(frame, rows == 0 ? "None" : rows.ToString(),
                    20 + i % 8 * 65, 135 + i / 8 * 44, 61, () =>
                    {
                        session.Edit(lot =>
                        {
                            if (rows > 0 && !lot.IsWaterfront) lot.waterfrontSide = LotWaterfrontSide.South;
                            lot.waterfrontRows = rows;
                        });
                        CloseAssetPopup();
                    });
                MarkActive(option, rows == session.Lot.waterfrontRows);
            }
            var traffic = Control(frame, "Attracts ship vessels", 20, 325, 290, () =>
            {
                session.Edit(lot => lot.harborVesselTraffic = lot.AttractsVessels
                    ? HarborVesselTraffic.Disabled : HarborVesselTraffic.Enabled);
                CloseAssetPopup();
                OpenWaterfrontRows();
            }, description: "Allow ambient vessel visits on a coast or major river");
            traffic.interactable = session.Lot.IsWaterfront;
            traffic.GetComponentInChildren<Text>().text = session.Lot.AttractsVessels
                ? "Attracts ship vessels: On" : "Attracts ship vessels: Off";
        }

        private void CloseChoices()
        {
            if (viewport) viewport.EndTexturePaint();
            if (!choices) return;
            choices.SetActive(false);
            Destroy(choices);
            choices = null;
        }

        private void OpenAssetPopup(string filter, string title)
        {
            if (assetPopup) return;
            CloseChoices();
            StopOverlay();
            category = filter;
            Refresh(rebuildPreview: false);
            if (drawingPath) FinishGroundPath(false);
            if (filter == LotAssetCatalog.StreetFurniture) { OpenPropsBrowser(); return; }
            if (filter == "Buildings")
            {
                OpenBuildingPicker();
                return;
            }
            if (filter == "Trees") { OpenTreeGallery(); return; }
            if (filter == "Characters") { OpenCharacterGallery(); return; }
            if (filter == "Landscaping") { OpenLandscapingGallery(); return; }
            if (filter == "Fences") { OpenFenceGallery(); return; }
            var frame = CreatePicker(title, "Search by asset name or category", out var search);

            var toggle = Checkbox(frame, "Vary placement size", "Vary placement size (up to ±15%)",
                20, 103, 520, varyPlacementSize);
            toggle.onValueChanged.AddListener(value => varyPlacementSize = value);
            toggle.gameObject.SetActive(filter != "Characters");
            propWealthFilter = LotWealth.None;
            CreatePickerResults(frame, 147);
            BindPickerSearch(search, PopulateAssets);
        }

        private void OpenPropsBrowser()
        {
            ClearRepeat();
            assetPopupOpener = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            viewport.SetPlacementGhost(null, null);
            propBrowserState ??= new PropBrowserState { era = PathAuthoringEra };
            var assets = catalog ? catalog.entries.Where(asset => asset != null && !LotAssetCatalog.IsRetiredTree(asset.id) &&
                (!PlayerMode || LotCustomizationService.IsCosmetic(catalog, asset.id))).ToArray() : Array.Empty<LotAssetCatalogEntry>();
            var browser = PropBrowserModal.Create(transform, font, "Props", assets, propBrowserState,
                recentAssets, ArmAsset, CloseAssetPopup);
            assetPopup = browser.gameObject;
        }

        private RectTransform CreatePicker(string title, string placeholder, out InputField search)
        {
            var frame = CreateModal(title);
            search = Field(frame, placeholder, 20, 58, 520);
            return frame;
        }

        private RectTransform CreateModal(string title, float width = 560, float height = 540)
        {
            ClearRepeat();
            assetPopupOpener = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;

            var shade = AddImage("Asset picker", transform, new Color32(4, 9, 15, 192));
            shade.raycastTarget = true;
            Place(shade.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            assetPopup = shade.gameObject;
            if (viewport) viewport.SetPlacementGhost(null, null);
            var frame = AddImage("Picker window", shade.transform, PanelColor);
            Place(frame.rectTransform, Vector2.one * .5f, Vector2.one * .5f,
                new Vector2(-width, -height) * .5f, new Vector2(width, height) * .5f);
            AddOutline(frame, Gold);
            Label(frame.transform, title, 20, 9, width - 120, 24).font = headingFont;
            Control(frame.transform, "Close", width - 92, 10, 72, CloseAssetPopup);
            return frame.rectTransform;
        }

        private void CreatePickerResults(Transform frame, float top, float bottom = 18f)
        {
            var scrollImage = AddImage("Asset results", frame.transform, new Color32(10, 18, 26, 255));
            scrollImage.raycastTarget = true;
            Place(scrollImage.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, bottom), new Vector2(-20, -top));
            var scrollView = scrollImage.rectTransform;
            scrollView.gameObject.AddComponent<RectMask2D>();
            assetScroll = scrollView.gameObject.AddComponent<ScrollRect>();
            assetScroll.horizontal = false;
            assetScroll.movementType = ScrollRect.MovementType.Clamped;
            assetScroll.scrollSensitivity = 32;
            assetScroll.viewport = scrollView;
            assetList = AddImage("Asset entries", scrollView, Color.clear).rectTransform;
            assetList.anchorMin = Vector2.up;
            assetList.anchorMax = Vector2.one;
            assetList.pivot = Vector2.up;
            assetList.anchoredPosition = Vector2.zero;
            assetList.sizeDelta = Vector2.zero;
            assetScroll.content = assetList;
        }

        private static void BindPickerSearch(InputField search, UnityAction<string> populate)
        {
            search.onValueChanged.AddListener(populate);
            populate("");
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(search.gameObject);
            search.ActivateInputField();
        }

        private void CloseAssetPopup()
        {
            if (!assetPopup) return;
            propertyThumbnails?.Dispose(); propertyThumbnails = null;
            buildingGalleryThumbnails?.Dispose(); buildingGalleryThumbnails = null;
            assetPopup.SetActive(false);
            Destroy(assetPopup);
            assetPopup = null;
            choosingFenceForPath = false;
            assetList = null;
            assetScroll = null;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(assetPopupOpener);
            assetPopupOpener = null;
            if (districtTreeSelection != null) { if (!districtTreeReopening) Destroy(gameObject); return; }
            Refresh();
        }

        private void PopulateAssets(string query)
        {
            var allowed = catalog ? catalog.entries.Where(asset => asset != null && asset.prefab && !BuildingRoster.IsRetired(asset) && !LotAssetCatalog.IsRetiredTree(asset.id) &&
                (!PlayerMode || LotCustomizationService.IsCosmetic(catalog, asset.id)) &&
                (category != "Fences" || propWealthFilter == LotWealth.None || LotPropStyles.Find(asset.id)?.wealth == propWealthFilter) &&
                (category.Length == 0 ? asset.category != "Buildings" : asset.category == category) &&
                (!(fencePath.Finished || choosingFenceForPath) || category != "Fences" || asset.fenceSpan > 0)).ToArray() : Array.Empty<LotAssetCatalogEntry>();
            var recents = category is "Landscaping" or LotAssetCatalog.Transport ? System.Array.Empty<string>() : recentAssets.ToArray();
            PopulatePicker(query, allowed, recents, item => item.id, item => item.label,
                item => PickerGroup(item),
                item => item.label + " " + item.category + " " + PickerGroup(item) +
                    (item.IsCharacter ? $" {item.fromYear} {item.toYear} NPC" : ""), thumbnails.Get,
                item => CategoryGlyph(item.category), item => item.id == armed, item =>
                {
                    if (choosingFenceForPath)
                    {
                        choosingFenceForPath = false;
                        StartFencePath();
                        chosenPathFence = item;
                        Refresh($"Draw the {item.label} fence path.");
                        return;
                    }
                    if (fencePath.Finished && item.fenceSpan > 0)
                    {
                        FillFencePath(item);
                        return;
                    }
                    ArmAsset(item);
                }, item => fencePath.Finished && item.fenceSpan > 0
                    ? "Fill the fence path with " + item.label : "Place " + item.label + " on the lot",
                !catalog ? "Local catalog unavailable" : "No matching assets");
        }

        private static string PickerGroup(LotAssetCatalogEntry asset)
        {
            if (asset.category == LotAssetCatalog.Transport && VehicleProfile.Find(asset.id) is { } profile)
            {
                var eras = profile.EraIds().Select(era => CityForgeTimeline.Find(era)?.Name ?? era).ToArray();
                if (eras.Length > 0) return string.Join(" / ", eras);
            }
            if (LotPropStyles.Find(asset.id) is { } style) return style.Label;
            return (asset.IsCharacter || asset.category == LotAssetCatalog.Transport ? CityForgeTimeline.Find(asset.eraId)?.Name : null) ??
                (string.IsNullOrEmpty(asset.group) ? asset.category : asset.group);
        }

        private void ArmAsset(LotAssetCatalogEntry item)
        {
            if (BuildingRoster.IsRetired(item)) { status.text = "This building is retired from new placement."; return; }
            armed = item.id;
            placementYaw = item.category == "Buildings" ? LotGrowableBuildings.SouthFacingYaw(item.id) : 0f;
            placementScale = item.DefaultPlacementScale;
            if (CanRotatePlacement(item) && item.category != "Fences" && varyPlacementSize)
            {
                var preview = new LotObjectDefinition { assetId = item.id, scale = placementScale };
                ApplyPlacementVariation(preview);
                placementScale = preview.scale;
            }
            if (item.IsCharacter || item.category == "Trees" || CanRotatePlacement(item)) selected = null;
            selectedPath = null;
            moving = false;
            CloseAssetPopup();
        }

        private bool pickingLotEntrance;
        private void OpenRowBuildingInfo(LotAssetCatalogEntry asset,Action returnToBuildings)
        {
            CloseAssetPopup();var frame=CreateModal("Row alignment · "+asset.label,1040,690);
            var geometry=LotRowBuildings.Geometry(asset, applyDefaultScale: false);float span=Mathf.Max(asset.footprint.x,asset.footprint.y)*.7f;
            var plan=new GameObject("South-facing building plan",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            plan.transform.SetParent(frame,false);At(plan.rectTransform,20,68,560,560);plan.texture=thumbnails.GetPlan(asset,span);
            plan.rectTransform.localRotation=Quaternion.Euler(0,0,-LotGrowableBuildings.FrontageOffset(asset.id));
            var rowNotes=Label(frame,"Measured at 100% scale, facing down (South). Walls exclude stairs, barrels and roof overhangs.",610,80,405,18);
            At(rowNotes.rectTransform,610,80,405,82);
            var left=Metric("Left joining wall X",180,geometry.leftWall);
            var right=Metric("Right joining wall X",235,geometry.rightWall);
            var step=Metric("Bottom front step Z",290,geometry.frontStep);
            var leftLine=AddImage("Left joining wall",frame,new Color(0.3f,.9f,1));
            var rightLine=AddImage("Right joining wall",frame,new Color(0.3f,.9f,1));
            var stepLine=AddImage("Front step line",frame,Gold);
            var feedback=Label(frame,"These markers are shared by future rows using this building.",610,380,405,18);
            At(feedback.rectTransform,610,380,405,100);
            left.onValueChanged.AddListener(_=>Draw());right.onValueChanged.AddListener(_=>Draw());step.onValueChanged.AddListener(_=>Draw());
            Control(frame,"Back",610,597,175,()=>OpenBuildingInfo(asset,returnToBuildings));
            Control(frame,"Save row alignment",805,597,210,()=>{
                if(!Read(left,out float l)||!Read(right,out float r)||!Read(step,out float z)||r-l<.25f||r-l>128||Mathf.Abs(l)>128||Mathf.Abs(r)>128||Mathf.Abs(z)>128){feedback.text="Enter valid wall coordinates and a front step coordinate. Right wall must be beyond left wall.";return;}
                try{var info=LotBuildingInfo.Load(asset.id)??new LotBuildingInfo{dimensionsOnly=true};info.rowGeometry=new LotRowGeometry{leftWall=l,rightWall=r,frontStep=z};info.Save(asset.id);CloseAssetPopup();Refresh("Saved row alignment for "+asset.label);returnToBuildings();}
                catch(Exception error)when(error is IOException||error is UnauthorizedAccessException){feedback.text="Could not save row alignment: "+error.Message;}
            });Draw(); StyleBuildingDetailModal(frame);
            InputField Metric(string title,int y,float value){Label(frame,title,610,y,200,17);var field=Field(frame,"Metres",825,y,185);field.contentType=InputField.ContentType.DecimalNumber;field.text=value.ToString("0.###",CultureInfo.InvariantCulture);return field;}
            void Draw(){if(Read(left,out float l))At(leftLine.rectTransform,20+280+l/span*280,68,2,560);if(Read(right,out float r))At(rightLine.rectTransform,20+280+r/span*280,68,2,560);if(Read(step,out float z))At(stepLine.rectTransform,20,68+280-z/span*280,560,2);}
            bool Read(InputField field,out float value)=>float.TryParse(field.text,NumberStyles.Float,CultureInfo.InvariantCulture,out value)&&float.IsFinite(value);
        }

        private void OpenBuildingInfo(LotAssetCatalogEntry asset, Action returnToBuildings)
        {
            CloseAssetPopup();
            var frame = CreateModal("Building info · " + asset.label, 1040, 660);
            var saved = LotBuildingInfo.Load(asset.id);
            var entry = saved != null && !saved.dimensionsOnly ? saved : null;
            const float metersPerFoot = .3048f;
            var facing = entry?.facing ?? (LotGrowableBuildings.FrontageOffset(asset.id) == 180f
                ? LotFrontage.North : LotFrontage.South);
            var type = entry?.entryType ?? LotEntryType.Pedestrian;
            var entrance = entry?.entrance ?? new Vector2(0f, asset.footprint.y * (facing == LotFrontage.North ? .5f : -.5f));
            float halfSpan = Mathf.Max(1f, Mathf.Max(asset.footprint.x, asset.footprint.y) * .65f);
            halfSpan = Mathf.Max(halfSpan, Mathf.Max(Mathf.Abs(entrance.x), Mathf.Abs(entrance.y)) * 1.15f);

            var plan = new GameObject("Building plan", typeof(RectTransform), typeof(RawImage), typeof(LotEntryPlanInput))
                .GetComponent<RawImage>();
            plan.transform.SetParent(frame, false);
            At(plan.rectTransform, 20, 68, 560, 560);
            plan.texture = thumbnails.GetPlan(asset, halfSpan);
            var marker = AddImage("Entry point", plan.transform, Gold);
            marker.raycastTarget = false;
            var widthLine = AddImage("Entry width", plan.transform, Gold);
            widthLine.raycastTarget = false;

            Label(frame, "Drag the marker to the doorway or driveway.", 610, 70, 408, 18);
            var orientation = Label(frame, "North is up · East is right", 610, 109, 350, 16);
            string[] directions = { "North is up · East is right", "North is right · East is down",
                "North is down · East is left", "North is left · East is up" };
            int planTurns = 0;
            Control(frame, "Rotate plan", 973, 109, 42, () =>
            {
                planTurns = (planTurns + 1) % 4;
                plan.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f * planTurns);
                orientation.text = directions[planTurns];
            }, LotGlyph.Rotate, "Rotate plan clockwise 90 degrees", iconOnly: true);
            Label(frame, "Entry type", 610, 167, 185, 17);
            var typeButton = Control(frame, type.ToString(), 805, 167, 210, () => { });
            Label(frame, "Entry width (m)", 610, 222, 185, 17);
            var width = Field(frame, "Width in meters", 805, 222, 210);
            width.contentType = InputField.ContentType.DecimalNumber;
            width.text = (entry != null && entry.width > 0f ? entry.width : DefaultWidth()).ToString(CultureInfo.InvariantCulture);
            Label(frame, "Door side on model", 610, 277, 185, 17);
            var side = Control(frame, facing.ToString(), 805, 277, 210, () => { });
            var coordinates = Label(frame, "", 610, 333, 408, 16);
            var dimensions = saved != null && saved.HasDimensions ? saved.dimensions : ApproximateBuildingDimensions(asset);
            Label(frame, "Base model dimensions (ft)", 610, 372, 408, 16);
            var buildingWidth = DimensionField("Width (X)", 400, dimensions.x);
            var buildingLength = DimensionField("Length (Z)", 444, dimensions.z);
            var buildingHeight = DimensionField("Height", 488, dimensions.y);
            Label(frame, "Measured door height (m)", 610, 525, 195, 16);
            var measuredDoor = Field(frame, "Measured door height", 805, 525, 210);
            measuredDoor.contentType = InputField.ContentType.DecimalNumber;
            if (saved != null && LotBuildingInfo.Positive(saved.measuredDoorHeight))
                measuredDoor.text = saved.measuredDoorHeight.ToString(CultureInfo.InvariantCulture);
            var feedback = Label(frame, "", 610, 565, 408, 16);
            At(feedback.rectTransform, 610, 563, 408, 30); feedback.fontSize = 15;

            typeButton.onClick.AddListener(() =>
            {
                type = type == LotEntryType.Pedestrian ? LotEntryType.Vehicle : LotEntryType.Pedestrian;
                typeButton.GetComponentInChildren<Text>().text = type.ToString();
                width.text = DefaultWidth().ToString(CultureInfo.InvariantCulture);
            });
            side.onClick.AddListener(() =>
            {
                facing = (LotFrontage)(((int)facing + 1) % 4);
                side.GetComponentInChildren<Text>().text = facing.ToString();
                UpdateMarker();
            });
            width.onValueChanged.AddListener(_ => UpdateMarker());
            plan.GetComponent<LotEntryPlanInput>().PlaceEntry = uv =>
            {
                entrance = (uv * 2f - Vector2.one) * halfSpan;
                feedback.text = "";
                UpdateMarker();
            };

            Control(frame, "Save building info", 805, 597, 210, () =>
            {
                if (!ReadWidth(out float meters))
                {
                    feedback.text = "Enter a positive width.";
                    return;
                }
                if (!ReadPositive(buildingWidth, out float x) || !ReadPositive(buildingLength, out float z) ||
                    !ReadPositive(buildingHeight, out float y))
                {
                    feedback.text = "Enter positive building dimensions in feet.";
                    return;
                }
                float door = 0f;
                if (!string.IsNullOrWhiteSpace(measuredDoor.text) &&
                    (!float.TryParse(measuredDoor.text, NumberStyles.Float, CultureInfo.InvariantCulture, out door) ||
                     !LotBuildingInfo.Positive(door)))
                {
                    feedback.text = "Enter a positive measured door height or leave it blank.";
                    return;
                }
                try
                {
                    new LotBuildingInfo
                    {
                        rowGeometry=saved?.rowGeometry,
                        entrance = entrance, facing = facing, entryType = type, width = meters, measuredDoorHeight = door,
                        dimensions = new Vector3(x, y, z) * metersPerFoot
                    }.Save(asset.id);
                    CloseAssetPopup();
                    Refresh($"Saved building info for {asset.label}.");
                    returnToBuildings();
                }
                catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException)
                {
                    feedback.text = "Could not save building info.";
                    Debug.LogWarning(error.Message);
                }
            });
            Control(frame,"Row alignment…",610,597,175,()=>OpenRowBuildingInfo(asset,returnToBuildings));
            UpdateMarker(); StyleBuildingDetailModal(frame);

            float DefaultWidth() => type == LotEntryType.Vehicle ? 3f : 1f;
            bool ReadWidth(out float meters) => ReadPositive(width, out meters);
            static bool ReadPositive(InputField field, out float meters) =>
                float.TryParse(field.text, NumberStyles.Float, CultureInfo.InvariantCulture, out meters) &&
                LotBuildingInfo.Positive(meters);

            InputField DimensionField(string label, int y, float value)
            {
                Label(frame, label, 610, y, 185, 17);
                var field = Field(frame, "Feet", 805, y, 210);
                field.gameObject.name = label + " input";
                field.contentType = InputField.ContentType.DecimalNumber;
                field.text = (value / metersPerFoot).ToString("0.##", CultureInfo.InvariantCulture);
                return field;
            }
            void UpdateMarker()
            {
                var uv = entrance / (2f * halfSpan) + Vector2.one * .5f;
                Place(marker.rectTransform, uv, uv, -Vector2.one * 6, Vector2.one * 6);
                float halfWidth = ReadWidth(out float meters) ? Mathf.Min(meters / (4f * halfSpan), .5f) : 0f;
                bool horizontal = facing is LotFrontage.North or LotFrontage.South;
                var direction = horizontal ? Vector2.right : Vector2.up;
                var thickness = horizontal ? new Vector2(0, 1.5f) : new Vector2(1.5f, 0);
                Place(widthLine.rectTransform, uv - direction * halfWidth, uv + direction * halfWidth, -thickness, thickness);
                coordinates.text = $"Entry position: X {entrance.x:0.00} m · Z {entrance.y:0.00} m";
            }
        }

        private static Vector3 ApproximateBuildingDimensions(LotAssetCatalogEntry asset)
        {
            var prepared = asset.buildingDimensionsMeters;
            if (LotBuildingInfo.Positive(prepared.x) && LotBuildingInfo.Positive(prepared.y) &&
                LotBuildingInfo.Positive(prepared.z)) return prepared;
            var model = LotRuntimeLoader.InstantiateObject(new LotObjectDefinition { assetId = asset.id, scale = 1f },
                asset, null);
            var renderers = model.GetComponentsInChildren<Renderer>();
            float height = 0f;
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                height = bounds.size.y;
            }
            model.SetActive(false);
            if (Application.isPlaying) Destroy(model);
            else DestroyImmediate(model);
            return new Vector3(asset.footprint.x, height, asset.footprint.y);
        }

        private void OpenBuildingPicker(CityForgeTimeline.Era era = null, LotContentCatalog.Category use = null,
            string query = "", bool editingInfo = false)
        {
            OpenBuildingGallery(era, use, query, editingInfo);
        }

        private bool CanScript(LotObjectDefinition item) =>
            CanEdit(item) && catalog && (catalog.Find(item.assetId)?.IsCharacter == true || VehicleProfile.Find(item.assetId) != null);

        private void OpenDeliverySettings()
        {
            if (PlayerMode || assetPopup) return;
            CloseChoices();
            var frame = CreateModal("Lot role & deliveries");
            Label(frame, "Choose this lot’s gameplay role and delivery destination.", 20, 49, 520, 16);
            var selected = session.Lot.DeliveryRole;
            var roles = new[] { LotDeliveryRole.None, LotDeliveryRole.LumberMill, LotDeliveryRole.TownCenter };
            var names = new[] { "None", "Lumber Mill", "Town Center" };
            var buttons = new Button[roles.Length];
            bool civic = LotClassification.FindCategory(session.Lot.category)?.id == "civics";
            for (int i = 0; i < roles.Length; i++)
            {
                int index = i;
                buttons[i] = Control(frame, names[i], 20, 110 + i * 48, 520, () => { selected = roles[index]; Paint(); });
            }
            void Paint() { for (int i = 0; i < roles.Length; i++) { MarkActive(buttons[i], selected == roles[i]); buttons[i].interactable = roles[i] != LotDeliveryRole.TownCenter || civic; } }
            Paint();
            var note = Label(frame, "A civic lot with the Town Center role can found a town. Its saved layout, first era, and resource requirements control its availability. Use any compatible building asset. Choose None to remove a role.", 20, 280, 520, 17);
            At(note.rectTransform, 20, 280, 520, 130);
            Control(frame, "Cancel", 343, 483, 91, CloseAssetPopup);
            Control(frame, "Apply", 445, 483, 95, () =>
            {
                session.Edit(lot => { lot.deliveryRole = selected; lot.deliveryRoleConfigured = true; });
                CloseAssetPopup(); Refresh("Delivery role applied.", rebuildPreview: false);
            });
        }

        private void OpenCapitalSettings()
        {
            if (PlayerMode || assetPopup) return;
            CloseChoices();
            var lot = session.Lot;
            bool extraction = LotExtraction.Applies(lot);
            var frame = CreateModal("Requirements & Bonus", 560, extraction ? 650 : 540);
            Label(frame, "Site requirements · all selected items are required", 20, 49, 520, 17);
            var resourceNames = new[]
            {
                "Timber", "Stone", "Iron", "Coal", "Fish", "Fertile soil", "Pasture",
                "Fresh water", "Natural harbor", "Scenic beauty", "Clay"
            };
            var resources = new Toggle[resourceNames.Length];
            for (int i = 0; i < resources.Length; i++)
            {
                var name = resourceNames[i];
                resources[i] = Checkbox(frame, name, name, 20 + i % 2 * 264, 88 + i / 2 * 34, 256,
                    lot.requiredResources.Contains((LotRequiredResource)i));
            }
            var kiln = Checkbox(frame, "Kiln access", "Kiln access", 284, 258, 256, lot.requiresKiln);

            Label(frame, "Lot bonus", 20, 292, 520, 18);
            var menu = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            menu.name = "Lot bonus type";
            menu.transform.SetParent(frame, false);
            At((RectTransform)menu.transform, 20, 329, 520, 33);
            foreach (var label in menu.GetComponentsInChildren<Text>(true)) label.font = font;
            var effect = menu.GetComponent<Dropdown>();
            effect.ClearOptions();
            effect.AddOptions(new List<string>
            {
                "None", "Early Works · public construction discount", "Local Justice · crime reduction",
                "Public Confidence · civic prestige", "Sturdy Foundations · public repair discount",
                "Port Administration · port fee revenue", "Population Growth · faster population growth",
                "Resource cost savings"
            });
            effect.SetValueWithoutNotify((int)lot.capitalBonus.effect);

            var percentLabel = Label(frame, "Bonus (%)", 20, 369, 76, 16);
            var percent = Field(frame, "Bonus percentage", 96, 369, 78);
            var usesLabel = Label(frame, "Buildings (0 = ongoing)", 195, 369, 233, 16);
            var uses = Field(frame, "Buildings", 434, 369, 106);
            percent.contentType = uses.contentType = InputField.ContentType.IntegerNumber;
            percent.characterLimit = 3;
            uses.characterLimit = 2;
            percent.SetTextWithoutNotify(lot.capitalBonus.percent.ToString());
            uses.SetTextWithoutNotify(lot.capitalBonus.eligibleBuildings.ToString());
            var resourceMenu = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            resourceMenu.name = "Discounted resource";
            resourceMenu.transform.SetParent(frame, false);
            At((RectTransform)resourceMenu.transform, 195, 369, 345, 33);
            foreach (var label in resourceMenu.GetComponentsInChildren<Text>(true)) label.font = font;
            var resource = resourceMenu.GetComponent<Dropdown>();
            resource.ClearOptions();
            resource.AddOptions(Enum.GetNames(typeof(LotCostResource)).ToList());
            resource.SetValueWithoutNotify((int)lot.capitalBonus.resource);
            var port = Checkbox(frame, "Operating port", "Bonus requires an operating port", 20, 416, 520,
                lot.capitalBonus.requiresOperatingPort);
            Dropdown captureResource = null;
            if (extraction)
            {
                Label(frame, $"Resource capture · {LotExtraction.CaptureRadius:0} m reach", 20, 472, 520, 18);
                var captureMenu = DefaultControls.CreateDropdown(new DefaultControls.Resources());
                captureMenu.transform.SetParent(frame,false);captureMenu.name="Extraction resource";
                At((RectTransform)captureMenu.transform,20,514,520,34);
                foreach(var text in captureMenu.GetComponentsInChildren<Text>(true))text.font=font;
                captureResource=captureMenu.GetComponent<Dropdown>();captureResource.ClearOptions();
                captureResource.AddOptions(LotExtraction.Resources.Select(item=>item.ToString()).ToList());
                captureResource.SetValueWithoutNotify(Mathf.Max(0,Array.IndexOf(LotExtraction.Resources,LotExtraction.Resource(lot))));
                Label(frame, "Timber requires 10 harvestable trees outside the lot footprint.",20,552,520,14);
                bool chosen=false;
                captureResource.onValueChanged.AddListener(_=>chosen=true);
                foreach(var toggle in resources)toggle.onValueChanged.AddListener(_=>
                {
                    if(chosen)return;
                    var candidates=resources.Select((item,index)=>(item,index)).Where(pair=>pair.item.isOn&&Array.IndexOf(LotExtraction.Resources,(LotRequiredResource)pair.index)>=0).ToArray();
                    if(candidates.Length==1)captureResource.SetValueWithoutNotify(Array.IndexOf(LotExtraction.Resources,(LotRequiredResource)candidates[0].index));
                });
            }
            int footer = extraction ? 593 : 479;
            var status = Label(frame, extraction ? "Capture rules apply during placement." : "Saved as lot settings for future gameplay.", 20, footer, 314, 14);
            Control(frame, "Cancel", 343, footer, 91, CloseAssetPopup);
            MarkActive(Control(frame, "Apply", 445, footer, 95, ApplySettings, LotGlyph.Check), true);

            effect.onValueChanged.AddListener(value =>
            {
                int[] defaults = { 0, 15, 25, 10, 20, 15, 10, 50 };
                percent.SetTextWithoutNotify(defaults[value].ToString());
                uses.SetTextWithoutNotify(value == (int)LotCapitalEffect.PublicBuildingCostReduction ? "3" : "0");
                port.SetIsOnWithoutNotify(value == (int)LotCapitalEffect.PortFeeRevenueIncrease);
                RefreshBonusFields();
            });
            RefreshBonusFields();

            void RefreshBonusFields()
            {
                bool enabled = effect.value != (int)LotCapitalEffect.None;
                percent.gameObject.SetActive(enabled);
                percentLabel.gameObject.SetActive(enabled);
                bool resourceSavings = effect.value == (int)LotCapitalEffect.ResourceCostReduction;
                resourceMenu.SetActive(resourceSavings);
                percentLabel.text = resourceSavings ? "Saved (%)" : "Bonus (%)";
                port.gameObject.SetActive(enabled && !resourceSavings);
                bool limited = effect.value == (int)LotCapitalEffect.PublicBuildingCostReduction;
                uses.gameObject.SetActive(limited);
                usesLabel.gameObject.SetActive(limited);
            }

            void ApplySettings()
            {
                var bonus = new LotCapitalBonus { effect = (LotCapitalEffect)effect.value };
                if (bonus.effect == LotCapitalEffect.ResourceCostReduction)
                    bonus.resource = (LotCostResource)resource.value;
                if (bonus.effect != LotCapitalEffect.None)
                {
                    bool validPercent = int.TryParse(percent.text, out bonus.percent);
                    bool validUses = bonus.effect != LotCapitalEffect.PublicBuildingCostReduction ||
                        int.TryParse(uses.text, out bonus.eligibleBuildings);
                    bonus.requiresOperatingPort = bonus.effect != LotCapitalEffect.ResourceCostReduction && port.isOn;
                    if (!validPercent || !validUses || !bonus.IsValid)
                    {
                        status.text = "Use 1–100% and 0–99 buildings.";
                        status.color = Gold;
                        return;
                    }
                }
                session.Edit(definition =>
                {
                    definition.requiredResources = resources.Select((toggle, index) => (toggle, index))
                        .Where(item => item.toggle.isOn).Select(item => (LotRequiredResource)item.index).ToList();
                    definition.requiresKiln = kiln.isOn;
                    definition.capitalBonus = bonus;
                    if(extraction){definition.resourceCaptureConfigured=true;definition.captureResource=LotExtraction.Resources[captureResource.value];}
                });
                CloseAssetPopup();
                Refresh("Lot requirements and bonus applied.", rebuildPreview: false);
            }
        }

        private void OpenCharacterScript()
        {
            var character = Selection;
            if (assetPopup || !CanScript(character)) return;
            if (VehicleProfile.Find(character.assetId) != null) { OpenVehicleScript(character); return; }
            CloseChoices();
            var settings = character.characterScript;
            if (!settings.configured)
            {
                settings.configured = true;
                settings.idlePercent = LotCharacterScript.Default.idlePercent;
                settings.walkTalkPercent = LotCharacterScript.Default.walkTalkPercent;
            }
            if (!character.characterScript.configured && ChildrenAtPlay.IsChild(character.assetId))
                settings.scriptedBehavior = LotScriptedBehavior.ChildrenAtPlay;
            var frame = CreateModal("Character Script");
            Label(frame, catalog.Find(character.assetId).label, 20, 49, 520, 17);
            Button randomizedTab = null, scriptedTab = null, apply = null;
            var randomized = AddImage("Randomized settings", frame, PanelColor).rectTransform;
            At(randomized, 20, 146, 520, 316);
            var scripted = AddImage("Scripted settings", frame, PanelColor).rectTransform;
            At(scripted, 20, 146, 520, 316);
            var behavior = settings.scriptedBehavior;
            var dockWorker = Control(scripted, "Dock Worker", 0, 0, 122, () => { });
            var shopkeeper = Control(scripted, "Shopkeeper", 133, 0, 122, () => { });
            var lumberjack = Control(scripted, "Lumberjack", 266, 0, 122, () => { });
            var harass = Control(scripted, "Harass", 399, 0, 122, () => { });
            var patrol = Control(scripted, "Patrol", 0, 44, 122, () => { });
            var farmer = Control(scripted, "Farmer", 133, 44, 122, () => { });
            var children = Control(scripted, "Children at play", 266, 44, 254, () => { });
            var childrenNote = Label(scripted, "Randomly plays this child's available animations in place. Idle occupies at least 50% of the time; children stay where you place them in the schoolyard.", 8, 94, 495, 16);
            At(childrenNote.rectTransform, 8, 94, 495, 110);
            var farmerNote = Label(scripted, "Place the Farmer in an open field on this lot. Walks between nearby patches and works with his hoe, staying inside the lot and clear of buildings and water.", 8, 94, 495, 16);
            At(farmerNote.rectTransform, 8, 94, 495, 110);
            var patrolNote = Label(scripted, "Place a Constable outside the Constable Station and assign Patrol. Walks nearby streets, runs to harassment, and escorts the hooligan back here. Runs in the district.", 8, 94, 495, 16);
            At(patrolNote.rectTransform, 8, 94, 495, 110);
            var harassNote = Label(scripted, "Evening only: raises both arms and follows nearby pedestrians, who hurry away.", 8, 94, 495, 16);
            At(harassNote.rectTransform, 8, 94, 495, 78);
            var lumberNote = Label(scripted, "Claims a nearby forest tree within 80m, walks over, chops it down, then returns home. Requires Walk and Chop animations. Harvesting runs in the district.", 8, 47, 495, 16);
            At(lumberNote.rectTransform, 8, 94, 495, 100);
            var shopNote = Label(scripted, "Steps outside the nearest marked pedestrian entrance, looks for customers, then returns inside.",
                8, 47, 495, 16);
            At(shopNote.rectTransform, 8, 94, 495, 54);
            var dockNote = Label(scripted, "Starts when a visiting ship is berthed at this harbor lot.",
                8, 47, 495, 16);
            At(dockNote.rectTransform, 8, 94, 495, 30);
            var dockOptions = AddImage("Dock worker options", scripted, PanelColor).rectTransform;
            At(dockOptions, 0, 130, 520, 182);
            var delay = NumberField(dockOptions, "Arrival delay (seconds)", settings.dockArrivalDelay, 8);
            var duration = NumberField(dockOptions, "Work time (seconds)", settings.DockWorkSeconds, 50);
            var cargo = Checkbox(dockOptions, "Move cargo", "Move cargo on deck", 14, 92, 492, !settings.dockIdleOnly);
            var stay = Checkbox(dockOptions, "Stay visible", "Stay visible on the lot between visits",
                14, 137, 492, settings.dockStayVisible);
            dockWorker.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.DockWorker));
            shopkeeper.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.Shopkeeper));
            lumberjack.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.Lumberjack));
            harass.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.Harass));
            patrol.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.Patrol));
            farmer.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.Farmer));
            children.onClick.AddListener(() => SelectBehavior(LotScriptedBehavior.ChildrenAtPlay));
            SelectBehavior(behavior);

            void SelectBehavior(LotScriptedBehavior selected)
            {
                behavior = selected;
                bool isDock = selected == LotScriptedBehavior.DockWorker;
                bool isShop = selected == LotScriptedBehavior.Shopkeeper;
                MarkActive(dockWorker, isDock);
                MarkActive(shopkeeper, isShop);
                MarkActive(lumberjack, selected == LotScriptedBehavior.Lumberjack);
                MarkActive(harass, selected == LotScriptedBehavior.Harass);
                MarkActive(patrol, selected == LotScriptedBehavior.Patrol);
                MarkActive(farmer, selected == LotScriptedBehavior.Farmer);
                MarkActive(children, selected == LotScriptedBehavior.ChildrenAtPlay);
                childrenNote.gameObject.SetActive(selected == LotScriptedBehavior.ChildrenAtPlay);
                farmerNote.gameObject.SetActive(selected == LotScriptedBehavior.Farmer);
                patrolNote.gameObject.SetActive(selected == LotScriptedBehavior.Patrol);
                harassNote.gameObject.SetActive(selected == LotScriptedBehavior.Harass);
                lumberNote.gameObject.SetActive(selected == LotScriptedBehavior.Lumberjack);
                dockNote.gameObject.SetActive(isDock);
                dockOptions.gameObject.SetActive(isDock);
                shopNote.gameObject.SetActive(isShop);
            }
            bool randomizedSelected = false;
            var error = Label(frame, "", 20, 483, 310, 15);
            error.color = Gold;
            randomizedTab = Control(frame, "Randomized", 20, 97, 256, () => SetTab(true));
            scriptedTab = Control(frame, "Scripted", 284, 97, 256, () => SetTab(false));

            var actions = new[] { "Idle", "Walk", "Run" };
            var actionButtons = new Button[actions.Length];
            var actionPanels = new RectTransform[actions.Length];
            for (int i = 0; i < actions.Length; i++)
            {
                int action = i;
                actionButtons[i] = Control(randomized, actions[i], i * 174, 0, 168, () => ShowAction(action));
                actionPanels[i] = AddImage(actions[i] + " options", randomized, ButtonColor).rectTransform;
                At(actionPanels[i], 0, 49, 520, 250);
                AddOutline(actionPanels[i].GetComponent<Image>(), Stroke);
            }

            var idle = NumberField(actionPanels[0], "Percent of time to be idle", settings.idlePercent, suffix: "%");
            var talk = NumberField(actionPanels[1], "Percent of time to talk", settings.walkTalkPercent, suffix: "%");
            idle.onValueChanged.AddListener(_ => error.text = "");
            talk.onValueChanged.AddListener(_ => error.text = "");
            var paths = Checkbox(actionPanels[1], "Stay on paths", "Stay on paths", 14, 67, 492, settings.stayOnPaths);
            var buildings = Checkbox(actionPanels[1], "Enter buildings", "Enter buildings with a designated door or entry",
                14, 112, 492, settings.enterBuildings);
            var interact = Checkbox(actionPanels[1], "Interact with NPCs", "Walk up to and interact with other NPCs",
                14, 157, 492, settings.interactWithNpcs);
            Label(actionPanels[2], "No additional settings for Run yet.", 14, 12, 492, 16);
            Control(frame, "Cancel", 343, 483, 91, CloseAssetPopup);
            apply = Control(frame, "Apply", 445, 483, 95, ApplyScript, LotGlyph.Check);
            MarkActive(apply, true);
            ShowAction(0);
            SetTab(settings.scriptedBehavior == LotScriptedBehavior.None);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(
                (randomizedSelected ? randomizedTab : scriptedTab).gameObject);

            void SetTab(bool showRandomized)
            {
                MarkActive(randomizedTab, showRandomized);
                MarkActive(scriptedTab, !showRandomized);
                randomized.gameObject.SetActive(showRandomized);
                scripted.gameObject.SetActive(!showRandomized);
                randomizedSelected = showRandomized;
                error.text = "";
            }

            void ShowAction(int action)
            {
                for (int i = 0; i < actionButtons.Length; i++)
                {
                    MarkActive(actionButtons[i], i == action);
                    actionPanels[i].gameObject.SetActive(i == action);
                }
            }

            void ApplyScript()
            {
                if (randomizedSelected && (!int.TryParse(idle.text, out settings.idlePercent) ||
                    !int.TryParse(talk.text, out settings.walkTalkPercent) || !settings.IsValid))
                {
                    error.text = "Enter percentages from 0 to 100.";
                    return;
                }
                if (!randomizedSelected && behavior == LotScriptedBehavior.Lumberjack)
                {
                    if (character.assetId != "v3-axeman")
                    {
                        error.text = "Choose an Axeman with Walk and Chop animations.";
                        return;
                    }
                }
                if (!randomizedSelected && behavior == LotScriptedBehavior.Farmer && character.assetId != "v3-farmer")
                { error.text = "Choose Farmer with Walk and Hoe animations."; return; }
                if (!randomizedSelected && behavior == LotScriptedBehavior.Patrol)
                {
                    if (character.assetId != "v3-founders-constable")
                    {
                        error.text = "Choose Constable with Walk and Run animations.";
                        return;
                    }
                    if (!DistrictPatrol.HasStation(session.Lot))
                    {
                        error.text = "Place the constable on a Constable Station lot.";
                        return;
                    }
                }
                if (!randomizedSelected && behavior == LotScriptedBehavior.Harass &&
                    !LotHarass.Supports(catalog.Find(character.assetId)?.prefab))
                {
                    error.text = "Choose Street Hooligan or a compatible character.";
                    return;
                }
                if (!randomizedSelected && behavior == LotScriptedBehavior.ChildrenAtPlay && !ChildrenAtPlay.IsChild(character.assetId))
                { error.text = "Choose one of the imported child characters."; return; }
                if (!session.Lot.objects.Contains(character)) return;
                settings.scriptedBehavior = randomizedSelected ? LotScriptedBehavior.None : behavior;
                if (settings.scriptedBehavior == LotScriptedBehavior.DockWorker)
                {
                    if (!int.TryParse(delay.text, out int arrivalDelay) || arrivalDelay < 0 || arrivalDelay > 60 ||
                        !int.TryParse(duration.text, out int workTime) || workTime < 1 || workTime > 120)
                    {
                        error.text = "Delay 0–60 s · Work 1–120 s";
                        return;
                    }
                    settings.dockArrivalDelay = arrivalDelay;
                    settings.dockWorkSeconds = workTime;
                    settings.dockIdleOnly = !cargo.isOn;
                    settings.dockStayVisible = stay.isOn;
                }
                settings.stayOnPaths = paths.isOn;
                settings.enterBuildings = buildings.isOn;
                settings.interactWithNpcs = interact.isOn;
                session.Edit(_ => character.characterScript = settings);
                CloseAssetPopup();
                viewport.RestartCharacterPreview(character.id);
                Refresh(settings.scriptedBehavior == LotScriptedBehavior.Farmer
                    ? "Farmer assigned · walks the field and works with his hoe in the district."
                    : settings.scriptedBehavior == LotScriptedBehavior.Patrol
                    ? "Patrol assigned · responds to harassment and escorts hooligans to this station."
                    : settings.scriptedBehavior == LotScriptedBehavior.Harass
                    ? "Harass assigned · follows and scares pedestrians in the evening."
                    : settings.scriptedBehavior == LotScriptedBehavior.Shopkeeper
                    ? "Shopkeeper assigned · uses the nearest marked pedestrian entrance."
                    : "Character behavior applied.");
            }
        }

        private InputField NumberField(Transform parent, string caption, int value, int top = 12, string suffix = "")
        {
            Label(parent, caption, 14, top, 400, 17);
            var field = Field(parent, suffix, 425, top, 81);
            field.gameObject.name = caption + " input";
            AddOutline(field.targetGraphic, Stroke);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 3;
            field.SetTextWithoutNotify(value.ToString());
            return field;
        }

        private void OpenGroundTexturePopup()
        {
            if (assetPopup || PlayerMode) return;
            category = "Textures";
            Refresh(rebuildPreview: false);
            CloseChoices();
            if (drawingPath) FinishGroundPath(false);
            if (drawingFence) FinishFencePath(false);
            var frame = CreatePicker("Lot Textures", "Search textures", out var search);
            Control(frame, "Texturize · Polygon brush", 20, 236, 520, OpenTexturePaint);
            CreatePickerResults(frame, 282);
            bool overlay = overlayBrush != null;
            var textureWealth = LotWealth.None;
            Button baseTab = null, overlayTab = null, one = null, four = null;
            baseTab = Control(frame, "Base Textures", 20, 103, 256, () => { overlay = false; Populate(search.text); });
            overlayTab = Control(frame, "Overlay Textures", 284, 103, 256, () => { overlay = true; Populate(search.text); });
            Label(frame, "Repeat over", 20, 146, 102, 16);
            one = Control(frame, "8 m", 126, 145, 90, () => SetSpan(1));
            four = Control(frame, "16 m", 222, 145, 146, () => SetSpan(2));
            AddTextureWealthFilter(frame, 190, value => { textureWealth = (LotWealth)value; Populate(search.text); });
            BindPickerSearch(search, Populate);

            void SetSpan(int span)
            {
                if (overlay) overlayBrushSpan = span;
                else session.Edit(lot => lot.baseTextureSpan = span);
                Refresh();
                Populate(search.text);
            }

            void Populate(string query)
            {
                var lot = session.Lot;
                int span = overlay ? overlayBrushSpan : lot.baseTextureSpan;
                MarkActive(baseTab, !overlay);
                MarkActive(overlayTab, overlay);
                MarkActive(one, span == 1);
                MarkActive(four, span == 2);
                var textures = (overlay ? LotGroundTexture.Overlay : LotGroundTexture.Base)
                    .Where(item=>item.IsAvailable && item.IsAvailableInEra(overlay,PathAuthoringEra)).ToArray();
                textures = textures.Where(item => item.Id.Length == 0 || textureWealth == LotWealth.None || item.AllowsWealth(overlay,textureWealth)).ToArray();
                PopulatePicker(query, textures,
                    Array.Empty<string>(), item => item.Id, item => item.Label, item => item.WealthGroup(overlay), item => item.Label + " " + item.WealthGroup(overlay),
                    item => item.Texture, _ => LotGlyph.Textures,
                    item => item.Id == (overlay ? overlayBrush?.Id : lot.baseTexture), item =>
                    {
                        if(!item.IsAvailableInEra(overlay,PathAuthoringEra)){Refresh("This texture is unavailable in the selected era.",rebuildPreview:false);return;}
                        if (overlay)
                        {
                            StopOverlay();
                            if (item.Id.Length == 0)
                            {
                                session.Edit(draft =>
                                {
                                    draft.overlayTexture = "";
                                    draft.overlays.Clear();
                                });
                            }
                            else
                            {
                                EnterTerrain();
                                overlayBrush = item;
                            }
                            CloseAssetPopup();
                            return;
                        }
                        session.Edit(draft =>
                        {
                            if (draft.baseTexture != item.Id && item.DefaultSpan != 1)
                                draft.baseTextureSpan = item.DefaultSpan;
                            draft.baseTexture = item.Id;
                        });
                        Refresh();
                        Populate(search.text);
                    }, item => !overlay && item.Id.Length == 0
                        ? "Use the district terrain"
                        : overlay && item.Id.Length != 0 ? "Drag to place " + item.Label : "Apply " + item.Label,
                    "No matching textures");
            }
        }

        private void SelectTerrain()
        {
            CloseChoices();
            if (drawingPath) FinishGroundPath(false);
            if (drawingFence) FinishFencePath(false);
            StopOverlay();
            EnterTerrain();
            Refresh();
        }

        private void EnterTerrain()
        {
            category = "Terrain";
            terrainMode = true;
            selected = armed = dragged = null;
            selectedPath = null;
            moving = false;
        }

        private void StopOverlay()
        {
            terrainMode = false;
            terrainTile = null;
            overlayBrush = null;
            ClearOverlayStroke();
        }

        private void ClearOverlayStroke()
        {
            overlayLast = null;
            overlayStroke.Clear();
            viewport.ClearOverlayPreview();
        }

        private Vector2 GridPosition(Vector2 point)
        {
            var gridPoint = (point + session.Lot.Size * .5f) / LotDefinition.TileMeters;
            return new Vector2(Mathf.Clamp(gridPoint.x, 0, session.Lot.width - .0001f),
                Mathf.Clamp(gridPoint.y, 0, session.Lot.length - .0001f));
        }

        private Rect TileBounds(Vector2Int tile) => new Rect(
            (Vector2)tile * LotDefinition.TileMeters - session.Lot.Size * .5f,
            Vector2.one * LotDefinition.TileMeters);

        private bool IsOnLot(Vector2 point) => LotFenceLayout.ClampToLot(point, session.Lot.Size * .5f) == point;

        private void PaintThrough(Vector2 start, Vector2 end)
        {
            var cell = Vector2Int.FloorToInt(start);
            var target = Vector2Int.FloorToInt(end);
            var delta = end - start;
            int stepX = Math.Sign(delta.x), stepY = Math.Sign(delta.y);
            while (true)
            {
                if (overlayStroke.Add(cell)) viewport.PreviewOverlayTile(TileBounds(cell));
                if (cell == target) break;

                float x = cell.x == target.x ? float.PositiveInfinity :
                    (cell.x + (stepX > 0 ? 1 : 0) - start.x) / delta.x;
                float y = cell.y == target.y ? float.PositiveInfinity :
                    (cell.y + (stepY > 0 ? 1 : 0) - start.y) / delta.y;
                if (x <= y) cell.x += stepX;
                if (y <= x) cell.y += stepY;
            }
        }

        private void EditOverlayTiles(List<Rect> tiles, LotGroundTexture brush, int rotate = 0)
        {
            if(brush!=null && !brush.IsAvailableInEra(true,PathAuthoringEra)){Refresh("This texture is unavailable in the selected era.",rebuildPreview:false);return;}
            var lot = session.Lot;
            if (brush == null && string.IsNullOrEmpty(lot.overlayTexture) &&
                !lot.overlays.Any(overlay => overlay.Bounds.Overlaps(tiles[0]))) return;
            var remaining = LotGroundOverlay.Cut(lot, tiles, rotate);
            if (brush != null)
            {
                foreach (var tile in tiles)
                    remaining.Add(new LotGroundOverlay
                    {
                        texture = brush.Id, span = overlayBrushSpan, min = tile.min, max = tile.max,
                        anchored = true,
                        anchor = -lot.Size * .5f + Vector2.one * (LotGroundTexture.RepeatMeters * overlayBrushSpan / 2f)
                    });
            }
            if (remaining.Count > LotGroundOverlay.MaxCount)
            {
                Refresh("This lot has reached its overlay limit.");
                return;
            }
            session.Edit(draft =>
            {
                draft.overlayTexture = "";
                draft.overlays = remaining;
            });
            Refresh();
        }

        private void RotateOverlay(int direction)
        {
            if (terrainMode && terrainTile.HasValue && overlayStroke.Count == 0)
                EditOverlayTiles(new List<Rect> { TileBounds(terrainTile.Value) }, null, direction);
        }

        private void OpenPathMaterialPopup() => OpenPathMaterialPopup(null);

        private void OpenPathMaterialPopup(LotPathDefinition path)
        {
            if(path!=null){OpenPathAppearancePopup(path);return;}
            if (assetPopup || PlayerMode || (path == null ? !groundPath.Finished : !session.Lot.paths.Contains(path))) return;
            CloseChoices();
            var frame = CreatePicker(path == null ? "Select path material" : "Change path material",
                "Search by material or category", out var search);
            var textureWealth = LotWealth.None;
            AddTextureWealthFilter(frame, 103, value => { textureWealth = (LotWealth)value; Populate(search.text); });
            CreatePickerResults(frame, 147);
            BindPickerSearch(search, Populate);
            void Populate(string query) => PopulatePicker(query, LotPathMaterial.All.Where(item => item.IsAvailable && item.IsAvailableInEra(PathAuthoringEra) &&
                (textureWealth == LotWealth.None || LotPropStyles.FindPath(item.Id)?.AllowsWealth(textureWealth) == true)).ToArray(), recentPathMaterials,
                item => item.Id, item => item.Label, LotPropStyles.PathGroup, item => item.Label + " " + LotPropStyles.PathGroup(item),
                item => item.Texture, _ => LotGlyph.Path, item => item.Id == path?.materialId,
                item => ApplyPathMaterial(path, item), item => "Pave this path with " + item.Label,
                "No matching materials");
        }

        private void ClearPickerRows()
        {
            foreach (Transform child in assetList)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private void PopulatePicker<T>(string query, T[] allowed, IReadOnlyList<string> recents,
            Func<T, string> id, Func<T, string> label, Func<T, string> group, Func<T, string> searchable,
            Func<T, Texture> thumbnail, Func<T, LotGlyph> icon, Func<T, bool> active,
            Action<T> select, Func<T, string> description, string emptyMessage) where T : class
        {
            ClearPickerRows();

            var terms = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            bool Matches(T item)
            {
                string text = searchable(item);
                return terms.All(term => text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            var recent = recents.Select(key => Array.Find(allowed, item => id(item) == key))
                .Where(item => item != null).Take(4).Where(Matches).ToArray();
            var matches = allowed.Where(Matches).ToArray();
            int y = 5;
            if (recent.Length != 0)
            {
                Heading("Recently used");
                foreach (var item in recent) Row(item);
            }

            foreach (var section in matches.Where(item => !recent.Contains(item))
                .GroupBy(group)
                .OrderBy(section =>
                {
                    int era = Array.FindIndex(CityForgeTimeline.Eras, item => item.Name == section.Key);
                    return era < 0 ? int.MaxValue : era;
                })
                .ThenBy(section => section.Key, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(section.Key)) Heading(section.Key);
                foreach (var item in section.OrderBy(label, StringComparer.OrdinalIgnoreCase)) Row(item);
            }
            if (matches.Length == 0)
                Heading(emptyMessage);

            assetList.sizeDelta = new Vector2(0, y + 5);
            assetList.anchoredPosition = Vector2.zero;
            assetScroll.StopMovement();

            void Heading(string title)
            {
                var text = Label(assetList, title, 12, y, 492, 17);
                text.color = Gold;
                y += 35;
            }

            void Row(T item)
            {
                var entry = Control(assetList, label(item), 8, y, 504, () => select(item), description: description(item));
                At((RectTransform)entry.transform, 8, y, 504, 62);
                var texture = thumbnail(item);
                if (texture)
                {
                    var preview = new GameObject("Asset thumbnail", typeof(RectTransform), typeof(RawImage))
                        .GetComponent<RawImage>();
                    preview.transform.SetParent(entry.transform, false);
                    preview.texture = texture;
                    preview.raycastTarget = false;
                    At(preview.rectTransform, 6, 4, 54, 54);
                }
                else AddGlyph(entry.transform, icon(item), 21, 19, 24);
                var caption = entry.GetComponentInChildren<Text>();
                caption.alignment = TextAnchor.MiddleLeft;
                caption.rectTransform.offsetMin = new Vector2(73, 0);
                MarkActive(entry, active(item));
                y += 68;
            }
        }

        private void RememberAsset(string id)
        {
            if (catalog && catalog.Find(id)?.category is "Buildings" or "Trees" or "Fences" or "Landscaping" or "Characters")
            {
                var key = catalog.Find(id).category == "Characters" ? BuildingGalleryPreferences.CharacterUsedKey : catalog.Find(id).category == "Landscaping" ? BuildingGalleryPreferences.LandscapingUsedKey : catalog.Find(id).category == "Fences" ? BuildingGalleryPreferences.FenceUsedKey : catalog.Find(id).category == "Trees" ? BuildingGalleryPreferences.TreeUsedKey : BuildingGalleryPreferences.UsedKey;
                var used = BuildingGalleryPreferences.Read(key);
                used.Add(id); BuildingGalleryPreferences.Save(key, used);
            }
            recentAssets.Remove(id);
            recentAssets.Insert(0, id);
            if (recentAssets.Count > 32) recentAssets.RemoveAt(32);
            PlayerPrefs.SetString(RecentAssetsKey, string.Join("|", recentAssets));
        }

        private void CommitEdgeBlend()
        {
            var path = selectedPath;
            if (path == null || PlayerMode) return;
            int blend = (int)edgeBlendSlider.value;
            if (session.Edit(_ => path.edgeBlend = blend))
                Refresh(rebuildPreview: false);
        }

        private string PathAuthoringEra => EraAppearance.EffectiveEra(session.Lot,appearancePreviewEra??ResidentialGround.LotEra(session.Lot));
        private void ApplyPathMaterial(LotPathDefinition path, LotPathMaterial material)
        {
            if(material==null||!material.IsAvailableInEra(PathAuthoringEra)){Refresh("This path surface is unavailable in the selected era.",rebuildPreview:false);return;}
            if (path == null)
            {
                FillGroundPath(material);
                return;
            }
            if (PlayerMode || !session.Lot.paths.Contains(path)) return;
            session.Edit(_ => path.materialId = material.Id);
            RememberPathMaterial(material.Id);
            CloseAssetPopup();
        }

        private void FillGroundPath(LotPathMaterial material)
        {
            if(material==null||!material.IsAvailableInEra(PathAuthoringEra)){Refresh("This path surface is unavailable in the selected era.",rebuildPreview:false);return;}
            if (!groundPath.Finished || PlayerMode) return;
            if (session.Lot.paths.Count >= LotPathDefinition.MaxPaths)
            {
                CloseAssetPopup();
                Refresh("This lot has reached its path limit.");
                return;
            }
            var path = new LotPathDefinition
            {
                points = groundPath.Points.ToArray(),
                closed = groundPath.Closed,
                curved = curvePath,
                width = pathWidth,
                materialId = material.Id,
                use = draftPathUse
            };
            if (!PathFits(path))
            {
                CloseAssetPopup();
                Refresh("Keep path markers within 20% beyond the lot edge.");
                return;
            }
            session.Edit(lot => lot.paths.Add(path));
            RememberPathMaterial(material.Id);
            ClearGroundPath();
            CloseAssetPopup();
            Refresh($"Placed {material.Label} path.");
        }

        private void RememberPathMaterial(string id)
        {
            recentPathMaterials.Remove(id);
            recentPathMaterials.Insert(0, id);
            if (recentPathMaterials.Count > 4) recentPathMaterials.RemoveAt(4);
            PlayerPrefs.SetString(RecentPathMaterialsKey, string.Join("|", recentPathMaterials));
        }

        private bool PathFits(LotPathDefinition path) =>
            path.points.All(point => LotPathDefinition.ContainsMarker(session.Lot, point));

        private static LotPathUse NextPathUse(LotPathUse use) =>
            use == LotPathUse.Pedestrian ? LotPathUse.Vehicle : LotPathUse.Pedestrian;

        private void OpenPathShapePicker()
        {
            if (PlayerMode || drawingPath || groundPath.Finished)
            {
                StartGroundPath();
                return;
            }
            var frame = CreatePicker("Paths", "", out var search);
            search.gameObject.SetActive(false);
            var shape = DefaultControls.CreateDropdown(new DefaultControls.Resources()).GetComponent<Dropdown>();
            shape.transform.SetParent(frame, false);
            At((RectTransform)shape.transform, 20, 104, 520, 38);
            shape.captionText.font = shape.itemText.font = font;
            shape.ClearOptions();
            shape.AddOptions(new List<string> { "Freehand", "Roundabout · 3 m", "Open rectangle · 3 m",
                "Half circle · 6 m", "Half circle · 3 m" });
            Control(frame, "Place path", 20, 152, 200, () =>
            {
                int selectedShape = shape.value;
                CloseAssetPopup();
                StartGroundPath();
                if (!drawingPath) return;
                pendingPathShape = selectedShape;
                if (pendingPathShape > 0)
                {
                    pathWidth = pendingPathShape == 3 ? 6 : 3;
                    curvePath = false;
                    viewport.ShowGroundPath(presetPreview, pathWidth, false, null);
                    Refresh("Move the outline over the lot and click to place it.", rebuildPreview: false);
                }
            }, LotGlyph.Path);
        }

        private bool MakePathPreset(PointWirePath target, Vector2 center)
        {
            target.Clear();
            if (pendingPathShape == 2)
            {
                foreach (var point in new[] { new Vector2(-6,-4), new Vector2(-6,4), new Vector2(6,4), new Vector2(6,-4) })
                    if (!Add(point)) { target.Clear(); return false; }
            }
            else
            {
                bool circle = pendingPathShape == 1;
                int count = circle ? 24 : 13;
                for (int i = 0; i < count; i++)
                {
                    float angle = Mathf.PI * i / 12f;
                    if (!Add(6f * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))))
                    {
                        target.Clear();
                        return false;
                    }
                }
            }
            return pendingPathShape == 1 ? target.TryClose() : target.TryFinishOpen();

            bool Add(Vector2 point) => LotPathDefinition.ContainsMarker(session.Lot, center + point) && target.TryAdd(center + point);
        }

        private void StartGroundPath()
        {
            CloseChoices();
            if (drawingPath || PlayerMode) return;
            if (session.Lot.paths.Count >= LotPathDefinition.MaxPaths)
            {
                Refresh("This lot has reached its path limit.");
                return;
            }
            StopOverlay();
            if (groundPath.Finished)
            {
                OpenPathMaterialPopup();
                return;
            }

            if (drawingFence) FinishFencePath(false);
            selected = armed = dragged = null;
            selectedPath = null;
            moving = false;
            category = "Paths";
            drawingPath = true;
            Refresh();
        }

        private void FinishGroundPath(bool close, bool commit = false)
        {
            drawingPath = false;
            if (!(close ? groundPath.TryClose() : groundPath.TryFinishOpen()))
            {
                // Enter with one marker must not throw away the sketch.
                drawingPath = groundPath.Points.Count > 0;
                Refresh("Add at least two markers, then press Enter.", rebuildPreview: false);
                return;
            }
            if (commit && !PlayerMode)
            {
                var material = recentPathMaterials.Select(LotPathMaterial.Find).FirstOrDefault(item => item != null && item.IsAvailable && item.IsAvailableInEra(PathAuthoringEra))
                    ?? LotPathMaterial.Find(LotPathMaterial.ResidentialFootpath)
                    ?? LotPathMaterial.All.FirstOrDefault(item => item.IsAvailable&&item.IsAvailableInEra(PathAuthoringEra));
                if (material != null) { FillGroundPath(material); return; }
            }
            Refresh(rebuildPreview: false);
        }

        private void ClearGroundPath()
        {
            drawingPath = false;
            pendingPathShape = 0;
            presetPreview.Clear();
            groundPath.Clear();
        }

        private Vector2? GroundPathPoint(Vector2 point) =>
            LotPathDefinition.ContainsMarker(session.Lot, point)
                ? LotFenceLayout.ClampToLot(SnapPoint(point), LotPathDefinition.MarkerLimits(session.Lot))
                : (Vector2?)null;

        private void SelectAllFenceSections()
        {
            CloseAssetPopup();
            var fences = session.Lot.objects.Where(item =>
                CanEdit(item) && catalog && catalog.Find(item.assetId)?.category == "Fences").ToArray();
            if (fences.Length == 0)
            {
                Refresh("No editable fence sections on this lot.");
                return;
            }

            ClearFencePath();
            ClearRepeat();
            selectedPath = null;
            armed = dragged = null;
            moving = false;
            selected = fences[0].id;
            if (fences.Length > 1)
                foreach (var fence in fences) selectedGroup.Add(fence.id);
            Refresh($"Selected {fences.Length} fence sections.");
        }

        private void SurroundLotWithFence()
        {
            CreateLotFenceGuide();
            OpenAssetPopup("Fences", "Fences");
        }

        private void ChooseFenceForDrawing()
        {
            CloseAssetPopup();
            ClearFencePath();
            choosingFenceForPath = true;
            OpenAssetPopup("Fences", "Choose fence for path");
        }

        private void StartFencePath()
        {
            CloseAssetPopup();
            StopOverlay();
            ClearFencePath();
            selected = armed = dragged = null;
            selectedPath = null;
            moving = false;
            drawingFence = true;
            viewport.ShowFencePath(fencePath);
            Refresh();
        }

        private void ClearFencePath()
        {
            drawingFence = false;
            chosenPathFence = null;
            fencePath.Clear();
            viewport.ShowFencePath(null);
        }

        private void FinishFencePath(bool close)
        {
            bool finished = close ? fencePath.TryClose() : fencePath.TryFinishOpen();
            drawingFence = false;
            if (!finished) ClearFencePath();
            else if (chosenPathFence != null)
            {
                FillFencePath(chosenPathFence);
                return;
            }
            Refresh();
        }

        private void FillFencePath(LotAssetCatalogEntry asset)
        {
            CloseAssetPopup();
            if (!LotFenceLayout.TryBuild(session.Lot, fencePath.Points, fencePath.Closed, asset,
                    out var pieces, out var error))
            {
                Refresh(error);
                return;
            }
            session.Edit(lot => lot.objects.AddRange(pieces));
            RememberAsset(asset.id);
            ClearFencePath();
            Refresh($"Placed {pieces.Count} fence pieces.");
        }

        private void ClearRepeat()
        {
            if (repeatSource == null) return;
            repeatSource = null;
            repeatPath.Clear();
            viewport.ShowRepeatPath(null, null);
        }

        private void RepeatAsset(Vector2 destination)
        {
            var source = repeatSource;
            var lot = session.Lot;
            var asset = catalog ? catalog.Find(source.assetId) : null;
            if (!lot.objects.Contains(source) || !CanEdit(source) || asset == null || !asset.prefab)
            {
                ClearRepeat();
                Refresh("Select an asset to repeat.", rebuildPreview: false);
                return;
            }

            var size = LotRuntimeLoader.Footprint(source, asset).size;
            var centerLimit = asset.category == "Trees" ? lot.Size * .5f : LotRuntimeLoader.PlacementHalfExtents(lot) - size * .5f;
            if (centerLimit.x < 0f || centerLimit.y < 0f || !LotRuntimeLoader.Fits(lot, source, asset))
            {
                Refresh("Move the selected asset closer to the lot before repeating it.", rebuildPreview: false);
                return;
            }

            // The pointer sets the row direction. Stop the final copy where its whole footprint fits.
            var requestedOffset = destination - source.position;
            float fraction = Mathf.Min(RepeatAxisFraction(source.position.x, requestedOffset.x, centerLimit.x),
                RepeatAxisFraction(source.position.y, requestedOffset.y, centerLimit.y));
            destination = source.position + requestedOffset * fraction;
            var offset = destination - source.position;
            float distance = offset.magnitude;
            var heading = offset.normalized;
            float radians = source.yaw * Mathf.Deg2Rad;
            var localHeading = new Vector2(heading.x * Mathf.Cos(radians) - heading.y * Mathf.Sin(radians),
                heading.x * Mathf.Sin(radians) + heading.y * Mathf.Cos(radians));
            var localSize = LotRuntimeLoader.Footprint(CopyAssetWithZeroYaw(), asset).size;
            float spacing = Mathf.Max(.01f, Mathf.Min(localSize.x / Mathf.Max(.00001f, Mathf.Abs(localHeading.x)),
                localSize.y / Mathf.Max(.00001f, Mathf.Abs(localHeading.y))));
            LotObjectDefinition CopyAssetWithZeroYaw()
            {
                var copy = CopyAsset(source, source.position);
                copy.yaw = 0f;
                return copy;
            }
            int count = Mathf.FloorToInt(distance / spacing);
            if (count == 0)
            {
                Refresh("Move the end point farther from the selected asset.", rebuildPreview: false);
                return;
            }
            if (count > 512 - lot.objects.Count)
            {
                Refresh("Shorten the row to stay within the lot's object limit.", rebuildPreview: false);
                return;
            }

            var copies = new List<LotObjectDefinition>(count);
            for (int i = 1; i <= count; i++)
            {
                var copy = CopyAsset(source, source.position + heading * (i * spacing));
                if (!LotRuntimeLoader.Fits(lot, copy, asset))
                {
                    Refresh("Keep the repeated assets inside the lot.", rebuildPreview: false);
                    return;
                }
                copies.Add(copy);
            }

            session.Edit(item => item.objects.AddRange(copies));
            ClearRepeat();
            Refresh($"Placed {count} {(count == 1 ? "copy" : "copies")}.");
        }

        private static float RepeatAxisFraction(float start, float offset, float limit) =>
            Mathf.Abs(offset) < .001f ? 1f :
                Mathf.Clamp01((Mathf.Sign(offset) * limit - start) / offset);

        private void CommitEntryMarker(Vector2 point)
        {
            var layout = session.Lot.zoningLayout;
            layout.hasEntrance = true;
            layout.entrance = point;
            if (layout.FitProblem(session.Lot) is { } problem)
            {
                Refresh(problem);
                return;
            }

            pickingLotEntrance = false;
            session.Edit(lot => lot.zoningLayout = layout);
            Refresh("Building entry marker set.");
        }

        private void SetSelectedPathWidth(int width)
        {
            var path = selectedPath;
            if (PlayerMode || path == null || path.width == width) return;
            session.Edit(_ => path.width = width);
            Refresh();
        }

        private void SetSelectedPathDepth(LotPathDepth depth)
        {
            var path = selectedPath;
            if (path == null || PlayerMode) return;
            session.Edit(_ =>
            {
                path.depth = depth;
                path.recessed = false;
            });
            Refresh();
        }

        private void Click(Vector2 point, string hit, LotPathDefinition pathHit)
        {
            CloseChoices();
            if (pickingLotEntrance)
            {
                CommitEntryMarker(point);
                return;
            }
            if (repeatSource != null)
            {
                RepeatAsset(SnapPoint(point));
                return;
            }
            if (terrainMode)
            {
                terrainTile = IsOnLot(point) ? Vector2Int.FloorToInt(GridPosition(point)) : (Vector2Int?)null;
                Refresh();
                return;
            }
            if (drawingPath)
            {
                if (pendingPathShape > 0)
                {
                    if (!MakePathPreset(groundPath, SnapPoint(point)))
                    {
                        Refresh("Move the preset inside the path placement area.", rebuildPreview: false);
                        return;
                    }
                    drawingPath = false;
                    pendingPathShape = 0;
                    Refresh(rebuildPreview: false);
                    OpenPathMaterialPopup();
                    return;
                }
                var marker = GroundPathPoint(point);
                if (!marker.HasValue) Refresh("Click on or near the lot to add a path marker.");
                else if (viewport.NearGroundPathStart(point)) FinishGroundPath(true);
                else if (groundPath.TryAdd(marker.Value)) Refresh(rebuildPreview: false);
                return;
            }
            if (drawingFence)
            {
                if (viewport.NearFenceStart(point)) FinishFencePath(true);
                else
                {
                    if (LotFenceLayout.IsNearLot(session.Lot, point))
                        fencePath.TryAdd(LotFenceLayout.ClampToLot(SnapPoint(point), session.Lot.Size * .5f));
                    else Refresh("Click on or near the lot to add a fence marker.");
                }
                return;
            }
            if (ArmedPreviewAsset is LotAssetCatalogEntry previewAsset)
            {
                if (!PlayerMode && previewAsset.category == "Buildings" && session.Lot.zoningLayout.Configured &&
                    session.Lot.zoningLayout.BuildingSlot.Contains(point))
                {
                    SeedBuildingFootprint(point, previewAsset);
                    return;
                }
                var position = PreviewPlacementPosition(point);
                if (!position.HasValue)
                {
                    Refresh("Choose a spot where the asset fits inside the lot.", rebuildPreview: false);
                    return;
                }
                if (session.Lot.objects.Count >= 512)
                {
                    Refresh("This lot has reached its object limit.", rebuildPreview: false);
                    return;
                }
                var placed = new LotObjectDefinition { assetId = previewAsset.id, position = position.Value, yaw = placementYaw, scale = placementScale,
                    varyTreeOnPlacement = randomizeTreeSpecies && previewAsset.category == "Trees" };
                if (previewAsset.fenceSpan > 0)
                {
                    placed.fenceLength = previewAsset.FencePlacementLength;
                    placed.fenceEndPost = true;
                }
                session.Edit(lot => lot.objects.Add(placed));
                selected = placed.id;
                if (randomizeTreeSpecies && previewAsset.category == "Trees")
                    armed = previewAsset.id;
                else if (previewAsset.category != "Fences")
                    armed = null;
                RememberAsset(previewAsset.id);
                Refresh();
                return;
            }
            // Prefer a visible path hit over an object's fallback footprint.
            if (!PlayerMode && !moving && armed == null && hit == null && pathHit != null)
            {
                selected = null;
                selectedPath = pathHit;
                Refresh();
                return;
            }

            var picked = Pick(point, hit);
            selectedPath = null;
            if (moving && selectedGroup.Count != 0 && Selection is { } anchor)
            {
                var items = SelectedAssets().ToArray();
                var delta = GroupOffset(items, SnapPoint(point) - anchor.position);
                if (delta.HasValue) session.Edit(_ =>
                {
                    foreach (var item in items) item.position += delta.Value;
                });
            }
            else if (moving)
                ChangeObject(item => item.position = MovePosition(item, point));
            else if (picked != null)
            {
                armed = null;
                if (ShiftHeld && Selection is { } anchorItem && CanEdit(anchorItem) && CanEdit(picked))
                {
                    var min = Vector2.Min(anchorItem.position, picked.position);
                    var max = Vector2.Max(anchorItem.position, picked.position);
                    const float edgeTolerance = .001f;
                    var range = Rect.MinMaxRect(min.x - edgeTolerance, min.y - edgeTolerance,
                        max.x + edgeTolerance, max.y + edgeTolerance);
                    selectedGroup.Clear();
                    foreach (var item in session.Lot.objects)
                        if (CanEdit(item) && range.Contains(item.position)) selectedGroup.Add(item.id);
                    if (selectedGroup.Count < 2) selectedGroup.Clear();
                }
                else selected = picked.id;
            }
            else if (armed != null && session.Lot.objects.Count < 512)
            {
                var item = new LotObjectDefinition { assetId = armed, position = SnapPoint(point) };
                var asset = catalog.Find(armed);
                if (asset.fenceSpan > 0)
                {
                    item.fenceLength = asset.FencePlacementLength;
                    item.fenceEndPost = true;
                }
                if (asset.category == "Fences")
                {
                    if (!LotFenceLayout.IsNearLot(session.Lot, point))
                    {
                        Refresh("Click on or near the lot to place the fence.");
                        return;
                    }
                    item.position = LotFenceLayout.ClampPiece(session.Lot, item, asset, item.position);
                }
                if (asset.category != "Fences" && varyPlacementSize) ApplyPlacementVariation(item);
                if (asset.category == "Fences" && !LotRuntimeLoader.Fits(session.Lot, item, asset))
                {
                    Refresh("This fence piece is too large for the lot.");
                    return;
                }
                session.Edit(lot => lot.objects.Add(item));
                selected = item.id;
                RememberAsset(item.assetId);
            }
            else
            {
                selected = null;
            }
            Refresh();
        }

        private LotObjectDefinition Pick(Vector2 point, string hit)
        {
            if (hit != null) return session.Lot.objects.Find(item => item.id == hit);
            return session.Lot.objects.LastOrDefault(item =>
            {
                var asset = catalog ? catalog.Find(item.assetId) : null;
                return asset != null && asset.category != "Trees" && LotRuntimeLoader.Footprint(item, asset).Contains(point);
            });
        }

        private LotAssetCatalogEntry ArmedPreviewAsset
        {
            get
            {
                var asset = catalog && armed != null ? catalog.Find(armed) : null;
                return asset?.IsCharacter == true || asset?.category is "Landscaping" or "Trees" || CanRotatePlacement(asset) ? asset : null;
            }
        }

        private static bool CanRotatePlacement(LotAssetCatalogEntry asset) =>
            asset?.category is "Buildings" or LotAssetCatalog.StreetFurniture or LotAssetCatalog.Transport or "Fences";

        private Vector2? RawPreviewPosition(Vector2 point) => ArmedPreviewAsset == null ? null : ArmedPreviewAsset.IsCharacter ? SnapCharacter(point) : SnapPoint(point);

        private Vector2? PreviewPlacementPosition(Vector2 point)
        {
            var asset = ArmedPreviewAsset;
            if (asset == null) return null;
            var position = asset.IsCharacter ? SnapCharacter(point) : SnapPoint(point);
            if (asset.category == "Fences")
            {
                if (!LotFenceLayout.IsNearLot(session.Lot, point)) return null;
                var fence = new LotObjectDefinition
                {
                    assetId = asset.id, position = position, yaw = placementYaw,
                    scale = placementScale, fenceLength = asset.FencePlacementLength
                };
                fence.position = LotFenceLayout.ClampPiece(session.Lot, fence, asset, position);
                return LotRuntimeLoader.Fits(session.Lot, fence, asset) ? fence.position : (Vector2?)null;
            }
            if (asset.category == "Trees")
            {
                var tree = new LotObjectDefinition { position = position, yaw = placementYaw, scale = placementScale };
                return LotRuntimeLoader.Fits(session.Lot, tree, asset) ? position : (Vector2?)null;
            }
            var candidate = new LotObjectDefinition {assetId=asset.id,position=position,yaw=placementYaw,scale=placementScale};
            return LotRuntimeLoader.Fits(session.Lot,candidate,asset)?position:(Vector2?)null;
        }

        private Vector2 SnapPoint(Vector2 point) =>
            snap ? new Vector2(Mathf.Round(point.x), Mathf.Round(point.y)) : point;

        private Vector2 SnapCharacter(Vector2 point)
        {
            var snapped = SnapPoint(point);
            bool onDeck = LotCharacterDeck.TryHeight(session.Lot, point, out float height);
            bool snappedOnDeck = LotCharacterDeck.TryHeight(session.Lot, snapped, out float snappedHeight);
            // A narrow porch can fall between grid points. Keep the clicked deck point in that case.
            return onDeck != snappedOnDeck || (onDeck && !Mathf.Approximately(height, snappedHeight)) ? point : snapped;
        }

        private Vector2 MovePosition(LotObjectDefinition item, Vector2 point)
        {
            var asset = catalog ? catalog.Find(item.assetId) : null;
            var snapped = asset?.IsCharacter == true ? SnapCharacter(point) : SnapPoint(point);
            return asset?.category == "Fences" || CanRotatePlacement(asset)
                ? LotFenceLayout.ClampPiece(session.Lot, item, asset, snapped)
                : snapped;
        }

        private void BeginMove(string hit, Vector2 point)
        {
            if (pickingLotEntrance) return;
            if (terrainMode)
            {
                if (overlayBrush == null || !IsOnLot(point)) return;
                var start = GridPosition(point);
                overlayLast = start;
                PaintThrough(start, start);
                return;
            }
            if (repeatSource != null || drawingFence || drawingPath || ArmedPreviewAsset != null || ShiftHeld) return;
            var item = Pick(point, hit);
            if (item == null) return;
            if (!selectedGroup.Contains(item.id)) selected = item.id;
            selectedPath = null;
            armed = null;
            moving = false;
            dragged = CanEdit(item) ? item.id : null;
            dragStart = point;
            dragPosition = item.position;
            dragOrigin = viewport.PreviewPosition(item.id) ?? item.position;
            Refresh();
        }

        private void PreviewMove(Vector2 point)
        {
            if (overlayStroke.Count != 0)
            {
                if (IsOnLot(point))
                {
                    var end = GridPosition(point);
                    PaintThrough(overlayLast ?? end, end);
                    overlayLast = end;
                }
                else overlayLast = null;
                return;
            }
            if (dragged == null) return;
            var item = session.Lot.objects.Find(candidate => candidate.id == dragged);
            if (item == null) return;
            if (selectedGroup.Count != 0)
            {
                var items = SelectedAssets().ToArray();
                var delta = GroupOffset(items, SnapPoint(item.position + point - dragStart) - item.position);
                if (!delta.HasValue) return;
                dragPosition = item.position + delta.Value;
                foreach (var member in items) viewport.PreviewMove(member.id, member.position + delta.Value);
                return;
            }
            dragPosition = MovePosition(item, dragOrigin + point - dragStart);
            viewport.PreviewMove(dragged, dragPosition);
        }

        private void EndMove()
        {
            if (overlayStroke.Count != 0)
            {
                var tiles = overlayStroke.Select(TileBounds).ToList();
                ClearOverlayStroke();
                EditOverlayTiles(tiles, overlayBrush);
                return;
            }
            if (dragged == null) return;
            var item = session.Lot.objects.Find(candidate => candidate.id == dragged);
            dragged = null;
            if (CanEdit(item) && item.position != dragPosition)
            {
                var delta = dragPosition - item.position;
                session.Edit(_ =>
                {
                    foreach (var member in SelectedAssets()) member.position += delta;
                });
            }
            Refresh();
        }

        private void ApplyPlacementVariation(LotObjectDefinition item)
        {
            var asset = catalog ? catalog.Find(item.assetId) : null;
            if (asset == null) return;
            if (asset.category == "Trees") { item.scale *= Mathf.Lerp(.85f, 1.15f, (float)placementRandom.NextDouble()); return; }
            var margin = LotRuntimeLoader.PlacementHalfExtents(session.Lot) - new Vector2(Mathf.Abs(item.position.x), Mathf.Abs(item.position.y));
            var footprint = LotRuntimeLoader.Footprint(item, asset).size * .5f;
            float max = Mathf.Min(1.15f, margin.x / footprint.x, margin.y / footprint.y);
            if (max < .85f) return;
            item.scale *= Mathf.Lerp(.85f, max, (float)placementRandom.NextDouble());
        }

        private void OnDestroy() { buildingGalleryThumbnails?.Dispose(); thumbnails.Dispose(); propertyThumbnails?.Dispose(); if (propertyFont) Destroy(propertyFont); }

        private LotObjectDefinition Selection => session.Lot.objects.Find(item => item.id == selected);

        private void RotateSelection()
        {
            var item = Selection;
            if (!CanEdit(item)) return;
            var asset = catalog ? catalog.Find(item.assetId) : null;
            session.Edit(_ =>
            {
                float oldYaw = item.yaw;
                item.yaw = (oldYaw + 45) % 360;
                if (asset?.category != "Buildings") return;
                var footprint = LotRuntimeLoader.Footprint(item, asset).size;
                var size = LotRuntimeLoader.PlacementHalfExtents(session.Lot) * 2f;
                if (footprint.x > size.x + .001f || footprint.y > size.y + .001f)
                    item.yaw = oldYaw;
                else
                    item.position = LotFenceLayout.ClampPiece(session.Lot, item, asset, item.position);
            });
            Refresh();
        }

        private void ChangeObject(Action<LotObjectDefinition> edit)
        {
            var item = Selection;
            if (CanEdit(item)) session.Edit(_ => edit(item));
            Refresh();
        }

        private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        private IEnumerable<LotObjectDefinition> SelectedAssets() => session.Lot.objects.Where(item =>
            item.id == selected || selectedGroup.Contains(item.id));

        private static LotObjectDefinition CopyAsset(LotObjectDefinition item, Vector2 position) => new()
        {
            assetId = item.assetId, position = position, yaw = item.yaw, scale = item.scale, elevation=item.elevation,
            fenceLength = item.fenceLength, fenceEndPost = item.fenceEndPost, characterScript = item.characterScript, vehicleScript = item.vehicleScript,
            varyTreeOnPlacement = item.varyTreeOnPlacement
        };

        private bool NudgeSelection()
        {
            var pixels = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) pixels.x -= 1;
            if (Input.GetKeyDown(KeyCode.RightArrow)) pixels.x += 1;
            if (Input.GetKeyDown(KeyCode.DownArrow)) pixels.y -= 1;
            if (Input.GetKeyDown(KeyCode.UpArrow)) pixels.y += 1;
            if (pixels == Vector2.zero || !viewport.TryScreenNudge(pixels, out var requested)) return false;

            var items = SelectedAssets().ToArray();
            var offset = GroupOffset(items, requested);
            if (offset.HasValue && offset.Value.sqrMagnitude > 0f)
            {
                session.Edit(_ =>
                {
                    foreach (var item in items) item.position += offset.Value;
                });
                Refresh();
            }
            return true;
        }

        private Vector2? GroupOffset(IEnumerable<LotObjectDefinition> items, Vector2 requested)
        {
            var half = session.Lot.Size * .5f;
            var min = Vector2.negativeInfinity;
            var max = Vector2.positiveInfinity;
            foreach (var item in items)
            {
                var asset = catalog ? catalog.Find(item.assetId) : null;
                if (asset == null || !asset.prefab || !CanEdit(item)) return null;
                var footprint = LotRuntimeLoader.Footprint(item, asset);
                min = Vector2.Max(min, -half - footprint.min);
                max = Vector2.Min(max, half - footprint.max);
            }
            if (min.x > max.x || min.y > max.y) return null;
            return Vector2.Min(Vector2.Max(requested, min), max);
        }

        private void Duplicate() => PasteAssets(SelectedAssets().Where(CanEdit).ToArray());

        private void PasteAssets(LotObjectDefinition[] items, Vector2? target = null)
        {
            if (items.Length == 0) return;
            if (items.Length > 512 - session.Lot.objects.Count)
            {
                Refresh("There isn't room for all the copies within the lot's object limit.", rebuildPreview: false);
                return;
            }
            var offset = GroupOffset(items, target.HasValue ? target.Value - items[0].position : Vector2.one);
            if (!offset.HasValue)
            {
                Refresh("The copied assets don't fit on this lot.", rebuildPreview: false);
                return;
            }

            var copies = items.Select(item => CopyAsset(item, item.position + offset.Value)).ToArray();
            session.Edit(lot => lot.objects.AddRange(copies));
            selected = copies[0].id;
            selectedGroup.Clear();
            if (copies.Length > 1)
                foreach (var copy in copies) selectedGroup.Add(copy.id);
            selectedPath = null;
            armed = null;
            moving = false;
            Refresh($"Pasted {copies.Length} {(copies.Length == 1 ? "asset" : "assets")} · Drag to move");
        }

        private void Delete()
        {
            if (terrainMode)
            {
                if (terrainTile.HasValue && overlayStroke.Count == 0)
                    EditOverlayTiles(new List<Rect> { TileBounds(terrainTile.Value) }, null);
                return;
            }
            if (selectedPath != null && !PlayerMode)
            {
                session.Edit(lot => lot.paths.Remove(selectedPath));
                selectedPath = null;
                Refresh();
                return;
            }
            var items = SelectedAssets().Where(CanEdit).ToArray();
            if (items.Length == 0) return;
            session.Edit(lot =>
            {
                foreach (var item in items) lot.objects.Remove(item);
            });
            selected = null;
            moving = false;
            Refresh();
        }

        private InputField CostField(string label, float x, Action<LotDefinition, int> edit)
        {
            Label(inspector, label, x + 5, 95, 145, 15);
            var field = Field(inspector, label, x, 127, 151);
            field.gameObject.name = label + " input";
            field.interactable = !PlayerMode;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 10;
            AddOutline(field.targetGraphic, Stroke);
            field.onEndEdit.AddListener(text =>
            {
                if (PlayerMode) return;
                if (int.TryParse(text, out int amount) && amount >= 0)
                {
                    session.Edit(lot => edit(lot, amount));
                    Refresh(rebuildPreview: false);
                }
                else Refresh("Enter a non-negative whole number for " + label.ToLowerInvariant() + ".",
                    rebuildPreview: false);
            });
            return field;
        }

        private bool HasUnfinishedLot => session.Dirty || groundPath.Points.Count != 0 || fencePath.Points.Count != 0;

        private void NewLot()
        {
            if (assetPopup) return;
            CloseChoices();
            if (!HasUnfinishedLot)
            {
                OpenLot(new LotDefinition(), chooseType: true);
                return;
            }
            var frame = CreateModal("Start a new lot");
            Label(frame, "Discard the current unsaved changes and start a new lot?", 20, 64, 520, 16);
            Control(frame, "Discard and start new", 322, 115, 218, () =>
            {
                CloseAssetPopup();
                OpenLot(new LotDefinition(), chooseType: true);
            });
        }

        private void OpenLot(LotDefinition lot, bool chooseType = false)
        {
            choosingNewLotType = chooseType && !PlayerMode;
            propBrowserState = null;
            pickingLotEntrance = false;
            if (!lotOpen)
            {
                lotOpen = true;
                foreach (var panel in editingUi) panel.SetActive(true);
                if(tooltip)tooltip.transform.parent.gameObject.SetActive(false);
            }
            category = null;
            session.Open(lot);
            selected = armed = dragged = null;
            selectedPath = null;
            moving = false;
            ClearFencePath();
            ClearGroundPath();
            StopOverlay();
            CloseChoices();
            Refresh();
        }

        private void OpenSavedLots(LotType type)
        {
            if (assetPopup) return;
            CloseChoices();
            string itemName = type == LotType.Template ? "template" : type == LotType.Zoning ? "zoning lot" : "lot";
            LotLibrary.Entry[] entries;
            try { entries = library.List(type); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Refresh($"Could not open the saved {itemName} library.");
                return;
            }

            var frame = CreateModal(type == LotType.Template ? "Lot Templates" : "Open", 740, 640);
            if (type != LotType.Template)
            {
                AddTab("Lots", LotType.Playable, 20);
                AddTab("Growable Lots", LotType.Zoning, 172);
            }

            void AddTab(string label, LotType target, int x)
            {
                var tab = Control(frame, label, x, 49, 142, () =>
                {
                    if (type == target) return;
                    CloseAssetPopup();
                    OpenSavedLots(target);
                });
                MarkActive(tab, type == target);
            }
            var search = Field(frame, $"Search saved {itemName}s", 20, 88, 420);
            var eraObject = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            eraObject.name = "Saved lot First Era filter";
            eraObject.transform.SetParent(frame, false);
            At((RectTransform)eraObject.transform, 452, 88, 268, 36);
            var eraFilter = eraObject.GetComponent<Dropdown>();
            eraFilter.ClearOptions();
            eraFilter.AddOptions(new[] { "First Era: All" }.Concat(CityForgeTimeline.Eras.Select(e => e.Name)).ToList());
            foreach (var text in eraObject.GetComponentsInChildren<Text>(true)) { text.font = font; text.fontSize = 16; text.color = Gold; }
            foreach (var image in eraObject.GetComponentsInChildren<Image>(true)) image.color = ButtonColor;
            var wealth = new bool[3];
            var uses = new bool[3];
            void AddFilter(string label, bool[] values, int index, int x, int width)
            {
                Button filter = null;
                filter = Control(frame, "☐ " + label, x, 127, width, () =>
                {
                    values[index] = !values[index];
                    filter.GetComponentInChildren<Text>().text = (values[index] ? "☑ " : "☐ ") + label;
                    MarkActive(filter, values[index]);
                    Render(search.text.Trim());
                });
            }
            var notice = Label(frame, "", 20, 537, 700, 15);
            notice.color = Gold;
            CreatePickerResults(frame, type == LotType.Zoning ? 168 : 134, 108);
            LotLibrary.Entry selectedEntry = null;
            var rows = new Dictionary<LotLibrary.Entry, Button>();
            bool confirmLoad = false, confirmDelete = false;
            Button load = null, delete = null;
            load = Control(frame, "Load", 358, 584, 170, LoadSelected, description: $"Open the selected {itemName}");
            delete = Control(frame, "Delete", 538, 584, 182, DeleteSelected,
                description: $"Delete the selected {itemName} from the library");
            if (type == LotType.Zoning)
            {
                for (int i = 0; i < 3; i++)
                {
                    AddFilter(new string('$', i + 1), wealth, i, 20 + 68 * i, 62);
                    AddFilter(new[] { "Residential", "Commercial", "Industrial" }[i], uses, i, 242 + 146 * i, 136);
                }
            }

            eraFilter.onValueChanged.AddListener(_ => Render(search.text.Trim()));
            BindPickerSearch(search, Render);

            void Render(string query)
            {
                ClearPickerRows();
                rows.Clear();
                if (selectedEntry != null && !Matches(selectedEntry.Lot, query))
                {
                    selectedEntry = null;
                    confirmLoad = confirmDelete = false;
                }
                int y = 5;
                foreach (var entry in entries)
                {
                    var lot = entry.Lot;
                    if (!Matches(lot, query)) continue;
                    var row = Control(assetList, lot.name, 8, y, 684, () =>
                    {
                        selectedEntry = entry;
                        confirmLoad = confirmDelete = false;
                        foreach (var pair in rows) MarkActive(pair.Value, pair.Key == selectedEntry);
                        UpdateActions();
                    });
                    At((RectTransform)row.transform, 8, y, 684, 58);
                    var title = row.GetComponentInChildren<Text>();
                    At(title.rectTransform, 10, 1, 664, 32);
                    title.alignment = TextAnchor.MiddleLeft;
                    var details = Label(row.transform,
                        type == LotType.Zoning ? $"{lot.zoningLayout.Label}  ·  {lot.width} × {lot.length} tiles  ·  " +
                            $"Slot {lot.zoningLayout.buildingSize.x:0.##} × {lot.zoningLayout.buildingSize.y:0.##} m" :
                            $"{lot.width} × {lot.length} tiles  ·  Cost {lot.cost:N0}  ·  Monthly {lot.monthlyCost:N0}  ·  {entry.SavedUtc.ToLocalTime():g}",
                        10, 26, 664, 13);
                    details.color = new Color32(174, 189, 200, 255);
                    At(details.rectTransform, 10, 28, 664, 26);
                    rows.Add(entry, row);
                    MarkActive(row, entry == selectedEntry);
                    y += 64;
                }
                if (y == 5) Label(assetList, entries.Length == 0 ? $"No saved {itemName}s yet." : $"No matching {itemName}s.", 12, 5, 664, 17);
                assetList.sizeDelta = new Vector2(0, Mathf.Max(45, y + 5));
                assetList.anchoredPosition = Vector2.zero;
                assetScroll.StopMovement();
                UpdateActions();
            }

            bool Matches(LotDefinition lot, string query) =>
                (eraFilter.value == 0 || LotClassification.Era(lot)?.id == CityForgeTimeline.Eras[eraFilter.value - 1].id) &&
                (type != LotType.Zoning || (Allows(wealth, (int)lot.zoningLayout.wealth - 1) &&
                    Allows(uses, ((int)lot.zoningLayout.zone - 1) / 3))) &&
                (lot.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (type == LotType.Zoning && lot.zoningLayout.Label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));

            static bool Allows(bool[] filters, int index) =>
                !filters.Any(value => value) || (index >= 0 && index < filters.Length && filters[index]);

            void UpdateActions(string message = null)
            {
                load.interactable = delete.interactable = selectedEntry != null;
                load.GetComponentInChildren<Text>().text = confirmLoad ? "Discard and load" : "Load";
                delete.GetComponentInChildren<Text>().text = confirmDelete ? "Confirm delete" : "Delete";
                notice.text = message ?? (confirmDelete ? $"Delete the selected {itemName} permanently?"
                    : confirmLoad ? "Discard the current unsaved changes?" : "");
            }

            void LoadSelected()
            {
                if (selectedEntry == null) return;
                confirmDelete = false;
                if (HasUnfinishedLot && !confirmLoad)
                {
                    confirmLoad = true;
                    UpdateActions();
                    return;
                }
                try
                {
                    var lot = library.Load(selectedEntry.Lot.id);
                    if (lot.type != type) throw new InvalidDataException("Saved lot type changed.");
                    CloseAssetPopup();
                    OpenLot(lot);
                }
                catch (Exception error) when (error is IOException || error is InvalidDataException ||
                    error is UnauthorizedAccessException || error is ArgumentException)
                {
                    confirmLoad = false;
                    UpdateActions($"Could not load the selected {itemName}.");
                }
            }

            void DeleteSelected()
            {
                if (selectedEntry == null) return;
                confirmLoad = false;
                if (!confirmDelete)
                {
                    confirmDelete = true;
                    UpdateActions();
                    return;
                }
                try
                {
                    string id = selectedEntry.Lot.id;
                    library.Delete(id);
                    if (session.Lot.id == id) session.MarkUnsaved();
                    entries = entries.Where(entry => entry.Lot.id != id).ToArray();
                    selectedEntry = null;
                    confirmDelete = false;
                    Refresh(rebuildPreview: false);
                    Render(search.text);
                    UpdateActions($"Saved {itemName} deleted.");
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    confirmDelete = false;
                    UpdateActions($"Could not delete the selected {itemName}.");
                }
            }
        }

        private void Save(LotType type)
        {
            if (viewport) viewport.EndTexturePaint();
            if (!PlayerMode && LotClassification.FindCategory(session.Lot.category)?.id == "industrial")
            {
                if (type == LotType.Zoning) type = LotType.Playable;
                if (session.Lot.zoningLayout.Configured)
                    session.Edit(lot =>
                    {
                        lot.zoningLayout = default;
                    });
            }
            var problem = Validate();
            if (problem != null)
            {
                ShowSaveProblem(problem);
                return;
            }
            try
            {
                if (PlayerMode)
                {
                    savePlayer(LotCustomizationService.CreateOverride(playerLot, session.Lot, catalog));
                    goBack();
                    return;
                }
                var saved = library.SaveAs(session.Lot, type);
                bool copied = saved != session.Lot;
                if (copied) session.Open(saved);
                else session.MarkSaved();
                Refresh(type == LotType.Template ? "Template saved." : type == LotType.Zoning ? "Growable lot saved." :
                    copied ? "Playable lot saved as a copy." : "Lot saved.",
                    rebuildPreview: false);
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException)
            {
                ShowSaveProblem((type == LotType.Template ? "Could not save the template. " : "Could not save the lot. ") + error.Message);
            }
        }

        private void ShowSaveProblem(string problem)
        {
            Refresh(problem, rebuildPreview: false);
            CloseAssetPopup();
            var frame = CreateModal("Unable to save lot", 620, 240);
            var message = Label(frame, problem, 24, 65, 572, 18);
            At(message.rectTransform, 24, 65, 572, 100);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            Control(frame, "OK", 252, 184, 116, CloseAssetPopup);
        }

        private string Validate()
        {
            if (choosingNewLotType) return "Choose Growable Lot or Single Building Lot to get started.";
            var zoning = session.Lot.zoningLayout;
            if (zoning.Configured)
            {
                if (!zoning.Valid) return "Review the growable layout settings.";
                var fitProblem = zoning.FitProblem(session.Lot);
                if (fitProblem != null) return fitProblem;
            }
            if(!PlayerMode&&zoning.buildingRow&&!LotRowBuildings.TryPack(session.Lot,catalog,session.Lot.id,out _,out var rowProblem))return rowProblem;
            if (zoning.Configured && SlotOverlapsBuilding(session.Lot, zoning))
                return "Move fixed buildings out of the variable slot.";
            if (!session.Lot.HasValidCapitalSettings()) return "Review the lot requirements and capital bonus.";
            foreach (var item in session.Lot.objects)
            {
                var asset = catalog ? catalog.Find(item.assetId) : null;
                if (asset == null || !asset.prefab) return "Missing asset: " + item.assetId;
                if (!LotRuntimeLoader.Fits(session.Lot, item, asset))
                    return "Move objects inside the lot before saving.";
            }
            if (session.Lot.paths.Any(path => !PathFits(path)))
                return "Keep path markers within 20% beyond the lot edge.";
            var half = session.Lot.Size * .5f;
            if (session.Lot.overlays.Any(overlay =>
                LotFenceLayout.ClampToLot(overlay.min, half) != overlay.min ||
                LotFenceLayout.ClampToLot(overlay.max, half) != overlay.max))
                return "Keep overlay areas inside the lot before saving.";
            return null;
        }

        private static string ChoiceLabel(string value) =>
            (string.IsNullOrEmpty(value) ? "Unspecified" : value) + "  ▾";

        private void Refresh(string message = null, bool rebuildPreview = true)
        {
            if (rebuildPreview && viewport && viewport.TexturePainting) viewport.EndTexturePaint();
            confirmDiscard = false;
            if (!lotOpen) return;
            if (rebuildPreview) ClearRepeat();
            var lot = session.Lot;
            if (selectedPath != null && !lot.paths.Contains(selectedPath)) selectedPath = null;
            if (waterfrontRowsLabel)
                waterfrontRowsLabel.text = lot.IsWaterfront ? $"Waterfront: {lot.waterfrontRows} {lot.waterfrontSide}  ▾" : "Waterfront: Land only  ▾";
            width.text = lot.width + "  ▾";
            length.text = lot.length + "  ▾";
            nameField.SetTextWithoutNotify(lot.name);
            costField.SetTextWithoutNotify(lot.cost.ToString());
            monthlyCostField.SetTextWithoutNotify(lot.monthlyCost.ToString());
            var parentCategory = LotClassification.FindCategory(lot.category);
            lotCategoryLabel.text = ChoiceLabel(parentCategory?.name ?? lot.category);
            lotSubcategoryLabel.text = ChoiceLabel(LotClassification.SubcategoryName(lot.category, lot.subcategory));
            bool growable = lot.zoningLayout.Configured;
            if (growable) choosingNewLotType = false;
            inspector.gameObject.SetActive(!choosingNewLotType);
            if (lotTypeChoices) lotTypeChoices.gameObject.SetActive(choosingNewLotType);
            if (inspectorHeading && !PlayerMode) inspectorHeading.text = "›   " + (growable ? "Growable Lot" : "Single Building Lot");
            if (growableLayoutButton) growableLayoutButton.gameObject.SetActive(growable);
            if (lotGroundButton) At((RectTransform)lotGroundButton.transform, growable ? 177 : 15, 697, growable ? 150 : 312, 36);
            var inspectorWealth = growable ? lot.zoningLayout.wealth : lot.wealth;
            string wealthIndicator = inspectorWealth == LotWealth.None ? "Unspecified" : new string('$', (int)inspectorWealth);
            bool industrial = LotClassification.FindCategory(lot.category)?.id == "industrial";
            lotWealthLabel.text = growable || PlayerMode ? wealthIndicator : ChoiceLabel(wealthIndicator);
            lotWealth.interactable = !PlayerMode && !growable;
            if (growableLayoutButton) growableLayoutButton.interactable = !industrial;
            lotEraLabel.text = ChoiceLabel(LotClassification.Era(lot)?.Name ??
                (lot.firstEraYear > 0 ? lot.firstEraYear.ToString() : lot.firstEraId));
            lotCategory.interactable = lotEra.interactable = !PlayerMode;
            lotSubcategory.interactable = !PlayerMode && parentCategory != null;
            snapLabel.text = snap ? "Snap: On" : "Snap: Off";
            gridLabel.text = grid ? "Grid: On" : "Grid: Off";
            lotTitle.text = lot.type == LotType.Template ? lot.name + "  ·  Template" :
                lot.zoningLayout.Configured ? lot.name + "  ·  " + lot.zoningLayout.Label : lot.name;
            lotSummary.text = $"{lot.width} × {lot.length} tiles  ·  {lot.objects.Count} objects" + (session.Dirty ? "  ·  Unsaved changes" : "");
            var item = Selection;
            bool hasSelection = item != null;
            bool propertySelection = !PlayerMode && selectedGroup.Count < 2 && item != null && catalog && catalog.Find(item.assetId)?.category == "Buildings";
            if (buildingPropertiesButton) buildingPropertiesButton.gameObject.SetActive(propertySelection);
            if (editBuildingButton)
            {
                editBuildingButton.gameObject.SetActive(propertySelection);
                editBuildingButton.interactable = propertySelection;
            }
            At(selectedLabel.rectTransform, 20, 482, propertySelection ? 186 : 308, 36);
            selectedLabel.fontSize = propertySelection ? 14 : 18;
            if (!hasSelection) selectedGroup.Clear();
            else if (selectedGroup.Count != 0)
            {
                selectedGroup.RemoveWhere(id => !lot.objects.Exists(candidate => candidate.id == id));
                if (selectedGroup.Count < 2) selectedGroup.Clear();
            }
            bool singleEditable = selectedGroup.Count < 2 && CanEdit(item);
            rotateSelectionButton.interactable = shrinkSelectionButton.interactable = growSelectionButton.interactable = singleEditable;
            scriptButton.interactable = singleEditable && CanScript(item);
            if (!hasSelection) moving = false;
            selectionToolbar.gameObject.SetActive(hasSelection);
            bool editableTree = singleEditable && catalog && catalog.Find(item.assetId)?.category == "Trees";
            varyTreeButton.gameObject.SetActive(editableTree);
            At(selectionToolbar, 648, 147, propertySelection ? 432 : 385, 141);
            handTool.GetComponentInChildren<Text>().text = viewport.HandTool ? "Pan: On" : "Pan: Off";
            MarkActive(handTool, viewport.HandTool);
            if (editableTree)
            {
                varyTreeButton.GetComponentInChildren<Text>().text = item.varyTreeOnPlacement
                    ? "Vary when placed: On" : "Vary when placed: Off";
                MarkActive(varyTreeButton, item.varyTreeOnPlacement);
            }
            pathSelectionToolbar.gameObject.SetActive(selectedPath != null);
            selectedPathUseButton.GetComponentInChildren<Text>().text = (selectedPath?.use ?? LotPathUse.Pedestrian).ToString();
            draftPathUseButton.GetComponentInChildren<Text>().text = draftPathUse.ToString();
            for (int i = 0; i < selectedPathWidths.Count; i++)
                MarkActive(selectedPathWidths[i], selectedPath?.width == LotPathSurface.Widths[i]);
            bool sunkPath = selectedPath != null && selectedPath.depth != LotPathDepth.Flat;
            MarkActive(flatPathButton, selectedPath != null && !selectedPath.HasRecess);
            MarkActive(halfFootPathButton, selectedPath?.depth == LotPathDepth.HalfFoot);
            MarkActive(oneFootPathButton, selectedPath?.depth == LotPathDepth.OneFoot);
            pathBorderButton.interactable = sunkPath;
            pathBorderButton.GetComponentInChildren<Text>().text = $"Border: {LotPathBorders.Label(selectedPath?.border ?? LotPathBorder.None)}";
            edgeBlendSlider.interactable = !sunkPath;
            if (!edgeBlendSlider.PointerHeld)
            {
                int blend = selectedPath?.edgeBlend ?? 0;
                edgeBlendSlider.SetValueWithoutNotify(blend);
                edgeBlendLabel.text = sunkPath ? "Edge Blending (Flat only)" : $"Edge Blending {blend}%";
            }
            MarkActive(curveSelectedCorners, selectedPath?.curved == true);
            MarkActive(curveDraftCorners, curvePath);
            MarkActive(selectTool, !viewport.HandTool && !moving && armed == null);
            MarkActive(moveTool, !viewport.HandTool && moving);
            foreach (var pair in categoryButtons) MarkActive(pair.Value, pair.Key == category);
            if (terrainTile.HasValue && (terrainTile.Value.x >= lot.width || terrainTile.Value.y >= lot.length))
                terrainTile = null;
            terrainInspector.gameObject.SetActive(terrainTile.HasValue);
            float inspectorHeight = terrainTile.HasValue ? (PlayerMode ? 740 : 904) : (PlayerMode ? 618 : 782);
            if (!PlayerMode)
            {
                foreach (var pair in inspectorBaseY)
                {
                    if (!pair.Key) continue;
                    var point = pair.Key.anchoredPosition;
                    point.y = pair.Value - (growable && pair.Value <= -95 ? 96 : 0);
                    pair.Key.anchoredPosition = point;
                }
                if (growable)
                {
                    At((RectTransform)growableLayoutButton.transform, 15, 102, 312, 36);
                    At((RectTransform)lotEra.transform, 140, 146, 187, 36);
                    At(lotEraCaption.rectTransform, 20, 146, 116, 24);
                    inspectorHeight += 96;
                }
            }
            inspector.sizeDelta = new Vector2(0, inspectorHeight);
            MarkActive(saveLot, session.Dirty);
            if (terrainTile.HasValue)
            {
                var tile = TileBounds(terrainTile.Value);
                bool hasOverlay = !string.IsNullOrEmpty(lot.overlayTexture) ||
                    lot.overlays.Any(overlay => overlay.Bounds.Overlaps(tile));
                terrainTileLabel.text = $"Tile {terrainTile.Value.x + 1}, {terrainTile.Value.y + 1}" +
                    (hasOverlay ? "" : " · No overlay");
                rotateOverlayLeft.interactable = rotateOverlayRight.interactable = hasOverlay;
            }
            MarkActive(terrainTool, terrainMode);
            MarkActive(textureTool, overlayBrush != null);
            overlayModeLabel.transform.parent.gameObject.SetActive(terrainMode);
            overlayModeLabel.text = overlayBrush != null
                ? $"Terrain · {overlayBrush.Label} · Esc to exit"
                : "Terrain · Click a tile · Delete clears overlay";
            undo.interactable = session.CanUndo;
            redo.interactable = session.CanRedo;
            selectedLabel.text = selectedPath != null
                ? $"Selected: {LotPathMaterial.Find(selectedPath.materialId).Label} path · {selectedPath.width} m"
                : selectedGroup.Count > 1 ? $"Selected: {selectedGroup.Count} assets"
                : item == null ? "Selected: None" :
                $"Selected: {catalog?.Find(item.assetId)?.label ?? item.assetId} · {item.yaw:0}° · {item.scale:0.##}×";
            chooseFence.gameObject.SetActive(fencePath.Finished);
            choosePathMaterial.gameObject.SetActive(groundPath.Finished);
            At((RectTransform)choosePathMaterial.transform, fencePath.Finished ? 240 : 22, 207, 220, 36);
            pathTools.gameObject.SetActive(drawingPath || groundPath.Finished);
            MarkActive(pathTool, drawingPath || groundPath.Finished);
            for (int i = 0; i < LotPathSurface.Widths.Length; i++) MarkActive(pathWidthButtons[i], LotPathSurface.Widths[i] == pathWidth);
            finishPath.interactable = drawingPath && groundPath.Points.Count >= 2;
            clearPath.interactable = groundPath.Points.Count > 0;
            var hint = viewport.HandTool ? "Pan · Drag to pan · Arrow keys to inspect · Reset view to center the lot" : pickingLotEntrance ? "Click inside the blue building slot to place the entry marker · Esc to cancel"
                : repeatSource != null ? "Click or press Enter at the end of the row · Esc to cancel"
                : terrainMode ? "Click to select · Delete clears overlay · Drag to paint with a texture"
                : drawingPath ? "Click to add points · Enter to finish · Esc to cancel · Click start to close"
                : drawingFence ? "Click to add markers · Enter to place fence · Click start to close · Esc to cancel"
                : groundPath.Finished ? "Select path material to pave the amber ribbon"
                : fencePath.Finished ? "Choose a fence to fill the purple path · Esc to discard the guide"
                : moving ? "Click to move" : CanRotatePlacement(ArmedPreviewAsset) ? "Click to place · R to rotate · Esc to cancel"
                : armed != null ? "Click to place"
                : selectedGroup.Count > 1 ? "Arrow keys to nudge · Drag to move the group"
                : CanEdit(item) ? "Arrow keys to nudge · Shift-click to select a range · R to repeat · H to hide/show"
                : !PlayerMode && lot.zoningLayout.Configured && lot.zoningLayout.buildingRow
                    ? "Cyan edges resize · inside moves · Esc deselects · Shift-drag or Shift + arrows to orbit · Building choices explains fit limits"
                : !PlayerMode && lot.zoningLayout.Configured && growthPreviews.Length > 0
                    ? "Delete removes the preview building from this lot’s growable options"
                    : "Drag an asset to move · Right drag or Shift + arrows to orbit · Shift + 0 to reset";
            var issue = Validate();
            validation.text = issue ?? "No validation issues";
            validation.color = issue == null ? new Color32(142, 211, 141, 255) : Gold;
            status.text = $"{lot.width} × {lot.length}  |  {lot.objects.Count} objects" +
                (session.Dirty ? "  |  Unsaved" : "") + "  |  " + (message ?? (pickingLotEntrance || repeatSource != null || drawingPath || groundPath.Finished || drawingFence || fencePath.Finished ? hint : issue ?? hint));
            viewport.EnableFootprintEditing(!viewport.HandTool && !PlayerMode && !assetPopup && !terrainMode &&
                repeatSource == null && !drawingPath && !drawingFence && ArmedPreviewAsset == null);
            viewport.SetCharacterFocus(category == "Characters");
            viewport.SetMoveState(dragged, moving);
            viewport.SetPlacementGhost(assetPopup || viewport.HandTool ? null : ArmedPreviewAsset, RawPreviewPosition, placementYaw, placementScale, p => PreviewPlacementPosition(p).HasValue);
            viewport.ShowGroundPath(pendingPathShape > 0 ? presetPreview : drawingPath || groundPath.Finished ? groundPath : null,
                pathWidth, curvePath, pendingPathShape > 0 ? null : GroundPathPoint);
            viewport.PickingEntryMarker = pickingLotEntrance;
            growthPreviewTools.gameObject.SetActive(!PlayerMode && lot.zoningLayout.Configured);
            if (rebuildPreview)
                viewport.Refresh(lot, catalog, selected, selectedGroup, selectedPath, grid,
                    terrainTile.HasValue ? TileBounds(terrainTile.Value) : (Rect?)null, ResolveGrowthPreview(lot), ResolveRowPreview(lot), appearancePreviewEra);
        }

        private LotObjectDefinition ResolveGrowthPreview(LotDefinition lot)
        {
            if (PlayerMode || !lot.zoningLayout.Configured) return null;
            if (growthPreviewLotId != lot.id)
            {
                growthPreviewLotId = lot.id;
                rowPreviewVisible=false;rowPreviewSeed=0;
                growthPreviewId = lot.zoningLayout.previewBuildingId;
            }

            if(lot.zoningLayout.buildingRow){
                bool fits=LotRowBuildings.TryPack(lot,catalog,lot.id+":"+rowPreviewSeed,out var row,out var problem);
                var rowChoices = catalog.entries.Where(a => a != null && layoutChoice(a)).ToArray();
                int fitChoices = rowChoices.Count(a => LotRowBuildings.PlacementProblem(lot, a, catalog, out _) == null);
                bool layoutChoice(LotAssetCatalogEntry a) => lot.zoningLayout.AllowsGrowthBuilding(a.id) &&
                    a.CanPreviewGrowable(lot.zoningLayout.zone, lot.zoningLayout.wealth, ResidentialGround.LotEra(lot));
                growthPreviews=Array.Empty<LotObjectDefinition>();
                rotateGrowthBuilding.interactable=fits;removeGrowthBuilding.interactable=false;
                previousGrowthPreview.interactable=nextGrowthPreview.interactable=fits;
                rotateGrowthBuilding.GetComponentInChildren<Text>().text=rowPreviewVisible?"Hide Row":"Preview Row";
                growthPreviewLabel.text=fits?$"Building row · {row.Length} buildings\n{fitChoices}/{rowChoices.Length} choices fit here · {(rowPreviewVisible ? "preview" : "hidden")}":problem;
                return null;
            }
            rotateGrowthBuilding.GetComponentInChildren<Text>().text="Rotate building";
            growthPreviews = LotGrowableBuildings.Candidates(lot, catalog)
                .OrderBy(building => catalog.Find(building.assetId).label, StringComparer.OrdinalIgnoreCase).ToArray();
            int index = Array.FindIndex(growthPreviews, building => building.assetId == growthPreviewId);
            if (index < 0) index = 0;
            bool hasPreview = growthPreviews.Length > 0;
            rotateGrowthBuilding.interactable = hasPreview;
            removeGrowthBuilding.interactable = hasPreview;
            previousGrowthPreview.interactable = nextGrowthPreview.interactable = growthPreviews.Length > 1;
            if (!hasPreview)
            {
                growthPreviewId = null;
                growthPreviewLabel.text = "Preview building\nNo eligible buildings";
                return null;
            }

            var preview = growthPreviews[index];
            growthPreviewId = preview.assetId;
            growthPreviewLabel.text = $"Preview building · {index + 1}/{growthPreviews.Length}\n{catalog.Find(preview.assetId).label}";
            return preview;
        }

        private LotObjectDefinition[] ResolveRowPreview(LotDefinition lot) =>
            lot.zoningLayout.buildingRow&&rowPreviewVisible&&LotRowBuildings.TryPack(lot,catalog,lot.id+":"+rowPreviewSeed,out var row,out _)?row:null;

        private bool RemoveGrowthPreview()
        {
            var lot = session.Lot;
            if (PlayerMode || !lot.zoningLayout.Configured || !catalog || growthPreviews.Length == 0 || string.IsNullOrEmpty(growthPreviewId))
                return false;

            if (growthPreviews.Length == 1)
            {
                Refresh("Keep at least one eligible building in this lot’s growth options.", rebuildPreview: false);
                return true;
            }
            var layout = lot.zoningLayout;
            string removedId = growthPreviewId;
            layout.growthBuildingIds = (layout.restrictGrowthBuildings
                ? layout.growthBuildingIds ?? Array.Empty<string>()
                : catalog.entries.Where(asset => asset != null &&
                    asset.CanPreviewGrowable(layout.zone, layout.wealth, ResidentialGround.LotEra(lot))).Select(asset => asset.id))
                .Where(id => id != removedId).ToArray();
            layout.restrictGrowthBuildings = true;
            if (layout.previewBuildingId == removedId) layout.previewBuildingId = null;
            session.Edit(current => current.zoningLayout = layout);
            growthPreviewId = null;
            Refresh($"Removed {catalog.Find(removedId)?.label} from this lot’s growable options.");
            return true;
        }

        private void PrepareFootprintEditing()
        {
            CloseChoices();
            dragged = null;
            armed = null;
            moving = false;
            repeatSource = null;
            selected = null;
            selectedGroup.Clear();
            selectedPath = null;
            pickingLotEntrance = false;
            ClearGroundPath();
            ClearFencePath();
            StopOverlay();
            viewport.HandTool = false;
            handTool.GetComponentInChildren<Text>().text = "Pan: Off";
            MarkActive(handTool, false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        private void RotateGrowthBuilding()
        {
            if(session.Lot.zoningLayout.buildingRow)
            {
                PrepareFootprintEditing();
                rowPreviewVisible = !rowPreviewVisible;
                Refresh();
                return;
            }
            var lot = session.Lot;
            var asset = catalog ? catalog.Find(growthPreviewId) : null;
            if (asset == null) return;
            var original = lot.zoningLayout;
            var draft = LotDefinition.Parse(JsonUtility.ToJson(lot));
            for (int step = 1; step < 4; step++)
            {
                var rotated = original;
                rotated.buildingQuarterTurns = (original.buildingQuarterTurns + step) % 4;
                draft.zoningLayout = rotated;
                if (LotGrowableBuildings.PlacementProblem(draft, asset, catalog, out _) != null) continue;
                session.Edit(current => current.zoningLayout = rotated);
                Refresh();
                return;
            }

            Refresh("The building does not fit at another angle in this slot.", rebuildPreview: false);
        }

        private void CycleGrowthPreview(int direction)
        {
            if(session.Lot.zoningLayout.buildingRow){rowPreviewSeed+=direction;rowPreviewVisible=true;Refresh();return;}
            int count = growthPreviews.Length;
            if (count < 2) return;
            int index = Array.FindIndex(growthPreviews, building => building.assetId == growthPreviewId);
            growthPreviewId = growthPreviews[(index + direction + count) % count].assetId;
            Refresh();
        }

        private Button Control(Transform parent, string title, float x, float y, float size, Action action,
            LotGlyph glyph = LotGlyph.None, string description = null, bool iconOnly = false)
        {
            var image = AddImage(title, parent, ButtonColor);
            image.raycastTarget = true;
            At(image.rectTransform, x, y, size, 36);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            AddOutline(image, Stroke);
            if (glyph != LotGlyph.None)
                AddGlyph(image.transform, glyph, iconOnly ? (size - 24) / 2 : 8, iconOnly ? 6 : 9, iconOnly ? 24 : 18);
            var label = AddText("Label", image.transform, iconOnly ? "" : title, font, 17, TextAnchor.MiddleCenter);
            Place(label.rectTransform, Vector2.zero, Vector2.one,
                glyph != LotGlyph.None && !iconOnly ? new Vector2(29, 0) : Vector2.zero, new Vector2(-4, 0));
            if (description != null) Describe(button, description);
            return button;
        }

        private RectTransform Tray(string name, float x, float y, float w, float h)
        {
            var tray = AddImage(name, transform, PanelColor);
            At(tray.rectTransform, x, y, w, h);
            AddOutline(tray, Stroke);
            return tray.rectTransform;
        }

        private void Section(Transform parent, string caption, int top)
        {
            var section = AddImage(caption, parent, ButtonColor);
            At(section.rectTransform, 14, top, 315, 35);
            var text = Label(section.transform, "›   " + caption, 11, 0, 290, 20);
            text.font = headingFont;
        }

        private void AddCategory(Transform parent, string value, string label, LotGlyph glyph, int column)
        {
            if (PlayerMode && value == "Buildings") return;
            categoryButtons.Add(value, ToolTile(parent, label, glyph, column,
                () => OpenAssetPopup(value, label), "Browse " + label.ToLowerInvariant()));
        }

        private Button ToolTile(Transform parent, string label, LotGlyph glyph, int column, Action action,
            string description)
        {
            var button = Control(parent, label, 5 + column * 67, 4, 64, action, glyph, description, true);
            At((RectTransform)button.transform, 5 + column * 67, 4, 64, 45);
            At(button.GetComponentInChildren<LotEditorIcon>().rectTransform, 21, 2, 22, 22);
            var caption = button.GetComponentInChildren<Text>();
            caption.text = label;
            caption.fontSize = label == LotAssetCatalog.StreetFurniture ? 9 : 12;
            At(caption.rectTransform, 0, 25, 64, 18);
            return button;
        }

        private static LotGlyph CategoryGlyph(string value)
        {
            switch (value)
            {
                case "Buildings": return LotGlyph.House;
                case "Trees": return LotGlyph.Tree;
                case "Fences": return LotGlyph.Fence;
                case "Characters": return LotGlyph.Character;
                case "Landscaping": return LotGlyph.Landscaping;
                case LotAssetCatalog.Transport: return LotGlyph.Transport;
                case LotAssetCatalog.StreetFurniture: return LotGlyph.StreetFurniture;
                default: return LotGlyph.Catalog;
            }
        }

        internal void Describe(Button button, string description) =>
            button.gameObject.AddComponent<LotToolDescription>().Configure(this, description);

        internal void ShowDescription(LotToolDescription owner, bool show)
        {
            if (!tooltip) return;
            if (!show)
            {
                if (tooltipOwner == owner) tooltip.transform.parent.gameObject.SetActive(false);
                return;
            }
            tooltipOwner = owner;
            tooltip.text = owner.Description;
            var rect = (RectTransform)transform;
            var control = (RectTransform)owner.transform;
            var point = (Vector2)rect.InverseTransformPoint(control.TransformPoint(control.rect.center));
            var bubble = (RectTransform)tooltip.transform.parent;
            var size = new Vector2(Mathf.Min(420f, tooltip.preferredWidth + 20), 30);
            var x = Mathf.Clamp(point.x - size.x / 2, rect.rect.xMin + 7, rect.rect.xMax - size.x - 7);
            var top = point.y - control.rect.height / 2 - 5;
            if (top - size.y < rect.rect.yMin) top = point.y + control.rect.height / 2 + size.y + 5;
            At(bubble, x - rect.rect.xMin, rect.rect.yMax - top, size.x, size.y);
            bubble.SetAsLastSibling();
            bubble.gameObject.SetActive(true);
        }

        private static void MarkActive(Button button, bool active)
        {
            button.targetGraphic.color = active ? Accent : ButtonColor;
            button.GetComponent<Outline>().effectColor = active ? Gold : Stroke;
        }

        internal static void AddOutline(Graphic graphic, Color color)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(1, -1);
        }

        internal static void AddGlyph(Transform parent, LotGlyph glyph, float x, float y, float size)
        {
            var root = new GameObject(glyph + " icon", typeof(RectTransform), typeof(CanvasRenderer));
            root.transform.SetParent(parent, false);
            var icon = root.AddComponent<LotEditorIcon>();
            icon.Glyph = glyph;
            icon.color = new Color32(239, 230, 210, 255);
            icon.raycastTarget = false;
            At(icon.rectTransform, x, y, size, size);
            icon.SetVerticesDirty();
        }

        private static void PinRight(RectTransform rect, float right, float width) =>
            Place(rect, Vector2.one, Vector2.one, new Vector2(-right - width, -40), new Vector2(-right, -4));

        private Toggle Checkbox(Transform parent, string name, string label, float x, float y, float width, bool value, float rowHeight = 32, float trailingWidth = 0)
        {
            var background = AddImage(name, parent, ButtonColor);
            At(background.rectTransform, x, y, width, rowHeight);
            background.raycastTarget = true;
            var toggle = background.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            var box = AddImage("Checkbox", background.transform, PanelColor);
            At(box.rectTransform, 9, (rowHeight - 20) / 2, 20, 20);
            AddOutline(box, Stroke);
            AddGlyph(box.transform, LotGlyph.Check, 0, 0, 20);
            toggle.graphic = box.GetComponentInChildren<LotEditorIcon>();
            var caption = Label(background.transform, label, 38, 0, width - 43 - trailingWidth, 16);
            At(caption.rectTransform, 38, 0, width - 43 - trailingWidth, rowHeight);
            toggle.SetIsOnWithoutNotify(value);
            return toggle;
        }

        private InputField Field(Transform parent, string placeholder, float x, float y, float size)
        {
            var image = AddImage(placeholder, parent, ButtonColor);
            image.raycastTarget = true;
            At(image.rectTransform, x, y, size, 36);
            var input = image.gameObject.AddComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = AddText("Value", image.transform, "", font, 18, TextAnchor.MiddleLeft);
            var hint = AddText("Placeholder", image.transform, placeholder, font, 18, TextAnchor.MiddleLeft);
            hint.color = new Color32(173, 181, 188, 255);
            input.placeholder = hint;
            foreach (var text in new[] { input.textComponent, hint })
                Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            return input;
        }

        private Text Label(Transform parent, string title, float x, float y, float size, int fontSize = 18)
        {
            var label = AddText(title, parent, title, font, fontSize, TextAnchor.MiddleLeft);
            At(label.rectTransform, x, y, size, 36);
            return label;
        }

        private static void At(RectTransform rect, float x, float y, float width, float height)
        {
            Place(rect, Vector2.up, Vector2.up, new Vector2(x, -y - height), new Vector2(x + width, -y));
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = low;
            rect.offsetMax = high;
        }
    }
    internal sealed class LotEntryPlanInput : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        internal Action<Vector2> PlaceEntry;

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            var plan = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(plan, eventData.position,
                    eventData.pressEventCamera, out var point)) return;
            var rect = plan.rect;
            PlaceEntry?.Invoke(new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, point.x),
                Mathf.InverseLerp(rect.yMin, rect.yMax, point.y)));
        }
    }

    internal sealed class LotEdgeBlendSlider : Slider
    {
        internal bool PointerHeld { get; private set; }
        internal Action Commit;

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable())
                PointerHeld = true;
            base.OnPointerDown(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (eventData.button != PointerEventData.InputButton.Left || !PointerHeld) return;
            PointerHeld = false;
            Commit?.Invoke();
        }

        protected override void OnDisable()
        {
            PointerHeld = false;
            base.OnDisable();
        }
    }
}
