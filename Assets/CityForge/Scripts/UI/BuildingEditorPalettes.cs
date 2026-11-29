using System.Collections.Generic;
using System.Linq;
using CityForge.Lots;
using UnityEngine;
using UnityEngine.UI;

namespace CityForge.UI
{
    internal sealed partial class BuildingEditorModal
    {
        readonly List<(Button Button, string Id)> paletteButtons = new();
        Text paletteLabel;
        void BuildPalettes()
        {
            var profile = BuildingPalettes.For(catalog.Find(buildings[current].assetId));
            var p = Box(content,"Coordinated finishes",0,0,1046,470);
            Heading(p,"Building Palette",0,24,8,980);
            Label(p,"Wall finishes, trim and accents change together.",24,52,990,30,20,Muted);
            var modelFrame = Rect(p,"Palette preview frame",26,88,286,330);
            var image = Rect(modelFrame,"Palette building preview",0,0,286,330).gameObject.AddComponent<RawImage>();
            image.texture = preview.Texture; image.raycastTarget = false;
            var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 624f/816;
            for(int i=0;i<profile.options.Length;i++)
            {
                var option = profile.options[i];
                var b = Button(p,option.label,344,88+i*64,674,56,()=>ChoosePalette(option.id));
                b.name = "Palette · "+option.id;
                var label = b.GetComponentInChildren<Text>();label.alignment=TextAnchor.MiddleLeft;
                label.rectTransform.anchoredPosition=new Vector2(108,0);label.rectTransform.sizeDelta=new Vector2(550,56);
                var accent = Rect(b.transform,"Accent finish",12,12,34,32).gameObject.AddComponent<Image>();
                accent.color=option.accentSwatch;accent.raycastTarget=false;
                var brick = Rect(b.transform,"Wall finish",52,12,34,32).gameObject.AddComponent<Image>();
                brick.color=option.wallSwatch;brick.raycastTarget=false;
                paletteButtons.Add((b,option.id));
            }
            Button(p,"Turn left",26,421,138,34,()=>preview.Turn(-45)).GetComponentInChildren<Text>().fontSize=17;
            Button(p,"Turn right",174,421,138,34,()=>preview.Turn(45)).GetComponentInChildren<Text>().fontSize=17;
            paletteLabel=Label(p,"",344,417,674,38,18,Muted);
        }
        void ChoosePalette(string id)
        {
            var asset=catalog.Find(buildings[current].assetId);
            if(!BuildingPalettes.Supports(asset))return;
            var state=Draft;state.paletteId=id;
            BuildingPalettes.ValidateChange(asset,Draft,state);
            drafts[buildings[current].id]=state;preview.Paint(state);RefreshPaint();
        }
        void RefreshPalettes()
        {
            if(tab!=0)return;
            var asset=catalog.Find(buildings[current].assetId);
            var profile=BuildingPalettes.For(asset);if(!profile)return;
            var id=BuildingPalettes.Selected(asset,Draft);
            foreach(var choice in paletteButtons)choice.Button.image.sprite=choice.Id==id?ZoneModalArtwork.Gold:ZoneModalArtwork.Dark;
            var option=profile.options.FirstOrDefault(o=>o.id==id);
            if(paletteLabel)paletteLabel.text=option!=null?option.label+" · coordinated exterior finishes":"Unavailable palette · original shown";
            tools.text="Coordinated\nBuilding palettes";
            status.text="Preview a palette, then apply. Save the lot to keep it.";
        }
    }
}
