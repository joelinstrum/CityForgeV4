# Experimental forest and river sandbox

Requested November 28, 2026 as a separate visual sandbox, with no gameplay controls.
Reference: Seta – Level Design, [How To Create Beautiful Terrain Under 10 Mins In Unity](https://www.youtube.com/watch?v=g1e-fftV1gE).

In Unity Play mode, the opening menu's **Experimental** button opens the forest-bank view. Escape returns to the menu. The camera remains fixed; only the river surface animates. This is a recreation using locally installed pine/grass/rock assets and URP, rather than the tutorial's HDRP package and exact authored terrain.

The menu button is hidden in player builds. Generated terrain, meshes, materials, scene and prefab are private local assets at `Assets/CityForge/Art/Experimental/ForestRiver`, outside Resources and build scenes. Do not add this scene to player build settings or register its vegetation with game libraries.

`ExperimentalForest` creates a separate temporary scene, suspends the menu canvas/camera, and restores its active scene and ambient lighting on return. It never calls region generation, district systems, lot placement or save APIs. `ForestRiverReflection` owns one reflection texture and material for the fixed camera and releases them at teardown.

`CityForge/Experimental/Prepare Forest River Sandbox` rebuilds only this sandbox from a fixed seed. The generated `ForestRiver.unity` can also be opened for authoring. Existing source tree prefabs, materials, biome catalogs, gameplay quality settings and player saves are not edited. Source material/texture references remain in the private local asset workflow.
