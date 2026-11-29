using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityForge.World
{
    /// <summary>Prepare only the presented district, including hidden renderer LODs, before unlocking input.</summary>
    public static class DistrictAssetReadiness
    {
        public sealed class Report
        {
            public int renderers, uniqueDraws, textures, streamedTextures, gpuBatches, scanYields;
            public bool gpuCompletionConfirmed;
            public double seconds;
        }
        public static Report LastReport { get; private set; }
        const double TimeoutSeconds = 30;
        const int DrawsPerBatch = 16;

        public static IEnumerator Prepare(Transform root, Camera source, Action<string,float> progress = null)
        {
            if (!root || !source) throw new ArgumentException("District preparation requires a root and camera.");
            var renderScene=source.scene.IsValid()?source.scene:source.gameObject.scene;
            bool immediateCleanup=!Application.isPlaying;
#if UNITY_EDITOR
            immediateCleanup|=UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(renderScene);
#endif
            var report = new Report();
            var started = Time.realtimeSinceStartupAsDouble;
            var textures = new HashSet<Texture2D>();
            var draws = new List<(Renderer renderer, Material material, int submesh)>();
            var seen = new HashSet<(int mesh, string variant, int submesh)>();
            var variants = new Dictionary<int,string>();
            var requested = new List<Texture2D>();
            RenderTexture target = null;
            GameObject cameraObject = null;
            void Include(Texture texture) { if (texture is Texture2D t) textures.Add(t); }
            try
            {
                progress?.Invoke("Preparing district assets", 0);
                // Disabled renderer LODs are included. Inactive scene branches and the asset catalog are not scanned.
                var renderers = root.GetComponentsInChildren<Renderer>();
                var scanBudget = System.Diagnostics.Stopwatch.StartNew();
                for (int r = 0; r < renderers.Length; r++)
                {
                    var renderer = renderers[r];
                    if(!renderer)continue;
                    Mesh mesh=null;
                    if(renderer is SkinnedMeshRenderer skin)mesh=skin.sharedMesh;
                    else if(renderer is MeshRenderer){var filter=renderer.GetComponent<MeshFilter>();if(filter)mesh=filter.sharedMesh;}
                    // Particle, line and sprite renderers still contribute textures; they have no MeshFilter.
                    report.renderers++;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var material = materials[i];
                        if (!material) continue;
                        if(!variants.TryGetValue(material.GetInstanceID(),out string variant))
                        {
                            foreach(int property in material.GetTexturePropertyNameIDs())Include(material.GetTexture(property));
                            variant=material.shader.GetInstanceID()+":"+string.Join(";",material.shaderKeywords.OrderBy(k=>k,StringComparer.Ordinal))+":"+material.renderQueue+":"+material.enableInstancing;
                            foreach(var state in new[]{"_SrcBlend","_DstBlend","_ZWrite","_Cull","_AlphaToMask"})
                                if(material.HasProperty(state))variant+=":"+state+"="+material.GetFloat(state).ToString("R",System.Globalization.CultureInfo.InvariantCulture);
                            variants.Add(material.GetInstanceID(),variant);
                        }
                        // Repeated buildings need each mesh/PSO combination once, not one warmup per instance.
                        if(mesh && i<mesh.subMeshCount && seen.Add((mesh.GetInstanceID(),variant+renderer.GetType().Name,i)))draws.Add((renderer,material,i));
                    }
                    // Bound CPU work without adding a rendered-frame wait for every repeated tree LOD.
                    if (r % 64 == 63 && scanBudget.ElapsedMilliseconds >= 8)
                    {
                        report.scanYields++;
                        progress?.Invoke("Preparing district assets", .15f*r/renderers.Length);
                        yield return null;
                        scanBudget.Restart();
                    }
                }
                // Include clock-switched room maps without loading unrelated building prefabs.
                foreach (var lighting in root.GetComponentsInChildren<AuthoredBuildingLighting>())
                    foreach (var surface in lighting.interiorSurfaces) { Include(surface.dayMap); Include(surface.nightMap); }
                report.uniqueDraws = draws.Count; report.textures = textures.Count;
                // Let the final framed camera contribute its actual screen-size mip requests.
                progress?.Invoke("Loading district textures", .16f);
                yield return null; yield return null;
                foreach (var t in textures)
                {
                    if (!QualitySettings.streamingMipmapsActive || !t.streamingMipmaps) continue;
                    report.streamedTextures++;
                    if (t.requestedMipmapLevel >= 0) continue; // Do not take ownership of another system's request.
                    // loadingMipmapLevel is the streamer's budget-adjusted target. desired can be -1
                    // for hidden LODs, or finer than the available memory permits; never force it to 0.
                    int targetMip=t.loadingMipmapLevel;
                    if(targetMip<0)targetMip=t.loadedMipmapLevel;
                    if(targetMip<0)targetMip=QualitySettings.streamingMipmapsMaxLevelReduction;
                    t.requestedMipmapLevel=Mathf.Clamp(targetMip,0,t.mipmapCount-1);
                    requested.Add(t);
                }
                double deadline = Time.realtimeSinceStartupAsDouble + TimeoutSeconds;
                while (requested.Any(t => t && !t.IsRequestedMipmapLevelLoaded()))
                {
                    if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException("District texture mips did not finish within the loading budget.");
                    yield return null;
                }
                yield return null; // Cancellation can release temporary mip requests before GPU work.
                target = new RenderTexture(256, 144, 24, RenderTextureFormat.DefaultHDR) { name = "District loading GPU preparation" };
                target.Create();
                // Day/night and other alternate maps may not be bound in the current frame.
                // Touch their selected mips too, without requesting the entire asset library.
                var maps=textures.ToArray();
                for(int start=0;start<maps.Length;start+=DrawsPerBatch)
                {
                    using(var commands=new CommandBuffer { name="Prepare district texture batch" })
                    {
                        for(int i=start;i<Mathf.Min(start+DrawsPerBatch,maps.Length);i++)if(maps[i])commands.Blit(maps[i],target);
                        Graphics.ExecuteCommandBuffer(commands);
                    }
                    report.gpuBatches++;
                    progress?.Invoke("Preparing district surfaces",.2f+.2f*Mathf.Min(start+DrawsPerBatch,maps.Length)/Mathf.Max(1,maps.Length));
                    if(SystemInfo.supportsAsyncGPUReadback)
                    {
                        var readback=AsyncGPUReadback.Request(target,0);
                        deadline=Time.realtimeSinceStartupAsDouble+TimeoutSeconds;
                        while(!readback.done){if(Time.realtimeSinceStartupAsDouble>deadline)throw new TimeoutException("District texture upload timed out.");yield return null;}
                        if(readback.hasError)throw new InvalidOperationException("District texture upload failed.");
                    }
                    yield return null;
                }
                // Submit bounded draw batches: hidden LOD mesh buffers and their actual material passes are uploaded too.
                for (int start = 0; start < draws.Count; start += DrawsPerBatch)
                {
                    using (var commands = new CommandBuffer { name = "Prepare district mesh/material batch" })
                    {
                        commands.SetRenderTarget(target); commands.ClearRenderTarget(true, true, Color.black);
                        commands.SetViewProjectionMatrices(source.worldToCameraMatrix, GL.GetGPUProjectionMatrix(source.projectionMatrix, true));
                        for (int i = start; i < Mathf.Min(start+DrawsPerBatch, draws.Count); i++)
                        {
                            var draw = draws[i];
                            if (draw.renderer && draw.material) commands.DrawRenderer(draw.renderer, draw.material, draw.submesh, 0);
                        }
                        Graphics.ExecuteCommandBuffer(commands);
                    }
                    report.gpuBatches++;
                    progress?.Invoke("Preparing district models and materials", .4f+.45f*Mathf.Min(start+DrawsPerBatch, draws.Count)/Mathf.Max(1,draws.Count));
                    // Drain each batch before adding more work, limiting pending uploads and driver pressure.
                    if (SystemInfo.supportsAsyncGPUReadback)
                    {
                        var readback = AsyncGPUReadback.Request(target, 0);
                        deadline = Time.realtimeSinceStartupAsDouble + TimeoutSeconds;
                        while (!readback.done) { if (Time.realtimeSinceStartupAsDouble>deadline) throw new TimeoutException("District GPU preparation timed out."); yield return null; }
                        if (readback.hasError) throw new InvalidOperationException("District GPU preparation failed.");
                    }
                    yield return null;
                }
                progress?.Invoke("Finishing district view", .9f);
                cameraObject = new GameObject("District loading camera");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, renderScene);
                var camera = cameraObject.AddComponent<Camera>(); camera.CopyFrom(source);
                camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                camera.scene = renderScene; camera.enabled = false; camera.targetTexture = target; camera.aspect = source.aspect;
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = source.GetUniversalAdditionalCameraData().renderPostProcessing;
                data.renderShadows = source.GetUniversalAdditionalCameraData().renderShadows;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) throw new NotSupportedException("District rendering preparation requires the active URP pipeline.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                if (SystemInfo.supportsAsyncGPUReadback)
                {
                    var readback = AsyncGPUReadback.Request(target, 0);
                    deadline = Time.realtimeSinceStartupAsDouble + TimeoutSeconds;
                    while (!readback.done) { if (Time.realtimeSinceStartupAsDouble>deadline) throw new TimeoutException("First district frame timed out."); yield return null; }
                    if (readback.hasError) throw new InvalidOperationException("First district frame failed to upload.");
                    report.gpuCompletionConfirmed = true;
                }
                else { yield return null; yield return null; }
                report.seconds = Time.realtimeSinceStartupAsDouble-started;
                LastReport = report;
                Debug.Log($"District asset preparation: {report.uniqueDraws} unique draws, {report.textures} textures ({report.streamedTextures} streamed), {report.gpuBatches} bounded GPU batches, {report.seconds:F2}s; GPU completion={report.gpuCompletionConfirmed}.");
                progress?.Invoke("District assets ready", 1);
            }
            finally
            {
                foreach (var t in requested) if (t) t.ClearRequestedMipmapLevel();
                if (cameraObject) { if(!immediateCleanup) UnityEngine.Object.Destroy(cameraObject); else UnityEngine.Object.DestroyImmediate(cameraObject); }
                if (target) { target.Release(); if(!immediateCleanup) UnityEngine.Object.Destroy(target); else UnityEngine.Object.DestroyImmediate(target); }
            }
        }
    }
}
