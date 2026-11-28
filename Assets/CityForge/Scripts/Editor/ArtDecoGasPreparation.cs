using System;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEngine;using UnityEngine.Rendering;using CityForge.Lots;using CityForge.UI;
namespace CityForge.EditorTools
{
    internal static class ArtDecoGasPreparation
    {
        private const string Root="Assets/CityForge/Resources/Lots/";
        internal static IEnumerable<LotAssetCatalogEntry> CatalogEntries()
        {
            const string pumps="v3-art-deco-gas-pumps",sign="v3-art-deco-riverside-gas-sign";
            string p=Root+"V3StreetFurniture/ArtDecoGasPumps/",s=Root+"V3StreetFurniture/RiversideGasSign/";
            var body=Surface(p+"Body.mat","Gas pump body",p+"Textures/tripo_image_dd2d8b04_0.jpg",p+"Textures/NormalGL_a38be956-c4f2-43eb-8c69-44f46f66d08e.jpg",p+"MetallicSmoothness.png");
            var globe1=Surface(p+"Globe1.mat","Round GAS globe 1",p+"Textures/Globe-1.png");
            var globe2=Surface(p+"Globe2.mat","Round GAS globe 2",p+"Textures/Globe-2.png");
            var collar=Surface(p+"Collar.mat","Pump collar metal",null);
            if(collar&&collar.GetFloat("_Metallic")!=.75f){collar.SetColor("_BaseColor",new Color(.23f,.22f,.19f));collar.SetFloat("_Metallic",.75f);EditorUtility.SetDirty(collar);AssetDatabase.SaveAssetIfDirty(collar);}
            var materials=new Dictionary<string,Material>{{"tripo_mat_dd2d8b04",body},{"Round globe 1",globe1},{"Round globe 2",globe2},{"Collar metal",collar}};
            Remap(p+"Model.fbx",materials);Remap(Root+"PropLOD/"+pumps+".fbx",materials);
            var near=PumpPrefab(p+"Model.fbx",p+"Near.prefab");
            var far=PumpPrefab(Root+"PropLOD/"+pumps+".fbx",p+"Distant.prefab");
            var pump=Entry(pumps,"Art Deco · Gas Pump Pair","Fuel & Service",p+"Near.prefab",2.25f);pump.distantPrefab=far;yield return pump;
            var signMaterial=Surface(s+"Sign.mat","Riverside GAS corrected sign",s+"Textures/Albedo.png",s+"Textures/Normal.png");
            string glowPath=s+"Textures/Emission.png";Linear(glowPath,false);var glow=AssetDatabase.LoadAssetAtPath<Texture2D>(glowPath);
            if(signMaterial&&glow&&(signMaterial.GetTexture("_EmissionMap")!=glow||!signMaterial.IsKeywordEnabled("_EMISSION")))
            {
                signMaterial.SetTexture("_EmissionMap",glow);signMaterial.SetColor("_EmissionColor",Color.black);signMaterial.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;signMaterial.EnableKeyword("_EMISSION");EditorUtility.SetDirty(signMaterial);AssetDatabase.SaveAssetIfDirty(signMaterial);
            }
            var signEntry=Entry(sign,"Art Deco · Riverside GAS Sign","Signs & Billboards",s+"Model.fbx",5f);signEntry.materialOverride=signMaterial;signEntry.preserveEmissionColors=true;yield return signEntry;
        }
        private static GameObject PumpPrefab(string modelPath,string prefabPath)
        {
            if(AssetImporter.GetAtPath(modelPath) is not ModelImporter importer)return null;
            if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            string stamp="gas-globe-projection-v2:"+AssetDatabase.GetAssetDependencyHash(modelPath);
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if(existing&&AssetImporter.GetAtPath(prefabPath)?.userData==stamp)return existing;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);if(!source)return null;
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                foreach(var filter in instance.GetComponentsInChildren<MeshFilter>())
                {
                    if(!filter.name.StartsWith("Rounded GAS globe",StringComparison.Ordinal))continue;
                    var original=filter.sharedMesh;var points=original.vertices;
                    var matrix=instance.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                    var positions=points.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();var bounds=new Bounds(positions[0],Vector3.zero);foreach(var v in positions.Skip(1))bounds.Encapsulate(v);
                    var uv=new Vector2[positions.Length];
                    for(int i=0;i<uv.Length;i++)
                    {
                        var d=positions[i]-bounds.center;bool front=d.z>=0;
                        // The prepared atlas's left disk is the readable GAS face. Project
                        // it onto both lens faces without modifying the round mesh or PNG.
                        uv[i]=new Vector2(.25f+(front?d.x:-d.x)/Mathf.Max(.0001f,bounds.extents.x)*.24f,
                            .5f+d.y/Mathf.Max(.0001f,bounds.extents.y)*.48f);
                    }
                    string meshPath=prefabPath.Replace(".prefab","-"+filter.name.Replace(' ','-')+".asset");
                    var mesh=UnityEngine.Object.Instantiate(original);mesh.name=System.IO.Path.GetFileNameWithoutExtension(meshPath);mesh.uv=uv;
                    var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);AssetDatabase.SaveAssetIfDirty(saved);}
                    else {AssetDatabase.CreateAsset(mesh,meshPath);saved=mesh;}
                    filter.sharedMesh=saved;
                }
                PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
                var prepared=AssetImporter.GetAtPath(prefabPath);prepared.userData=stamp;prepared.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(instance);}
        }
        private static LotAssetCatalogEntry Entry(string id,string label,string group,string path,float height)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var dimensions=Vector3.one;
            if(model){var rs=model.GetComponentsInChildren<Renderer>();if(rs.Length>0){var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);dimensions=b.size;}}
            float fit=height/Mathf.Max(.001f,dimensions.y);
            return new LotAssetCatalogEntry{id=id,label=label,category=LotAssetCatalog.StreetFurniture,group=group,prefab=model,fitModel=true,playerPlaceable=true,footprint=new Vector2(dimensions.x,dimensions.z)*fit,eraId="modern",additionalEraIds=CityForgeTimeline.Eras.SkipWhile(e=>e.id!="modern").Skip(1).Select(e=>e.id).ToArray(),fromYear=CityForgeTimeline.Find("modern")?.FirstYear??1920,toYear=CityForgeTimeline.Eras.Last().LastYear};
        }
        private static Material Surface(string path,string label,string albedo,string normal=null,string metallic=null)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material)return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=label};material.SetFloat("_Smoothness",.35f);
            if(albedo!=null)material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            if(normal!=null){Linear(normal,true);material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));material.EnableKeyword("_NORMALMAP");}
            if(metallic!=null){Linear(metallic,false);material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(metallic));material.SetFloat("_Metallic",1);material.EnableKeyword("_METALLICSPECGLOSSMAP");}
            AssetDatabase.CreateAsset(material,path);return material;
        }
        private static void Linear(string path,bool normal)
        {
            if(AssetImporter.GetAtPath(path) is not TextureImporter importer)return;
            if(importer.sRGBTexture||normal&&importer.textureType!=TextureImporterType.NormalMap){importer.sRGBTexture=false;if(normal){importer.textureType=TextureImporterType.NormalMap;importer.convertToNormalmap=false;}importer.SaveAndReimport();}
        }
        private static void Remap(string path,Dictionary<string,Material> materials)
        {
            if(AssetImporter.GetAtPath(path) is not ModelImporter importer)return;
            var map=importer.GetExternalObjectMap();bool changed=false;
            foreach(var pair in materials){var key=new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key);if(!map.TryGetValue(key,out var current)||current!=pair.Value){importer.AddRemap(key,pair.Value);changed=true;}}
            if(changed)importer.SaveAndReimport();
        }
    }
}
