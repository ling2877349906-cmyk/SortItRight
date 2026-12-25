using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Builds Assets/Audio/MainMixer.mixer: Master -> Music / SFX with the volume parameters
    /// MasterVolume / MusicVolume / SFXVolume exposed for AudioMixer.SetFloat().
    ///
    /// Unity has no public API for creating a mixer from code, so the editor's AudioMixerController
    /// is driven through reflection:
    ///   CreateMixerControllerAtPath -> CreateNewGroup -> AddExposedParameter(AudioGroupParameterPath)
    /// The group hierarchy and the readable parameter names are then finished in the .mixer text,
    /// because Unity persists those in a way the editor API does not expose.
    /// The result is always verified with AudioMixer.SetFloat().
    /// </summary>
    public static class MixerBuilder
    {
        private const string ControllerType = "UnityEditor.Audio.AudioMixerController, UnityEditor";
        private const string GroupType = "UnityEditor.Audio.AudioMixerGroupController, UnityEditor";
        private const string GroupPathType = "UnityEditor.Audio.AudioGroupParameterPath, UnityEditor";
        private const string EmptyGuid = "00000000000000000000000000000000";

        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic |
                                         BindingFlags.Instance | BindingFlags.Static;

        private static readonly string[] GroupNames = { "Master", "Music", "SFX" };
        private static readonly string[] ParameterNames = { "MasterVolume", "MusicVolume", "SFXVolume" };

        public static AudioMixer BuildOrFix()
        {
            AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(BuildKit.MixerPath);
            if (existing != null && Verify(existing))
            {
                Debug.Log("[MixerBuilder] MIXER_OK existing mixer already works.");
                return existing;
            }
            if (existing != null)
            {
                Debug.Log("[MixerBuilder] Mixer incomplete - rebuilding.");
                AssetDatabase.DeleteAsset(BuildKit.MixerPath);
                AssetDatabase.Refresh();
            }

            Type controllerType = Type.GetType(ControllerType);
            Type groupPathType = Type.GetType(GroupPathType);
            if (controllerType == null || groupPathType == null)
            {
                Debug.LogError("[MixerBuilder] MIXER_FAIL editor audio types unavailable.");
                return null;
            }

            object controller = controllerType.GetMethod("CreateMixerControllerAtPath", All)
                ?.Invoke(null, new object[] { BuildKit.MixerPath });
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (controller == null)
            {
                Debug.LogError("[MixerBuilder] MIXER_FAIL could not create the mixer asset.");
                return null;
            }

            ExposeVolume(controller, controllerType, groupPathType, "masterGroup", null, "MasterVolume");
            ExposeVolume(controller, controllerType, groupPathType, null, "Music", "MusicVolume");
            ExposeVolume(controller, controllerType, groupPathType, null, "SFX", "SFXVolume");

            AssetDatabase.SaveAssets();
            FinishMixerFile();

            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(BuildKit.MixerPath);
            if (mixer != null && Verify(mixer))
            {
                Debug.Log("[MixerBuilder] MIXER_OK Master/Music/SFX with MasterVolume/MusicVolume/SFXVolume.");
                return mixer;
            }

            DumpMixerFile();
            Debug.LogWarning("[MixerBuilder] MIXER_VERIFY_FAILED - SetFloat did not accept the parameters.");
            return mixer;
        }

        public static bool Verify(AudioMixer mixer)
        {
            if (mixer == null) return false;
            bool ok = true;
            ok &= mixer.SetFloat("MasterVolume", 0f);
            ok &= mixer.SetFloat("MusicVolume", -3f);
            ok &= mixer.SetFloat("SFXVolume", -3f);
            return ok;
        }

        // ------------------------------------------------------------ groups --
        private static object CreateGroup(object controller, string name)
        {
            MethodInfo m = controller.GetType().GetMethods(All).FirstOrDefault(x =>
                x.Name == "CreateNewGroup" && x.GetParameters().Length == 2 &&
                x.GetParameters()[0].ParameterType == typeof(string));
            if (m == null)
            {
                Debug.LogError("[MixerBuilder] CreateNewGroup(string, bool) not found.");
                return null;
            }
            object group = m.Invoke(controller, new object[] { name, false });
            Debug.Log("[MixerBuilder] Created group '" + name + "'.");
            return group;
        }

        private static object GetGroup(object controller, string masterProperty, string groupName)
        {
            Type t = controller.GetType();
            if (masterProperty != null)
                return t.GetProperty(masterProperty, All)?.GetValue(controller);

            object master = t.GetProperty("masterGroup", All)?.GetValue(controller);
            if (master == null) return null;

            Array children = master.GetType().GetProperty("children", All)?.GetValue(master) as Array;
            if (children != null)
            {
                foreach (object child in children)
                {
                    string name = child.GetType().GetProperty("name", All)?.GetValue(child) as string;
                    if (name == groupName) return child;
                }
            }
            // The child may already exist from a previous run of this method.
            return CreateGroup(controller, groupName);
        }

        private static void ExposeVolume(object controller, Type controllerType, Type groupPathType,
                                         string masterProperty, string groupName, string parameterName)
        {
            object group = GetGroup(controller, masterProperty, groupName);
            if (group == null)
            {
                Debug.LogWarning("[MixerBuilder] Group for " + parameterName + " not found.");
                return;
            }

            Type groupType = group.GetType();
            groupType.GetMethod("PreallocateGUIDs", All)?.Invoke(group, null);
            object guid = groupType.GetMethod("GetGUIDForVolume", All)?.Invoke(group, null);
            if (guid == null || guid.ToString() == EmptyGuid)
            {
                Debug.LogWarning("[MixerBuilder] No volume GUID for " + parameterName);
                return;
            }

            object path = Activator.CreateInstance(groupPathType, new[] { group, guid });
            controllerType.GetMethod("AddExposedParameter", All)?.Invoke(controller, new[] { path });
            Debug.Log("[MixerBuilder] Exposed " + parameterName + " (" + guid + ")");
        }

        // ------------------------------------------------------- file finish --
        private static void FinishMixerFile()
        {
            string path = MixerFullPath;
            if (!File.Exists(path))
            {
                Debug.LogError("[MixerBuilder] Mixer file missing: " + path);
                return;
            }

            AssetDatabase.SaveAssets();
            string text = File.ReadAllText(path);

            // ---- group ids + volume guids ------------------------------------
            Dictionary<string, string> ids = new Dictionary<string, string>();
            Dictionary<string, string> volumes = new Dictionary<string, string>();

            MatchCollection blocks = Regex.Matches(text,
                @"(?ms)^--- !u!243 &(-?\d+)\r?\nAudioMixerGroupController:\r?\n(.*?)(?=^--- !u!|\z)");
            foreach (Match block in blocks)
            {
                string id = block.Groups[1].Value;
                string body = block.Groups[2].Value;
                Match nameMatch = Regex.Match(body, @"m_Name:\s*([^\r\n]*)");
                Match volumeMatch = Regex.Match(body, @"m_Volume:\s*([0-9a-fA-F]{32})");
                if (!nameMatch.Success) continue;
                string name = nameMatch.Groups[1].Value.Trim();
                ids[name] = id;
                if (volumeMatch.Success) volumes[name] = volumeMatch.Groups[1].Value;
            }

            // ---- link Music / SFX under Master -------------------------------
            if (ids.ContainsKey("Master"))
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder("  m_Children:");
                bool any = false;
                foreach (string name in GroupNames)
                {
                    if (name == "Master" || !ids.ContainsKey(name)) continue;
                    sb.Append("\n  - {fileID: ").Append(ids[name]).Append('}');
                    any = true;
                }
                if (!any) sb.Append(" []");

                text = Regex.Replace(text,
                    @"(?ms)(^--- !u!243 &" + ids["Master"] + @"\r?\nAudioMixerGroupController:\r?\n.*?)^  m_Children:.*?(?=^  [A-Za-z_])",
                    m => m.Groups[1].Value + sb + "\n");
            }

            // ---- give the exposed parameters readable names ------------------
            Match exposed = Regex.Match(text, @"(?ms)^  m_ExposedParameters:.*?(?=^  [A-Za-z_])");
            if (exposed.Success)
            {
                List<string> guids = Regex.Matches(exposed.Value, @"-\s*guid:\s*([0-9a-fA-F]{32})")
                    .Cast<Match>().Select(m => m.Groups[1].Value).ToList();

                if (guids.Count == 0)
                {
                    // nothing exposed through the API: fall back to the group volume guids
                    foreach (string name in GroupNames)
                        if (volumes.ContainsKey(name)) guids.Add(volumes[name]);
                }

                if (guids.Count > 0)
                {
                    System.Text.StringBuilder sb = new System.Text.StringBuilder("  m_ExposedParameters:");
                    for (int i = 0; i < guids.Count; i++)
                    {
                        string name = i < ParameterNames.Length ? ParameterNames[i] : "Parameter" + i;
                        sb.Append("\n  - guid: ").Append(guids[i]).Append("\n    name: ").Append(name);
                    }
                    sb.Append('\n');
                    text = text.Substring(0, exposed.Index) + sb + text.Substring(exposed.Index + exposed.Length);
                    Debug.Log("[MixerBuilder] Exposed parameter names: " +
                              string.Join(", ", guids.Select((g, i) =>
                                  (i < ParameterNames.Length ? ParameterNames[i] : "?") + "=" + g)));
                }
            }

            File.WriteAllText(path, text);
            AssetDatabase.ImportAsset(BuildKit.MixerPath, ImportAssetOptions.ForceUpdate |
                                                        ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh();
            Debug.Log("[MixerBuilder] Mixer file finished.");
        }

        public static void DumpMixerFile()
        {
            string path = MixerFullPath;
            if (!File.Exists(path))
            {
                Debug.Log("[MixerBuilder] No mixer file to dump.");
                return;
            }
            Debug.Log("[MixerBuilder] ---- mixer file ----\n" + File.ReadAllText(path));
        }

        private static string MixerFullPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", BuildKit.MixerPath)); }
        }
    }
}
