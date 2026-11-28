using UnityEngine;

namespace CityForge.World
{
    // Additive pose over the existing humanoid walk; lower-body animation remains authoritative.
    public sealed class StreetSocialPose : MonoBehaviour
    {
        Transform head, upper, forearm, hand;
        Quaternion headRest, upperRest, forearmRest;
        bool applied;
        public Transform Partner;
        public bool Linked, LeftSide, Moving;
        public float Phase;
        public bool Initialize(Animator animator, bool leftSide)
        {
            if (!animator || !animator.isHuman) return false;
            LeftSide=leftSide;
            head=animator.GetBoneTransform(HumanBodyBones.Head);
            upper=animator.GetBoneTransform(leftSide?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
            forearm=animator.GetBoneTransform(leftSide?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
            hand=animator.GetBoneTransform(leftSide?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
            return head && upper && forearm && hand;
        }
        void Restore()
        {
            if(!applied)return;
            if(head)head.localRotation=headRest;
            if(upper)upper.localRotation=upperRest;
            if(forearm)forearm.localRotation=forearmRest;
            applied=false;
        }
        void Update(){if(!PrototypeRegionView.ZoningSimulationPaused)Restore();}
        void OnDisable(){Restore();}
        void BendArm(Vector3 target,float side)
        {
            Vector3 shoulder=upper.position;
            float a=Vector3.Distance(shoulder,forearm.position), b=Vector3.Distance(forearm.position,hand.position);
            Vector3 reach=target-shoulder;
            float distance=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            Vector3 direction=reach.normalized;
            float along=(a*a-b*b+distance*distance)/(2*distance);
            Vector3 pole=Vector3.ProjectOnPlane(Vector3.down-transform.right*side*.35f,direction).normalized;
            Vector3 elbow=shoulder+direction*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(forearm.position-shoulder,elbow-shoulder)*upper.rotation;
            forearm.rotation=Quaternion.FromToRotation(hand.position-forearm.position,target-forearm.position)*forearm.rotation;
        }
        void LateUpdate()
        {
            if(!Partner || !head || !upper || !forearm || PrototypeRegionView.ZoningSimulationPaused)return;
            Restore();
            headRest=head.localRotation;upperRest=upper.localRotation;forearmRest=forearm.localRotation;applied=true;
            Phase+=Time.deltaTime;
            float side=LeftSide?1:-1;
            // Alternate speaker/listener beats, with a quiet interval between gestures.
            float beat=Mathf.Sin(Phase*1.15f+(LeftSide?0:Mathf.PI));
            float gesture=Mathf.SmoothStep(0,1,Mathf.Max(0,beat));
            head.localRotation*=Quaternion.Euler(2*Mathf.Sin(Phase*2.3f)*gesture,side*18*gesture,0);
            if(Linked && Moving)
            {
                // Solve toward a shared link point using each rig's actual arm lengths.
                float height=head.position.y-transform.position.y;
                Vector3 target=(transform.position+Partner.position)*.5f+Vector3.up*(height*.8f)+transform.forward*(.05f+(LeftSide?.025f:-.025f));
                BendArm(target,side);
            }
            else
            {
                upper.localRotation*=Quaternion.Euler(-12*gesture,0,-side*8*gesture);
                forearm.localRotation*=Quaternion.Euler(-35*gesture,0,0);
            }
        }
    }
}
