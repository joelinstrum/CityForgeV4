#if UNITY_EDITOR
using System;
using System.IO;
using CityForge.Lots;
using CityForge.World;
using UnityEditor;
using UnityEngine;

namespace CityForge.EditorTools
{
    [InitializeOnLoad]
    static class StreetPairChecks
    {
        static StreetPairChecks(){EditorApplication.update+=Poll;}
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        static void Poll()
        {
            const string request="Library/StreetPairs.request";
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(request))return;
            string output=File.ReadAllText(request).Trim();File.Delete(request);
            Directory.CreateDirectory(output);
            try{Run(output);File.WriteAllText(output+"/checks.txt","PASS: eight installed Art Deco humanoids; walking arm link reach on both sides across 30 gait samples; leg animation unchanged; pose restoration on disable; unsupported rig rejected.\n");}
            catch(Exception e){File.WriteAllText(output+"/checks.txt","FAIL: "+e);Debug.LogException(e);}
        }
        static void Run(string output)
        {
            var catalog=LotAssetCatalog.Load();
            string[] ids={"artdeco-man-brown","artdeco-man-tan","artdeco-man-black","artdeco-man-blue-brown","artdeco-lady-green","artdeco-lady-pink","artdeco-lady-tan","artdeco-lady-navy"};
            foreach(string id in ids)
            {
                var root=new GameObject("Disposable street pose check");
                try
                {
                    var asset=catalog.Find(id);Require(asset!=null&&asset.prefab,"Missing "+id);
                    var body=UnityEngine.Object.Instantiate(asset.prefab,root.transform);
                    var animator=body.GetComponentInChildren<Animator>();
                    Require(animator&&animator.isHuman,"Non-humanoid "+id);
                    animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.applyRootMotion=false;animator.Rebind();
                    foreach(bool left in new[]{true,false})
                    {
                        body.transform.localPosition=Vector3.zero;
                        var partner=new GameObject("Partner");partner.transform.SetParent(root.transform);partner.transform.position=body.transform.position+Vector3.right*(left?.65f:-.65f);
                        var pose=body.AddComponent<StreetSocialPose>();Require(pose.Initialize(animator,left),"Pose mapping "+id);
                        pose.Partner=partner.transform;pose.Linked=pose.Moving=true;
                        for(int frame=0;frame<30;frame++)
                        {
                            pose.SendMessage("Update");
                            animator.Play("Walk",0,frame/30f);animator.Update(0);
                            var leg=animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                            var legRotation=leg.localRotation;
                            var arm=animator.GetBoneTransform(left?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
                            var armRotation=arm.localRotation;
                            pose.SendMessage("LateUpdate");
                            var hand=animator.GetBoneTransform(left?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
                            float height=animator.GetBoneTransform(HumanBodyBones.Head).position.y-body.transform.position.y;
                            var target=(body.transform.position+partner.transform.position)*.5f+Vector3.up*(height*.8f)+body.transform.forward*(.05f+(left?.025f:-.025f));
                            Require(Vector3.Distance(hand.position,target)<.09f,id+" link reach: "+Vector3.Distance(hand.position,target)+" shoulder="+arm.position+" target="+target+" headHeight="+height+" armLength="+(Vector3.Distance(arm.position,animator.GetBoneTransform(left?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm).position)+Vector3.Distance(animator.GetBoneTransform(left?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm).position,hand.position)));
                            Require(Quaternion.Angle(legRotation,leg.localRotation)<.01f,"Walk legs overridden");
                            pose.SendMessage("OnDisable");Require(Quaternion.Angle(armRotation,arm.localRotation)<.01f,"Pose did not restore");
                        }
                        UnityEngine.Object.DestroyImmediate(pose);UnityEngine.Object.DestroyImmediate(partner);
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
            }
            var unsupported=new GameObject("Unsupported rig");try{Require(!unsupported.AddComponent<StreetSocialPose>().Initialize(null,true),"Unsupported rig accepted");}finally{UnityEngine.Object.DestroyImmediate(unsupported);}
        }
    }
}
#endif
