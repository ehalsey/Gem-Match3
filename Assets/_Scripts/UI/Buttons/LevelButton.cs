using Rimaethon.Runtime.UI;
using Rimaethon.Scripts.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.UI.Buttons
{
    public class LevelButton:UIButton
    {
        [SerializeField] TextMeshProUGUI levelText;
        [SerializeField] private Sprite greyButtonImage;
        private int _levelIndex=1;
        private const string LevelName = "Level ";
        private bool _isLevelExist;

        private void Start()
        {
            Debug.Log($"[LevelButton] Start - SaveManager.Instance is {(SaveManager.Instance != null ? "NOT NULL" : "NULL")}");
            _levelIndex = SaveManager.Instance.GetLevelIndex();
            _isLevelExist = SaveManager.Instance.HasNewLevel();
            levelText.text = LevelName+_levelIndex;
            Debug.Log($"[LevelButton] Level {_levelIndex}, exists: {_isLevelExist}");
            if (_isLevelExist) return;
            Button.GetComponent<Image>().sprite = greyButtonImage;
            levelText.color = Color.grey;
        }
        protected override void DoOnClick()
        {
            Debug.Log($"[LevelButton] DoOnClick called, _isLevelExist: {_isLevelExist}");
            if(!_isLevelExist)
            {
                Debug.LogWarning("[LevelButton] Level doesn't exist, ignoring click");
                return;
            }
            base.DoOnClick();

            Debug.Log($"[LevelButton] Broadcasting OnLevelButtonPressed event for level {_levelIndex}");
            EventManager.Instance.Broadcast(GameEvents.OnLevelButtonPressed, _levelIndex);
        }
    }
}
