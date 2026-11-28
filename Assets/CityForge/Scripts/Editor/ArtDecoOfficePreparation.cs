using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEngine;using CityForge.Lots;using CityForge.UI;using CityForge.World;
namespace CityForge.EditorTools {
internal static class ArtDecoOfficePreparation {
 const string Root="Assets/CityForge/Resources/Lots/V3Buildings/";
 internal static IEnumerable<LotAssetCatalogEntry> CatalogEntries(){
  foreach(var item in new[]{("MetropolitanOffice","metropolitan-office","Metropolitan Office",24f),("MansfieldTower","mansfield-tower","Mansfield Tower",36f),("CommerceExchange","commerce-exchange","Commerce Exchange",24f),("ContinentalInsurance","continental-insurance","Continental Insurance",24f),("FranklinDeptStore","franklin-department-store","Franklin Department Store",16f)}){
   string root=Root+item.Item1+"/";var model=AssetDatabase.LoadAssetAtPath<GameObject>(root+"Model.fbx");if(!model)continue;
   var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);float scale=item.Item4/bounds.size.y;
   string Texture(string pattern)=>Directory.GetFiles(root+"Textures",pattern).Single();
   string albedo=Texture("*_0.jpg"),normal=Texture("NormalGL*.jpg"),emission=root+"Textures/Emission.png",metal=root+"MetallicSmoothness.png";
   ImportTexture(albedo,true,false);ImportTexture(normal,false,true);ImportTexture(emission,false,false);ImportTexture(metal,false,false);
   string path=root+"Building.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);bool create=!material;if(create)material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=item.Item3};
   bool changed=create;
   void Map(string property,string texture){var value=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);if(material.GetTexture(property)!=value){material.SetTexture(property,value);changed=true;}}
   Map("_BaseMap",albedo);Map("_BumpMap",normal);Map("_EmissionMap",emission);Map("_MetallicGlossMap",metal);
   foreach(string key in new[]{"_NORMALMAP","_EMISSION","_METALLICSPECGLOSSMAP"})if(!material.IsKeywordEnabled(key)){material.EnableKeyword(key);changed=true;}
   if(material.GetFloat("_Smoothness")!=1||material.GetFloat("_Metallic")!=1){material.SetFloat("_Smoothness",1);material.SetFloat("_Metallic",1);changed=true;}
   if(material.globalIlluminationFlags!=MaterialGlobalIlluminationFlags.BakedEmissive){material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;changed=true;}
   if(create)material.SetColor("_EmissionColor",new Color(.001f,.001f,.001f,1));
   if(create)AssetDatabase.CreateAsset(material,path);else if(changed){EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);}
   yield return new LotAssetCatalogEntry{id="v3-building-c2-art-deco-"+item.Item2,label="Art Deco · "+item.Item3,category="Buildings",group="commercial",eraId="modern",fromYear=CityForgeTimeline.Find("modern").FirstYear,toYear=CityForgeTimeline.Find("modern").LastYear,additionalEraIds=new[]{"postwar","contemporary"},prefab=model,distantPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(root+"Distant.fbx"),materialOverride=material,nightWindowGlass=null,preserveEmissionColors=false,fitModel=true,defaultBuildingScale=1,footprint=new Vector2(bounds.size.x,bounds.size.z)*scale,buildingDimensionsMeters=bounds.size*scale,growableZone=TownZone.Commercial2,growableWealth=LotWealth.Medium};
  }
 }
 static void ImportTexture(string path,bool srgb,bool normal){if(AssetImporter.GetAtPath(path) is not TextureImporter i)return;var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;if(i.sRGBTexture==srgb&&i.textureType==type&&i.maxTextureSize==4096&&i.mipmapEnabled&&i.textureCompression==TextureImporterCompression.Uncompressed&&i.filterMode==FilterMode.Trilinear)return;i.sRGBTexture=srgb;i.textureType=type;i.maxTextureSize=4096;i.mipmapEnabled=true;i.textureCompression=TextureImporterCompression.Uncompressed;i.filterMode=FilterMode.Trilinear;i.SaveAndReimport();}
}
}
