using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Data_Classes;
using _Scripts.Utility;
using Cysharp.Threading.Tasks;
using DefaultNamespace;
using DG.Tweening;
using Rimaethon.Scripts.Managers;
using Rimaethon.Scripts.Utility;
using Scripts;
using Sirenix.Utilities;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _Scripts.Managers
{
    public class LevelManager:Singleton<LevelManager>
    {
        [SerializeField] private ItemDatabaseSO itemDatabase;
        [SerializeField] private GameObject boardPrefab;
        [SerializeField] private GameObject backgroundPrefab;
        [SerializeField] private bool shouldGenerateRandomLevel;
        [SerializeField] private RandomLevelGenerator randomLevelGenerator;
        private Dictionary<int,List<IBoardItem>> _goalPositions = new Dictionary<int, List<IBoardItem>>();
        private Dictionary<int,int> _goalCounts= new Dictionary<int, int>();
        private readonly List<Board> _boards=new List<Board>();
        private int _moveCount=20;
        private bool _isLevelSet;
        private LevelData _levelData;
        public readonly HashSet<int> ItemsGettingMatchedByLightBall = new HashSet<int>();
        private const float BoardStretchAmount = -1f;
        private float initialXPos;
        public bool DoesBoardHasThingsToDo;
        private bool isLevelCompleted;
        private int normalHeight=10;
        private float _spriteMaskYOffsetForAdditionalHeight=0.5f;
        private int normalWidth=8;
        private float _boardXOffsetForAdditionalWidth=0.25f;
        private bool _isActiveInstance = false; // Track if this is the active instance

        private void OnEnable()
        {
            // Don't register events yet - wait for Start() to confirm we're the active instance
            Debug.Log("[LevelManager] OnEnable() called");
        }

        private void RegisterEventHandlers()
        {
            Debug.Log("[LevelManager] Registering event handlers for active instance");
            EventManager.Instance.AddHandler<Vector2Int,int>(GameEvents.OnItemExplosion, HandleItemExplosion);
            EventManager.Instance.AddHandler<int>(GameEvents.OnMoveCountChanged, HandleMoveCount);
        }
        private void OnDisable()
        {
            Debug.Log("[LevelManager] OnDisable() called - deactivating instance");
            _isActiveInstance = false; // Mark as inactive immediately
            UnregisterEventHandlers();
        }

        private void OnDestroy()
        {
            Debug.Log("[LevelManager] OnDestroy() called - final cleanup");
            _isActiveInstance = false; // Mark as inactive
            UnregisterEventHandlers();
        }

        private void UnregisterEventHandlers()
        {
            Debug.Log("[LevelManager] Unregistering event handlers");
            if(EventManager.Instance==null)
                return;
            EventManager.Instance.RemoveHandler<Vector2Int,int>(GameEvents.OnItemExplosion, HandleItemExplosion);
            EventManager.Instance.RemoveHandler<int>(GameEvents.OnMoveCountChanged, HandleMoveCount);
        }

        private void Start()
        {
            Debug.Log("[LevelManager] Start() called - activating as primary instance");
            _isActiveInstance = true; // Mark this as the active instance

            // Reset all state for level retry
            _boards.Clear();
            _goalPositions.Clear();
            _goalCounts.Clear();
            ItemsGettingMatchedByLightBall.Clear();
            isLevelCompleted = false;
            DoesBoardHasThingsToDo = false;

            _levelData=SaveManager.Instance.GetCurrentLevelData();
            _isLevelSet = true;
            _moveCount = _levelData.MoveCount; // Explicitly set move count here
            Debug.Log($"[LevelManager] Move count set to: {_moveCount}");

            // Register event handlers AFTER we're confirmed as active instance
            RegisterEventHandlers();

            InitializeLevel().Forget();
        }
        //Actually It would be better to have a specified logic for where to put Cloche or user added boosters but it is not in the scope of this project
        private async UniTask InitializeLevel()
        {
            EventManager.Instance.Broadcast(GameEvents.OnPlayerInputLock);

            SpriteRenderer backgroundSpriteRenderer= Instantiate(backgroundPrefab, Vector3.zero,Quaternion.identity).GetComponent<SpriteRenderer>();
            if(shouldGenerateRandomLevel)
            {
                GameObject boardInstance=Instantiate(boardPrefab, transform.position, Quaternion.identity);
                boardInstance.transform.SetParent(transform);
                Board board = randomLevelGenerator.GenerateRandomBoard(backgroundSpriteRenderer, boardInstance);
                _boards.Add(board);
                _goalPositions = randomLevelGenerator._goalPositions;
                _goalCounts = randomLevelGenerator._goalCounts;
                boardInstance.GetComponent<BoardManager>().InitializeBoard(board);
            }
            else if(_isLevelSet)
            {
                HashSet<int> spawnAbleItems =_levelData.SpawnAbleFillerItemIds.ToHashSet();
                spawnAbleItems.AddRange(_levelData.GoalSaveData.GoalIDs.ToList());
                backgroundSpriteRenderer.sprite= itemDatabase.Backgrounds[_levelData.backgroundID];
                await ObjectPool.Instance.InitializeStacks(spawnAbleItems,25,15);
                foreach (var  boardData in _levelData.Boards)
                {
                    GameObject boardInstance=Instantiate(boardPrefab, transform.position, Quaternion.identity);

                    boardInstance.transform.SetParent(transform);
                    Board board= new Board(itemDatabase.GetBoardSpriteData(boardData.BoardSpriteID),boardData,boardInstance,_levelData.SpawnAbleFillerItemIds);

                    _boards.Add(board);
                    boardInstance.GetComponent<SpriteRenderer>().sprite=itemDatabase.GetBoardSpriteData(boardData.BoardSpriteID).Sprite;
                    BoardManager boardManager= boardInstance.GetComponent<BoardManager>();
                    boardManager.InitializeBoard(board);
                    if(board.Height>normalHeight)
                        boardManager._spriteMask.transform.localPosition=
                            new Vector3(boardManager._spriteMask.transform.localPosition.x,boardManager._spriteMask.transform.localPosition.y+_spriteMaskYOffsetForAdditionalHeight*(board.Height-normalHeight),boardManager._spriteMask.transform.localPosition.z);
                    if(board.Width>normalWidth)
                        transform.position=new Vector3(transform.position.x-(_boardXOffsetForAdditionalWidth*(board.Width-normalWidth)),transform.position.y,transform.position.z);

                    randomLevelGenerator.InitializeGoalDictionaries(board,_levelData.GoalSaveData.GoalIDs.ToList(),_goalPositions,_goalCounts);
                    for(int i=0;i<_levelData.GoalSaveData.GoalAmounts.Length;i++)
                    {
                        _goalCounts[_levelData.GoalSaveData.GoalIDs[i]]=_levelData.GoalSaveData.GoalAmounts[i];
                    }
                }
                _moveCount = _levelData.MoveCount;
                Debug.Log($"[LevelManager] Move count loaded from level data: {_moveCount}");
            }
            // Center the board vertically for the camera
            Vector3 boardInitialOffset= new Vector3(-0.6f, -4.2f, transform.position.z);

            initialXPos = transform.position.x;
            transform.position=boardInitialOffset;

            Debug.Log($"[LevelManager] About to show UI with move count: {_moveCount}");
            await InGameUIManager.Instance.HandleGoalAndPowerUpUI(_goalCounts,_moveCount);
            Debug.Log($"[LevelManager] UI displayed, starting board animation");
            await HandleBoardAnimation();
            Debug.Log($"[LevelManager] Board animation complete, level ready to play with {_moveCount} moves");
        }
        private async UniTask HandleBoardAnimation()
        {
            await UniTask.Delay(200);
            await transform.DOMoveX(initialXPos + BoardStretchAmount, 0.4f).SetUpdate(UpdateType.Fixed).SetEase(Ease.InOutSine).ToUniTask();
            await transform.DOMoveX(initialXPos, 0.2f).SetUpdate(UpdateType.Fixed).SetEase(Ease.InOutSine).ToUniTask();
            await UniTask.Delay(200);
            List<int> boostersUsedThisLevel=SceneController.Instance.GetBoostersUsedThisLevel();
            if (boostersUsedThisLevel != null)
            {
                HashSet<Vector2Int> spawnablePositions = GetRandomSpawnablePos(boostersUsedThisLevel.Count);

                foreach (var boosterID in boostersUsedThisLevel )
                {
                    Vector2Int spawnPos = spawnablePositions.First();
                    EventManager.Instance.Broadcast(GameEvents.OnItemRemoval, spawnPos);
                    EventManager.Instance.Broadcast<Vector2Int,int>(GameEvents.AddItemToAddToBoard, spawnPos, boosterID);
                    spawnablePositions.Remove(spawnPos);
                    await UniTask.Delay(200);
                }
                boostersUsedThisLevel.Clear();
            }
            EventManager.Instance.Broadcast(GameEvents.OnPlayerInputUnlock);
        }

        private void HandleMoveCount(int valueToAdd)
        {
            if (!_isActiveInstance)
            {
                Debug.LogWarning($"[LevelManager] HandleMoveCount called on INACTIVE instance (moveCount: {_moveCount}) - IGNORING");
                return;
            }

            Debug.Log($"[LevelManager] HandleMoveCount called on ACTIVE instance - valueToAdd: {valueToAdd}, current _moveCount: {_moveCount}");
            _moveCount+=valueToAdd;
            Debug.Log($"[LevelManager] After change - new _moveCount: {_moveCount}");
            if (_moveCount > 0)
            {
                Debug.Log($"[LevelManager] Moves remaining: {_moveCount}, continuing game");
                return;
            }
            Debug.LogWarning($"[LevelManager] No moves left! (_moveCount: {_moveCount}) - triggering level end sequence");
            EventManager.Instance.Broadcast(GameEvents.OnPlayerInputLock);
            EventManager.Instance.Broadcast(GameEvents.OnBoardLock);
            WaitForBoardToFinish().Forget();
        }
        private async UniTask WaitForBoardToFinish()
        {
            await UniTask.Delay(300);
            while (DoesBoardHasThingsToDo)
            {
                await UniTask.Delay(300);
            }
            await UniTask.Delay(400);

            if (CheckForLevelCompletion())
            {
                EventManager.Instance.Broadcast(GameEvents.OnPlayerInputUnlock);
                return;
            }
            AudioManager.Instance.PlaySFX(SFXClips.LevelLoseSound);
            EventManager.Instance.Broadcast(GameEvents.OnNoMovesLeft);
            EventManager.Instance.Broadcast(GameEvents.OnPlayerInputUnlock);
        }
        public bool IsGoalReached(int itemID)
        {
            return _goalCounts[itemID] <= 0;
        }
        private void HandleItemExplosion(Vector2Int pos,int itemID)
        {
            if (!_isActiveInstance)
            {
                Debug.LogWarning($"[LevelManager] HandleItemExplosion called on INACTIVE instance - IGNORING");
                return;
            }

            Debug.Log($"[LevelManager] HandleItemExplosion - itemID: {itemID} at pos: {pos}");
            if (_goalCounts.ContainsKey(itemID))
            {
                IBoardItem boardItem;
                if (_boards[0].Cells[pos.x, pos.y].HasItem && _boards[0].Cells[pos.x, pos.y].BoardItem.ItemID == itemID)
                {
                    boardItem = _boards[0].Cells[pos.x, pos.y].BoardItem;
                }else if (_boards[0].Cells[pos.x, pos.y].HasUnderLayItem && _boards[0].Cells[pos.x, pos.y].UnderLayBoardItem.ItemID == itemID)
                {
                    boardItem = _boards[0].Cells[pos.x, pos.y].UnderLayBoardItem;
                }
                else
                {
                    return;
                }
                if (_goalCounts[itemID] > 0)
                {
                    _goalCounts[itemID]--;
                    if (!boardItem.IsGeneratorItem)
                    {
                        _goalPositions[boardItem.ItemID].Remove(boardItem);
                    }
                    EventManager.Instance.Broadcast<int,int>(GameEvents.OnGoalUIUpdate, boardItem.ItemID, _goalCounts[boardItem.ItemID]);
                    if (_goalCounts[boardItem.ItemID] == 0)
                    {
                        if (boardItem.IsGeneratorItem)
                        {
                            _goalPositions[boardItem.ItemID].Clear();
                        }
                        CheckForLevelCompletion();

                    }

                }
            }

        }
        private bool CheckForLevelCompletion()
        {
            if(isLevelCompleted)
            {
                Debug.Log("[LevelManager] CheckForLevelCompletion - already completed");
                return true;
            }

            bool allGoalsComplete = _goalCounts.Values.All(count => count == 0);
            Debug.Log($"[LevelManager] CheckForLevelCompletion - All goals complete: {allGoalsComplete}, Goal counts: {string.Join(", ", _goalCounts.Select(kvp => $"{kvp.Key}={kvp.Value}"))}");

            if (allGoalsComplete)
            {
                isLevelCompleted = true;
                Debug.Log("[LevelManager] Level COMPLETED! Triggering completion sequence");
                HandleCompletion().Forget();
                return true;
            }

            return false;

        }
        private async UniTask HandleCompletion()
        {
            EventManager.Instance.Broadcast(GameEvents.OnPlayerInputLock);
            EventManager.Instance.Broadcast(GameEvents.OnBoardLock);
            await UniTask.Delay( 500);
            while (DoesBoardHasThingsToDo)
            {
                await UniTask.Delay( 200);
            }
            await UniTask.Delay( 500);
            EventManager.Instance.Broadcast(GameEvents.OnLevelCompleted);
            EventManager.Instance.Broadcast(GameEvents.OnPlayerInputUnlock);
        }

        //To Accommodate Power Up usage in multiple board levels I believe its best to put these methods here instead of BoardManager
        public bool IsValidPosition(Vector2Int pos)
        {
            foreach (var board in _boards)
            {
                if (board.IsInBoundaries(pos))
                {

                    return true;
                }
            }

            return false;
        }
        public Board GetBoard(Vector2Int pos)
        {
            foreach (var board in _boards)
            {
                if (board.IsInBoundaries(pos))
                {
                    return board;
                }
            }

            return null;
        }
        public void CheckHammerHit(Vector2Int pos)
        {
            foreach (var board in _boards)
            {
                if (!board.IsInBoundaries(pos)) continue;
                if (board.Cells[pos.x, pos.y].HasItem)
                {

                    IBoardItem item = board.GetItem(pos);
                    item.OnExplode();
                }
            }
        }

        //https://youtu.be/iSaTx0T9GFw?t=3697 as can be seen in here cells that has underlay item is considered valid position so I will do the same.
        public HashSet<Vector2Int> GetRandomSpawnablePos(int numberOfPositions)
        {
            int maxTries = 30 * numberOfPositions; // Increase max tries based on number of positions needed
            HashSet<Vector2Int> spawnablePositions = new HashSet<Vector2Int>(); // Use HashSet to ensure uniqueness

            foreach (var board in _boards)
            {
                while (maxTries > 0 && spawnablePositions.Count < numberOfPositions)
                {
                    maxTries--;
                    Cell cell = board.Cells[Random.Range(0, board.Width), Random.Range(0, board.Height)];
                    if (cell.HasItem && cell.BoardItem.IsShuffleAble && !cell.HasOverLayItem&&!cell.BoardItem.IsMoving && !cell.BoardItem.IsBooster&&
                        !cell.BoardItem.IsExploding && !cell.BoardItem.IsMoving &&
                        !cell.IsLocked && !cell.BoardItem.IsMatching&&cell.BoardItem.IsActive)
                    {
                        spawnablePositions.Add(cell.CellPosition); // Add position to HashSet
                    }
                }
            }
            if (spawnablePositions.Count < numberOfPositions)
            {
                Debug.LogWarning("Could not find enough unique spawnable positions.");
            }
            return spawnablePositions;
        }
        //Actually this part deserves its own class with specialized methods for finding suitable goal areas for TNT and rockets such as finding most goals in a column for vertical rocket.
        //So that player doesn't feel like missile is making bad and unpredictable decisions
        public Vector2Int GetRandomGoalPos()
        {
            foreach (var goalList in  _goalPositions.Values)
            {
               if (goalList.Count > 0)
               {
                   Vector2Int goalPos = goalList[UnityEngine.Random.Range(0, goalList.Count)].Position;
                   return goalPos;
               }
            }
            foreach (var board in _boards)
            {
                foreach (var cell in board.Cells)
                {
                    if(cell.HasItem)
                        return cell.CellPosition;
                }
            }
            return new Vector2Int(-1, -1);
        }
    }
}
