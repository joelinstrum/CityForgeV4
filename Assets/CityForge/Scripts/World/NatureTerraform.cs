using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using CityForge.CameraSystem;
using UnityEngine;
using CityForge.UI;
namespace CityForge.World
{
    public enum TerraformAction { Raise,Lower,Level,Smooth }
    public enum TerraformLevel { Lowest,Average,Clicked,Sea,LotsAndZones }
    [Serializable]public sealed class TerraformBrushSettings
    {
        public TerraformAction Action=TerraformAction.Level;
        public TerraformLevel Level=TerraformLevel.LotsAndZones;
        public float Size=32,Step=5,Offset=0,Blend=.35f;
    }
    public sealed partial class PrototypeRegionView
    {
        internal bool TerraformPainting=>flatteningDistrict||levelerNature&&(levelerDragging||levelerTargets.Count>0);
        bool levelerNature;TerraformBrushSettings terraformSettings;int terraformStroke;
        TerrainCollider terraformCollider;bool terraformColliderEnabled;
        bool CanUseLeveler=>levelerNature?SelectedDistrict>=0&&!DistrictLoading&&!IsSaving&&!TownConstructionVisible&&!RemakeBlocksInput&&!playerLotWorkspace&&!transportModal&&GetComponent<NatureToolbar>() is var tools&&tools&&tools.Selected==NatureTool.Terrain&&!tools.Popup.Visible:CanDetonate;
        internal void ArmTerraform(TerraformBrushSettings settings)
        {
            if(flatteningDistrict||SelectedDistrict<0||DistrictLoading||IsSaving||!ApprovedDistrict)return;
            SetLeveler(false);CloseTownSection();CloseFounderPicker();offeredFounderPicker=true;
            terraformSettings=settings;terraformSettings.Size=Mathf.Clamp(Mathf.Round(settings.Size/4)*4,8,128);
            terraformStroke=ZoneGroundPlanes.Count==0?0:ZoneGroundPlanes.Max(p=>p.stroke);
            levelerNature=true;terraformCollider=ApprovedDistrict.DisplayTerrain.GetComponent<TerrainCollider>();terraformColliderEnabled=terraformCollider.enabled;terraformCollider.enabled=true;
            SetLeveler(true);
        }
        readonly HashSet<int> terraformPendingDistricts=new();
        internal bool TerraformUpdatePending=>SelectedDistrict>=0&&ActiveDistrictMembers.Any(terraformPendingDistricts.Contains);
        internal bool TerraformUpdateRunning {get;private set;}
        internal void UpdateTerraformTerrain()
        {
            if(TerraformUpdateRunning||flatteningDistrict||SelectedDistrict<0||DistrictLoading||IsSaving||!ApprovedDistrict)return;
            CancelTerraform();
            var land=ApprovedDistrict;var members=ActiveDistrictMembers.ToArray();
            var controls=GetComponentInChildren<CityForgeCameraController>();bool controlEnabled=controls&&controls.enabled,viewEnabled=enabled;
            TerraformUpdateRunning=true;districtLoading=true;enabled=false;if(controls)controls.enabled=false;
            bool success=false;
            var overlay=RegionLoadingOverlay.ShowOperation("Updating Terrain");
            overlay.BeginDistrict(UpdateTerraformStages(land,members,overlay.Report,()=>success=true),()=>{
                if(!this)return;
                if(success)foreach(int member in members)terraformPendingDistricts.Remove(member);
                TerraformUpdateRunning=false;districtLoading=false;enabled=viewEnabled;if(controls)controls.enabled=controlEnabled;
                if(success)ShowDistrictMessage("Terrain updated · Water and shoreline refreshed");
            },error=>{ShowDistrictMessage("Terrain update failed · Please try again");Debug.LogException(error);},"Preparing terrain update");
        }
        IEnumerator UpdateTerraformStages(MeadowDistrictLandscape land,int[] members,Action<string,float> progress,Action complete)
        {
            // Present the blocker and progress bar before starting native terrain work.
            progress("Preparing terrain update",.02f);yield return null;yield return null;
            var planes=ZoneGroundPlanes.Where(p=>p.nature&&members.Contains(p.district)).ToArray();
            for(int i=0;i<planes.Length;i++){
                var plane=planes[i];var area=plane.Bounds;float margin=GroundPlaneBlend(plane);area.min-=Vector2.one*margin;area.max+=Vector2.one*margin;
                land.QueueTerraformCoast(area,true,plane);
                if(i%32==31){progress("Preparing shoreline edits",.05f+.25f*(i+1)/planes.Length);yield return null;}
            }
            progress("Updating water and shoreline",.35f);yield return null;
            land.FlushTerraformCoast();
            var rivers=land.GetComponentsInChildren<CrestDistrictRiverPreview>();
            for(int i=0;i<rivers.Length;i++){progress("Updating river surfaces",.7f+.2f*i/Mathf.Max(1,rivers.Length));yield return null;rivers[i].RefreshFlattenedRiver();}
            progress("Finishing terrain update",.95f);yield return null;
            MarkImmigrationSitesChanged();QueueLotGrowth();complete();
            progress("Terrain updated",1);yield return null;
        }
        internal void CancelTerraform(){if(flatteningDistrict)cancelDistrictFlatten=true;if(levelerNature)SetLeveler(false);}
        void ConfigureTerraformPlane(ZoneGroundPlane plane)
        {
            if(!levelerNature)return;plane.nature=true;plane.stroke=terraformStroke;plane.strength=terraformSettings.Action==TerraformAction.Smooth?Mathf.Clamp(terraformSettings.Blend,.1f,1):1;
        }
        float TerraformTarget(ZoneGroundPlane plane,DistrictLotGrading grading)
        {
            // A fixed building datum avoids sampling and stays identical across separate strokes.
            if(terraformSettings.Action==TerraformAction.Level&&terraformSettings.Level==TerraformLevel.LotsAndZones)
                return Mathf.Max(0,SeaLevel+1f+terraformSettings.Offset);
            var stats=grading.Statistics(plane.Bounds,p=>plane.Contains(p)&&InActiveDistrict(p),CurrentLotTerrainHeight(plane.center));
            float target=terraformSettings.Action switch{
                TerraformAction.Raise=>stats.Mean+terraformSettings.Step,
                TerraformAction.Lower=>stats.Mean-terraformSettings.Step,
                TerraformAction.Smooth=>stats.Mean,
                _=>terraformSettings.Level switch{TerraformLevel.Average=>stats.Mean,TerraformLevel.Clicked=>CurrentLotTerrainHeight(plane.center),TerraformLevel.Sea=>SeaLevel,_=>stats.Min}+terraformSettings.Offset};
            return Mathf.Max(0,target);
        }
        internal bool GradeIncludesPoint(ZoneGroundPlane plane,Vector2 p)=>DistrictMembers(plane.district).Contains(DistrictAtWorld(new Vector3(p.x,0,p.y)));
        internal bool TerraformClears(Vector2 p)=>ZoneGroundPlanes.Any(edit=>edit.leveler&&edit.Contains(p,GroundPlaneBlend(edit))&&GradeIncludesPoint(edit,p));
        string LevelerCaption(int tiles)=>levelerNature?$"{terraformSettings.Action} land · {tiles*4} m brush · Drag to sculpt · Shift: double size · Tab: rotate · Esc: finish":$"Level ground · {tiles} × {tiles} tiles · Click and drag · Shift: double size · Tab: rotate · Esc: exit";
    }
}
