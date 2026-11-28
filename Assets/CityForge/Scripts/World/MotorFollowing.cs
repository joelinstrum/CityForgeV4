using System.Collections.Generic;
using UnityEngine;
namespace CityForge.World {
// A shared per-tick spatial snapshot; peers never depend on update enumeration order.
internal sealed class MotorFollowing {
 internal const float LookAhead=50f,StoppedGap=2f,Headway=1.2f;
 internal readonly struct Car {
  internal readonly int Id;internal readonly Vector2 Point,Forward;internal readonly float Speed,Length,Height;
  internal Car(int id,Vector2 p,Vector2 forward,float speed,float length,float height=0){Id=id;Point=p;Forward=forward;Speed=speed;Length=length;Height=height;}
 }
 readonly Dictionary<Vector2Int,List<Car>> cells=new();readonly Stack<List<Car>> pool=new();
 static Vector2Int Cell(Vector2 p)=>Vector2Int.FloorToInt(p/LookAhead);
 internal void Clear(){foreach(var list in cells.Values){list.Clear();pool.Push(list);}cells.Clear();}
 internal void Add(Car car){var at=Cell(car.Point);if(!cells.TryGetValue(at,out var list))cells[at]=list=pool.Count>0?pool.Pop():new List<Car>();list.Add(car);}
 internal bool Leader(Car self,Vector2[] route,int next,bool closed,out float gap,out float speed){
  gap=float.PositiveInfinity;speed=0;if(route==null||route.Length<2)return false;var at=Cell(self.Point);
  for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)if(cells.TryGetValue(at+new Vector2Int(x,z),out var peers))foreach(var other in peers){
   if(other.Id==self.Id||Mathf.Abs(other.Height-self.Height)>3||(other.Point-self.Point).sqrMagnitude>LookAhead*LookAhead)continue;
   if(!Ahead(route,self.Point,next,closed,other.Point,other.Forward,out float along))continue;
   if(along<.05f){if(other.Id>=self.Id)continue;along=0;}
   float bumper=along-(self.Length+other.Length)*.5f;if(bumper>=gap)continue;gap=bumper;speed=Mathf.Max(0,other.Speed);
  }
  return !float.IsPositiveInfinity(gap);
 }
 internal static bool Ahead(Vector2[] route,Vector2 start,int next,bool closed,Vector2 target,Vector2 leaderHeading,out float distance){
  distance=float.PositiveInfinity;float walked=0,bestSide=1.8f*1.8f;var p=start;
  for(int i=0;i<route.Length&&walked<LookAhead;i++){
   var q=route[next];var edge=q-p;float length=edge.magnitude;
   if(length>.0001f){float t=Mathf.Clamp01(Vector2.Dot(target-p,edge)/(length*length));float side=(target-p-edge*t).sqrMagnitude;float along=walked+length*t;
    if(side<bestSide&&along<=LookAhead&&Vector2.Dot(edge/length,leaderHeading)>.5f){bestSide=side;distance=along;}}
   walked+=length;p=q;next++;if(!closed&&next>=route.Length)break;next%=route.Length;
  }
  // A point behind an open start must not project onto that endpoint as a leader.
  if(distance<.05f&&Vector2.Dot(target-start,leaderHeading)<-.05f)return false;
  return !float.IsPositiveInfinity(distance);
 }
 internal static float Speed(float cornerSpeed,float current,float gap,float leaderSpeed,float delta){
  float available=Mathf.Max(0,gap-StoppedGap);
  float desired=Mathf.Min(cornerSpeed,available/Headway,Mathf.Sqrt(leaderSpeed*leaderSpeed+2*3.5f*available));
  return Mathf.Min(cornerSpeed,Mathf.MoveTowards(current,desired,(desired<current?3.5f:1.6f)*delta));
 }
 internal static float TravelBudget(float speed,float delta,float gap)=>Mathf.Min(speed*delta,Mathf.Max(0,gap-StoppedGap));
}
}
