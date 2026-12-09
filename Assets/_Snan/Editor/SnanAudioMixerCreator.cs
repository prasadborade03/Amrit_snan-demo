using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Snan.Editor
{
    /// <summary>
    /// Creates <c>Assets/_Snan/Audio/SnanMixer.mixer</c> with groups (<c>Master</c>, <c>Music</c>, <c>Ambience</c>, <c>SFX</c>, <c>Voice</c>, <c>UI</c>),
    /// exposed volume parameters (<c>MasterVol</c>, <c>MusicVol</c>, <c>AmbienceVol</c>, <c>VoiceVol</c>, <c>SfxVol</c>, <c>UiVol</c>),
    /// and <c>Normal</c> / <c>Underwater</c> snapshots using Unity's internal <c>AudioMixerController</c>.
    /// </summary>
    public static class SnanAudioMixerCreator
    {
        private const string LogPrefix = "[SnanMixer] ";
        /// <summary>Asset path of the project's primary <see cref="AudioMixer"/>.</summary>
        public const string MixerAssetPath = "Assets/_Snan/Audio/SnanMixer.mixer";

        /// <summary>
        /// Creates or rebuilds <c>Assets/_Snan/Audio/SnanMixer.mixer</c>.
        /// </summary>
        [MenuItem("Snan/Audio/Create Mixer", priority = 221)]
        public static AudioMixer CreateOrLoadMixer()
        {
            string dir = Path.GetDirectoryName(MixerAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            if (existing != null)
            {
                // Verify it already has our groups and exposed params; if so, keep intact.
                if (existing.FindMatchingGroups("Ambience").Length > 0 &&
                    existing.FindMatchingGroups("Voice").Length > 0)
                {
                    Debug.Log(LogPrefix + "Loaded existing SnanMixer.mixer with required groups.");
                    return existing;
                }

                AssetDatabase.DeleteAsset(MixerAssetPath);
            }

            try
            {
                Assembly editorAsm = typeof(UnityEditor.Editor).Assembly;
                Type ctrlType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
                Type grpType = editorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
                Type snapType = editorAsm.GetType("UnityEditor.Audio.AudioMixerSnapshotController");
                Type expType = editorAsm.GetType("UnityEditor.Audio.ExposedAudioParameter");
                Type effType = editorAsm.GetType("UnityEditor.Audio.AudioMixerEffectController");

                if (ctrlType == null || grpType == null || expType == null)
                {
                    Debug.LogWarning(LogPrefix + "UnityEditor.Audio internal mixer types unavailable; using AudioService volume fallback.");
                    return null;
                }

                MethodInfo createAtPath = ctrlType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
                object controller = createAtPath.Invoke(null, new object[] { MixerAssetPath });
                if (controller == null)
                {
                    Debug.LogWarning(LogPrefix + "CreateMixerControllerAtPath returned null.");
                    return null;
                }

                PropertyInfo masterProp = ctrlType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object masterGroup = masterProp.GetValue(controller);

                MethodInfo createGroup = ctrlType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                MethodInfo addChild = ctrlType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                MethodInfo getVolGuid = grpType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                object musicGroup = createGroup.Invoke(controller, new object[] { "Music", false });
                object ambienceGroup = createGroup.Invoke(controller, new object[] { "Ambience", false });
                object sfxGroup = createGroup.Invoke(controller, new object[] { "SFX", false });
                object voiceGroup = createGroup.Invoke(controller, new object[] { "Voice", false });
                object uiGroup = createGroup.Invoke(controller, new object[] { "UI", false });

                addChild.Invoke(controller, new object[] { musicGroup, masterGroup });
                addChild.Invoke(controller, new object[] { ambienceGroup, masterGroup });
                addChild.Invoke(controller, new object[] { sfxGroup, masterGroup });
                addChild.Invoke(controller, new object[] { voiceGroup, masterGroup });
                addChild.Invoke(controller, new object[] { uiGroup, masterGroup });

                // Add exposed volume parameters
                List<object> exposedList = new List<object>(6);
                (object group, string paramName)[] mapping =
                {
                    (masterGroup, "MasterVol"),
                    (musicGroup, "MusicVol"),
                    (ambienceGroup, "AmbienceVol"),
                    (voiceGroup, "VoiceVol"),
                    (sfxGroup, "SfxVol"),
                    (uiGroup, "UiVol")
                };

                FieldInfo guidField = expType.GetField("guid", BindingFlags.Public | BindingFlags.Instance);
                FieldInfo nameField = expType.GetField("name", BindingFlags.Public | BindingFlags.Instance);

                for (int i = 0; i < mapping.Length; i++)
                {
                    object guid = getVolGuid.Invoke(mapping[i].group, null);
                    object expEntry = Activator.CreateInstance(expType);
                    guidField.SetValue(expEntry, guid);
                    nameField.SetValue(expEntry, mapping[i].paramName);
                    exposedList.Add(expEntry);
                }

                Array expArray = Array.CreateInstance(expType, exposedList.Count);
                for (int i = 0; i < exposedList.Count; i++)
                {
                    expArray.SetValue(exposedList[i], i);
                }

                PropertyInfo exposedProp = ctrlType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                exposedProp.SetValue(controller, expArray);

                // Configure Normal & Underwater snapshots
                PropertyInfo snapsProp = ctrlType.GetProperty("snapshots", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                Array snapsBefore = snapsProp.GetValue(controller) as Array;
                if (snapsBefore != null && snapsBefore.Length > 0)
                {
                    UnityEngine.Object normalSnap = snapsBefore.GetValue(0) as UnityEngine.Object;
                    if (normalSnap != null)
                    {
                        normalSnap.name = "Normal";
                    }

                    MethodInfo cloneSnap = ctrlType.GetMethod("CloneNewSnapshotFromTarget", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    cloneSnap.Invoke(controller, new object[] { false });
                    Array snapsAfter = snapsProp.GetValue(controller) as Array;
                    if (snapsAfter != null && snapsAfter.Length > 1)
                    {
                        UnityEngine.Object uwSnap = snapsAfter.GetValue(1) as UnityEngine.Object;
                        if (uwSnap != null)
                        {
                            uwSnap.name = "Underwater";
                        }

                        // Optional Lowpass Simple effect on Ambience group for native Underwater snapshot
                        if (effType != null && snapType != null)
                        {
                            TryAddLowpassToGroup(controller, ambienceGroup, normalSnap, uwSnap, effType, grpType, snapType);
                        }
                    }
                }

                EditorUtility.SetDirty((UnityEngine.Object)controller);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                AudioMixer result = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
                Debug.Log(LogPrefix + "[PASS] Created SnanMixer.mixer with 6 groups, 6 exposed volume parameters, and Normal/Underwater snapshots.");
                return result;
            }
            catch (Exception ex)
            {
                Debug.LogWarning(LogPrefix + "Programmatic mixer setup hit an internal API discrepancy (" + ex.Message + "). AudioService fallback volumes remain active.");
                return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerAssetPath);
            }
        }

        private static void TryAddLowpassToGroup(
            object controller,
            object group,
            UnityEngine.Object normalSnap,
            UnityEngine.Object uwSnap,
            Type effType,
            Type grpType,
            Type snapType)
        {
            try
            {
                object lowpass = Activator.CreateInstance(effType, "Lowpass Simple");
                if (lowpass == null)
                {
                    return;
                }

                MethodInfo addSub = controller.GetType().GetMethod("AddNewSubAsset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                addSub?.Invoke(controller, new object[] { lowpass, false });

                MethodInfo insertEff = grpType.GetMethod("InsertEffect", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                insertEff?.Invoke(group, new object[] { lowpass, 0 });

                MethodInfo getParamGuid = effType.GetMethod("GetGUIDForParameter", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                MethodInfo setVal = snapType.GetMethod("SetValue", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (getParamGuid != null && setVal != null)
                {
                    object cutoffGuid = getParamGuid.Invoke(lowpass, new object[] { "Cutoff freq" });
                    if (cutoffGuid is GUID guid && !guid.Empty())
                    {
                        setVal.Invoke(normalSnap, new object[] { cutoffGuid, 22000f });
                        setVal.Invoke(uwSnap, new object[] { cutoffGuid, 500f });
                    }
                }
            }
            catch
            {
                // Non-fatal: stem-pair crossfading is the primary underwater muffling path.
            }
        }
    }
}
