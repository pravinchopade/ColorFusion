using System;
using UnityEngine;

namespace ColorFusion.Gameplay
{
    public class ScoreManager : MonoBehaviour
    {
        private const string BestScoreKey = "CF_BestScore_Classic";

        public int CurrentScore { get; private set; }
        public int BestScore { get; private set; }

        public event Action<int, int> OnScoreUpdated;

        private void Awake()
        {
            LoadBestScore();
        }

        public void ResetScore()
        {
            CurrentScore = 0;
            OnScoreUpdated?.Invoke(CurrentScore, BestScore);
        }

        public void AddScore(int points)
        {
            if (points < 0) points = 0;
            CurrentScore += points;

            if (CurrentScore > BestScore)
            {
                BestScore = CurrentScore;
                SaveBestScore();
            }

            OnScoreUpdated?.Invoke(CurrentScore, BestScore);
        }

        public void SetScore(int score)
        {
            CurrentScore = Mathf.Max(0, score);
            if (CurrentScore > BestScore)
            {
                BestScore = CurrentScore;
                SaveBestScore();
            }
            OnScoreUpdated?.Invoke(CurrentScore, BestScore);
        }

        public void RefreshBestScore()
        {
            LoadBestScore();
            OnScoreUpdated?.Invoke(CurrentScore, BestScore);
        }

        private void LoadBestScore()
        {
            BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        }

        private void SaveBestScore()
        {
            PlayerPrefs.SetInt(BestScoreKey, BestScore);
            PlayerPrefs.Save();
        }
    }
}
