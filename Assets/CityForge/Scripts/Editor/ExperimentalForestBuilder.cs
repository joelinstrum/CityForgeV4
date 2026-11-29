using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityForge.Experimental;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CityForge.Editor
{
    public static class ExperimentalForestBuilder
    {
        public const string Output = "Assets/CityForge/Art/Experimental/ForestRiver";
        private const string Nature = "Assets/CityForge/Art/Environment/MeadowNativeURP/Meadow Environment Dynamic Nature/";
        private const string Pines = "Assets/CityForge/Resources/Lots/Trees/PurchasedAnimatedTrees/Source/Prefabs/Static/Pines/";
        private static System.Random random;
        private static readonly Dictionary<string,Material> foliageCache = new Dictionary<string,Material>();
        private static float R(float min, float max) => min + (float)random.NextDouble() * (max-min);
        private static T Load<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing sandbox source: " + path);
        private static T Save<T>(T item, string name) where T:Object
        {
            var path=Output+"/"+name;
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(existing){EditorUtility.CopySerialized(item,existing);Object.DestroyImmediate(item);return existing;}
            AssetDatabase.CreateAsset(item,path);return item;
        }
        public static float Center(float z) => 12f+12f*Mathf.Sin(z*.025f+.5f)+4f*Mathf.Sin(z*.063f);
        public static float Width(float z) => 7.4f+1.4f*Mathf.Sin(z*.037f+1f);
        public static float Bank(float x,float z) => Mathf.Abs(x-Center(z))-Width(z);
        public static float Height(float x,float z)
        {
            float bank=Bank(x,z);
            float hills=2.4f+4f*Mathf.PerlinNoise(x*.012f+21,z*.014f+12)+1.2f*Mathf.PerlinNoise(x*.035f+3,z*.03f+8);
            hills+=Mathf.Max(0,z-80)*.035f;
            hills+=Mathf.SmoothStep(0,1,Mathf.Clamp01((z-100)/120))*22;
            hills+=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(x)-65)/60))*10;
            hills+=.19f*Mathf.PerlinNoise(x*.4f+99,z*.4f+53);
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((bank+3.5f)/13f));
            return Mathf.Lerp(-1.9f,hills,t);
        }
        private static GameObject Child(string name,Transform parent)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);return go;}

        [MenuItem("CityForge/Experimental/Prepare Forest River Sandbox")]
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Prepare outside Play mode.");
            Directory.CreateDirectory(Output);AssetDatabase.Refresh();random=new System.Random(17042);foliageCache.Clear();
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root=new GameObject("Forest River — Experimental Sandbox");
            var forest=root.AddComponent<ExperimentalForest>();
            bool editing=true;
            AssetDatabase.StartAssetEditing();
            try
            {
                var sun=Child("Low morning sun",root.transform).AddComponent<Light>();
                sun.type=LightType.Directional;sun.color=new Color(1f,.92f,.76f);sun.intensity=1.7f;
                sun.shadows=LightShadows.Soft;sun.shadowStrength=.87f;sun.shadowBias=.03f;sun.shadowNormalBias=.12f;
                sun.transform.rotation=Quaternion.Euler(24f,208f,0);forest.sunlight=sun;
                var sky=new Material(Shader.Find("CityForge/Experimental/Overcast Morning"));sky.name="Pale morning sky";
                sky.SetVector("_SunDirection",-sun.transform.forward);
                forest.sky=Save(sky,"MorningSky.mat");forest.ApplyEnvironment();

                var data=new TerrainData {name="Sculpted forest valley",heightmapResolution=513,alphamapResolution=512,baseMapResolution=1024,size=new Vector3(260,40,310)};
                var heights=new float[513,513];
                for(int z=0;z<513;z++)for(int x=0;x<513;x++)heights[z,x]=(Height(x/512f*260-130,z/512f*310-85)+12)/40;
                data.SetHeights(0,0,heights);
                var layers=new List<TerrainLayer>();
                foreach(var name in new[]{"forest_ground_grass_01","forest_ground_needles_01","ground_meadow_soil_01"})
                {
                    var layer=Object.Instantiate(Load<TerrainLayer>(Nature+"Demo Scenes/Terrain_Layers/layer_T_"+name+".terrainlayer"));
                    layer.tileSize=new Vector2(3.4f,3.4f);layer.normalScale=.8f;layer.smoothness=.05f;
                    layers.Add(Save(layer,name+".terrainlayer"));
                }
                var stone=new TerrainLayer{name="Pale river gravel",diffuseTexture=Load<Texture2D>("Assets/ScannedRocks/Textures/PBRspecTextures/RockTexture2_Albedo.png"),normalMapTexture=Load<Texture2D>("Assets/ScannedRocks/Textures/PBRspecTextures/RockTexture2_norm.png"),tileSize=new Vector2(4,4),normalScale=.65f,smoothness=.1f};
                layers.Add(Save(stone,"RiverGravel.terrainlayer"));data.terrainLayers=layers.ToArray();
                var alpha=new float[512,512,4];
                for(int z=0;z<512;z++)for(int x=0;x<512;x++)
                {
                    float wx=x/511f*260-130,wz=z/511f*310-85,bank=Bank(wx,wz);
                    float n=Mathf.PerlinNoise(wx*.1f+23,wz*.1f+44);
                    float gravel=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((bank-1+n*2)/8));
                    float trail=Mathf.Exp(-Mathf.Pow((wx-(Center(wz)-14f))/1.2f,2))*.5f;
                    float needles=Mathf.Clamp01(.18f+(n-.3f)*1.5f);
                    alpha[z,x,3]=gravel*.85f;alpha[z,x,2]=Mathf.Max(gravel*.15f,trail)*(1-alpha[z,x,3]);
                    float rest=1-alpha[z,x,3]-alpha[z,x,2];alpha[z,x,0]=rest*(1-needles);alpha[z,x,1]=rest*needles;
                }
                data.SetAlphamaps(0,0,alpha);data=Save(data,"ForestTerrain.asset");
                var terrainGo=Terrain.CreateTerrainGameObject(data);terrainGo.name="Rolling terrain and sculpted river bed";terrainGo.transform.SetParent(root.transform);terrainGo.transform.position=new Vector3(-130,-12,-85);
                var terrain=terrainGo.GetComponent<Terrain>();terrain.materialTemplate=Save(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")),"Terrain.mat");terrain.heightmapPixelError=2;terrain.basemapDistance=260;
                Object.DestroyImmediate(terrainGo.GetComponent<TerrainCollider>());

                var waterMat=Save(new Material(Shader.Find("CityForge/Experimental/Forest River")),"River.mat");
                var verts=new List<Vector3>();var tris=new List<int>();
                for(int i=0;i<=620;i++)
                {
                    float z=-85+i*.5f;float width=Width(z)+2.3f;
                    verts.Add(new Vector3(Center(z)-width,.45f,z));verts.Add(new Vector3(Center(z)+width,.45f,z));
                    if(i==620)continue;int v=i*2;tris.AddRange(new[]{v,v+2,v+1,v+1,v+2,v+3});
                }
                var riverMesh=new Mesh{name="Winding river ribbon"};riverMesh.SetVertices(verts);riverMesh.SetTriangles(tris,0);riverMesh.RecalculateNormals();riverMesh.RecalculateBounds();
                MeshObject("Slow clear river",root.transform,Save(riverMesh,"RiverMesh.asset"),waterMat,false);

                var treeParent=Child("Pine woodland — mature canopy",root.transform).transform;
                var treePrefabs=Enumerable.Range(1,5).Select(i=>PreparePine(Load<GameObject>(Pines+"Pine "+i+".prefab"),i)).ToArray();
                var positions=new List<Vector2>();
                int trees=0;
                for(int trial=0;trial<5000&&trees<420;trial++)
                {
                    float x=R(-110,115),z=R(-65,205);var point=new Vector2(x,z);
                    if(Bank(x,z)<8||positions.Any(p=>(p-point).sqrMagnitude<24))continue;
                    // An intentional open view from the bank into the bend.
                    if(z>-27&&z<35&&x>-14&&x<8)continue;
                    positions.Add(point);Place(treePrefabs[random.Next(5)],treeParent,x,z,R(.95f,1.45f),"Pine");trees++;
                }
                Place(treePrefabs[3],treeParent,-21,-17,1.42f,"Foreground pine left");
                Place(treePrefabs[1],treeParent,-1,5,1.23f,"Bank pine");
                Place(treePrefabs[2],treeParent,-24,18,1.18f,"Canopy framing pine");
                var youngParent=Child("Young pines and low woodland layers",root.transform).transform;
                int young=0;
                for(int i=0;i<250;i++)
                {
                    float x=R(-65,90),z=R(-35,140);if(Bank(x,z)<7|| (z<10&&x>-18&&x<2))continue;
                    Place(treePrefabs[random.Next(5)],youngParent,x,z,R(.14f,.38f),"Young pine");young++;
                }

                var rocksParent=Child("Weathered bank stones",root.transform).transform;
                var rocks=Enumerable.Range(1,3).Select(i=>Load<GameObject>(Nature+"Rocks/Rocks/Prefabs Grass/prefab_Rock_0"+i+"_grass.prefab")).ToArray();
                for(int i=0;i<95;i++)
                {
                    float z=R(-42,125),side=random.Next(2)==0?-1:1;
                    float x=Center(z)+side*(Width(z)+R(2.5f,8));
                    var rock=Place(rocks[random.Next(3)],rocksParent,x,z,R(.22f,.65f),"Bank rock");rock.transform.position-=Vector3.up*.18f;
                }
                foreach(var template in treePrefabs)Object.DestroyImmediate(template);
                int grass=BuildGrass(root.transform);
                var camera=Child("Fixed forest-bank camera",root.transform).AddComponent<Camera>();camera.tag="MainCamera";
                camera.transform.position=new Vector3(-13,Height(-13,-28)+1.85f,-28);
                camera.transform.LookAt(new Vector3(2,7.1f,35));camera.fieldOfView=63;camera.nearClipPlane=.08f;camera.farClipPlane=245;
                camera.allowHDR=true;camera.allowMSAA=true;camera.gameObject.AddComponent<AudioListener>();
                var cameraData=camera.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=true;cameraData.requiresDepthTexture=true;cameraData.requiresColorTexture=true;cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var reflection=root.AddComponent<ForestRiverReflection>();reflection.viewpoint=camera;reflection.river=root.transform.Find("Slow clear river").GetComponent<Renderer>();
                var volume=Child("Forest-only color and exposure",root.transform).AddComponent<Volume>();volume.isGlobal=true;volume.priority=15;
                var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Quiet morning forest";
                var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
                var color=profile.Add<ColorAdjustments>(true);color.postExposure.Override(.35f);color.contrast.Override(9);color.saturation.Override(-10);
                var balance=profile.Add<WhiteBalance>(true);balance.temperature.Override(4);
                var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.17f);bloom.threshold.Override(1.1f);bloom.scatter.Override(.65f);
                var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.13f);vignette.smoothness.Override(.5f);
                volume.sharedProfile=Save(profile,"ForestVolume.asset");

                AssetDatabase.StopAssetEditing();editing=false;
                PrefabUtility.SaveAsPrefabAsset(root,Output+"/ForestRiver.prefab");
                EditorSceneManager.SaveScene(scene,Output+"/ForestRiver.unity");AssetDatabase.SaveAssets();
                return $"Prepared isolated forest: {trees+3} mature pines, {young} young pines, {grass} grass clumps, 95 stones. Camera {camera.transform.position}.";
            }
            finally
            {
                if(editing)AssetDatabase.StopAssetEditing();
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
        private static Material PrepareFoliage(Material source,string name,string textureProperty,float cutoff)
        {
            var path=Output+"/"+name+".mat";
            if(foliageCache.TryGetValue(path,out var cached))return cached;
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)material=new Material(Shader.Find("CityForge/Experimental/Forest Foliage"));
            material.shader=Shader.Find("CityForge/Experimental/Forest Foliage");
            foliageCache[path]=material;
            material.SetTexture("_BaseMap",source.GetTexture(textureProperty));
            material.SetColor("_BaseColor",new Color(.87f,1f,.77f));material.SetFloat("_Cutoff",cutoff);material.enableInstancing=true;
            if(!AssetDatabase.Contains(material))AssetDatabase.CreateAsset(material,path);
            EditorUtility.SetDirty(material);return material;
        }
        private static GameObject PreparePine(GameObject source,int index)
        {
            var root=new GameObject("Mature Scots pine "+index);
            var sourceLods=source.GetComponentInChildren<LODGroup>().GetLODs();
            var lods=new List<LOD>();
            var sourceBounds=new Bounds(Vector3.zero,Vector3.zero);
            foreach(var r in sourceLods[0].renderers)sourceBounds.Encapsulate(r.bounds);
            float cutoff=sourceBounds.max.y*.5f;
            for(int level=0;level<Mathf.Min(2,sourceLods.Length);level++)
            {
                var renderers=new List<Renderer>();int part=0;
                foreach(var renderer in sourceLods[level].renderers)
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    var original=filter.sharedMesh;var mesh=Object.Instantiate(original);mesh.name="Open-trunk pine crown";
                    var transform=filter.transform.localToWorldMatrix;
                    var v=original.vertices;var n=original.normals;var originalWorld=v.Select(p=>transform.MultiplyPoint3x4(p)).ToArray();
                    for(int i=0;i<v.Length;i++)
                    {
                        v[i]=originalWorld[i];
                        float widen=Mathf.Lerp(1,1.12f,Mathf.SmoothStep(0,1,Mathf.Clamp01((v[i].y-cutoff+2)/4)));
                        v[i].x*=widen;v[i].z*=widen;v[i].y=v[i].y<cutoff?v[i].y*1.2f:cutoff*1.2f+(v[i].y-cutoff)*.65f;
                        if(n.Length==v.Length)n[i]=transform.MultiplyVector(n[i]).normalized;
                    }
                    mesh.vertices=v;if(n.Length==v.Length)mesh.normals=n;
                    var materials=renderer.sharedMaterials.ToArray();
                    for(int sub=0;sub<mesh.subMeshCount;sub++)
                    {
                        bool leaf=materials[sub].name.Contains("leaves");
                        var triangles=original.GetTriangles(sub);var kept=new List<int>();
                        for(int i=0;i<triangles.Length;i+=3)
                        {
                            var center=(originalWorld[triangles[i]]+originalWorld[triangles[i+1]]+originalWorld[triangles[i+2]])/3;
                            if(leaf&&center.y<1.5f)continue;
                            if(!leaf&&center.y>1&&center.y<cutoff&&new Vector2(center.x,center.z).magnitude>.65f)continue;
                            kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);
                        }
                        if(leaf)
                        {
                            foreach(int vertex in triangles.Distinct())
                            {
                                var sourcePosition=originalWorld[vertex];
                                v[vertex]=new Vector3(sourcePosition.x*1.15f,cutoff*1.1f+sourcePosition.y/sourceBounds.max.y*6.3f,sourcePosition.z*1.15f);
                            }
                        }
                        mesh.SetTriangles(kept,sub);
                        if(leaf)materials[sub]=PrepareFoliage(materials[sub],"PineNeedles","_BaseMap",.21f);
                    }
                    mesh.vertices=v;mesh.RecalculateBounds();mesh.RecalculateTangents();
                    var child=Child("Crown and bark LOD"+level,root.transform);child.AddComponent<MeshFilter>().sharedMesh=Save(mesh,$"Pine{index}LOD{level}Part{part++}.asset");
                    var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=materials;renderers.Add(r);
                }
                lods.Add(new LOD(level==0?.18f:.012f,renderers.ToArray()));
            }
            var group=root.AddComponent<LODGroup>();group.SetLODs(lods.ToArray());group.RecalculateBounds();
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Output+"/ScotsPine"+index+".prefab");
            // Asset imports are batched, so use the in-memory template for this preparation.
            return root;
        }

        private static GameObject Place(GameObject prefab,Transform parent,float x,float z,float scale,string name)
        {
            var go=Object.Instantiate(prefab,parent);go.name=name;
            go.transform.position=new Vector3(x,Height(x,z)-.06f,z);go.transform.rotation=Quaternion.Euler(0,R(0,360),0);go.transform.localScale=Vector3.one*scale;
            foreach(var collider in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
            return go;
        }
        private static void MeshObject(string name,Transform parent,Mesh mesh,Material mat,bool shadows)
        {
            var go=Child(name,parent);go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
        }
        private static int BuildGrass(Transform parent)
        {
            var grassParent=Child("Mixed grasses and forest-floor tufts",parent).transform;
            var prefabs=new[]{"01_detailed_1","02_detailed_1","03_1","01_detailed_2"}.Select(n=>Load<GameObject>(Nature+"Grass/Prefabs Unity Terrain Grass/prefab_Terrain_grass_meadow_"+n+".prefab")).ToArray();
            int total=0,chunk=0;
            for(int gx=-3;gx<5;gx++)for(int gz=-2;gz<8;gz++)
            {
                var groups=new List<CombineInstance>[4];for(int i=0;i<4;i++)groups[i]=new List<CombineInstance>();
                float distance=Vector2.Distance(new Vector2(gx*16+8,gz*16+8),new Vector2(-13,-28));
                int attempts=distance<32?6500:distance<65?3000:850;
                for(int i=0;i<attempts;i++)
                {
                    float x=gx*16+R(0,16),z=gz*16+R(0,16);float bank=Bank(x,z);
                    if(bank<6f)continue;
                    float trail=Mathf.Abs(x-(Center(z)-14));if(trail<.9f&&random.NextDouble()<.88)continue;
                    float density=Mathf.PerlinNoise(x*.09f+5,z*.09f+8);if(random.NextDouble()>density*.85+.12)continue;
                    int variant=random.Next(4);var mf=prefabs[variant].GetComponentInChildren<MeshFilter>();
                    float size=R(.6f,1.1f);
                    groups[variant].Add(new CombineInstance{mesh=mf.sharedMesh,transform=Matrix4x4.TRS(new Vector3(x,Height(x,z)-.03f,z),Quaternion.Euler(0,R(0,360),0),new Vector3(size,size*R(.65f,1.05f)*(variant==3?.3f:variant==1?.45f:variant==0?.6f:1f),size))});total++;
                }
                for(int i=0;i<4;i++)
                {
                    if(groups[i].Count==0)continue;
                    var mesh=new Mesh{name="Forest grass patch"};mesh.indexFormat=IndexFormat.UInt32;mesh.CombineMeshes(groups[i].ToArray(),true,true);mesh.RecalculateBounds();
                    var source=prefabs[i].GetComponentInChildren<Renderer>().sharedMaterial;
                    var material=PrepareFoliage(source,"GrassMaterial"+i,"_BaseColorMap",.4f);
                    MeshObject("Grass patch "+chunk,grassParent,Save(mesh,"Grass"+(chunk++)+".asset"),material,false);
                }
            }
            return total;
        }

        public static string Capture(string path)
        {
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Output+"/ForestRiver.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var root=scene.GetRootGameObjects().Single();root.GetComponent<ExperimentalForest>().ApplyEnvironment();
                var camera=root.GetComponentInChildren<Camera>();
                var texture=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGBHalf);texture.Create();var old=RenderTexture.active;
                try
                {
                    camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;
                    var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,image.EncodeToPNG());Object.DestroyImmediate(image);
                }
                finally{camera.targetTexture=null;RenderTexture.active=old;texture.Release();Object.DestroyImmediate(texture);}
                return path;
            }
            finally{SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
