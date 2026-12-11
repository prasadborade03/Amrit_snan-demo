HUMAN-OWNED ART DIRECTORY — Amrit Snan (Nashik Simhastha)
============================================================

Ownership Boundary:
-------------------
This folder (Assets/_Snan/Art/) is strictly human-owned.
Automated coding agents must NOT create, modify, or place environment art,
level layouts, terrain, buildings, ghat architecture, props, sky art,
lighting bakes, materials, textures, or character models here.

Per Phase 0 setup rules, this directory is intentionally left empty except
for this README.txt file.

Recommended Human Subfolders (create as needed during Track B):
---------------------------------------------------------------
- Assets/_Snan/Art/Environment/   (Ramkund tank, ghat steps, temples, background structures)
- Assets/_Snan/Art/Characters/    (Distant akhara silhouettes, ambient pilgrims)
- Assets/_Snan/Art/Materials/     (URP materials for environment & props)
- Assets/_Snan/Art/Textures/      (Stone, brass, saffron fabric, foliage textures <= 2048px)
- Assets/_Snan/Art/VFXTextures/   (Splash/foam/droplet/diya spritesheets)

Integration Contract:
---------------------
Systems and Environment meet via marker prefabs in Assets/_Snan/Prefabs/Markers/
(PlayerSpawn, WaterSurface, WaterZone, RitualAnchor_*, AudioZone, NPCPath,
ProcessionPath, SunDirection, PlayableBounds) and layer assignments:
  - Ground colliders must use layer "Ground" (for wading depth raycasts).
  - Static meshes must be marked Static for lightmap baking.
  - Step rises should be <= 0.2 m (CharacterController stepOffset 0.3).
  - Keep within §13 budgets (WebGL <= 1.5M tris / <= 300 draw calls;
    Quest 2 <= 750K tris / <= 150 draw calls).
