using System.Collections.Generic;
using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Owns the question list: builds the order, exposes the current item, moves to the next one
    /// and reports when the round is finished. It never allows the same question to be counted twice.
    /// </summary>
    public class QuestionManager : MonoBehaviour
    {
        private readonly List<RecyclingItem> _questions = new List<RecyclingItem>();

        /// <summary>Index of the question the player is looking at (0 based).</summary>
        public int Index { get; private set; } = -1;

        public int Total => _questions.Count;
        public int Number => Mathf.Clamp(Index + 1, 0, Mathf.Max(0, Total));
        public RecyclingItem Current => (Index >= 0 && Index < Total) ? _questions[Index] : null;
        public bool IsFinished => Index >= Total - 1;
        public bool HasQuestions => Total > 0;

        /// <summary>True while the answer of the current question is already being shown.</summary>
        public bool CurrentWasAnswered { get; private set; }

        /// <summary>
        /// Builds the round. The JSON order is shuffled so two rounds feel different, but only
        /// GameSession.QuestionsPerRound items are used at most.
        /// </summary>
        public void SetItems(List<RecyclingItem> items, bool shuffle = true)
        {
            _questions.Clear();
            if (items != null)
            {
                _questions.AddRange(items);
                if (shuffle)
                {
                    for (int i = _questions.Count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        RecyclingItem tmp = _questions[i];
                        _questions[i] = _questions[j];
                        _questions[j] = tmp;
                    }
                }
                if (_questions.Count > GameSession.QuestionsPerRound)
                    _questions.RemoveRange(GameSession.QuestionsPerRound, _questions.Count - GameSession.QuestionsPerRound);
            }
            Index = -1;
            CurrentWasAnswered = false;
        }

        /// <summary>Moves to the first question. Returns false when there is nothing to show.</summary>
        public bool ShowFirst()
        {
            if (!HasQuestions) return false;
            Index = 0;
            CurrentWasAnswered = false;
            return true;
        }

        /// <summary>Moves to the next question. Returns false when the round is over.</summary>
        public bool ShowNext()
        {
            if (IsFinished) return false;
            Index++;
            CurrentWasAnswered = false;
            return true;
        }

        /// <summary>Marks the current question as answered so it can never be scored twice.</summary>
        public void MarkAnswered()
        {
            CurrentWasAnswered = true;
        }

        public void Clear()
        {
            _questions.Clear();
            Index = -1;
            CurrentWasAnswered = false;
        }
    }
}
