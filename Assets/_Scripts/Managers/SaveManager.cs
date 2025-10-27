using System;
using System.Collections.Generic;
using System.IO;
using _Scripts.Core.Interfaces;
using _Scripts.Data_Classes;
using Data;
using DefaultNamespace;
using Rimaethon.Scripts.Managers;
using Rimaethon.Scripts.Utility;
using Sirenix.Serialization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

//Get and Set Methods in this class are just for testing purposes. In a real game, these methods should be server authoritative .
public class SaveManager : PersistentSingleton<SaveManager>,ITimeDependent
{
    [SerializeField] private ItemDatabaseSO itemDatabase;
    [SerializeField] private List<int> _boosterIdsToInitialize;
    [SerializeField] private List<int> _powerUpIdsToInitialize;
    [SerializeField] private int _initialBoosterCount = 10;
    private string eventDataFolder => GetDataPath("Events");
    private string levelDataFolder => GetDataPath("Levels");
    private string gameDataPath => GetPersistentDataPath("GameData");
    private string userDataPath => GetPersistentDataPath("UserData");
    private readonly string eventDataName = "MainEvent";
    private readonly string Extension = ".json";

    // Helper method to get correct path for read-only data (levels, events)
    private string GetDataPath(string subfolder)
    {
#if UNITY_EDITOR
        return $"Assets/Data/{subfolder}/";
#else
        return System.IO.Path.Combine(Application.streamingAssetsPath, "Data", subfolder) + System.IO.Path.DirectorySeparatorChar;
#endif
    }

    // Helper method to get correct path for read-write data (user saves)
    private string GetPersistentDataPath(string fileName)
    {
#if UNITY_EDITOR
        return $"Assets/Data/General/{fileName}";
#else
        return System.IO.Path.Combine(Application.persistentDataPath, fileName);
#endif
    }
    private UserData _userData;
    private GameData _gameData;
    private EventData mainEventData;
    private LevelData _currentLevelData;
    private bool _hasMainEvent;
    private bool _hasNewLevel;
    private bool _isDataInitialized;
#if UNITY_EDITOR
    public bool shouldStartFromSpecificLevel;
    public int currentLevelToStartIfExists;
#endif

    protected override void Awake()
    {
        Debug.Log("[SaveManager] Awake() called");
        base.Awake();

        // Ensure EventSystem exists for UI input to work
        var existingEventSystem = FindObjectOfType<EventSystem>();
        if (existingEventSystem == null)
        {
            Debug.Log("[SaveManager] No EventSystem found, creating one...");
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            var inputModule = eventSystemObj.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
            DontDestroyOnLoad(eventSystemObj);
            Debug.Log("[SaveManager] EventSystem created with InputSystemUIInputModule!");
        }
        else
        {
            Debug.Log("[SaveManager] EventSystem already exists: " + existingEventSystem.name);
            // Check if it has the correct input module
            var inputModule = existingEventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                Debug.LogWarning("[SaveManager] EventSystem is using wrong InputModule! Adding InputSystemUIInputModule...");
                inputModule = existingEventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
            }
            else if (inputModule.point == null || inputModule.point.action == null)
            {
                Debug.LogWarning("[SaveManager] InputSystemUIInputModule point action is NULL in Awake! Assigning defaults...");
                inputModule.AssignDefaultActions();
                Debug.Log("[SaveManager] Assigned default actions in Awake");
            }
        }
    }

    private void OnEnable()
    {
        Debug.Log("[SaveManager] OnEnable() called");
        CheckAndCreateData();
        if (EventManager.Instance == null)
        {
            Debug.LogWarning("[SaveManager] EventManager.Instance is null in OnEnable, skipping event handler registration");
            return;
        }
        EventManager.Instance.AddHandler(GameEvents.OnGameSceneLoaded, CheckAndCreateData);
        EventManager.Instance.AddHandler(GameEvents.OnMenuSceneLoaded, CheckAndCreateData);
        Debug.Log("[SaveManager] Event handlers registered");
    }

    private void OnDisable()
    {
        if (EventManager.Instance == null) return;
        EventManager.Instance.RemoveHandler(GameEvents.OnGameSceneLoaded, CheckAndCreateData);
        EventManager.Instance.RemoveHandler(GameEvents.OnMenuSceneLoaded, CheckAndCreateData);
    }

    private void CheckAndCreateData()
    {
        Debug.Log("[SaveManager] CheckAndCreateData() called");

        // Ensure EventSystem exists for UI input to work (only create once)
        var existingEventSystem = FindObjectOfType<EventSystem>();
        if (existingEventSystem == null)
        {
            Debug.Log("[SaveManager] Creating EventSystem in CheckAndCreateData...");
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            var inputModule = eventSystemObj.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
            DontDestroyOnLoad(eventSystemObj);
            Debug.Log("[SaveManager] EventSystem created with InputSystemUIInputModule!");
        }
        else
        {
            // Check if it has the correct input module
            var inputModule = existingEventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                Debug.LogWarning("[SaveManager] EventSystem missing InputSystemUIInputModule! Adding it now...");
                var oldModule = existingEventSystem.GetComponent<StandaloneInputModule>();
                if (oldModule != null)
                {
                    Destroy(oldModule);
                    Debug.Log("[SaveManager] Removed old StandaloneInputModule");
                }
                inputModule = existingEventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
                Debug.Log("[SaveManager] Added InputSystemUIInputModule with default actions to EventSystem");
            }
            else
            {
                // Check if point action is configured (this is critical for mouse input!)
                if (inputModule.point == null || inputModule.point.action == null)
                {
                    Debug.LogWarning("[SaveManager] InputSystemUIInputModule point action is NULL! Fixing...");
                    inputModule.AssignDefaultActions();
                    Debug.Log("[SaveManager] Assigned default actions to InputSystemUIInputModule");

                    // Verify it worked
                    if (inputModule.point != null && inputModule.point.action != null)
                    {
                        Debug.Log("[SaveManager] SUCCESS - Point action is now configured!");
                    }
                    else
                    {
                        Debug.LogError("[SaveManager] FAILED - Point action is still NULL after AssignDefaultActions!");
                    }
                }
                else
                {
                    Debug.Log("[SaveManager] EventSystem InputSystemUIInputModule is properly configured");
                }
            }
        }

        if (!File.Exists(userDataPath+Extension))
        {
            InitializeUserData();
            SaveToJson( _userData,userDataPath);
        }
        else
        {
            _userData=LoadFromJson<UserData>(userDataPath+Extension);
            foreach (var boosterData in _userData.BoosterAmounts.Values)
            {
                boosterData.unlimitedDuration -= DateTimeOffset.UtcNow.ToUnixTimeSeconds() - boosterData.unlimitedStartTime;
                boosterData.unlimitedStartTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if(boosterData.unlimitedDuration<=0)
                {
                    boosterData.isUnlimited = false;
                    boosterData.unlimitedDuration = 0;
                    boosterData.unlimitedStartTime = 0;
                }
            }
        }
        if (!File.Exists(gameDataPath))
        {
            InitializeGameData();
            SaveToJson(_gameData,gameDataPath);
        }
        else
        {
            _gameData=LoadFromJson<GameData>(gameDataPath);
        }
        if(File.Exists(eventDataFolder+eventDataName+Extension))
        {
            mainEventData=LoadFromJson<EventData>(eventDataFolder+eventDataName+Extension);
            _hasMainEvent = true;
        }else
        {
           Debug.LogError("Main Event Data is missing");
        }
#if UNITY_EDITOR
        if (shouldStartFromSpecificLevel)
        {
            if(_gameData.NumberOfLevels>=currentLevelToStartIfExists)
            {
                _userData.currentLevel = currentLevelToStartIfExists;
            }
            else
            {
                Debug.LogError("Current Level is greater than the number of levels");
            }
        }
#endif

        if(File.Exists(levelDataFolder+_userData.currentLevel+Extension))
        {
            var data = File.ReadAllBytes(levelDataFolder + _userData.currentLevel + Extension);
            _currentLevelData= SerializationUtility.DeserializeValue<LevelData>(data, DataFormat.JSON);
            _hasNewLevel = true;
        }
        else
        {
            _hasNewLevel = false;
        }
        _isDataInitialized = true;


    }

    #region User Data Getters and Setters

    #region Resources
    public int GetCoinAmount()
    {
        return _userData.coinAmount;
    }
    public void AdjustCoinAmount(int amount)
    {
        _userData.coinAmount += amount;
        EventManager.Instance.Broadcast(GameEvents.OnCoinAmountChanged);
        SaveToJson<UserData>( _userData,userDataPath);
    }

    public int GetHeartAmount()
    {
        return _userData.heartAmount;
    }
    public void AdjustHeartAmount(int amount)
    {
        _userData.heartAmount += amount;
        EventManager.Instance.Broadcast(GameEvents.OnHeartAmountChanged);
        SaveToJson<UserData>( _userData,userDataPath);
    }
    public void AddTimeToUnlimitedHeartTime(int duration)
    {
        _userData.firstHeartNotBeingFullUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _userData.heartRefillTimeInSeconds += duration;
        SaveToJson<UserData>( _userData,userDataPath);
    }
    public bool HasUnlimitedHearts()
    {
        return _userData.hasUnlimitedHearts;
    }
    public string GetUnlimitedHeartTime()
    {
        return DateTimeOffset.FromUnixTimeSeconds(_userData.unlimitedHeartDuration).DateTime.TimeOfDay.ToString();
    }
    public int GetMaxHeartAmount()
    {
        return _userData.maxHeartAmount;
    }
    public int GetHeartRefillTimeInSeconds()
    {
        return _userData.heartRefillTimeInSeconds;
    }
    public long GetFirstHeartNotBeingFullUnixTime()
    {
        return _userData.firstHeartNotBeingFullUnixTime;
    }
    public int GetStarAmount()
    {
        return _userData.starAmount;
    }
    public void AdjustStarAmount(int amount)
    {
        _userData.starAmount += amount;
        EventManager.Instance.Broadcast(GameEvents.OnStarAmountChanged);
        SaveToJson<UserData>( _userData,userDataPath);
    }

    #endregion

    #region Boosters and PowerUps

    public int GetBoosterAmount(int boosterId)
    {
        if (_userData.BoosterAmounts.ContainsKey(boosterId))
        {
            return _userData.BoosterAmounts[boosterId].boosterAmount;
        }
        return 0;
    }
    public int GetPowerUpAmount(int powerUpId)
    {
        if (_userData.PowerUpAmounts.ContainsKey(powerUpId))
        {
            return _userData.PowerUpAmounts[powerUpId];
        }
        return 0;
    }
    //Increase and decrease with certain amount. Such as -1 when booster used and +3 when booster bought/earned
    public void AdjustBoosterAmount(int boosterId, int count)
    {
        if (_userData.BoosterAmounts.ContainsKey(boosterId))
        {
            _userData.BoosterAmounts[boosterId].boosterAmount += count;
        }
        EventManager.Instance.Broadcast(GameEvents.OnBoosterAmountChanged);

        SaveToJson<UserData>( _userData,userDataPath);
    }
    public void AdjustPowerUpAmount(int powerUpId, int count)
    {
        if (_userData.PowerUpAmounts.ContainsKey(powerUpId))
        {
            _userData.PowerUpAmounts[powerUpId] += count;
        }
        EventManager.Instance.Broadcast(GameEvents.OnPowerUpAmountChanged);
        SaveToJson<UserData>( _userData,userDataPath);
    }

    public void AddTimeToUnlimitedBooster(int boosterId, int duration)
    {
        if (_userData.BoosterAmounts.ContainsKey(boosterId))
        {
            if(!_userData.BoosterAmounts[boosterId].isUnlimited)
            {
                _userData.BoosterAmounts[boosterId].isUnlimited = true;
                _userData.BoosterAmounts[boosterId].unlimitedStartTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                _userData.BoosterAmounts[boosterId].unlimitedDuration = duration;
            }
            else
            {
                _userData.BoosterAmounts[boosterId].unlimitedDuration += duration;
            }
            _userData.BoosterAmounts[boosterId].unlimitedDuration += duration;
        }
        SaveToJson<UserData>( _userData,userDataPath);
    }
    public bool HasUnlimitedBooster(int boosterId)
    {
        if (_userData.BoosterAmounts.ContainsKey(boosterId))
        {
            return _userData.BoosterAmounts[boosterId].isUnlimited;
        }
        return false;
    }
    public string GetUnlimitedBoosterTime(int boosterId)
    {
        if (_userData.BoosterAmounts.ContainsKey(boosterId))
        {
           return DateTimeOffset.FromUnixTimeSeconds(_userData.BoosterAmounts[boosterId].unlimitedDuration).DateTime.TimeOfDay.ToString();
        }
        return "";
    }
    #endregion

    #region Settings
    public bool IsMusicOn()
    {
        return _userData.isMusicOn;
    }
    public bool IsSfxOn()
    {
        if(!_isDataInitialized)
            CheckAndCreateData();
        return _userData.isSfxOn;
    }
    public bool IsHintOn()
    {
        return _userData.isHintOn;
    }
    public bool IsNotificationOn()
    {
        return _userData.isNotificationOn;
    }
    public void SetMusic(bool value)
    {
        _userData.isMusicOn = value;
        SaveToJson<UserData>( _userData,userDataPath);
        EventManager.Instance.Broadcast(GameEvents.OnMusicToggle);
    }
    public void SetSFX(bool value)
    {
        _userData.isSfxOn = value;
        SaveToJson<UserData>( _userData,userDataPath);
    }
    public void SetHint(bool value)
    {
        _userData.isHintOn = value;
        SaveToJson<UserData>( _userData,userDataPath);
    }
    public void SetNotification(bool value)
    {
        _userData.isNotificationOn = value;
        SaveToJson<UserData>( _userData,userDataPath);
    }



    #endregion

    #endregion

    #region Level Data Getters and Setters
    public int GetCurrentLevelName()
    {
        return _userData.currentLevel;
    }
    public int[] GetCurrentLevelGoalIds()
    {
        return _currentLevelData.GoalSaveData.GoalIDs;
    }
    public int[] GetCurrentLevelGoalAmounts()
    {
        return _currentLevelData.GoalSaveData.GoalAmounts;
    }
    public bool HasNewLevel()
    {
        CheckAndCreateData();
        return _hasNewLevel;
    }
    public int GetLevelIndex()
    {
        return _userData.currentLevel;
    }
    public void IncreaseLevelIndex()
    {
        _userData.currentLevel++;
        SaveToJson(_userData, userDataPath);
    }

    public LevelData GetCurrentLevelData()
    {
        return _currentLevelData;
    }
    #endregion

    #region Main Event Getters and Setters

    public EventData GetMainEventData()
    {
        return mainEventData;
    }
    public bool HasMainEvent()
    {
        return _hasMainEvent;
    }
    public void SaveMainEventData(EventData eventData)
    {
        mainEventData = eventData;
        SaveToJson(mainEventData, eventDataFolder + eventDataName );
    }

    #endregion

    #region Game Data Getters and Setters
    public string GetVersion()
    {
        return _gameData.Version;
    }
    public int GetNumberOfLevels()
    {
        return _gameData.NumberOfLevels;
    }

    #endregion

    #region Initializers
    private void InitializeUserData()
    {
        _userData = new UserData();
        _userData.BoosterAmounts = new Dictionary<int, BoosterData>();
        foreach (var item in _boosterIdsToInitialize)
        {
            _userData.BoosterAmounts.Add(item, new BoosterData
            {
                boosterAmount = _initialBoosterCount,
                isUnlimited = false,
                unlimitedStartTime = 0,
                unlimitedDuration = 0
            });
        }
        _userData.PowerUpAmounts = new Dictionary<int, int>();
        foreach (var item in _powerUpIdsToInitialize)
        {
            _userData.PowerUpAmounts.Add(item, _initialBoosterCount);
        }
    }
    private void InitializeGameData()
    {
        _gameData= new GameData
        {
            Version = Application.version,
            NumberOfLevels = GetNumberOfFilesInFolder(levelDataFolder)
        };
    }

    #endregion

    #region Helpers
    private int GetNumberOfFilesInFolder(string folderPath)
    {
        return Directory.GetFiles(folderPath).Length;
    }
    public void SaveToJson<T>(T data, string path)
    {
        var serializedData = SerializationUtility.SerializeValue(data, DataFormat.JSON);
        File.WriteAllBytes(path + Extension, serializedData);
    }
    public T LoadFromJson<T>(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return SerializationUtility.DeserializeValue<T>(bytes, DataFormat.JSON);
    }
    #endregion

    public void OnTimeUpdate(long currentTime)
    {
        foreach (var boosterData in _userData.BoosterAmounts.Values)
        {
            boosterData.unlimitedDuration--;
            if(boosterData.unlimitedDuration<=0)
            {
                boosterData.isUnlimited = false;
                boosterData.unlimitedDuration = 0;
                boosterData.unlimitedStartTime = 0;
            }
        }
        if (currentTime - _userData.firstHeartNotBeingFullUnixTime >= _userData.heartRefillTimeInSeconds)
        {
            _userData.firstHeartNotBeingFullUnixTime = currentTime;
            if (_userData.heartAmount < _userData.maxHeartAmount)
            {
                _userData.heartAmount++;
            }
            if (_userData.hasUnlimitedHearts)
            {
                _userData.unlimitedHeartDuration = currentTime - _userData.unlimitedHeartStartTime+_userData.unlimitedHeartDuration;
            }
        }

        if (_hasMainEvent)
        {
            if (mainEventData.eventStartUnixTime + mainEventData.eventDuration <= currentTime)
            {
                _hasMainEvent = false;
            }
            SaveMainEventData(mainEventData);
        }
        SaveToJson<UserData>(_userData,userDataPath);
    }
}
