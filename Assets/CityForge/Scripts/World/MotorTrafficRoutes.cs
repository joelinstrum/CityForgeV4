using System;
using System.Linq;
using UnityEngine;

namespace CityForge.World
{
    internal static class MotorTrafficDirection
    {
        // Small bounded fillets keep motors rolling through corners within a town road.
        internal static Vector2[] RoundCorners(Vector2[] source,bool closed)
        {
            var points=source.Where((p,i)=>i==0||(p-source[i-1]).sqrMagnitude>.000001f).ToList();
            if(closed&&points.Count>2&&(points[0]-points[^1]).sqrMagnitude<.000001f)points.RemoveAt(points.Count-1);
            if(points.Count<3)return points.ToArray();
            var result=new System.Collections.Generic.List<Vector2>();
            for(int i=0;i<points.Count;i++){
                var corner=points[i];
                if(!closed&&(i==0||i==points.Count-1)){result.Add(corner);continue;}
                var incoming=corner-points[(i+points.Count-1)%points.Count];var outgoing=points[(i+1)%points.Count]-corner;
                float angle=Vector2.Angle(incoming,outgoing);
                if(angle<20f||angle>160f){result.Add(corner);continue;}
                float trim=Mathf.Min(3f,Mathf.Min(incoming.magnitude,outgoing.magnitude)*.3f);
                var start=corner-incoming.normalized*trim;var finish=corner+outgoing.normalized*trim;
                int steps=Mathf.Max(8,Mathf.CeilToInt(trim*2/.3f));
                for(int j=0;j<=steps;j++){float t=j/(float)steps;result.Add(Vector2.Lerp(Vector2.Lerp(start,corner,t),Vector2.Lerp(corner,finish,t),t));}
            }
            return result.ToArray();
        }
        // Road authors may draw either way. Motor traffic uses one deterministic direction per alignment.
        internal static Vector2[] Normalize(Vector2[] source,bool closed)
        {
            var points=(Vector2[])source.Clone();
            if(points.Length<2)return points;
            bool Before(Vector2 a,Vector2 b)=>a.x<b.x-.001f || Mathf.Abs(a.x-b.x)<=.001f && a.y<b.y;
            if(!closed)
            {
                if(Before(points[^1],points[0]))Array.Reverse(points);
                return points;
            }
            float area=0;
            for(int i=0;i<points.Length;i++){var next=points[(i+1)%points.Length];area+=points[i].x*next.y-next.x*points[i].y;}
            if(area>0)Array.Reverse(points);
            int first=0;for(int i=1;i<points.Length;i++)if(Before(points[i],points[first]))first=i;
            return Enumerable.Range(0,points.Length).Select(i=>points[(first+i)%points.Length]).ToArray();
        }
    }
    public sealed partial class PrototypeRegionView
    {
        int motorRoadRevision=-1;
        (Vector2[] Points,bool Closed)[] motorRoadRoutes;
        internal (Vector2[] Points,bool Closed)[] MotorTrafficRoutes()
        {
            if(motorRoadRoutes!=null && motorRoadRevision==FreightRoadRevision)return motorRoadRoutes;
            motorRoadRevision=FreightRoadRevision;
            return motorRoadRoutes=districtRoadMeshes.Keys.Select(road=>(Points:MotorBoulevardCenterline(road),Closed:road.closed)).Concat(BridgeRoadRoutes()).Select(r=>(MotorTrafficDirection.RoundCorners(MotorTrafficDirection.Normalize(r.Points,r.Closed),r.Closed),r.Closed)).ToArray();
        }
    }
}
