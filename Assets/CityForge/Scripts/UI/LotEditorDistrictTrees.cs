using System;
using CityForge.Lots;
using UnityEngine;
namespace CityForge.UI
{
    internal sealed partial class LotEditorPanel
    {
        private bool districtTreeReopening;
        private Action<LotAssetCatalogEntry> districtTreeSelection;
        private Func<LotAssetCatalogEntry,bool> districtTreeFilter;
        internal static LotEditorPanel ShowDistrictTreeGallery(Transform parent, Font uiFont,
            Func<LotAssetCatalogEntry,bool> filter, Action<LotAssetCatalogEntry> select)
        {
            var root=new GameObject("District tree browser",typeof(RectTransform));
            var rect=(RectTransform)root.transform;rect.SetParent(parent.GetComponentInParent<Canvas>()?.transform ?? parent,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var panel=root.AddComponent<LotEditorPanel>();panel.enabled=true;
            panel.font=panel.headingFont=uiFont;panel.catalog=LotAssetCatalog.Load();
            panel.districtTreeSelection=select;panel.districtTreeFilter=filter;
            panel.recentAssets.AddRange(BuildingGalleryPreferences.Read(BuildingGalleryPreferences.TreeUsedKey));
            panel.OpenTreeGallery();return panel;
        }
    }
}
