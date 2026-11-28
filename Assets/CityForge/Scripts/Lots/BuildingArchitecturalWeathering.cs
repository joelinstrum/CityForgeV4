using System;
using UnityEngine;
namespace CityForge.Lots
{
    // Opt-in assembly capability. Materials remain shared; state is applied per renderer slot.
    [ExecuteAlways,DisallowMultipleComponent] public sealed class BuildingArchitecturalWeathering : MonoBehaviour
    {
        [Range(0,1)] public float intensity=.65f;
        public Vector4 halfBoundsCenterHeight=new(3.6f,8,-1.15f,13.91f);
        public Material[] materials=Array.Empty<Material>();
        Matrix4x4 lastTransform;bool applied;
        void OnEnable()=>Apply();
        void LateUpdate(){if(!applied||lastTransform!=transform.localToWorldMatrix)Apply();}
        void OnValidate()=>Apply();
        public void Apply()
        {
            if(materials==null||materials.Length==0)return;
            lastTransform=transform.localToWorldMatrix;applied=true;
            var block=new MaterialPropertyBlock();
            foreach(var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    if(Array.IndexOf(materials,slots[i])<0)continue;
                    renderer.GetPropertyBlock(block,i);block.SetFloat("_CFWeatherUseBuilding",1);block.SetMatrix("_CFWorldToBuilding",transform.worldToLocalMatrix);block.SetFloat("_CFWeatherIntensity",intensity);block.SetVector("_CFBounds",halfBoundsCenterHeight);renderer.SetPropertyBlock(block,i);
                }
            }
        }
    }
}
