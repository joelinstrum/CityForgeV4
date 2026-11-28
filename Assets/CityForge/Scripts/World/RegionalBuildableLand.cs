using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CityForge.World
{
    // New-map geography only. One shared, smooth plain plan precedes biome/resource composition.
    internal static class RegionalBuildableLand
    {
        internal const float Target=.28f;
        internal static float Fraction(float[,] heights,bool[,] dry,float side,bool[,] focus=null)
        {
            int n=heights.GetLength(0),radius=Mathf.Max(1,Mathf.CeilToInt(64/(side/(n-1))));int land=0,usable=0;
            for(int z=radius;z<n-radius;z+=4)for(int x=radius;x<n-radius;x+=4){
                if(!dry[z,x]||(focus!=null&&!focus[z,x]))continue;land++;float low=float.PositiveInfinity,high=float.NegativeInfinity;bool clear=true;
                for(int dz=-radius;dz<=radius;dz++)for(int dx=-radius;dx<=radius;dx++){if(!dry[z+dz,x+dx])clear=false;float h=heights[z+dz,x+dx]*PrototypeRegionData.Height;low=Mathf.Min(low,h);high=Mathf.Max(high,h);}
                if(clear&&high-low<=2.5f)usable++;
            }
            return land==0?1:usable/(float)land;
        }
        internal static bool[,] Dry(RegionCreationSettings recipe,float[,] heights,float side,RegionTerrainLayout layout,IEnumerable<RegionWaterBody> water)
        {
            int n=heights.GetLength(0);var dry=new bool[n,n];var bodies=water.ToArray();float sea=TropicalOceanDepth.DeepRecipe(recipe)?TropicalOceanDepth.Sea:12;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){
                var uv=new Vector2(x/(float)(n-1),z/(float)(n-1));bool land=heights[z,x]*PrototypeRegionData.Height>=sea+.8f;
                if(layout!=null&&layout.LandDistance(uv)<0)land=false;
                if(land)foreach(var body in bodies)if(body.kind==WaterBodyKind.River&&body.centerline?.Length>1&&(body.IndexedCenterlineDistance(uv)-body.halfWidthNormalized)*side<8){land=false;break;}
                dry[z,x]=land;
            }
            return dry;
        }
        internal static bool[,] Waterfront(RegionCreationSettings recipe,int n,float side,RegionTerrainLayout layout,IEnumerable<RegionWaterBody> water)
        {
            int grid=recipe.GridSide;var cells=new bool[grid,grid];var bodies=water.ToArray();
            foreach(var body in bodies)if(body.kind==WaterBodyKind.River&&body.centerline!=null)foreach(var p in body.centerline)
                cells[Mathf.Clamp((int)(p.y*grid),0,grid-1),Mathf.Clamp((int)(p.x*grid),0,grid-1)]=true;
            if(layout!=null&&bodies.Any(b=>b.kind==WaterBodyKind.Ocean))for(int z=0;z<n;z+=4)for(int x=0;x<n;x+=4){var p=new Vector2(x/(float)(n-1),z/(float)(n-1));if(Mathf.Abs(layout.LandDistance(p))*side<side/grid*.12f)cells[Mathf.Min(grid-1,z*grid/(n-1)),Mathf.Min(grid-1,x*grid/(n-1))]=true;}
            var focus=new bool[n,n];for(int z=0;z<n;z++)for(int x=0;x<n;x++)focus[z,x]=cells[Mathf.Min(grid-1,z*grid/(n-1)),Mathf.Min(grid-1,x*grid/(n-1))];return focus;
        }
        internal static void Apply(RegionCreationSettings recipe,float[,] heights,float side,RegionTerrainLayout layout,List<RegionWaterBody> water)
        {
            var dry=Dry(recipe,heights,side,layout,water);var focus=Waterfront(recipe,heights.GetLength(0),side,layout,water);
            bool Enough()=>Fraction(heights,dry,side)>=Target&&Fraction(heights,dry,side,focus)>=.35f;
            if(Enough())return;
            int n=heights.GetLength(0);float district=side/recipe.GridSide;
            bool hasOcean=water.Any(b=>b.kind==WaterBodyKind.Ocean);
            var source=(float[,])heights.Clone();var weight=new float[n,n];var values=new List<float>();
            for(int z=0;z<n;z+=4)for(int x=0;x<n;x+=4)if(dry[z,x])values.Add(source[z,x]);
            values.Sort();if(values.Count==0)return;
            // A common lowland datum lets overlapping plains join without terraces between them.
            float datum=values[Mathf.FloorToInt((values.Count-1)*.30f)];
            if(hasOcean){float sea=TropicalOceanDepth.DeepRecipe(recipe)?TropicalOceanDepth.Sea:12;datum=Mathf.Min(datum,(sea+3)/PrototypeRegionData.Height);}
            var candidates=new List<(Vector2 p,float score)>();var random=new System.Random(recipe.seed^0x32a8f);
            int count=recipe.GridSide*2;
            for(int z=0;z<count;z++)for(int x=0;x<count;x++){
                var p=new Vector2((x+.5f+(float)(random.NextDouble()-.5)*.3f)/count,(z+.5f+(float)(random.NextDouble()-.5)*.3f)/count);
                int ix=Mathf.RoundToInt(p.x*(n-1)),iz=Mathf.RoundToInt(p.y*(n-1));if(!dry[iz,ix])continue;
                float low=float.PositiveInfinity,high=float.NegativeInfinity;int usable=0;
                int r=Mathf.Max(1,Mathf.RoundToInt(.42f*district/side*(n-1)));
                for(int dz=-r;dz<=r;dz+=4)for(int dx=-r;dx<=r;dx+=4){int xx=Mathf.Clamp(ix+dx,0,n-1),zz=Mathf.Clamp(iz+dz,0,n-1);if(!dry[zz,xx])continue;usable++;low=Mathf.Min(low,source[zz,xx]);high=Mathf.Max(high,source[zz,xx]);}
                if(usable<4)continue;
                float waterDistance=float.PositiveInfinity;
                foreach(var body in water)if(body.kind==WaterBodyKind.River&&body.centerline?.Length>1)
                    waterDistance=Mathf.Min(waterDistance,Mathf.Max(0,body.IndexedCenterlineDistance(p)-body.halfWidthNormalized)*side);
                if(layout!=null&&hasOcean)waterDistance=Mathf.Min(waterDistance,Mathf.Abs(layout.LandDistance(p))*side);
                // Favor water-facing districts, without sacrificing broad, gentle terrain.
                float waterfrontPenalty=float.IsPositiveInfinity(waterDistance)?0:Mathf.Clamp01(waterDistance/district)*.065f;
                candidates.Add((p,(focus[iz,ix]?0:10f)+(high-low)+Mathf.Abs(source[iz,ix]-datum)*.35f+waterfrontPenalty));
            }
            candidates.Sort((a,b)=>a.score.CompareTo(b.score));int applied=0;
            foreach(var candidate in candidates){
                float core=.48f*district,shoulder=.42f*district;
                int cx=Mathf.RoundToInt(candidate.p.x*(n-1)),cz=Mathf.RoundToInt(candidate.p.y*(n-1));
                int r=Mathf.CeilToInt((core+shoulder)/side*(n-1));
                for(int z=Mathf.Max(0,cz-r);z<=Mathf.Min(n-1,cz+r);z++)for(int x=Mathf.Max(0,cx-r);x<=Mathf.Min(n-1,cx+r);x++){
                    var uv=new Vector2(x/(float)(n-1),z/(float)(n-1));float d=Vector2.Distance(uv,candidate.p)*side;
                    float t=Mathf.Clamp01((d-core)/shoulder);float smooth=t*t*t*(t*(t*6-15)+10);float blend=1-smooth;
                    // Match the existing shoreline datum, then rise smoothly into the plain.
                    // A protected wide ring would leave tiny islands with no usable interior.
                    float target=datum;
                    if(layout!=null&&hasOcean){
                        float coast=layout.LandDistance(uv)*side;if(coast<0)continue;
                        float sea=TropicalOceanDepth.DeepRecipe(recipe)?TropicalOceanDepth.Sea:12;
                        float shore=Mathf.Clamp01(coast/64);shore=shore*shore*shore*(shore*(shore*6-15)+10);
                        target=Mathf.Lerp((sea+1)/PrototypeRegionData.Height,datum,shore);
                    }
                    if(blend<=0)continue;weight[z,x]=1-(1-weight[z,x])*(1-blend);heights[z,x]=Mathf.Lerp(source[z,x],target,weight[z,x]);
                }
                if(++applied%2==0&&Enough())break;
            }
        }
    }
}
