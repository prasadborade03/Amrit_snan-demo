using System;
using System.Collections.Generic;
using Snan.Atmosphere;
using Snan.Audio;
using Snan.Haptics;
using Snan.Input;
using Snan.Interaction;
using Snan.NPC;
using Snan.Player;
using Snan.Ritual;
using Snan.UI;
using Snan.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using Object = UnityEngine.Object;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
#endif

namespace Snan.Editor
{
    /// <summary>
    /// Validates the active scene against the Phase 8 Environment Integration Contract
    /// (`Snan > Validate Scene`), checking required markers, layers, Ground colliders,
    /// static flags, and runtime managers.
    /// </summary>
    public static class SnanSceneValidator
    {
        private const string LogPrefix = "[SnanSceneValidator] ";

        private static readonly string[] RequiredAnchorIds =
        {
            "pranam",
            "sankalp",
            "enter",
            "dip",
            "arghya",
            "deepdaan"
        };

        /// <summary>
        /// Validates the currently open scene and logs a summary report.
        /// </summary>
        [MenuItem("Snan/Validate Scene", priority = 205)]
        public static void ValidateActiveSceneMenu()
        {
            ValidateActiveScene(logWarningsAsErrors: false);
        }

        /// <summary>
        /// Validates the active scene programmatically and returns the number of error-level failures.
        /// </summary>
        public static int ValidateActiveScene(bool logWarningsAsErrors = false)
        {
            Scene active = SceneManager.GetActiveScene();
            int errors = 0;
            int warnings = 0;

            void Fail(string msg)
            {
                Debug.LogError(LogPrefix + "[FAIL] " + msg);
                errors++;
            }

            void Warn(string msg)
            {
                if (logWarningsAsErrors)
                {
                    Debug.LogError(LogPrefix + "[WARN->FAIL] " + msg);
                    errors++;
                }
                else
                {
                    Debug.LogWarning(LogPrefix + "[WARN] " + msg);
                    warnings++;
                }
            }

            // 1. Required markers
            if (Object.FindAnyObjectByType<PlayerSpawnPoint>() == null)
                Fail("Missing required marker: PlayerSpawn (PlayerSpawnPoint).");

            WaterSurfaceBinder[] surfaces = Object.FindObjectsByType<WaterSurfaceBinder>(FindObjectsInactive.Include);
            if (surfaces.Length == 0)
                Fail("Missing required marker: WaterSurface (WaterSurfaceBinder).");

            WaterZone[] zones = Object.FindObjectsByType<WaterZone>(FindObjectsInactive.Include);
            if (zones.Length == 0)
                Fail("Missing required marker: WaterZone.");

            if (Object.FindAnyObjectByType<AtmosphereAnchor>() == null)
                Fail("Missing required marker: SunDirection (AtmosphereAnchor).");

            if (Object.FindAnyObjectByType<BoundsGuard>() == null)
                Fail("Missing required marker: PlayableBounds (BoundsGuard).");

            // 2. Ritual anchors
            RitualAnchor[] anchors = Object.FindObjectsByType<RitualAnchor>(FindObjectsInactive.Include);
            HashSet<string> foundIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            for (int i = 0; i < anchors.Length; i++)
            {
                RitualAnchor a = anchors[i];
                if (a == null) continue;
                if (!string.IsNullOrEmpty(a.AnchorId))
                {
                    foundIds.Add(a.AnchorId);
                }

                if (interactableLayer >= 0 && a.gameObject.layer != interactableLayer)
                {
                    Fail("RitualAnchor '" + a.name + "' must be on 'Interactable' layer.");
                }

                Collider col = a.GetComponent<Collider>();
                if (col == null || !col.isTrigger)
                {
                    Fail("RitualAnchor '" + a.name + "' must have a trigger Collider.");
                }
            }

            for (int i = 0; i < RequiredAnchorIds.Length; i++)
            {
                if (!foundIds.Contains(RequiredAnchorIds[i]))
                {
                    Fail("Missing required RitualAnchor with anchorId='" + RequiredAnchorIds[i] + "'.");
                }
            }

            // 3. WaterZone layers & colliders
            int waterLayer = LayerMask.NameToLayer("Water");
            for (int i = 0; i < zones.Length; i++)
            {
                WaterZone wz = zones[i];
                if (wz == null) continue;
                if (waterLayer >= 0 && wz.gameObject.layer != waterLayer)
                    Fail("WaterZone '" + wz.name + "' must be on 'Water' layer.");
                BoxCollider box = wz.GetComponent<BoxCollider>();
                if (box == null || !box.isTrigger)
                    Fail("WaterZone '" + wz.name + "' must have a trigger BoxCollider.");
            }

            // 4. Player layer, tag & Ground layer colliders + static flags
            int playerLayer = LayerMask.NameToLayer("Player");
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Fail("Missing Player GameObject with tag 'Player'.");
            }
            else if (playerLayer >= 0 && player.layer != playerLayer)
            {
                Fail("Player '" + player.name + "' must be on 'Player' layer.");
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            int groundColliderCount = 0;
            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                GameObject go = mr.gameObject;
                if (groundLayer >= 0 && go.layer == groundLayer)
                {
                    Collider col = go.GetComponent<Collider>();
                    if (col == null || col.isTrigger)
                    {
                        Fail("Ground-layer mesh '" + go.name + "' is missing a non-trigger Collider for wading raycasts.");
                    }
                    else
                    {
                        groundColliderCount++;
                    }

                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                    if ((flags & StaticEditorFlags.ContributeGI) == 0 && (flags & StaticEditorFlags.BatchingStatic) == 0)
                    {
                        Warn("Ground-layer static mesh '" + go.name + "' is not marked Static (ContributeGI / BatchingStatic).");
                    }
                }
            }

            if (groundColliderCount == 0)
            {
                Fail("No colliders found on 'Ground' layer (required for WadingController raycasts).");
            }

            // 5. Required runtime managers
            RitualDirector director = Object.FindAnyObjectByType<RitualDirector>();
            if (director == null)
            {
                Fail("Missing RitualDirector in scene.");
            }
            else if (director.Sequence == null || director.Sequence.Count == 0)
            {
                Fail("RitualDirector has no RitualSequenceSO assigned.");
            }

            AtmosphereController atmo = Object.FindAnyObjectByType<AtmosphereController>();
            if (atmo == null)
            {
                Fail("Missing AtmosphereController in scene.");
            }
            else if (atmo.Profile == null)
            {
                Fail("AtmosphereController has no AtmosphereProfile assigned.");
            }

            if (Object.FindAnyObjectByType<UIManager>() == null)
                Fail("Missing UIManager (SnanUIRoot) in scene.");

            if (Object.FindAnyObjectByType<AudioService>() == null)
                Fail("Missing AudioService in scene.");

            if (Object.FindAnyObjectByType<InputRouter>() == null)
                Fail("Missing InputRouter in scene.");

            if (Object.FindAnyObjectByType<FlatPlayerController>() == null)
                Fail("Missing FlatPlayerController in scene.");

            if (Object.FindAnyObjectByType<PlatformRigSwitcher>() == null)
                Fail("Missing PlatformRigSwitcher in scene.");

#if SNAN_XR && !UNITY_WEBGL
            XRRigController[] xrRigs = Object.FindObjectsByType<XRRigController>(FindObjectsInactive.Include);
            if (xrRigs.Length == 0)
            {
                Warn("No XRRigController (SnanXRRig) found in scene.");
            }
            else if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
            {
                Warn("SnanXRRig is present but scene has no XRInteractionManager.");
            }

            TeleportationArea[] tpAreas = Object.FindObjectsByType<TeleportationArea>(FindObjectsInactive.Include);
            if (tpAreas.Length == 0)
            {
                Warn("No TeleportationArea components found on Ground surfaces (VR teleportation will be unavailable).");
            }
#endif

            // Phase 10 NPC / Procession / Deepdaan checks
            if (Object.FindAnyObjectByType<DeepdaanStep>() == null)
                Fail("Missing DeepdaanStep on RitualAnchor_Deepdaan.");

            if (Object.FindAnyObjectByType<FloatingOfferingPool>() == null)
                Warn("No FloatingOfferingPool found in scene for Deepdaan diya pooling.");

            FloatingOffering[] offerings = Object.FindObjectsByType<FloatingOffering>(FindObjectsInactive.Include);
            for (int i = 0; i < offerings.Length; i++)
            {
                FloatingOffering off = offerings[i];
                if (off != null && off.FlameLight != null && off.FlameLight.shadows != LightShadows.None)
                {
                    Fail("FloatingOffering '" + off.name + "' FlameLight must have shadows = LightShadows.None.");
                }
            }

            if (Object.FindAnyObjectByType<AmbientZone>() == null)
                Warn("No AudioZone (AmbientZone) found in scene.");

            NpcPathMarker npcPath = Object.FindAnyObjectByType<NpcPathMarker>();
            if (npcPath == null)
            {
                Debug.Log(LogPrefix + "[INFO] Optional Phase 10 marker NPCPath not placed yet.");
            }
            else
            {
                SplineContainer sc = npcPath.GetComponent<SplineContainer>();
                if (sc == null || sc.Spline == null || sc.Spline.Count < 2)
                {
                    Warn("NPCPath '" + npcPath.name + "' spline should have at least 2 knots.");
                }
            }

            ProcessionPathMarker procPath = Object.FindAnyObjectByType<ProcessionPathMarker>();
            if (procPath == null)
            {
                Debug.Log(LogPrefix + "[INFO] Optional Phase 10 marker ProcessionPath not placed yet.");
            }
            else
            {
                SplineContainer sc = procPath.GetComponent<SplineContainer>();
                if (sc == null || sc.Spline == null || sc.Spline.Count < 2)
                {
                    Warn("ProcessionPath '" + procPath.name + "' spline should have at least 2 knots.");
                }
            }

            if (errors == 0)
            {
                Debug.Log(LogPrefix + "[PASS] Scene '" + active.name + "' passed Phase 8 contract validation with 0 errors and " + warnings + " warning(s).");
            }
            else
            {
                Debug.LogError(LogPrefix + "[FAIL] Scene '" + active.name + "' failed validation with " + errors + " error(s) and " + warnings + " warning(s).");
            }

            return errors;
        }
    }
}
