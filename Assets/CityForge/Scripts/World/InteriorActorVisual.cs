using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace CityForge.World
{
    // Replaceable rendering backend; room assignment/timeline do not depend on this class.
    public sealed class InteriorActorVisual : System.IDisposable
    {
        public readonly GameObject root;
        public readonly InteriorActorLibrary sourceLibrary;
        public readonly Animator animator;
        public readonly SkinnedMeshRenderer renderer;
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] playables;
        readonly Transform hips,poolParent;
        readonly MaterialPropertyBlock block=new();
        public int Evaluations {get;private set;}
        public InteriorActorVisual(InteriorActorLibrary library,Transform parent)
        {
            sourceLibrary=library;poolParent=parent;root=UnityEngine.Object.Instantiate(library.actorPrefab,parent,false);root.name="Pooled interior actor";
            animator=root.GetComponentInChildren<Animator>();animator.applyRootMotion=false;animator.runtimeAnimatorController=null;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            renderer=root.GetComponentInChildren<SkinnedMeshRenderer>();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            graph=PlayableGraph.Create("Interior visual (manual)");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,library.clips.Length);
            playables=new AnimationClipPlayable[library.clips.Length];
            for(int i=0;i<playables.Length;i++){playables[i]=AnimationClipPlayable.Create(graph,library.clips[i]);playables[i].SetApplyFootIK(true);playables[i].SetSpeed(0);graph.Connect(playables[i],0,mixer,i);}
            AnimationPlayableOutput.Create(graph,"Interior skeletal pose",animator).SetSourcePlayable(mixer);
            graph.Play();Hide();
        }
        public void Present(Transform room,InteriorActorTimeline.Pose pose,InteriorActorTimeline.Pose previous,float blend,Color tint,float emission,Texture2D appearance=null)
        {
            root.transform.SetParent(null,false);
            if(root.scene!=room.gameObject.scene)UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,room.gameObject.scene);
            if(root.layer!=room.gameObject.layer)foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=room.gameObject.layer;
            root.SetActive(true);animator.enabled=true;
            for(int i=0;i<playables.Length;i++)mixer.SetInputWeight(i,0);
            playables[previous.clip].SetTime(previous.clipTime);playables[pose.clip].SetTime(pose.clipTime);
            if(previous.clip==pose.clip)mixer.SetInputWeight(pose.clip,1);
            else {mixer.SetInputWeight(previous.clip,1-blend);mixer.SetInputWeight(pose.clip,blend);}
            root.transform.localScale=room.lossyScale;root.transform.SetPositionAndRotation(room.position,room.rotation);
            graph.Evaluate(0);Evaluations++;
            var localHip=root.transform.InverseTransformPoint(hips.position);
            root.transform.rotation=room.rotation*Quaternion.Euler(0,pose.heading,0);
            // Remove clip horizontal drift; timeline alone owns the authored route.
            root.transform.position=room.TransformPoint(pose.position)-root.transform.TransformVector(new Vector3(localHip.x,0,localHip.z));
            renderer.enabled=true;block.Clear();block.SetColor("_BaseColor",tint);block.SetColor("_EmissionColor",tint*emission);if(appearance){block.SetTexture("_BaseMap",appearance);block.SetTexture("_EmissionMap",appearance);}renderer.SetPropertyBlock(block);
        }
        public void Hide(){if(!root)return;root.transform.SetParent(poolParent,false);renderer.enabled=false;animator.enabled=false;root.SetActive(false);}
        public void Dispose(){if(graph.IsValid())graph.Destroy();if(root)UnityEngine.Object.DestroyImmediate(root);}
    }
}
