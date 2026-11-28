using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityForge.World
{
    public sealed partial class PrototypeRegionView
    {
        bool flatteningDistrict, cancelDistrictFlatten;

        internal void FlattenDistrict(float offset)
        {
            if(flatteningDistrict||SelectedDistrict<0||DistrictLoading||IsSaving||!ApprovedDistrict||!float.IsFinite(offset))return;
            var planes=DistrictFlattenPlan(ActiveDistrictMembers.Select(i=>(i,DistrictOrigin(i))),DistrictSide,
                Mathf.Max(0,SeaLevel+1f+Mathf.Clamp(offset,-12,12)),ZoneGroundPlanes.Count==0?1:ZoneGroundPlanes.Max(p=>p.stroke)+1);
            if(ZoneGroundPlanes.Count+planes.Length>10000){ShowDistrictMessage("The terrain edit limit has been reached.");return;}
            CancelTerraform();SetLeveler(false);
            cancelDistrictFlatten=false;
            flatteningDistrict=true;
            StartCoroutine(FlattenDistrictStages(planes,SelectedDistrict,ApprovedDistrict));
        }

        // Use original member squares, never a combined district's bounding rectangle.
        // Bounded stamps keep work yieldable and respect the existing save-size limits.
        internal static ZoneGroundPlane[] DistrictFlattenPlan(IEnumerable<(int district,Vector2 origin)> members,
            float side,float height,int stroke)
        {
            const float span=256;
            var result=new List<ZoneGroundPlane>();
            var memberArray=members.ToArray();var ids=memberArray.Select(m=>m.district).ToArray();
            foreach(var member in memberArray)
            for(float z=0;z<side;z+=span)
            for(float x=0;x<side;x+=span)
            {
                var size=new Vector2(Mathf.Min(span,side-x),Mathf.Min(span,side-z));
                result.Add(new ZoneGroundPlane{district=member.district,center=member.origin+new Vector2(x,z)+size*.5f,
                    size=size,height=height,leveler=true,nature=true,stroke=stroke,strength=1,flattenMembers=ids,preserveWater=true,cornerRadius=0,roughEdges=false});
            }
            return result.ToArray();
        }

        // Repair the exact full-member stamp pattern produced by the first release.
        // Ordinary brush edits and partial/cancelled strokes retain their saved behavior.
        internal void UpgradeDistrictFlattenWater()
        {
            foreach(var group in ZoneGroundPlanes.Where(p=>p.nature&&p.leveler&&!p.roughEdges&&!p.preserveWater&&p.rotation==0&&p.cornerRadius==0&&p.strength==1&&p.sweep==Vector2.zero).GroupBy(p=>p.stroke))
            {
                var stamps=group.ToArray();var members=stamps.Select(p=>p.district).Distinct().ToArray();
                var expected=DistrictFlattenPlan(members.Select(i=>(i,DistrictOrigin(i))),DistrictSide,stamps[0].height,group.Key);
                if(stamps.Length!=expected.Length||stamps.Any(p=>p.height!=stamps[0].height))continue;
                if(expected.All(e=>stamps.Count(p=>p.district==e.district&&(p.center-e.center).sqrMagnitude<.001f&&(p.size-e.size).sqrMagnitude<.001f)==1))
                    foreach(var stamp in stamps)stamp.preserveWater=true;
            }
        }

        sealed class FlattenRiverPlan
        {
            internal readonly List<(Vector2 a,Vector2 b)> edges=new();
            internal float BoundaryWeight(Vector2 p)
            {
                float distance=float.PositiveInfinity;
                foreach(var edge in edges){var d=edge.b-edge.a;float t=Mathf.Clamp01(Vector2.Dot(p-edge.a,d)/d.sqrMagnitude);distance=Mathf.Min(distance,Vector2.Distance(p,edge.a+d*t));}
                // Keep the original level and tangent at every exterior connection.
                return Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,256,distance));
            }
        }
        int flattenPlanCount=-1;
        readonly Dictionary<int,FlattenRiverPlan> flattenRiverPlans=new();
        readonly Dictionary<int,List<ZoneGroundPlane>> flattenedRiverCells=new();
        void PrepareFlattenRiverPlans()
        {
            if(flattenPlanCount==ZoneGroundPlanes.Count)return;
            UpgradeDistrictFlattenWater();flattenPlanCount=ZoneGroundPlanes.Count;flattenRiverPlans.Clear();flattenedRiverCells.Clear();
            foreach(var group in ZoneGroundPlanes.Where(p=>p.preserveWater).GroupBy(p=>p.stroke))
            {
                var stamps=group.ToArray();var members=stamps.SelectMany(p=>p.flattenMembers?.Length>0?p.flattenMembers:new[]{p.district}).Distinct().ToHashSet();
                var plan=new FlattenRiverPlan();
                foreach(int member in members)
                {
                    var o=DistrictOrigin(member);float side=DistrictSide;
                    var corners=new[]{o,o+Vector2.right*side,o+Vector2.one*side,o+Vector2.up*side};
                    for(int i=0;i<4;i++){var a=corners[i];var b=corners[(i+1)%4];var mid=(a+b)*.5f;var outward=(mid-(o+Vector2.one*side*.5f)).normalized;
                        int other=DistrictAtWorld(new Vector3(mid.x+outward.x,0,mid.y+outward.y));if(!members.Contains(other))plan.edges.Add((a,b));}
                }
                flattenRiverPlans[group.Key]=plan;
                foreach(var stamp in stamps){if(!flattenedRiverCells.TryGetValue(stamp.district,out var list))flattenedRiverCells[stamp.district]=list=new();list.Add(stamp);}
            }
        }
        ZoneGroundPlane FlattenRiverStamp(Vector2 p)
        {
            PrepareFlattenRiverPlans();int cell=DistrictAtWorld(new Vector3(p.x,0,p.y));
            if(flattenedRiverCells.TryGetValue(cell,out var stamps))for(int i=stamps.Count-1;i>=0;i--)if(stamps[i].Contains(p))return stamps[i];
            return null;
        }
        internal bool HasFlattenedRiverGrades { get {PrepareFlattenRiverPlans();return flattenedRiverCells.Count>0;} }
        internal float NativeRiverWaterLevel(Vector2 p)
        {
            var uv=p/MapSide+Vector2.one*.5f;
            if(RegionalRiverNetwork.HasGroundFollowingWater(Data))return RegionalRiverNetwork.GroundWaterLevel(Data,uv.x,uv.y);
            RegionWaterBody nearest=null;float distance=float.PositiveInfinity;
            foreach(var body in Data.WaterBodies)if(!body.playerChannel&&body.kind==WaterBodyKind.River&&body.centerline?.Length>1){float d=body.IndexedCenterlineDistance(uv);if(d<distance){nearest=body;distance=d;}}
            return nearest!=null&&nearest.hasSurfaceLevel?nearest.surfaceLevelNormalized*PrototypeRegionData.Height:SeaLevel;
        }
        internal float FlattenedRiverWaterLevel(Vector2 p,float nativeLevel)
        {
            var stamp=FlattenRiverStamp(p);if(stamp==null)return nativeLevel;
            return Mathf.Lerp(nativeLevel,stamp.height-1,flattenRiverPlans[stamp.stroke].BoundaryWeight(p));
        }
        internal float FlattenedRiverTerrain(ZoneGroundPlane stamp,Vector2 p,float natural,float flat)
        {
            PrepareFlattenRiverPlans();var uv=p/MapSide+Vector2.one*.5f;float distance=float.PositiveInfinity;
            foreach(var body in Data.WaterBodies)if((body.playerChannel||body.kind!=WaterBodyKind.River)&&body.Contains(uv))return natural;
            foreach(var body in Data.WaterBodies)if(!body.playerChannel&&body.kind==WaterBodyKind.River&&body.centerline?.Length>1)
                distance=Mathf.Min(distance,(body.IndexedCenterlineDistance(uv)-body.halfWidthNormalized)*MapSide);
            if(distance>=64)return flat;
            float native=NativeRiverWaterLevel(p);
            float water=Mathf.Lerp(native,stamp.height-1,flattenRiverPlans[stamp.stroke].BoundaryWeight(p));
            float bankBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,64,distance));
            return Mathf.Lerp(natural+water-native,flat,bankBlend);
        }
        // Keep shoreline repaint out of the retained wet footprint.
        internal float WaterPreservingFlattenWeight(Vector2 p)
        {
            var uv=p/MapSide+Vector2.one*.5f;float distance=float.PositiveInfinity;
            foreach(var body in Data.WaterBodies)if(body.kind!=WaterBodyKind.River&&body.Contains(uv))return 0;
            foreach(var body in Data.WaterBodies)if(body.kind==WaterBodyKind.River&&body.centerline?.Length>1)
                distance=Mathf.Min(distance,(body.IndexedCenterlineDistance(uv)-body.halfWidthNormalized)*MapSide);
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,60,distance));
        }

        IEnumerator FlattenDistrictStages(ZoneGroundPlane[] planes,int district,MeadowDistrictLandscape land)
        {
            int completed=0;
            try
            {
                foreach(var plane in planes)
                {
                    if(cancelDistrictFlatten||!flatteningDistrict||SelectedDistrict!=district||ApprovedDistrict!=land||DistrictLoading||IsSaving)break;
                    levelerStrokeHeight=plane.height;
                    string problem=CommitLeveler(plane);
                    if(problem!=null){ShowDistrictMessage(problem);yield break;}
                    completed++;
                    ShowDistrictMessage($"Flattening district · {completed}/{planes.Length}");
                    yield return null;
                }
            }
            finally
            {
                levelerStrokeHeight=null;
                flatteningDistrict=false;
                cancelDistrictFlatten=false;
                if(SelectedDistrict==district&&ApprovedDistrict==land)
                {
                    FinishLevelerDestruction();
                    land.FlushTerraformCoast();
                    foreach(var river in land.GetComponentsInChildren<CrestDistrictRiverPreview>())river.RefreshFlattenedRiver();
                    MarkImmigrationSitesChanged();QueueLotGrowth();
                    ShowDistrictMessage(completed==planes.Length?"District flattened · Terrain and shoreline updated":"District flattening stopped");
                }
            }
        }
    }
}
