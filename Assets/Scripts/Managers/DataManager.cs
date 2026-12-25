using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace SortItRight
{
    /// <summary>
    /// Loads the recycling item database from an external JSON file and hands it to QuestionManager.
    ///
    /// Why UnityWebRequest instead of File.ReadAllText?
    ///  - On WebGL, Application.streamingAssetsPath is a URL served by the browser, not a folder,
    ///    so File I/O simply does not exist there. UnityWebRequest is the only supported way and
    ///    works on Windows, Mac, WebGL and Android alike.
    ///  - Load failures are reported through <see cref="LastError"/> so the UI can show a clear
    ///    message instead of the game crashing.
    /// </summary>
    public class DataManager : MonoBehaviour
    {
        public const string FileName = "recycling_items.json";

        public static DataManager Instance { get; private set; }

        [Tooltip("Loaded waste items. QuestionManager reads this list.")]
        public List<RecyclingItem> Items = new List<RecyclingItem>();

        public bool IsLoaded { get; private set; }
        public string LastError { get; private set; }

        /// <summary>Builds the correct URL/path for the current platform.</summary>
        public static string StreamingPath(string fileName)
        {
            // Forward slashes work on Windows and are required by browser URLs.
            return Application.streamingAssetsPath + "/" + fileName;
        }

        void Awake()
        {
            Instance = this;
        }

        /// <summary>Coroutine: download + parse the JSON. Returns true on success.</summary>
        public IEnumerator LoadRoutine()
        {
            IsLoaded = false;
            LastError = null;
            Items.Clear();

            string url = StreamingPath(FileName);
            Debug.Log("[DataManager] Loading waste items from: " + url);

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    LastError = "Could not read " + FileName + " (" + request.error + ")";
                    Debug.LogError("[DataManager] " + LastError);
                    yield break;
                }

                string json = request.downloadHandler.text;
                if (string.IsNullOrEmpty(json))
                {
                    LastError = FileName + " is empty.";
                    Debug.LogError("[DataManager] " + LastError);
                    yield break;
                }

                RecyclingItemList parsed = null;
                try
                {
                    parsed = JsonUtility.FromJson<RecyclingItemList>(json);
                }
                catch (Exception e)
                {
                    LastError = "JSON format error: " + e.Message;
                    Debug.LogError("[DataManager] " + LastError);
                    yield break;
                }

                if (parsed == null || parsed.items == null || parsed.items.Length == 0)
                {
                    LastError = "JSON does not contain any items.";
                    Debug.LogError("[DataManager] " + LastError);
                    yield break;
                }

                Items.AddRange(parsed.items);
                IsLoaded = true;
                Debug.Log("[DataManager] Loaded " + Items.Count + " waste items.");
            }
        }

        /// <summary>Hands the loaded list to the question system.</summary>
        public void GiveItemsTo(QuestionManager questionManager)
        {
            questionManager.SetItems(Items);
        }
    }
}
