using System.Collections.Generic;
using System.Text;
using UnityEngine;
using JellyBlockBlast.Core;
using JellyBlockBlast.Data;

namespace JellyBlockBlast.Gameplay
{
    public class LevelController : MonoBehaviour
    {
        private readonly List<LevelDefinition> _levels = new List<LevelDefinition>(120);
        private readonly StringBuilder _sb = new StringBuilder(96);

        public int TotalLevels => _levels.Count;
        public LevelDefinition CurrentLevel { get; private set; }
        public int GemsCollected { get; private set; }
        public int InitialIceCount { get; private set; }
        public int InitialBossHp { get; private set; }
        public int MovesUsed { get; private set; }

        public void Initialize()
        {
            if (_levels.Count > 0)
            {
                return;
            }

            TextAsset jsonAsset = Resources.Load<TextAsset>("Levels/levels");
            if (jsonAsset == null || string.IsNullOrWhiteSpace(jsonAsset.text))
            {
                Debug.LogError("[LevelController] Missing Resources/Levels/levels.json!");
                return;
            }

            LevelCollectionData collection = JsonUtility.FromJson<LevelCollectionData>(jsonAsset.text);
            if (collection != null && collection.levels != null)
            {
                for (int i = 0; i < collection.levels.Length; i++)
                {
                    if (collection.levels[i] != null)
                    {
                        _levels.Add(collection.levels[i]);
                    }
                }
            }
        }

        public LevelDefinition GetLevel(int levelNumber)
        {
            Initialize();
            int idx = levelNumber - 1;
            if (idx < 0 || idx >= _levels.Count)
            {
                return _levels.Count > 0 ? _levels[0] : null;
            }
            return _levels[idx];
        }

        public bool SetupLevel(int levelNumber, GridManager grid)
        {
            Initialize();
            CurrentLevel = GetLevel(levelNumber);
            GemsCollected = 0;
            InitialIceCount = 0;
            InitialBossHp = 0;
            MovesUsed = 0;

            if (CurrentLevel == null || grid == null)
            {
                return false;
            }

            grid.ResetBoard();

            if (CurrentLevel.presets != null)
            {
                for (int i = 0; i < CurrentLevel.presets.Length; i++)
                {
                    LevelCellPreset p = CurrentLevel.presets[i];
                    if (p == null)
                    {
                        continue;
                    }

                    grid.PlacePresetCell(p.col, p.row, p.colorIndex, p.hasGem, p.iceHits, p.countdownMoves, p.bossHp);
                    if (p.iceHits > 0)
                    {
                        InitialIceCount++;
                    }
                    if (p.bossHp > 0)
                    {
                        InitialBossHp += p.bossHp;
                    }
                }
            }

            return true;
        }

        public void RecordMove()
        {
            MovesUsed++;
        }

        /// <summary>
        /// Efficiency bonus awarded upon completing a level quickly so pure Ice/Gem levels
        /// cleanly earn 3 Stars without forcing players to stall for points.
        /// </summary>
        public int CalculateEfficiencyBonus()
        {
            return Mathf.Max(0, 20 - MovesUsed) * 45;
        }

        public void RecordClearedGems(int count)
        {
            if (count > 0)
            {
                GemsCollected += count;
            }
        }

        public bool AreObjectivesComplete(int currentScore, GridManager grid)
        {
            if (CurrentLevel == null || grid == null)
            {
                return false;
            }

            if (CurrentLevel.targetScore > 0 && currentScore < CurrentLevel.targetScore)
            {
                return false;
            }

            if (CurrentLevel.targetGems > 0 && GemsCollected < CurrentLevel.targetGems)
            {
                return false;
            }

            if (CurrentLevel.clearAllIce && grid.CountRemainingIce() > 0)
            {
                return false;
            }

            if ((CurrentLevel.defeatBoss || InitialBossHp > 0) && grid.HasAliveBoss())
            {
                return false;
            }

            return true;
        }

        public int CalculateStars(int finalScore)
        {
            if (CurrentLevel == null)
            {
                return 1;
            }

            if (finalScore >= CurrentLevel.star3Score)
            {
                return 3;
            }

            if (finalScore >= CurrentLevel.star2Score)
            {
                return 2;
            }

            return 1;
        }

        public string BuildObjectiveHudText(int currentScore, GridManager grid)
        {
            if (CurrentLevel == null || grid == null)
            {
                return string.Empty;
            }

            _sb.Clear();
            _sb.Append("LVL ");
            _sb.Append(CurrentLevel.levelNumber);
            _sb.Append("  |  ");

            bool anyObj = false;
            if (CurrentLevel.targetScore > 0)
            {
                _sb.Append("SCORE ");
                _sb.Append(Mathf.Min(currentScore, CurrentLevel.targetScore));
                _sb.Append('/');
                _sb.Append(CurrentLevel.targetScore);
                anyObj = true;
            }

            if (CurrentLevel.targetGems > 0)
            {
                if (anyObj) _sb.Append("  •  ");
                _sb.Append("GEMS ");
                _sb.Append(Mathf.Min(GemsCollected, CurrentLevel.targetGems));
                _sb.Append('/');
                _sb.Append(CurrentLevel.targetGems);
                anyObj = true;
            }

            if (CurrentLevel.clearAllIce)
            {
                if (anyObj) _sb.Append("  •  ");
                int remIce = grid.CountRemainingIce();
                _sb.Append("ICE ");
                _sb.Append(remIce);
                _sb.Append(" LEFT");
                anyObj = true;
            }

            if (CurrentLevel.defeatBoss || InitialBossHp > 0)
            {
                if (anyObj) _sb.Append("  •  ");
                int hp = grid.GetBossHp();
                if (hp > 0)
                {
                    _sb.Append("BOSS HP: ");
                    _sb.Append(hp);
                }
                else
                {
                    _sb.Append("BOSS KO!");
                }
            }

            return _sb.ToString();
        }
    }
}
