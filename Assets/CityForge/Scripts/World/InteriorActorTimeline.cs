using System;
using UnityEngine;
namespace CityForge.World
{
    // Stateless room activity; independent of skeletal/VAT/GPU presentation.
    public static class InteriorActorTimeline
    {
        public struct Pose
        {
            public int clip; public float clipTime, elapsed, duration;
            public Vector3 position; public float heading;
        }
        public static uint StableHash(string key){uint h=2166136261;foreach(char c in key??""){h^=c;h*=16777619;}return h;}
        public static float TimingScale(uint seed)=>.94f+(seed%1201)/10000f;
        public static double Duration(InteriorRoomActivityPreset p,InteriorActorLibrary lib,uint seed) =>
            (Mathf.Max(.1f,p.seatedSeconds*TimingScale(seed))+Mathf.Max(.1f,p.outwardSeconds*TimingScale(seed))+Mathf.Max(.1f,p.standingSeconds*TimingScale(seed))+Mathf.Max(.1f,p.returnSeconds*TimingScale(seed)))+lib.clips[1].length+lib.clips[4].length+lib.clips[5].length;
        public static Pose Sample(InteriorRoomActivityPreset p,InteriorActorLibrary lib,uint seed,double seconds,bool startingOffset=true)
        {
            double cycle=Duration(p,lib,seed);
            double t=(seconds+(startingOffset?(seed%100003)/100003.0*cycle:0))%cycle;if(t<0)t+=cycle;
            float scale=TimingScale(seed);int phase=0;float duration=0;
            for(;phase<7;phase++){duration=phase switch {0=>Mathf.Max(.1f,p.seatedSeconds*scale),1=>lib.clips[1].length,2=>Mathf.Max(.1f,p.outwardSeconds*scale),3=>Mathf.Max(.1f,p.standingSeconds*scale),4=>Mathf.Max(.1f,p.returnSeconds*scale),5=>lib.clips[4].length,_=>lib.clips[5].length};if(t<duration||phase==6)break;t-=duration;}
            float elapsed=(float)t,u=elapsed/duration;
            var result=new Pose{elapsed=elapsed,duration=duration};
            switch(phase){
                case 0: result.clip=0;result.position=p.couchSeat.position;result.heading=p.couchSeat.heading;break;
                case 1: result.clip=1;result.position=p.couchSeat.position;result.heading=p.couchSeat.heading;break;
                case 2: result.clip=2;Route(p,u,false,out result.position,out result.heading);break;
                case 3: result.clip=3;result.position=p.windowObservation.position;result.heading=p.windowObservation.heading;break;
                case 4: result.clip=2;Route(p,u,true,out result.position,out result.heading);break;
                case 5: result.clip=4;result.position=p.couchApproach.position;result.heading=Mathf.LerpAngle(p.couchApproach.heading,p.couchSeat.heading,Mathf.SmoothStep(0,1,u));break;
                default: result.clip=5;result.position=p.couchSeat.position;result.heading=p.couchSeat.heading;break;
            }
            float rate=result.clip==2?RouteLength(p)/duration/.9f:1;
            result.clipTime=(result.clip==1||result.clip==4||result.clip==5)?Mathf.Min(elapsed,lib.clips[result.clip].length-.0001f):Mathf.Repeat(elapsed*rate,lib.clips[result.clip].length);
            return result;
        }
        public static float RouteLength(InteriorRoomActivityPreset p){float length=0;for(int i=1;i<p.walkingWaypoints.Length;i++)length+=Vector3.Distance(p.walkingWaypoints[i-1].position,p.walkingWaypoints[i].position);return length;}
        static void Route(InteriorRoomActivityPreset p,float u,bool reverse,out Vector3 pos,out float heading)
        {
            float distance=Mathf.Clamp01(reverse?1-u:u)*RouteLength(p);var points=p.walkingWaypoints;
            for(int i=1;i<points.Length;i++){
                Vector3 delta=points[i].position-points[i-1].position;float len=delta.magnitude;
                if(distance>len&&i<points.Length-1){distance-=len;continue;}
                float f=len>0?Mathf.Clamp01(distance/len):0;pos=Vector3.Lerp(points[i-1].position,points[i].position,f);
                float travel=Mathf.Atan2(reverse?-delta.x:delta.x,reverse?-delta.z:delta.z)*Mathf.Rad2Deg;
                float entry=reverse?points[i].heading+180:points[i-1].heading;
                float exit=reverse?points[i-1].heading+180:points[i].heading;
                // Ease headings at authored corners without moving off the clearance-tested polyline.
                heading=f<.22f?Mathf.LerpAngle(entry,travel,Mathf.SmoothStep(0,1,f/.22f)):f>.78f?Mathf.LerpAngle(travel,exit,Mathf.SmoothStep(0,1,(f-.78f)/.22f)):travel;return;
            }
            pos=points[0].position;heading=points[0].heading;
        }
    }
}
