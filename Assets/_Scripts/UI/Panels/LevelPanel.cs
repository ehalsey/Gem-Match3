using Rimaethon.Scripts.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rimaethon.Runtime.UI
{
    public class LevelPanel:MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Sprite _noNewLevelSprite;
        [SerializeField] private Sprite _hasNewLevelSprite;
        [SerializeField] private Button _openLevelPanelButton;
        [SerializeField] private Button _startLevelButton;
        [SerializeField] private TextMeshProUGUI levelButtonText;
        [SerializeField] private TextMeshProUGUI levelBannerText;
        private const string LevelName = "Level ";
        private bool _hasNewLevel;
        private void OnEnable()
        {
            Debug.Log("[LevelPanel] OnEnable() called");
            _startLevelButton.onClick.AddListener(InitializeLevel);
            _openLevelPanelButton.onClick.AddListener(OpenPanel);
            Debug.Log("[LevelPanel] Button listeners added");
            if (EventManager.Instance == null)
            {
                Debug.LogWarning("[LevelPanel] EventManager.Instance is null in OnEnable");
                return;
            }
            EventManager.Instance.AddHandler(GameEvents.OnLevelDownloaded, HandleLevelButton);
        }
        private void OnDisable()
        {
            Debug.Log("[LevelPanel] OnDisable() called");
            _startLevelButton.onClick.RemoveAllListeners();
            _openLevelPanelButton.onClick.RemoveAllListeners();
            if(EventManager.Instance!=null)
                EventManager.Instance.RemoveHandler(GameEvents.OnLevelDownloaded, HandleLevelButton);
        }
        private void Awake()
        {
            Debug.Log("[LevelPanel] Awake() called");
            HandleLevelButton();
        }
        private void HandleLevelButton()
        {
            Debug.Log("[LevelPanel] HandleLevelButton() called");
            _hasNewLevel = SaveManager.Instance.HasNewLevel();
            Debug.Log("[LevelPanel] HasNewLevel: " + _hasNewLevel);
            if (!_hasNewLevel)
            {
                levelButtonText.color = Color.grey;
                _openLevelPanelButton.gameObject.GetComponent<Image>().sprite = _noNewLevelSprite;
                levelButtonText.text = LevelName + SaveManager.Instance.GetCurrentLevelName();
            }
            else
            {
                levelButtonText.color = Color.white;
                _openLevelPanelButton.gameObject.GetComponent<Image>().sprite = _hasNewLevelSprite;
                levelButtonText.text = LevelName+SaveManager.Instance.GetCurrentLevelName();
                levelBannerText.text = LevelName+SaveManager.Instance.GetCurrentLevelName();
            }
        }
        private void InitializeLevel()
        {
            Debug.Log("[LevelPanel] InitializeLevel() called - START LEVEL BUTTON CLICKED!");
            if (EventManager.Instance != null)
            {
                EventManager.Instance.Broadcast(GameEvents.OnLevelButtonPressed);
                Debug.Log("[LevelPanel] OnLevelButtonPressed event broadcasted");
            }
            else
            {
                Debug.LogError("[LevelPanel] Cannot broadcast OnLevelButtonPressed - EventManager.Instance is null!");
            }
        }
        private void OpenPanel()
        {
            Debug.Log("[LevelPanel] OpenPanel() called - LEVEL ICON BUTTON CLICKED!");
            if(!_hasNewLevel)
            {
                Debug.Log("[LevelPanel] No new level available, panel not opened");
                return;
            }
            _panel.SetActive(true);
            Debug.Log("[LevelPanel] Level panel opened");
        }
        private void ClosePanel()
        {
            _panel.SetActive(false);
        }

    }
}
