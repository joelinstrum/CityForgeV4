using System;
using System.Collections.Generic;
using UnityEngine;
using CityForge.CameraSystem;
namespace CityForge.World
{
    // One scheduler on the district camera; actors are visual props, never NPC records.
    public sealed class InteriorActorManager : MonoBehaviour
    {
        public InteriorActorLibrary library;
        public Camera viewCamera;
        public CityForgeCameraController cameraRig;
        public bool previewMode,previewPaused;
        public Action<Renderer> previewLighting;
        public RegionTimeOfDay previewTime = RegionTimeOfDay.Noon;
        public bool actorsEnabled=true;
        public int ActiveCount {get;private set;}
        public int AssignedCount=>records.Count;
        public int PooledCount=>pool.Count;
        public double Seconds {get;private set;}
        public int AnimationEvaluations {get;private set;}
        public int OccupancyAssignments {get;private set;}
        sealed class Building
        {
            public string key;public Transform wrapper,model;public Bounds bounds;public InteriorRoomActivityPreset room;public InteriorActorLibrary library;
            public Renderer roomRenderer;public uint seed;public float score;public InteriorActorVisual visual;public bool eligible;
        }
        readonly Dictionary<string,Building> buildings=new();
        readonly List<Building> records=new(),ranked=new();
        readonly List<InteriorActorVisual> pool=new();
        readonly Plane[] planes=new Plane[6];
        PrototypeRegionView region;float visibilityTimer,animationTimer;
        public static void Attach(GameObject wrapper,Transform model,string assetId,string stableBuildingKey,CityForgeCameraController rig)
        {
            if(!rig||!Application.isPlaying)return;
            var manager=rig.GetComponent<InteriorActorManager>();
            if(!manager){var lib=Resources.Load<InteriorActorLibrary>("Interiors/ActorMale001/Library");if(!lib)return;manager=rig.gameObject.AddComponent<InteriorActorManager>();manager.library=lib;manager.viewCamera=rig.GetComponent<Camera>();manager.cameraRig=rig;}
            manager.Register(wrapper,model,assetId,stableBuildingKey);
        }
        public bool Register(GameObject wrapper,Transform model,string assetId,string key,bool forceOccupancy=false)
        {
            if(!model||buildings.ContainsKey(key))return false;
            var binding=model.GetComponentInChildren<InteriorActorBinding>(true);
            var selected=binding&&binding.library?binding.library:library;if(!selected)return false;
            var existing=wrapper.GetComponent<InteriorActorRegistration>();if(existing&&existing.manager)return false;
            var b=new Building{key=key,wrapper=wrapper.transform,model=model,seed=InteriorActorTimeline.StableHash(key),library=selected};
            bool first=true;
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
                var world=r.bounds;for(int i=0;i<8;i++){var p=world.center+Vector3.Scale(world.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));p=wrapper.transform.InverseTransformPoint(p);if(first){b.bounds=new Bounds(p,Vector3.zero);first=false;}else b.bounds.Encapsulate(p);}
            }
            buildings.Add(key,b);
            var life=wrapper.GetComponent<InteriorActorRegistration>()??wrapper.AddComponent<InteriorActorRegistration>();life.manager=this;life.buildingKey=key;
            if(!forceOccupancy&&(b.seed%100000)/100000f>=selected.occupancyProbability)return false;
            float total=0;foreach(var room in selected.rooms)if(room.buildingAssetId==assetId&&room.Compatible)total+=Mathf.Max(0,room.selectionWeight);
            if(total<=0)return false;
            float pick=((b.seed>>8)%100000)/100000f*total;
            foreach(var room in selected.rooms){if(room.buildingAssetId!=assetId||!room.Compatible)continue;pick-=Mathf.Max(0,room.selectionWeight);if(pick<=0){b.room=room;break;}}
            if(b.room==null)return false;
            foreach(var r in model.GetComponentsInChildren<Renderer>())if(r.name==b.room.roomRendererName){b.roomRenderer=r;break;}
            if(!b.roomRenderer)return false;
            records.Add(b);OccupancyAssignments++;return true;
        }
        public void HideBuilding(string key){if(!buildings.TryGetValue(key,out var b))return;if(b.visual!=null){b.visual.Hide();b.visual=null;}if(b.eligible)ActiveCount=Mathf.Max(0,ActiveCount-1);b.eligible=false;visibilityTimer=0;}
        public void Unregister(string key){if(!buildings.TryGetValue(key,out var b))return;HideBuilding(key);
            if(b.wrapper){var life=b.wrapper.GetComponent<InteriorActorRegistration>();if(life&&life.manager==this){life.manager=null;life.buildingKey=null;}}if(b.visual!=null){b.visual.Hide();b.visual=null;}records.Remove(b);ranked.Remove(b);buildings.Remove(key);visibilityTimer=0;}
        public void ClearBuildings(){foreach(var key in new List<string>(buildings.Keys))Unregister(key);ActiveCount=0;}
        void Update()
        {
            if(!region)region=GetComponentInParent<PrototypeRegionView>();
            bool paused=previewMode?previewPaused:(!region||region.ClockPaused||PrototypeRegionView.ZoningSimulationPaused||region.SelectedDistrict<0||region.DistrictLoading||region.IsSaving);
            if(!paused)Seconds+=Time.deltaTime;
            visibilityTimer-=Time.unscaledDeltaTime;animationTimer-=Time.unscaledDeltaTime;
            if(visibilityTimer<=0){RefreshVisibility();visibilityTimer=.1f;}
            if(animationTimer<=0){Evaluate(Seconds);animationTimer=1f/30;}
        }
        public void RefreshVisibility()
        {
            ranked.Clear();bool show=actorsEnabled&&viewCamera&&(previewMode||viewCamera.enabled)&&viewCamera.gameObject.activeInHierarchy&&
                (previewMode||!region||region.SelectedDistrict>=0)&&(!cameraRig||cameraRig.Riding||cameraRig.ZoomLevel==0);
            if(show){GeometryUtility.CalculateFrustumPlanes(viewCamera,planes);
                foreach(var b in records){if(!b.wrapper||!b.model||!b.wrapper.gameObject.activeInHierarchy||!b.roomRenderer||!b.roomRenderer.enabled||b.room.curtainsConcealActor)continue;
                    Vector3 window=b.model.TransformPoint(b.room.windowCenter),delta=viewCamera.transform.position-window;float distance=delta.magnitude;
                    if((!viewCamera.orthographic&&distance>b.library.maximumDistance)||Vector3.Dot(b.model.TransformDirection(b.room.windowOutward),viewCamera.orthographic?-viewCamera.transform.forward:delta)<=0)continue;
                    var right=b.model.TransformVector(Vector3.right*b.room.windowSize.x*.5f);var up=b.model.TransformVector(Vector3.up*b.room.windowSize.y*.5f);var depth=b.model.TransformVector(b.room.windowOutward*.075f);
                    var size=new Vector3(Mathf.Abs(right.x)+Mathf.Abs(up.x)+Mathf.Abs(depth.x),Mathf.Abs(right.y)+Mathf.Abs(up.y)+Mathf.Abs(depth.y),Mathf.Abs(right.z)+Mathf.Abs(up.z)+Mathf.Abs(depth.z))*2;
                    if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(window,size)))continue;
                    var a=viewCamera.WorldToScreenPoint(window+b.model.up*b.room.windowSize.y*.5f);var c=viewCamera.WorldToScreenPoint(window-b.model.up*b.room.windowSize.y*.5f);
                    float height=Vector2.Distance(a,c),width=Vector2.Distance(viewCamera.WorldToScreenPoint(window+right),viewCamera.WorldToScreenPoint(window-right));
                    if(a.z<=0||Mathf.Min(width,height)<b.library.minimumWindowPixels||Occluded(b,window))continue;
                    b.score=width*height;ranked.Add(b);
                }}
            ranked.Sort((a,b)=>{int score=b.score.CompareTo(a.score);return score!=0?score:string.CompareOrdinal(a.key,b.key);});
            int budget=library?Mathf.Max(0,library.maximumActiveActors):24,active=0;
            var variantCounts=new Dictionary<InteriorActorLibrary,int>();
            foreach(var b in records)b.eligible=false;
            foreach(var b in ranked){if(active>=budget)break;variantCounts.TryGetValue(b.library,out int used);
                if(used>=Mathf.Max(0,b.library.maximumActiveActors))continue;
                b.eligible=true;variantCounts[b.library]=used+1;active++;}
            foreach(var b in records)if(!b.eligible&&b.visual!=null){b.visual.Hide();b.visual=null;}
            // A single shared active/pool budget covers all variants; inactive skins never cross libraries.
            for(int i=pool.Count-1;i>=0&&pool.Count>budget;i--)if(!pool[i].root.activeSelf){pool[i].Dispose();pool.RemoveAt(i);}
            foreach(var b in ranked){if(!b.eligible||b.visual!=null)continue;InteriorActorVisual visual=null;
                foreach(var v in pool)if(!v.root.activeSelf&&v.sourceLibrary==b.library){visual=v;break;}
                if(visual==null){
                    if(pool.Count>=budget){var unused=pool.Find(v=>!v.root.activeSelf);if(unused!=null){unused.Dispose();pool.Remove(unused);}}
                    visual=new InteriorActorVisual(b.library,transform);pool.Add(visual);
                }b.visual=visual;visual.root.SetActive(true);
            }
            ActiveCount=active;
        }
        bool Occluded(Building target,Vector3 window)
        {
            Vector3 from=viewCamera.orthographic?window-viewCamera.transform.forward*Vector3.Dot(window-viewCamera.transform.position,viewCamera.transform.forward):viewCamera.transform.position;
            Vector3 delta=window-from;
            foreach(var other in buildings.Values){if(other==target||!other.wrapper||!other.wrapper.gameObject.activeInHierarchy)continue;
                Vector3 a=other.wrapper.InverseTransformPoint(from),d=other.wrapper.InverseTransformVector(delta);
                float length=d.magnitude;if(length<.001f)continue;
                if(other.bounds.IntersectRay(new Ray(a,d/length),out float hit)&&hit>0&&hit<length-.15f)return true;
            }return false;
        }
        public void Evaluate(double seconds,bool offsets=true)
        {
            foreach(var b in records){if(b.visual==null||!b.eligible)continue;
                var pose=InteriorActorTimeline.Sample(b.room,b.library,b.seed,seconds,offsets);
                var previous=pose;float blend=1;
                const float fade=.3f;
                if(pose.elapsed<fade){previous=InteriorActorTimeline.Sample(b.room,b.library,b.seed,seconds-pose.elapsed-.0001,offsets);blend=Mathf.SmoothStep(0,1,pose.elapsed/fade);}
                // World travel during stand/sit matches the normalized clip's seated/approach endpoints.
                if(pose.clip==1)pose.position=Vector3.Lerp(b.room.couchSeat.position,b.room.couchApproach.position,Mathf.SmoothStep(0,1,Mathf.Clamp01((pose.elapsed-.35f)/2f)));
                if(pose.clip==5)pose.position=Vector3.Lerp(b.room.couchApproach.position,b.room.couchSeat.position,Mathf.SmoothStep(0,1,Mathf.Clamp01((pose.elapsed-(pose.duration-2.35f))/2f)));
                var clock=previewMode?previewTime:region?region.TimeOfDay:RegionTimeOfDay.Noon;
                bool night=clock==RegionTimeOfDay.Night||clock==RegionTimeOfDay.Evening;
                pose.heading=Mathf.LerpAngle(previous.heading,pose.heading,blend);
                var maps=b.library.appearanceMaps;var appearance=maps!=null&&maps.Length>0?maps[b.seed%(uint)maps.Length]:null;
                b.visual.Present(b.model,pose,previous,blend,night?b.library.nightTint:b.library.dayTint,night?b.library.nightEmission:0,appearance);previewLighting?.Invoke(b.visual.renderer);AnimationEvaluations++;
            }
        }
        void OnDisable(){foreach(var b in records)if(b.visual!=null){b.visual.Hide();b.visual=null;}ActiveCount=0;}
        void OnDestroy(){foreach(var v in pool)v.Dispose();pool.Clear();}
    }
}
