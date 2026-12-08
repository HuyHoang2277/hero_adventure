using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class GameGrid : MonoBehaviour
{
    [SerializeField] private int gridSize = 8;
    public int GridSize => gridSize;

    [SerializeField] private int matchThreshold = 3;
    public int MatchThreshold => matchThreshold;

    [SerializeField] private int maxCascades = 15;

    [SerializeField] private float spacing = 0.66f;
    [SerializeField] private float startY = -0.65f;

    [SerializeField] private GemSpawner gemSpawner;

    public Gem[,] gridGems { get; private set; }
    private float startX;

    private bool isProcessing = false;
    public bool IsProcessing => isProcessing;

    public struct ValidMove
    {
        public Vector2Int from;
        public Vector2Int to;
        public GemType gemType;
        public int matchCount;
    }

    public void Init()
    {
        if (gridSize <= 7)
        {
            gridSize = 8;
            spacing = 0.66f;
            startY = -0.65f;
        }

        if (matchThreshold < 3) matchThreshold = 3;
        if (maxCascades < 5) maxCascades = 15;

        ClearGrid();
        startX = -(gridSize - 1) * spacing / 2f;
        CreateGrid();
    }

    public void ClearGrid()
    {
        isProcessing = false;
        StopAllCoroutines();

        if (gridGems != null)
        {
            for (int x = 0; x < gridSize; x++)
            {
                for (int y = 0; y < gridSize; y++)
                {
                    if (gridGems[x, y] != null)
                    {
                        gridGems[x, y].transform.DOKill();
                        gemSpawner.DespawnGem(gridGems[x, y]);
                        gridGems[x, y] = null;
                    }
                }
            }
        }

        // Dọn thêm các viên ngọc đang chạy tween thu nhỏ giữa chừng (đã bị gán null khỏi gridGems)
        List<Gem> strayGems = new List<Gem>();
        foreach (Transform child in transform)
        {
            if (child == null || !child.gameObject.activeInHierarchy) continue;
            Gem gem = child.GetComponent<Gem>();
            if (gem != null) strayGems.Add(gem);
        }

        foreach (Gem gem in strayGems)
        {
            gem.transform.DOKill();
            gemSpawner.DespawnGem(gem);
        }
    }

    private void CreateGrid()
    {
        gridGems = new Gem[gridSize, gridSize];

        GemData[,] chosenData = GenerateValidBoardData();

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                SpawnGemAtPosition(x, y, chosenData[x, y], true);
            }
        }
    }

    private GemData[,] GenerateValidBoardData()
    {
        int attempts = 0;
        while (attempts < 200)
        {
            attempts++;
            GemData[,] candidate = new GemData[gridSize, gridSize];

            for (int x = 0; x < gridSize; x++)
            {
                for (int y = 0; y < gridSize; y++)
                {
                    List<GemType> excluded = new List<GemType>();

                    if (x >= 2 && candidate[x - 1, y] != null && candidate[x - 2, y] != null
                        && candidate[x - 1, y].gemType == candidate[x - 2, y].gemType)
                    {
                        excluded.Add(candidate[x - 1, y].gemType);
                    }

                    if (y >= 2 && candidate[x, y - 1] != null && candidate[x, y - 2] != null
                        && candidate[x, y - 1].gemType == candidate[x, y - 2].gemType)
                    {
                        excluded.Add(candidate[x, y - 1].gemType);
                    }

                    candidate[x, y] = gemSpawner.GetRandomGemDataExcept(excluded);
                }
            }

            if (CountMatchesInData(candidate) == 0 && HasValidMovesInData(candidate))
            {
                return candidate;
            }
        }

        return GenerateFallbackBoard();
    }

    private int CountMatchesInData(GemData[,] data)
    {
        // Horizontal matches of 3 or more
        for (int y = 0; y < gridSize; y++)
        {
            int len = 1;
            for (int x = 0; x < gridSize; x++)
            {
                bool isLast = (x == gridSize - 1);
                bool same = !isLast && data[x, y] != null && data[x + 1, y] != null
                            && data[x, y].gemType == data[x + 1, y].gemType;
                if (same)
                {
                    len++;
                }
                else
                {
                    if (len >= 3) return len;
                    len = 1;
                }
            }
        }

        // Vertical matches of 3 or more
        for (int x = 0; x < gridSize; x++)
        {
            int len = 1;
            for (int y = 0; y < gridSize; y++)
            {
                bool isLast = (y == gridSize - 1);
                bool same = !isLast && data[x, y] != null && data[x, y + 1] != null
                            && data[x, y].gemType == data[x, y + 1].gemType;
                if (same)
                {
                    len++;
                }
                else
                {
                    if (len >= 3) return len;
                    len = 1;
                }
            }
        }

        return 0;
    }

    private bool HasValidMovesInData(GemData[,] data)
    {
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (x + 1 < gridSize)
                {
                    SwapData(data, x, y, x + 1, y);
                    bool match = CountMatchesInData(data) > 0;
                    SwapData(data, x, y, x + 1, y);
                    if (match) return true;
                }

                if (y + 1 < gridSize)
                {
                    SwapData(data, x, y, x, y + 1);
                    bool match = CountMatchesInData(data) > 0;
                    SwapData(data, x, y, x, y + 1);
                    if (match) return true;
                }
            }
        }
        return false;
    }

    private void SwapData(GemData[,] data, int x1, int y1, int x2, int y2)
    {
        GemData temp = data[x1, y1];
        data[x1, y1] = data[x2, y2];
        data[x2, y2] = temp;
    }

    private GemData[,] GenerateFallbackBoard()
    {
        GemData[,] board = new GemData[gridSize, gridSize];
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                List<GemType> excluded = new List<GemType>();
                if (x >= 2 && board[x - 1, y] != null && board[x - 2, y] != null
                    && board[x - 1, y].gemType == board[x - 2, y].gemType)
                    excluded.Add(board[x - 1, y].gemType);
                if (y >= 2 && board[x, y - 1] != null && board[x, y - 2] != null
                    && board[x, y - 1].gemType == board[x, y - 2].gemType)
                    excluded.Add(board[x, y - 1].gemType);

                board[x, y] = gemSpawner.GetRandomGemDataExcept(excluded);
            }
        }
        return board;
    }

    private void SpawnGemAtPosition(int x, int y, GemData data, bool animate = true)
    {
        Vector2 finalPosition = GetWorldPosition(x, y);
        Vector2 spawnPosition = animate ? GetWorldPosition(x, -4) : finalPosition;

        Gem newGem = gemSpawner.SpawnGem(spawnPosition, this.transform);

        if (newGem != null)
        {
            newGem.Init(data, new Vector2Int(x, y));
            gridGems[x, y] = newGem;

            if (animate)
            {
                newGem.transform.DOMove(finalPosition, 0.4f).SetEase(Ease.OutBounce);
            }
        }
    }

    public Vector2 GetWorldPosition(int x, int y)
    {
        float posX = startX + (x * spacing);
        float posY = startY - (y * spacing);
        return new Vector2(posX, posY);
    }

    public bool IsValidGridPos(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < gridSize && pos.y >= 0 && pos.y < gridSize;
    }

    public Gem GetGem(Vector2Int pos)
    {
        if (IsValidGridPos(pos)) return gridGems[pos.x, pos.y];
        return null;
    }

    #region SWAP LOGIC

    public bool TrySwap(Vector2Int from, Vector2Int to, bool isPlayer = true, Action<bool> onComplete = null)
    {
        if (isProcessing) return false;

        if (!IsValidGridPos(from) || !IsValidGridPos(to)) return false;

        Gem gemA = gridGems[from.x, from.y];
        Gem gemB = gridGems[to.x, to.y];
        if (gemA == null || gemB == null) return false;
        if (gemA.IsLocked || gemB.IsLocked)
        {
            if (gemA.IsLocked) gemA.PlayLockedFeedback();
            if (gemB.IsLocked) gemB.PlayLockedFeedback();
            return false;
        }

        // Must be adjacent (4-direction)
        int dist = Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
        if (dist != 1) return false;

        StartCoroutine(SwapRoutine(from, to, isPlayer, onComplete));
        return true;
    }

    private IEnumerator SwapRoutine(Vector2Int posA, Vector2Int posB, bool isPlayer, Action<bool> onComplete)
    {
        isProcessing = true;

        Gem gemA = gridGems[posA.x, posA.y];
        Gem gemB = gridGems[posB.x, posB.y];

        if (gemA == null || gemB == null)
        {
            isProcessing = false;
            onComplete?.Invoke(false);
            yield break;
        }

        // Swap references in array
        gridGems[posA.x, posA.y] = gemB;
        gridGems[posB.x, posB.y] = gemA;
        gemA.SetGridPosition(posB);
        gemB.SetGridPosition(posA);

        // Animate swap
        Vector2 targetPosA = GetWorldPosition(posA.x, posA.y);
        Vector2 targetPosB = GetWorldPosition(posB.x, posB.y);

        gemA.transform.DOMove(targetPosB, 0.2f).SetEase(Ease.OutQuad);
        gemB.transform.DOMove(targetPosA, 0.2f).SetEase(Ease.OutQuad);

        yield return new WaitForSeconds(0.22f);

        List<List<Gem>> matches = FindAllMatches();

        if (matches.Count == 0)
        {
            // Swap back
            gridGems[posA.x, posA.y] = gemA;
            gridGems[posB.x, posB.y] = gemB;
            gemA.SetGridPosition(posA);
            gemB.SetGridPosition(posB);

            gemA.transform.DOMove(targetPosA, 0.2f).SetEase(Ease.OutQuad);
            gemB.transform.DOMove(targetPosB, 0.2f).SetEase(Ease.OutQuad);

            yield return new WaitForSeconds(0.22f);

            isProcessing = false;
            onComplete?.Invoke(false);
        }
        else
        {
            onComplete?.Invoke(true);
            yield return StartCoroutine(ProcessCascadeRoutine(isPlayer));
        }
    }

    #endregion

    #region MATCH & CASCADE

    public List<List<Gem>> FindAllMatches()
    {
        bool[,] matched = new bool[gridSize, gridSize];

        // Horizontal match search
        for (int y = 0; y < gridSize; y++)
        {
            int matchLen = 1;
            for (int x = 0; x < gridSize; x++)
            {
                bool isLast = (x == gridSize - 1);
                bool sameType = !isLast && gridGems[x, y] != null && gridGems[x + 1, y] != null
                                && gridGems[x, y].GetGemData() != null && gridGems[x + 1, y].GetGemData() != null
                                && gridGems[x, y].GetGemData().gemType == gridGems[x + 1, y].GetGemData().gemType;

                if (sameType)
                {
                    matchLen++;
                }
                else
                {
                    if (matchLen >= matchThreshold)
                    {
                        for (int k = 0; k < matchLen; k++)
                        {
                            matched[x - k, y] = true;
                        }
                    }
                    matchLen = 1;
                }
            }
        }

        // Vertical match search
        for (int x = 0; x < gridSize; x++)
        {
            int matchLen = 1;
            for (int y = 0; y < gridSize; y++)
            {
                bool isLast = (y == gridSize - 1);
                bool sameType = !isLast && gridGems[x, y] != null && gridGems[x, y + 1] != null
                                && gridGems[x, y].GetGemData() != null && gridGems[x, y + 1].GetGemData() != null
                                && gridGems[x, y].GetGemData().gemType == gridGems[x, y + 1].GetGemData().gemType;

                if (sameType)
                {
                    matchLen++;
                }
                else
                {
                    if (matchLen >= matchThreshold)
                    {
                        for (int k = 0; k < matchLen; k++)
                        {
                            matched[x, y - k] = true;
                        }
                    }
                    matchLen = 1;
                }
            }
        }

        // Group connected matched gems via BFS (handles L, T, + shapes)
        bool[,] visited = new bool[gridSize, gridSize];
        List<List<Gem>> matchGroups = new List<List<Gem>>();

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (matched[x, y] && !visited[x, y] && gridGems[x, y] != null)
                {
                    GemType type = gridGems[x, y].GetGemData().gemType;
                    List<Gem> group = new List<Gem>();
                    Queue<Vector2Int> queue = new Queue<Vector2Int>();

                    queue.Enqueue(new Vector2Int(x, y));
                    visited[x, y] = true;

                    while (queue.Count > 0)
                    {
                        Vector2Int curr = queue.Dequeue();
                        group.Add(gridGems[curr.x, curr.y]);

                        Vector2Int[] neighbors = {
                            new Vector2Int(curr.x + 1, curr.y),
                            new Vector2Int(curr.x - 1, curr.y),
                            new Vector2Int(curr.x, curr.y + 1),
                            new Vector2Int(curr.x, curr.y - 1)
                        };

                        foreach (var n in neighbors)
                        {
                            if (n.x >= 0 && n.x < gridSize && n.y >= 0 && n.y < gridSize)
                            {
                                if (matched[n.x, n.y] && !visited[n.x, n.y] && gridGems[n.x, n.y] != null
                                    && gridGems[n.x, n.y].GetGemData().gemType == type)
                                {
                                    visited[n.x, n.y] = true;
                                    queue.Enqueue(n);
                                }
                            }
                        }
                    }

                    matchGroups.Add(group);
                }
            }
        }

        return matchGroups;
    }

    private IEnumerator ProcessCascadeRoutine(bool isPlayer)
    {
        int cascadeCount = 0;

        while (cascadeCount < maxCascades)
        {
            List<List<Gem>> matches = FindAllMatches();
            if (matches.Count == 0) break;

            cascadeCount++;

            // 1. Gather all matched gems
            HashSet<Gem> allMatchedGems = new HashSet<Gem>();
            foreach (var group in matches)
            {
                foreach (var gem in group)
                {
                    allMatchedGems.Add(gem);
                }
            }

            // 2. Identify special blasts (Match 4: Row/Col sweep, Match 5+: 3x3 Area blast)
            HashSet<Gem> extraBlastedGems = new HashSet<Gem>();
            ProcessSpecialExplosions(matches, allMatchedGems, extraBlastedGems);

            // 2.5 Giải khóa bất kỳ ô nào kề trực tiếp với ngọc bị ăn hoặc nằm trong vụ nổ đặc biệt
            UnlockAdjacentBossLocks(allMatchedGems, extraBlastedGems);

            // 3. Post events for standard matched groups
            foreach (List<Gem> group in matches)
            {
                GemData gemData = group[0].GetGemData();
                ObserverManager<EventID>.PostEvent(EventID.OnGemsMatched, new MatchEventData
                {
                    GemType = gemData.gemType,
                    MatchCount = group.Count,
                    PowerValue = gemData.powerValue,
                    MaxHealthPercent = gemData.maxHealthPercent,
                    IsPlayerMatch = isPlayer,
                    IsExtraBlast = false,
                    CascadeStep = cascadeCount
                });

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayGemMatch(group.Count, cascadeCount);
                }
            }

            // 4. Post events for extra blasted gems (mỗi viên lẻ tính hệ số giảm tải và không cộng dồn Combo)
            foreach (Gem gem in extraBlastedGems)
            {
                GemData gemData = gem.GetGemData();
                if (gemData != null)
                {
                    ObserverManager<EventID>.PostEvent(EventID.OnGemsMatched, new MatchEventData
                    {
                        GemType = gemData.gemType,
                        MatchCount = 1,
                        PowerValue = gemData.powerValue,
                        MaxHealthPercent = gemData.maxHealthPercent,
                        IsPlayerMatch = isPlayer,
                        IsExtraBlast = true,
                        CascadeStep = cascadeCount
                    });
                }
            }

            // 5. Audio, Screen Shake, Hit-Stop & Haptics for explosions
            if (extraBlastedGems.Count > 0)
            {
                if (Camera.main != null)
                {
                    Camera.main.transform.DOKill();
                    Camera.main.transform.DOShakePosition(0.25f, 0.25f, 20);
                }
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayAttackCritSwing();
                }
                if (extraBlastedGems.Count >= 6)
                {
                    CombatVFXManager.Instance?.TriggerHitStop(0.05f);
                    CombatVFXManager.Instance?.TriggerHaptic(45);
                }
                else
                {
                    CombatVFXManager.Instance?.TriggerHaptic(25);
                }
            }

            // 6. Despawn matched gems + 2D Particle Burst theo màu ngọc
            foreach (Gem gem in allMatchedGems)
            {
                if (gem.IsBurning) gem.SetBurning(0, playExtinguishFx: true);
                if (gem.IsSoulCorrupted)
                {
                    if (isPlayer) _purifiedSoulGemPositions.Add(gem.transform.position);
                    gem.SetSoulCorrupted(0, playPurifyFx: isPlayer);
                }
                GemData gemData = gem.GetGemData();
                if (gemData != null)
                {
                    CombatVFXManager.Instance?.PlayGemBurst(gem.transform.position, gemData.lineColor, 10);
                }

                gridGems[gem.gridPosition.x, gem.gridPosition.y] = null;
                gem.transform.DOKill();
                Gem captured = gem;
                captured.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    gemSpawner.DespawnGem(captured);
                });
            }

            // 7. Despawn extra blasted gems with punch animation + 2D Particle Burst
            foreach (Gem gem in extraBlastedGems)
            {
                if (gem.IsBurning) gem.SetBurning(0, playExtinguishFx: true);
                if (gem.IsSoulCorrupted)
                {
                    if (isPlayer) _purifiedSoulGemPositions.Add(gem.transform.position);
                    gem.SetSoulCorrupted(0, playPurifyFx: isPlayer);
                }
                GemData gemData = gem.GetGemData();
                if (gemData != null)
                {
                    CombatVFXManager.Instance?.PlayGemBurst(gem.transform.position, gemData.lineColor, 8);
                }

                gridGems[gem.gridPosition.x, gem.gridPosition.y] = null;
                gem.transform.DOKill();
                Gem captured = gem;
                captured.transform.DOPunchScale(Vector3.one * 0.35f, 0.12f, 10, 1).OnComplete(() =>
                {
                    captured.transform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack).OnComplete(() =>
                    {
                        gemSpawner.DespawnGem(captured);
                    });
                });
            }

            yield return new WaitForSeconds(0.3f);

            // 8. Drop existing gems and spawn new gems from top (cascades naturally allowed)
            yield return StartCoroutine(DropAndFillRoutine());

            yield return new WaitForSeconds(0.35f);
        }

        // Clean up: If cascade limit reached but matches still exist, resolve them
        while (FindAllMatches().Count > 0)
        {
            List<List<Gem>> leftoverMatches = FindAllMatches();
            foreach (var group in leftoverMatches)
            {
                foreach (var gem in group)
                {
                    if (gem != null)
                    {
                        gridGems[gem.gridPosition.x, gem.gridPosition.y] = null;
                        gemSpawner.DespawnGem(gem);
                    }
                }
            }
            yield return StartCoroutine(DropAndFillRoutine());
            yield return new WaitForSeconds(0.2f);
        }

        if (!HasValidMoves())
        {
            yield return StartCoroutine(ShuffleRoutine());
        }

        isProcessing = false;
        BattleManager.Instance?.OnGridTurnCompleted(isPlayer);
    }

    private void ProcessSpecialExplosions(List<List<Gem>> matches, HashSet<Gem> allMatchedGems, HashSet<Gem> extraBlastedGems)
    {
        foreach (List<Gem> group in matches)
        {
            if (group == null || group.Count < 4) continue;

            if (group.Count == 4)
            {
                int minY = int.MaxValue, maxY = int.MinValue;
                int minX = int.MaxValue, maxX = int.MinValue;
                foreach (Gem g in group)
                {
                    if (g.gridPosition.y < minY) minY = g.gridPosition.y;
                    if (g.gridPosition.y > maxY) maxY = g.gridPosition.y;
                    if (g.gridPosition.x < minX) minX = g.gridPosition.x;
                    if (g.gridPosition.x > maxX) maxX = g.gridPosition.x;
                }

                if (minY == maxY)
                {
                    // Horizontal Match 4: Explode entire row!
                    int row = minY;
                    for (int x = 0; x < gridSize; x++)
                    {
                        Gem gem = gridGems[x, row];
                        if (gem != null && !allMatchedGems.Contains(gem))
                        {
                            extraBlastedGems.Add(gem);
                        }
                    }
                }
                else if (minX == maxX)
                {
                    // Vertical Match 4: Explode entire column!
                    int col = minX;
                    for (int y = 0; y < gridSize; y++)
                    {
                        Gem gem = gridGems[col, y];
                        if (gem != null && !allMatchedGems.Contains(gem))
                        {
                            extraBlastedGems.Add(gem);
                        }
                    }
                }
                else
                {
                    TriggerAreaBlast(group, allMatchedGems, extraBlastedGems);
                }
            }
            else // group.Count >= 5
            {
                // Match 5+ (thẳng 5+, hình L, T, +): Nổ chữ thập quét cả hàng và cột qua giao điểm/tâm!
                TriggerCrossBlast(group, allMatchedGems, extraBlastedGems);
            }
        }
    }

    private void TriggerCrossBlast(List<Gem> group, HashSet<Gem> allMatchedGems, HashSet<Gem> extraBlastedGems)
    {
        HashSet<Vector2Int> positions = new HashSet<Vector2Int>();
        int sumX = 0, sumY = 0;
        foreach (Gem g in group)
        {
            positions.Add(g.gridPosition);
            sumX += g.gridPosition.x;
            sumY += g.gridPosition.y;
        }

        int centerX = Mathf.Clamp(Mathf.RoundToInt((float)sumX / group.Count), 0, gridSize - 1);
        int centerY = Mathf.Clamp(Mathf.RoundToInt((float)sumY / group.Count), 0, gridSize - 1);

        // Ưu tiên chọn ô giao điểm (L, T, +) để tia nổ quét trọn cả 2 trục
        foreach (Gem g in group)
        {
            Vector2Int p = g.gridPosition;
            bool hasHorizontal = positions.Contains(new Vector2Int(p.x - 1, p.y)) || positions.Contains(new Vector2Int(p.x + 1, p.y));
            bool hasVertical = positions.Contains(new Vector2Int(p.x, p.y - 1)) || positions.Contains(new Vector2Int(p.x, p.y + 1));
            if (hasHorizontal && hasVertical)
            {
                centerX = p.x;
                centerY = p.y;
                break;
            }
        }

        for (int x = 0; x < gridSize; x++)
        {
            Gem gem = gridGems[x, centerY];
            if (gem != null && !allMatchedGems.Contains(gem))
            {
                extraBlastedGems.Add(gem);
            }
        }

        for (int y = 0; y < gridSize; y++)
        {
            Gem gem = gridGems[centerX, y];
            if (gem != null && !allMatchedGems.Contains(gem))
            {
                extraBlastedGems.Add(gem);
            }
        }
    }

    private void TriggerAreaBlast(List<Gem> group, HashSet<Gem> allMatchedGems, HashSet<Gem> extraBlastedGems)
    {
        int sumX = 0, sumY = 0;
        foreach (Gem g in group)
        {
            sumX += g.gridPosition.x;
            sumY += g.gridPosition.y;
        }
        int centerX = Mathf.RoundToInt((float)sumX / group.Count);
        int centerY = Mathf.RoundToInt((float)sumY / group.Count);

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int targetX = centerX + dx;
                int targetY = centerY + dy;

                if (targetX >= 0 && targetX < gridSize && targetY >= 0 && targetY < gridSize)
                {
                    Gem gem = gridGems[targetX, targetY];
                    if (gem != null && !allMatchedGems.Contains(gem))
                    {
                        extraBlastedGems.Add(gem);
                    }
                }
            }
        }
    }

    private IEnumerator DropAndFillRoutine()
    {
        for (int x = 0; x < gridSize; x++)
        {
            int emptySpots = 0;

            for (int y = gridSize - 1; y >= 0; y--)
            {
                if (gridGems[x, y] == null)
                {
                    emptySpots++;
                }
                else if (emptySpots > 0)
                {
                    Gem gem = gridGems[x, y];
                    int targetY = y + emptySpots;

                    gridGems[x, targetY] = gem;
                    gridGems[x, y] = null;

                    gem.SetGridPosition(new Vector2Int(x, targetY));
                    gem.transform.DOMove(GetWorldPosition(x, targetY), 0.3f).SetEase(Ease.OutBounce);
                }
            }

            for (int y = 0; y < emptySpots; y++)
            {
                int targetY = emptySpots - 1 - y;
                Vector2 spawnPos = GetWorldPosition(x, -(y + 1));
                Vector2 finalPos = GetWorldPosition(x, targetY);

                Gem newGem = gemSpawner.SpawnGem(spawnPos, this.transform);
                if (newGem != null)
                {
                    // Allow natural cascades: spawn randomly by weight without blocking matches
                    GemData data = gemSpawner.GetRandomGemData();

                    newGem.Init(data, new Vector2Int(x, targetY));
                    gridGems[x, targetY] = newGem;
                    newGem.transform.DOMove(finalPos, 0.35f).SetEase(Ease.OutBounce);
                }
            }
        }

        yield return null;
    }

    #endregion

    #region VALID MOVES & AI

    public List<ValidMove> FindAllPossibleMoves()
    {
        List<ValidMove> validMoves = new List<ValidMove>();

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                // Test swap right
                if (x + 1 < gridSize)
                {
                    TestMove(new Vector2Int(x, y), new Vector2Int(x + 1, y), validMoves);
                }

                // Test swap down
                if (y + 1 < gridSize)
                {
                    TestMove(new Vector2Int(x, y), new Vector2Int(x, y + 1), validMoves);
                }
            }
        }

        return validMoves;
    }

    private void TestMove(Vector2Int a, Vector2Int b, List<ValidMove> validMoves)
    {
        Gem gemA = gridGems[a.x, a.y];
        Gem gemB = gridGems[b.x, b.y];

        if (gemA == null || gemB == null) return;
        if (gemA.IsLocked || gemB.IsLocked) return;
        if (gemA.GetGemData().gemType == gemB.GetGemData().gemType) return;

        // Temporary swap
        gridGems[a.x, a.y] = gemB;
        gridGems[b.x, b.y] = gemA;

        List<List<Gem>> matches = FindAllMatches();

        if (matches.Count > 0)
        {
            foreach (var group in matches)
            {
                validMoves.Add(new ValidMove
                {
                    from = a,
                    to = b,
                    gemType = group[0].GetGemData().gemType,
                    matchCount = group.Count
                });
            }
        }

        // Revert swap
        gridGems[a.x, a.y] = gemA;
        gridGems[b.x, b.y] = gemB;
    }

    public bool HasValidMoves()
    {
        return FindAllPossibleMoves().Count > 0;
    }

    public IEnumerator ShuffleRoutine()
    {
        GemData[,] newData = GenerateValidBoardData();

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (gridGems[x, y] != null)
                {
                    gridGems[x, y].Init(newData[x, y], new Vector2Int(x, y));
                    gridGems[x, y].transform.DOPunchScale(Vector3.one * 0.2f, 0.3f);
                }
            }
        }

        yield return new WaitForSeconds(0.35f);
    }

    public struct BossBoulderResult
    {
        public Vector2Int CenterCell;
        public Vector3 CenterWorldPos;
        public int DestroyedCount;
        public int DamageCount;
        public int CritCount;
        public int ShieldCount;
        public int DodgeCount;
        public int HealthCount;
        public int ManaCount;
    }

    public bool TrySelectBestBossBoulderCenter(out Vector2Int centerCell, out Vector3 centerWorldPos)
    {
        centerCell = new Vector2Int(gridSize / 2, gridSize / 2);
        centerWorldPos = transform.position;
        if (gridGems == null || gridSize < 3) return false;

        float bestScore = float.MinValue;
        bool found = false;

        for (int cx = 1; cx < gridSize - 1; cx++)
        {
            for (int cy = 1; cy < gridSize - 1; cy++)
            {
                float score = UnityEngine.Random.Range(0f, 1.8f);
                int valid = 0;

                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Gem g = gridGems[cx + dx, cy + dy];
                        if (g == null) continue;
                        valid++;
                        GemData gd = g.GetGemData();
                        if (gd == null) continue;
                        switch (gd.gemType)
                        {
                            case GemType.Damage: score += 1.25f; break;
                            case GemType.Shield: score += 1.15f; break;
                            case GemType.Health: score += 1.10f; break;
                            case GemType.Mana: score += 0.90f; break;
                            default: score += 0.80f; break;
                        }
                    }
                }

                if (valid > 0 && score > bestScore)
                {
                    bestScore = score;
                    centerCell = new Vector2Int(cx, cy);
                    centerWorldPos = GetWorldPosition(cx, cy);
                    found = true;
                }
            }
        }

        return found;
    }

    public IEnumerator ExecuteBossBoulderSmashRoutine(Vector2Int centerCell, System.Action<BossBoulderResult> onResult)
    {
        BossBoulderResult result = new BossBoulderResult
        {
            CenterCell = centerCell,
            CenterWorldPos = GetWorldPosition(centerCell.x, centerCell.y)
        };

        if (gridGems == null || gridSize < 3)
        {
            onResult?.Invoke(result);
            yield break;
        }

        int cx = Mathf.Clamp(centerCell.x, 1, gridSize - 2);
        int cy = Mathf.Clamp(centerCell.y, 1, gridSize - 2);
        result.CenterCell = new Vector2Int(cx, cy);
        result.CenterWorldPos = GetWorldPosition(cx, cy);

        HashSet<Gem> smashedGems = new HashSet<Gem>();
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int tx = cx + dx;
                int ty = cy + dy;
                if (tx < 0 || tx >= gridSize || ty < 0 || ty >= gridSize) continue;

                Gem gem = gridGems[tx, ty];
                if (gem == null) continue;

                smashedGems.Add(gem);
                result.DestroyedCount++;

                GemData gd = gem.GetGemData();
                if (gd != null)
                {
                    switch (gd.gemType)
                    {
                        case GemType.Damage: result.DamageCount++; break;
                        case GemType.CritRate: result.CritCount++; break;
                        case GemType.Shield: result.ShieldCount++; break;
                        case GemType.Dodge: result.DodgeCount++; break;
                        case GemType.Health: result.HealthCount++; break;
                        case GemType.Mana: result.ManaCount++; break;
                    }
                    CombatVFXManager.Instance?.PlayGemBurst(gem.transform.position, gd.lineColor, 7);
                }

                gem.SetLocked(0);
                gridGems[tx, ty] = null;
                gem.transform.DOKill();
                Gem captured = gem;
                captured.transform.DOPunchScale(Vector3.one * 0.32f, 0.10f, 8, 0.8f).OnComplete(() =>
                {
                    captured.transform.DOScale(Vector3.zero, 0.14f).SetEase(Ease.InBack).OnComplete(() =>
                    {
                        gemSpawner.DespawnGem(captured);
                    });
                });
            }
        }

        if (smashedGems.Count > 0)
        {
            UnlockAdjacentBossLocks(smashedGems, new HashSet<Gem>());
        }

        yield return new WaitForSeconds(0.26f);

        yield return StartCoroutine(DropAndFillRoutine());
        yield return new WaitForSeconds(0.32f);

        // Dọn gọn các cụm tình cờ khớp sẵn sau khi ngọc mới rơi để không tự kích cascade lượt quái
        int cleanupPasses = 0;
        while (cleanupPasses < 8 && FindAllMatches().Count > 0)
        {
            cleanupPasses++;
            List<List<Gem>> leftoverMatches = FindAllMatches();
            foreach (var group in leftoverMatches)
            {
                foreach (var gem in group)
                {
                    if (gem != null)
                    {
                        gridGems[gem.gridPosition.x, gem.gridPosition.y] = null;
                        gemSpawner.DespawnGem(gem);
                    }
                }
            }
            yield return StartCoroutine(DropAndFillRoutine());
            yield return new WaitForSeconds(0.18f);
        }

        if (!HasValidMoves())
        {
            ClearAllLocks();
            yield return StartCoroutine(ShuffleRoutine());
        }

        onResult?.Invoke(result);
    }

    public int ApplyBossLockHazard(int count, int turns, Color? accentColor = null)
    {
        if (gridGems == null || count <= 0 || turns <= 0) return 0;

        Color lockTint = accentColor ?? new Color(0.76f, 0.34f, 1.00f, 1f);
        List<Gem> candidates = new List<Gem>(gridSize * gridSize);
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Gem g = gridGems[x, y];
                if (g != null && !g.IsLocked) candidates.Add(g);
            }
        }

        int lockedApplied = 0;
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, candidates.Count);
            Gem pick = candidates[idx];
            candidates.RemoveAt(idx);

            pick.SetLocked(turns, lockTint);
            if (!HasValidMoves())
            {
                // Tuyệt đối không khóa nếu khiến bàn cờ mất hết nước đi hợp lệ
                pick.SetLocked(0);
                continue;
            }

            lockedApplied++;
            pick.transform.DOPunchScale(Vector3.one * 0.22f, 0.25f);
            CombatVFXManager.Instance?.PlaySupportSparkle(pick.transform.position, lockTint);
        }

        return lockedApplied;
    }

    public void TickLockedGems()
    {
        if (gridGems == null) return;
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (gridGems[x, y] != null && gridGems[x, y].IsLocked)
                {
                    gridGems[x, y].TickLockTurn();
                }
            }
        }
    }

    public struct DetonatedBurnGem
    {
        public GemType GemType;
        public Vector3 WorldPos;
        public int ExtraCrossBlasted;
    }

    public int ApplyBossBurnHazard(int count, int turns, List<Vector3> ignitedWorldPositions = null)
    {
        if (gridGems == null || count <= 0 || turns <= 0) return 0;

        List<Gem> candidates = new List<Gem>(gridSize * gridSize);
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Gem g = gridGems[x, y];
                if (g != null && !g.IsLocked && !g.IsBurning) candidates.Add(g);
            }
        }

        int ignited = 0;
        Color fireCol = new Color(1.00f, 0.56f, 0.10f, 1f);
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, candidates.Count);
            Gem pick = candidates[idx];
            candidates.RemoveAt(idx);

            pick.SetBurning(turns);
            ignited++;
            ignitedWorldPositions?.Add(pick.transform.position);
            pick.transform.DOPunchScale(Vector3.one * 0.28f, 0.26f);
            CombatVFXManager.Instance?.PlayGemBurst(pick.transform.position, fireCol, 10);
        }

        return ignited;
    }

    public bool HasAnyBurningGems()
    {
        if (gridGems == null) return false;
        for (int x = 0; x < gridSize; x++)
            for (int y = 0; y < gridSize; y++)
                if (gridGems[x, y] != null && gridGems[x, y].IsBurning) return true;
        return false;
    }

    public IEnumerator TickAndDetonateBurningGemsRoutine(System.Action<List<DetonatedBurnGem>> onDetonated)
    {
        List<DetonatedBurnGem> detonated = new List<DetonatedBurnGem>();
        if (gridGems == null)
        {
            onDetonated?.Invoke(detonated);
            yield break;
        }

        Queue<Gem> bombQueue = new Queue<Gem>();
        HashSet<Gem> queuedBombs = new HashSet<Gem>();
        List<Gem> tickingDown = new List<Gem>();

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Gem g = gridGems[x, y];
                if (g == null || !g.IsBurning) continue;

                if (g.BurningTurns > 1)
                {
                    tickingDown.Add(g);
                }
                else if (queuedBombs.Add(g))
                {
                    bombQueue.Enqueue(g);
                }
            }
        }

        if (bombQueue.Count == 0)
        {
            // Chưa có bom nào hết giờ -> chỉ đếm ngược các viên còn lại 2 -> 1
            for (int i = 0; i < tickingDown.Count; i++)
            {
                if (tickingDown[i] != null && tickingDown[i].IsBurning)
                {
                    tickingDown[i].SetBurning(tickingDown[i].BurningTurns - 1);
                }
            }
            onDetonated?.Invoke(detonated);
            yield break;
        }

        // Mở rộng vụ nổ mỗi viên Ngọc Cháy thành chữ thập '+' (tâm + 4 ô kề) và kích nổ dây chuyền nếu chạm bom khác
        HashSet<Gem> allBlastedGems = new HashSet<Gem>();
        Vector2Int[] crossDirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Color fireCoreCol = new Color(1.00f, 0.62f, 0.12f, 1f);
        Color fireArmCol = new Color(1.00f, 0.30f, 0.06f, 1f);

        while (bombQueue.Count > 0)
        {
            Gem bomb = bombQueue.Dequeue();
            if (bomb == null) continue;

            allBlastedGems.Add(bomb);
            int extraCount = 0;
            Vector2Int bp = bomb.gridPosition;

            for (int d = 0; d < crossDirs.Length; d++)
            {
                Vector2Int np = bp + crossDirs[d];
                if (!IsValidGridPos(np)) continue;
                Gem neighbor = gridGems[np.x, np.y];
                if (neighbor == null) continue;

                if (neighbor.IsBurning && queuedBombs.Add(neighbor))
                {
                    bombQueue.Enqueue(neighbor);
                }
                else if (allBlastedGems.Add(neighbor))
                {
                    extraCount++;
                }
            }

            GemData gd = bomb.GetGemData();
            detonated.Add(new DetonatedBurnGem
            {
                GemType = gd != null ? gd.gemType : GemType.Damage,
                WorldPos = bomb.transform.position,
                ExtraCrossBlasted = extraCount
            });

            CombatVFXManager.Instance?.PlaySkillBurst(bomb.transform.position, fireCoreCol);
        }

        // Các viên đang cháy không nằm trong vụ nổ dây chuyền vẫn giảm số lượt bình thường
        for (int i = 0; i < tickingDown.Count; i++)
        {
            Gem g = tickingDown[i];
            if (g != null && g.IsBurning && !allBlastedGems.Contains(g))
            {
                g.SetBurning(g.BurningTurns - 1);
            }
        }

        foreach (Gem g in allBlastedGems)
        {
            if (g == null) continue;
            CombatVFXManager.Instance?.PlayGemBurst(g.transform.position, queuedBombs.Contains(g) ? fireCoreCol : fireArmCol, 12);

            g.SetLocked(0);
            g.SetBurning(0);
            gridGems[g.gridPosition.x, g.gridPosition.y] = null;
            g.transform.DOKill();
            Gem captured = g;
            captured.transform.DOPunchScale(Vector3.one * 0.44f, 0.12f, 10, 0.9f).OnComplete(() =>
            {
                captured.transform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack).OnComplete(() =>
                {
                    gemSpawner.DespawnGem(captured);
                });
            });
        }

        CombatVFXManager.Instance?.TriggerCameraShake(0.26f, 0.15f);
        CombatVFXManager.Instance?.TriggerHaptic(60);

        yield return new WaitForSeconds(0.30f);
        yield return StartCoroutine(DropAndFillRoutine());
        yield return new WaitForSeconds(0.30f);

        int cleanupPasses = 0;
        while (cleanupPasses < 8 && FindAllMatches().Count > 0)
        {
            cleanupPasses++;
            List<List<Gem>> leftoverMatches = FindAllMatches();
            foreach (var group in leftoverMatches)
            {
                foreach (var gem in group)
                {
                    if (gem != null)
                    {
                        gem.SetBurning(0);
                        gridGems[gem.gridPosition.x, gem.gridPosition.y] = null;
                        gemSpawner.DespawnGem(gem);
                    }
                }
            }
            yield return StartCoroutine(DropAndFillRoutine());
            yield return new WaitForSeconds(0.18f);
        }

        if (!HasValidMoves())
        {
            ClearAllLocks();
            yield return StartCoroutine(ShuffleRoutine());
        }

        onDetonated?.Invoke(detonated);
    }

    private readonly List<Vector3> _purifiedSoulGemPositions = new List<Vector3>(8);

    public List<Vector3> ConsumePurifiedSoulGemPositions()
    {
        if (_purifiedSoulGemPositions.Count == 0) return null;
        List<Vector3> copy = new List<Vector3>(_purifiedSoulGemPositions);
        _purifiedSoulGemPositions.Clear();
        return copy;
    }

    public int ApplyBossSoulCorruptHazard(int count, int turns, List<Vector3> corruptedWorldPositions = null)
    {
        if (gridGems == null || count <= 0 || turns <= 0) return 0;

        List<Gem> candidates = new List<Gem>(gridSize * gridSize);
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Gem g = gridGems[x, y];
                if (g != null && !g.IsLocked && !g.IsBurning && !g.IsSoulCorrupted) candidates.Add(g);
            }
        }

        int corrupted = 0;
        Color soulCol = new Color(0.28f, 0.90f, 1.00f, 1f);
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, candidates.Count);
            Gem pick = candidates[idx];
            candidates.RemoveAt(idx);

            pick.SetSoulCorrupted(turns);
            corrupted++;
            corruptedWorldPositions?.Add(pick.transform.position);
            pick.transform.DOPunchScale(Vector3.one * 0.24f, 0.24f);
            CombatVFXManager.Instance?.PlayGemBurst(pick.transform.position, soulCol, 8);
        }

        return corrupted;
    }

    public bool HasAnySoulCorruptedGems()
    {
        if (gridGems == null) return false;
        for (int x = 0; x < gridSize; x++)
            for (int y = 0; y < gridSize; y++)
                if (gridGems[x, y] != null && gridGems[x, y].IsSoulCorrupted) return true;
        return false;
    }

    public IEnumerator TickAndCollectSoulCorruptedGemsRoutine(System.Action<List<Vector3>> onSiphoned)
    {
        List<Vector3> siphoned = new List<Vector3>(8);
        if (gridGems == null)
        {
            onSiphoned?.Invoke(siphoned);
            yield break;
        }

        Color soulCol = new Color(0.32f, 0.92f, 1.00f, 1f);
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Gem g = gridGems[x, y];
                if (g == null || !g.IsSoulCorrupted) continue;

                siphoned.Add(g.transform.position);
                g.transform.DOPunchScale(Vector3.one * 0.20f, 0.20f);
                CombatVFXManager.Instance?.PlayGemBurst(g.transform.position, soulCol, 7);
                g.SetSoulCorrupted(g.SoulCorruptTurns - 1, playPurifyFx: false);
            }
        }

        if (siphoned.Count > 0)
        {
            yield return new WaitForSeconds(0.18f);
        }

        onSiphoned?.Invoke(siphoned);
    }

    public void ClearAllLocks()
    {
        _purifiedSoulGemPositions.Clear();
        if (gridGems == null) return;
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (gridGems[x, y] != null)
                {
                    if (gridGems[x, y].IsLocked) gridGems[x, y].SetLocked(0);
                    if (gridGems[x, y].IsBurning) gridGems[x, y].SetBurning(0);
                    if (gridGems[x, y].IsSoulCorrupted) gridGems[x, y].SetSoulCorrupted(0);
                }
            }
        }
    }

    private void UnlockAdjacentBossLocks(HashSet<Gem> allMatched, HashSet<Gem> extraBlasted)
    {
        if (gridGems == null) return;

        void TryUnlockNeighbor(Vector2Int p)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int d = 0; d < dirs.Length; d++)
            {
                Vector2Int np = p + dirs[d];
                if (!IsValidGridPos(np)) continue;
                Gem ng = gridGems[np.x, np.y];
                if (ng != null && ng.IsLocked)
                {
                    ng.SetLocked(0, null, playUnlockFx: true);
                    CombatVFXManager.Instance?.PlaySupportSparkle(ng.transform.position, new Color(0.76f, 0.45f, 1f, 1f));
                }
            }
        }

        foreach (Gem g in allMatched)
        {
            if (g == null) continue;
            if (g.IsLocked) g.SetLocked(0, null, playUnlockFx: true);
            TryUnlockNeighbor(g.gridPosition);
        }

        foreach (Gem g in extraBlasted)
        {
            if (g == null) continue;
            if (g.IsLocked) g.SetLocked(0, null, playUnlockFx: true);
            TryUnlockNeighbor(g.gridPosition);
        }
    }

    #endregion
}
