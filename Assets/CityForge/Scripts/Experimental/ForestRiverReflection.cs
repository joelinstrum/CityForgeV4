using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CityForge.Experimental
{
    // A single reflection for the deliberately fixed sandbox viewpoint.
    public sealed class ForestRiverReflection : MonoBehaviour
    {
        public Camera viewpoint;
        public Renderer river;
        private RenderTexture reflection;
        private Material material;
        private GameObject reflectionCamera;
        private IEnumerator Start()
        {
            yield return null;
            Capture();
        }
        public void Capture()
        {
            if(reflection)return;
            reflection=new RenderTexture(1024,Mathf.Max(256,Mathf.RoundToInt(1024/viewpoint.aspect)),24,RenderTextureFormat.ARGBHalf);
            reflection.name="Sandbox river reflection";reflection.Create();
            reflectionCamera=new GameObject("One-time river reflection");reflectionCamera.transform.SetParent(transform);
            var camera=reflectionCamera.AddComponent<Camera>();camera.CopyFrom(viewpoint);camera.enabled=false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            camera.targetTexture=reflection;
            const float level=.45f;
            var mirror=Matrix4x4.identity;mirror.m11=-1;mirror.m13=2*level;
            camera.transform.position=mirror.MultiplyPoint(viewpoint.transform.position);
            camera.transform.rotation=Quaternion.Euler(-viewpoint.transform.eulerAngles.x,viewpoint.transform.eulerAngles.y,0);
            camera.worldToCameraMatrix=viewpoint.worldToCameraMatrix*mirror;
            var point=camera.worldToCameraMatrix.MultiplyPoint(new Vector3(0,level+.03f,0));
            var normal=camera.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            camera.projectionMatrix=viewpoint.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(point,normal)));
            var invert=GL.invertCulling;var enabled=river.enabled;
            try{river.enabled=false;GL.invertCulling=true;camera.Render();}
            finally{river.enabled=enabled;GL.invertCulling=invert;}
            material=new Material(river.sharedMaterial);material.SetTexture("_ReflectionTex",reflection);material.SetFloat("_HasReflection",1);river.sharedMaterial=material;
            Destroy(reflectionCamera);
        }
        private void OnDestroy()
        {
            if(reflection){reflection.Release();Destroy(reflection);}
            if(material)Destroy(material);
            if(reflectionCamera)Destroy(reflectionCamera);
        }
    }
}
