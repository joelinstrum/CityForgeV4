using System;using System.Collections;using System.Linq;using System.Collections.Generic;using CityForge.Lots;using CityForge.World;using UnityEngine;using UnityEngine.UI;using static CityForge.UI.LotEditorWorkspace;
namespace CityForge.UI
{
    internal sealed class PropBrowserState
    {
        internal string era, setting = "", type = "", query = "";
        internal bool recentOnly;
        internal int page;
    }
    internal sealed class PropBrowserModal : MonoBehaviour
    {
        private readonly Color dark = new Color32(18, 30, 40, 255), gold = new Color32(173, 139, 81, 255);
        private Font font;
        private RectTransform frame, cards;
        private Text count, pageLabel;
        private Button previous, next, recent;
        private Button[] settings, types;
        private LotAssetThumbnails thumbnails;
        private readonly Queue<(RawImage image, LotAssetCatalogEntry asset, bool allowed)> thumbnailQueue = new();
        private int thumbnailFrame;
        private LotAssetCatalogEntry[] assets;
        private HashSet<string> recentIds;
        private Action<LotAssetCatalogEntry> selected;
        private Func<LotAssetCatalogEntry, bool> canPlace;
        private Action close;
        internal PropBrowserState State { get; private set; }
        internal LotAssetCatalogEntry[] VisibleEntries { get; private set; } = Array.Empty<LotAssetCatalogEntry>();
        internal Dropdown EraDropdown { get; private set; }
        internal InputField Search { get; private set; }
        internal static PropBrowserModal Create(Transform parent, Font font, string title, LotAssetCatalogEntry[] assets,
            PropBrowserState state, IEnumerable<string> recents, Action<LotAssetCatalogEntry> selected, Action close,
            bool vehicles = false, Func<LotAssetCatalogEntry, bool> canPlace = null)
        {
            var shade = AddImage("Props modal", parent, new Color(0, 0, 0, .65f)); shade.raycastTarget = true;
            var rect = shade.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var browser = shade.gameObject.AddComponent<PropBrowserModal>();
            browser.font = font; browser.assets = assets.Where(a => a != null && a.prefab && (PropCatalog.IsProp(a) || vehicles && a.category == LotAssetCatalog.Transport && VehicleProfile.Find(a.id) != null)).GroupBy(a => a.id).Select(g => g.First()).ToArray();
            browser.State = state; browser.recentIds = new HashSet<string>(recents ?? Array.Empty<string>());
            browser.selected = selected; browser.close = close; browser.canPlace = canPlace;
            browser.Build(title, vehicles); return browser;
        }
        private void Build(string title, bool vehicles)
        {
            thumbnails = new LotAssetThumbnails(128, transparent: true, tightFraming: true);
            frame = AddImage("Props window", transform, dark).rectTransform;
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f; frame.sizeDelta = new Vector2(1120, 760);
            var border = frame.gameObject.AddComponent<Outline>(); border.effectColor = gold; border.effectDistance = Vector2.one;
            frame.gameObject.AddComponent<PropBrowserFit>().Initialize();
            Label(frame, title, 24, 14, 850, 30);
            Button(frame, "Close", 1000, 14, 96, () => close());
            Label(frame, "Era", 24, 59, 240, 14).rectTransform.sizeDelta = new Vector2(240, 20);
            EraDropdown = Dropdown(frame, 24, 82, 246, new[] { "All eras" }.Concat(CityForgeTimeline.Eras.Select(e => e.Name)).ToArray());
            int era = Array.FindIndex(CityForgeTimeline.Eras, e => e.id == State.era);
            EraDropdown.SetValueWithoutNotify(era + 1);
            EraDropdown.onValueChanged.AddListener(index => { State.era = index == 0 ? "" : CityForgeTimeline.Eras[index - 1].id; Changed(); });
            Search = DefaultControls.CreateInputField(new DefaultControls.Resources()).GetComponent<InputField>(); Search.name = "Search props"; Search.transform.SetParent(frame, false); At(Search.GetComponent<RectTransform>(), 286, 82, 510, 38);
            Search.image.color = new Color32(9, 19, 28, 255); Search.textComponent.font = font; Search.textComponent.fontSize = 18; Search.textComponent.color = new Color32(239, 228, 203, 255);
            if (Search.placeholder is Text placeholder) { placeholder.font = font; placeholder.fontSize = 18; placeholder.text = "Search names, signs, lamps, fences…"; placeholder.color = new Color(.65f,.68f,.7f); }
            Search.SetTextWithoutNotify(State.query); Search.onValueChanged.AddListener(value => { State.query = value; Changed(); });
            recent = Button(frame, "Recently used", 812, 82, 284, () => { State.recentOnly = !State.recentOnly; Changed(); });
            settings = new Button[PropCatalog.Settings.Length];
            for (int i = 0; i < settings.Length; i++) { int index = i; settings[i] = Button(frame, PropCatalog.SettingLabels[i], 24 + i * 216, 138, 208, () => { State.setting = PropCatalog.Settings[index]; Changed(); }); }
            count = Label(frame, "", 24, 187, 1072, 16);
            Label(frame, "PROP TYPE", 24, 222, 190, 15);
            types = new Button[vehicles ? PropCatalog.Types.Length : PropCatalog.Types.Length - 1];
            for (int i = 0; i < types.Length; i++) { int index = i; types[i] = Button(frame, PropCatalog.TypeLabels[i], 24, 252 + i * 36, 205, () => { State.type = PropCatalog.Types[index]; Changed(); }, 32, 15); }
            cards = AddImage("Prop cards", frame, Color.clear).rectTransform; At(cards, 246, 222, 850, 466);
            previous = Button(frame, "← Previous", 630, 706, 150, () => { State.page--; Populate(); });
            pageLabel = Label(frame, "", 795, 706, 130, 18);
            next = Button(frame, "Next →", 946, 706, 150, () => { State.page++; Populate(); });
            Label(frame, "Choose a prop to place", 24, 706, 570, 16);
            Populate();
        }
        internal void Changed() { State.page = 0; Populate(); }
        internal void Populate()
        {
            thumbnailQueue.Clear(); thumbnailFrame = Time.frameCount + 1;
            foreach (Transform child in cards) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            VisibleEntries = assets.Where(a => PropCatalog.Matches(a, State.era, State.setting, State.type, State.query) && (!State.recentOnly || recentIds.Contains(a.id)))
                .OrderByDescending(a => recentIds.Contains(a.id)).ThenBy(a => a.label, StringComparer.OrdinalIgnoreCase).ToArray();
            int pages = Mathf.Max(1, (VisibleEntries.Length + 11) / 12); State.page = Mathf.Clamp(State.page, 0, pages - 1);
            count.text = $"{VisibleEntries.Length} {(VisibleEntries.Length == 1 ? "prop" : "props")}  ·  " + (CityForgeTimeline.Find(State.era)?.Name ?? "All eras") + "  ·  " + PropCatalog.SettingLabels[Mathf.Max(0, Array.IndexOf(PropCatalog.Settings, State.setting))];
            for (int i = 0; i < settings.Length; i++) Mark(settings[i], State.setting == PropCatalog.Settings[i]);
            for (int i = 0; i < types.Length; i++) Mark(types[i], State.type == PropCatalog.Types[i]); Mark(recent, State.recentOnly);
            pageLabel.text = $"{State.page + 1} / {pages}"; previous.interactable = State.page > 0; next.interactable = State.page < pages - 1;
            if (VisibleEntries.Length == 0) { var empty = Label(cards, "No matching props.\nChoose another era or clear the filters.", 25, 120, 790, 22); empty.rectTransform.sizeDelta = new Vector2(790, 100); return; }
            var page = VisibleEntries.Skip(State.page * 12).Take(12).ToArray();
            for (int i = 0; i < page.Length; i++)
            {
                var asset = page[i]; bool allowed = canPlace?.Invoke(asset) ?? true;
                var button = Button(cards, asset.label, i % 3 * 286, i / 3 * 116, 278, () => { if (canPlace?.Invoke(asset) != false) selected(asset); }, 108);
                button.GetComponentInChildren<Text>().gameObject.SetActive(false); button.interactable = allowed; button.gameObject.name = "Prop card · " + asset.id;
                var raw = new GameObject("Thumbnail", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>(); raw.transform.SetParent(button.transform, false); At(raw.rectTransform, 4, 6, 92, 92); raw.raycastTarget = false; SetThumbnail(raw, asset, allowed);
                var name = Label(button.transform, asset.label, 102, 9, 167, 17); name.rectTransform.sizeDelta = new Vector2(167, 46); name.horizontalOverflow = HorizontalWrapMode.Wrap;
                var caption = Label(button.transform, PropCatalog.TypeLabel(PropCatalog.Describe(asset).type) + (recentIds.Contains(asset.id) ? " · Recent" : "") + (allowed ? "" : "\nUnavailable in district era"), 102, 61, 167, 13); caption.rectTransform.sizeDelta = new Vector2(167, 43); caption.horizontalOverflow = HorizontalWrapMode.Wrap; caption.color = new Color32(183, 187, 184, 255);
            }
        }
        private void SetThumbnail(RawImage image, LotAssetCatalogEntry asset, bool allowed)
        {
            image.color = Color.clear;
            thumbnailQueue.Enqueue((image, asset, allowed));
        }
        private void LateUpdate()
        {
            if (Time.frameCount < thumbnailFrame) return;
            // Bound preview work and let the first URP frame initialize before rendering.
            for (int i = 0; i < 3 && thumbnailQueue.Count > 0; i++)
            {
                var job = thumbnailQueue.Dequeue();
                if (!job.image || !job.image.gameObject.activeInHierarchy) continue;
                var texture = thumbnails.Get(job.asset);
                job.image.texture = texture;
                job.image.color = texture ? job.allowed ? Color.white : new Color(1,1,1,.4f) : Color.clear;
                if (texture) job.image.uvRect = thumbnails.VisibleUV(texture);
            }
        }
        private void Mark(Button button, bool active) { button.image.color = active ? gold : new Color32(31, 46, 59, 255); button.GetComponentInChildren<Text>().color = active ? new Color32(15, 23, 30, 255) : new Color32(239, 228, 203, 255); }
        private Text Label(Transform parent, string value, float x, float y, float width, int size) { var text = AddText(value, parent, value, font, size, TextAnchor.MiddleLeft); At(text.rectTransform, x, y, width, 38); return text; }
        private Button Button(Transform parent, string title, float x, float y, float width, Action action, float height = 38, int size = 17)
        {
            var image = AddImage(title, parent, new Color32(31, 46, 59, 255)); image.raycastTarget = true; At(image.rectTransform, x, y, width, height);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(() => action());
            var label = AddText("Caption", image.transform, title, font, size, TextAnchor.MiddleCenter); label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one; label.rectTransform.offsetMin = new Vector2(7,0); label.rectTransform.offsetMax = new Vector2(-7,0);
            return button;
        }
        private Dropdown Dropdown(Transform parent, float x, float y, float width, string[] options)
        {
            var control = DefaultControls.CreateDropdown(new DefaultControls.Resources()).GetComponent<Dropdown>(); control.name = "Prop era"; control.transform.SetParent(parent, false); At(control.GetComponent<RectTransform>(), x, y, width, 38); control.ClearOptions(); control.AddOptions(options.ToList()); control.image.color = new Color32(31,46,59,255);
            foreach (var text in control.GetComponentsInChildren<Text>(true)) { text.font = font; text.fontSize = 16; text.color = new Color32(239,228,203,255); }
            var arrow = control.transform.Find("Arrow");
            if (arrow && arrow.TryGetComponent<Image>(out var arrowImage)) arrowImage.enabled = false;
            var arrowLabel = AddText("Era dropdown arrow", control.transform, "▾", font, 18, TextAnchor.MiddleCenter);
            At(arrowLabel.rectTransform, width - 27, 5, 22, 28);
            control.template.GetComponent<Image>().color = dark; control.itemText.transform.parent.GetComponent<Toggle>().targetGraphic.color = new Color32(31,46,59,255);
            return control;
        }
        private static void At(RectTransform rect, float x, float y, float width, float height) { rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up; rect.anchoredPosition = new Vector2(x,-y); rect.sizeDelta = new Vector2(width,height); }
        private void Update() { if (Application.isFocused && Input.GetKeyDown(KeyCode.Escape)) close?.Invoke(); }
        private void OnDestroy() { thumbnails?.Dispose(); }
    }
    internal sealed class PropBrowserFit : MonoBehaviour
    {
        private Vector2 last;
        internal void Initialize() { Fit(); }
        private void LateUpdate() { if (transform.parent is RectTransform p && p.rect.size != last) Fit(); }
        private void Fit() { if (transform.parent is not RectTransform p || p.rect.width < 40 || p.rect.height < 40) return; last = p.rect.size; transform.localScale = Vector3.one * Mathf.Min(1, (last.x-32)/1120, (last.y-32)/760); }
    }
}
