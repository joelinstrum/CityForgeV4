using UnityEngine;

namespace CityForge.World
{
    public sealed partial class PrototypeRegionView
    {
        static int StreetGender(string id)
        {
            if(string.IsNullOrEmpty(id))return 0;
            if(id.Contains("lady"))return 2;
            if(id.Contains("gentleman")||id.StartsWith("artdeco-man-"))return 1;
            return 0;
        }
        bool StreetPairSpace(Vector2 from,Vector2 to,Pedestrian leader)
        {
            return RouteWalkingSurfaceAvailable(to,leader.Roads,leader.Sidewalks) &&
                FreightClear(from,to,.3f) && Mathf.Abs(PedestrianGround(from).y-PedestrianGround(to).y)<.25f;
        }
        void TryPairStreetWalkers(Pedestrian a,Pedestrian b)
        {
            if(a.Route==null||a.Route.Length<2||a.Route!=b.Route||!a.Animator||!b.Animator||!a.Animator.isHuman||!b.Animator.isHuman)return;
            var origin=new Vector2(a.Body.position.x,a.Body.position.z);
            var heading=(a.Route[a.Next]-origin).normalized;
            if(heading.sqrMagnitude<.5f)return;
            int ag=StreetGender(a.AssetId),bg=StreetGender(b.AssetId);
            bool linked=ag!=0&&bg!=0&&ag!=bg;
            var point=origin+new Vector2(heading.y,-heading.x)*(linked?.65f:.9f);
            if(!StreetPairSpace(origin,point,a))return;
            a.SocialPose=a.Body.gameObject.AddComponent<StreetSocialPose>();
            b.SocialPose=b.Body.gameObject.AddComponent<StreetSocialPose>();
            if(!a.SocialPose.Initialize(a.Animator,true)||!b.SocialPose.Initialize(b.Animator,false))
            {Destroy(a.SocialPose);Destroy(b.SocialPose);return;}
            a.Companion=b;b.Companion=a;b.PairFollower=true;
            a.ArmInArm=b.ArmInArm=linked;
            a.SocialPose.Partner=b.Body;b.SocialPose.Partner=a.Body;
            a.SocialPose.Linked=b.SocialPose.Linked=linked;
            a.Speed=b.Speed=Mathf.Min(a.Speed,b.Speed);
            b.ActivityPhase=a.ActivityPhase;
            b.Body.position=PedestrianGround(point);
            a.Body.rotation=b.Body.rotation=Quaternion.LookRotation(new Vector3(heading.x,0,heading.y));
        }
        bool StreetPairAvailable(Pedestrian a)
        {
            var b=a.Companion;
            return b!=null&&b.Body&&pedestrians.Contains(b)&&!a.EagleCarried&&!b.EagleCarried&&
                Time.time>=a.ScaredUntil&&Time.time>=b.ScaredUntil&&a.Route==b.Route&&
                a.Body.gameObject.activeSelf==b.Body.gameObject.activeSelf;
        }
        void ReleaseStreetPair(Pedestrian a)
        {
            var b=a.Companion;
            a.Companion=null;a.PairFollower=false;
            if(a.SocialPose){a.SocialPose.enabled=false;Destroy(a.SocialPose);}
            if(b==null)return;
            b.Companion=null;b.PairFollower=false;
            if(b.SocialPose){b.SocialPose.enabled=false;Destroy(b.SocialPose);}
            // The follower resumes the shared circuit from its current progress.
        }
        bool TickStreetCompanion(Pedestrian follower)
        {
            if(!StreetPairAvailable(follower)){ReleaseStreetPair(follower);return false;}
            var leader=follower.Companion;
            var center=new Vector2(leader.Body.position.x,leader.Body.position.z);
            var right=leader.Body.right;
            var target=center+new Vector2(right.x,right.z)*(leader.ArmInArm?.65f:.9f);
            var current=new Vector2(follower.Body.position.x,follower.Body.position.z);
            if((target-current).sqrMagnitude>9 || !StreetPairSpace(current,target,leader))
            {ReleaseStreetPair(follower);return false;}
            bool moving=leader.RouteRetry<=0 && (leader.ActivityProfile==null||leader.ActivityProfile.Walking(leader.ActivityPhase));
            follower.Body.position=PedestrianGround(target);follower.Body.rotation=leader.Body.rotation;
            follower.Next=leader.Next;follower.Direction=leader.Direction;follower.ActivityPhase=leader.ActivityPhase;
            SetPedestrianAnimation(follower,moving);
            leader.SocialPose.Moving=follower.SocialPose.Moving=moving;
            return true;
        }
    }
}
