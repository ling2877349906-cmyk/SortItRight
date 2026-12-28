using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace SortItRight
{
    [Serializable]
    public class StoryLine
    {
        public string speaker;
        public string text;
    }

    [Serializable]
    public class StoryChapter
    {
        public int id;
        public string title;
        public string subtitle;
        public string mode;
        public StoryLine[] intro;
        public string winLine;
        public string loseLine;
    }

    [Serializable]
    public class StoryBook
    {
        public StoryLine[] prologue;
        public StoryChapter[] chapters;
    }

    /// <summary>
    /// Plays the story dialogue before the tutorial rules: Uncle Ahmad's briefing and R3CY's
    /// chapter intro. The dialogue text comes from StreamingAssets/stories.json (external data),
    /// and the same book also supplies the ending lines shown on the Result screen.
    /// </summary>
    public class StoryController : MonoBehaviour
    {
        public static StoryBook Book;

        [Header("Dialogue UI")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button skipButton;

        [Header("Characters")]
        [SerializeField] private Sprite ahmadSprite;
        [SerializeField] private Sprite r3cySprite;

        [Header("Tutorial")]
        [SerializeField] private TutorialController tutorialController;

        private readonly List<StoryLine> _lines = new List<StoryLine>();
        private int _index;
        private bool _typing;
        private Coroutine _typingRoutine;

        // ---------------------------------------------------------- loading ---
        public static IEnumerator LoadBookRoutine(Action<StoryBook> done)
        {
            if (Book != null)
            {
                done?.Invoke(Book);
                yield break;
            }

            string url = DataManager.StreamingPath("stories.json");
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        Book = JsonUtility.FromJson<StoryBook>(request.downloadHandler.text);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[Story] Could not parse stories.json: " + e.Message);
                    }
                }
                else
                {
                    Debug.LogWarning("[Story] Could not load stories.json: " + request.error);
                }
            }
            done?.Invoke(Book);
        }

        public static StoryChapter GetChapter(int id)
        {
            if (Book == null || Book.chapters == null) return null;
            return Book.chapters.FirstOrDefault(c => c.id == id);
        }

        public static string GetEnding(int id, bool won)
        {
            StoryChapter chapter = GetChapter(id);
            if (chapter == null) return "";
            return won ? chapter.winLine : chapter.loseLine;
        }

        // ----------------------------------------------------------- flow -----
        private IEnumerator Start()
        {
            if (dialoguePanel == null) yield break;
            dialoguePanel.SetActive(false);

            if (Book == null) yield return LoadBookRoutine(null);

            _lines.Clear();
            if (Book != null && Book.prologue != null) _lines.AddRange(Book.prologue);
            StoryChapter chapter = GetChapter(GameSession.Chapter);
            if (chapter != null && chapter.intro != null) _lines.AddRange(chapter.intro);
            if (_lines.Count == 0) yield break;

            if (tutorialController == null)
                tutorialController = FindAnyObjectByType<TutorialController>();
            if (tutorialController != null) tutorialController.HideRules();

            if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);
            if (skipButton != null) skipButton.onClick.AddListener(SkipDialogue);

            dialoguePanel.SetActive(true);
            _index = 0;
            ShowLine();
        }

        private void ShowLine()
        {
            if (_index >= _lines.Count)
            {
                FinishDialogue();
                return;
            }

            StoryLine line = _lines[_index];
            if (speakerText != null) speakerText.text = line.speaker;

            if (portrait != null)
            {
                bool ahmad = line.speaker != null &&
                             line.speaker.IndexOf("ahmad", StringComparison.OrdinalIgnoreCase) >= 0;
                Sprite sprite = ahmad ? ahmadSprite : r3cySprite;
                portrait.sprite = sprite;
                portrait.enabled = sprite != null;
                portrait.preserveAspect = true;
            }

            if (_typingRoutine != null) StopCoroutine(_typingRoutine);
            _typingRoutine = StartCoroutine(TypeLine(line.text));
        }

        private IEnumerator TypeLine(string text)
        {
            _typing = true;
            if (bodyText != null)
            {
                bodyText.text = text;
                bodyText.maxVisibleCharacters = 0;
                float shown = 0f;
                int total = text.Length;
                while (shown < total)
                {
                    shown += Time.unscaledDeltaTime * 45f;
                    bodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                    yield return null;
                }
                bodyText.maxVisibleCharacters = total;
            }
            _typing = false;
        }

        /// <summary>Called by the Next button: finish the typing line first, then advance.</summary>
        public void OnNextClicked()
        {
            if (_typing)
            {
                if (_typingRoutine != null) StopCoroutine(_typingRoutine);
                if (bodyText != null) bodyText.maxVisibleCharacters = 99999;
                _typing = false;
                return;
            }
            _index++;
            ShowLine();
        }

        public void SkipDialogue()
        {
            if (_typingRoutine != null) StopCoroutine(_typingRoutine);
            _typing = false;
            FinishDialogue();
        }

        private void FinishDialogue()
        {
            if (dialoguePanel != null) dialoguePanel.SetActive(false);
            if (tutorialController != null) tutorialController.ShowRules();
        }
    }
}
