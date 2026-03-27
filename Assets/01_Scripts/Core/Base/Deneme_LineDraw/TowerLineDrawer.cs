using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DrawnLinee
{
    public List<GameObject> segments = new List<GameObject>(); // Tüm oluşturulan yol segmentleri ve çizgi gameobject’leri
    public List<Vector3> pathPoints = new List<Vector3>();
    public Transform sourceTower;
    public Transform targetTower;
    public Faction faction;
    public int soldierCount;
}

public class TowerLineDrawer : MonoBehaviour
{
    public static TowerLineDrawer Instance;

    [Header("Genel Ayarlar")]
    public Camera mainCamera;
    public float fixedY = 0.1f;
    public float minDistanceToTower = 1f;
    public float lineWidth = 0.2f;

    [Header("Faksiyon Renkleri")]
    public Color playerColor = Color.blue;
    public Color enemyColor = Color.red;

    [Header("Road Prefab Ayarları")]
    public GameObject playerRoadPrefab;
    public GameObject enemyRoadPrefab;
    public float roadSegmentSpacing = 0.5f;

    [Header("Asker Prefab Ayarları")]
    public GameObject playerSoldierPrefab;
    public GameObject enemySoldierPrefab;
    public int defaultSoldierCount = 5;

    public static List<DrawnLinee> activeWaves = new List<DrawnLinee>();

    // Player input için geçici çizgi
    private LineRenderer currentLine;
    private bool isDrawing = false;
    private Transform sourceTowerTransform;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(this);
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
            HandleMouseDown();
        if (isDrawing && Input.GetMouseButton(0))
            UpdateDrawing();
        if (isDrawing && Input.GetMouseButtonUp(0))
            FinishDrawing();
    }

    private void HandleMouseDown()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            TowersManager tower = hit.collider.GetComponent<TowersManager>();
            // Sadece oyuncu veya capture edilmiş kulelerden çizime izin ver.
            if (tower != null && (tower.originalFaction == Faction.Player || tower.capturedByPlayer))
            {
                sourceTowerTransform = tower.transform;
                isDrawing = true;
                GameObject lineObj = new GameObject("PlayerLine");
                currentLine = lineObj.AddComponent<LineRenderer>();
                currentLine.positionCount = 2;
                currentLine.startWidth = lineWidth;
                currentLine.endWidth = lineWidth;
                currentLine.material = new Material(Shader.Find("Sprites/Default"));
                Vector3 pos = new Vector3(sourceTowerTransform.position.x, fixedY, sourceTowerTransform.position.z);
                currentLine.SetPosition(0, pos);
                currentLine.SetPosition(1, pos);
                currentLine.startColor = playerColor;
                currentLine.endColor = playerColor;
            }
        }
    }

    private void UpdateDrawing()
    {
        if (currentLine != null)
        {
            Vector3 currentPos = GetMouseWorldPosition();
            currentLine.SetPosition(1, currentPos);
        }
    }

    private void FinishDrawing()
    {
        Transform targetTowerTransform = GetTargetTower(GetMouseWorldPosition());
        if (targetTowerTransform != null)
        {
            Vector3 sourcePos = new Vector3(sourceTowerTransform.position.x, fixedY, sourceTowerTransform.position.z);
            Vector3 targetPos = new Vector3(targetTowerTransform.position.x, fixedY, targetTowerTransform.position.z);

            // Engel kontrolü vs. yapılıyor ...
            currentLine.SetPosition(0, sourcePos);
            currentLine.SetPosition(1, targetPos);

            TowersManager srcTM = sourceTowerTransform.GetComponent<TowersManager>();
            int currentConnections = activeWaves.FindAll(w => w.sourceTower == sourceTowerTransform).Count;
            if (currentConnections >= srcTM.towerLevel)
            {
                Debug.Log("Bu kule maksimum bağlantıya ulaştı.");
                Destroy(currentLine.gameObject);
                ResetDrawing();
                return;
            }

            // Yeni: Player wave oluşturuluyor.
            DrawnLinee playerWave = CreateWave(sourcePos, targetPos, sourceTowerTransform, targetTowerTransform, Faction.Player, defaultSoldierCount);
            activeWaves.Add(playerWave);
            List<GameObject> segments = PlaceRoadSegments(sourcePos, targetPos, false);
            playerWave.segments = segments;
            playerWave.segments.Add(currentLine.gameObject);
            StartCoroutine(SendSoldiersContinuously(playerWave, false));

            // Şimdi enemy defense dalgası için, 2 saniyelik bir gecikmeyle routine başlatıyoruz.
            StartCoroutine(EnemyDefenseWaveRoutine(sourcePos, targetPos, targetTowerTransform, sourceTowerTransform));
        }
        else
        {
            Destroy(currentLine.gameObject);
        }
        ResetDrawing();
    }
    private IEnumerator EnemyDefenseWaveRoutine(Vector3 playerPos, Vector3 enemyPos, Transform enemyTower, Transform playerTower)
    {
        // Daha kısa bekleme: 0.5 saniye
        yield return new WaitForSeconds(0.5f);
        if (currentLine != null)
        {
            currentLine.colorGradient = CreateSplitGradient(playerColor, enemyColor);
        }

        DrawnLinee enemyWave = CreateWave(enemyPos, playerPos, enemyTower, playerTower, Faction.Enemy, defaultSoldierCount);
        activeWaves.Add(enemyWave);
        List<GameObject> segments = PlaceRoadSegments(enemyPos, playerPos, true);
        enemyWave.segments = segments;
        StartCoroutine(SendSoldiersContinuously(enemyWave, true));
    }


    // Yardımcı metot: Çizim tamamlandıktan veya iptal edildikten sonra ilgili değerleri sıfırlar.
    private void ResetDrawing()
    {
        isDrawing = false;
        sourceTowerTransform = null;
        currentLine = null;
    }

    private Vector3 GetMouseWorldPosition()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0, fixedY, 0));
        if (plane.Raycast(ray, out float distance))
            return ray.GetPoint(distance);
        return Vector3.zero;
    }

    private Transform GetTargetTower(Vector3 pos)
    {
        TowersManager[] towers = FindObjectsOfType<TowersManager>();
        foreach (var tower in towers)
        {
            if (Vector3.Distance(pos, tower.transform.position) < minDistanceToTower)
                return tower.transform;
        }
        return null;
    }

    public List<GameObject> PlaceRoadSegments(Vector3 start, Vector3 end, bool isEnemy)
    {
        List<GameObject> segments = new List<GameObject>();
        GameObject chosenPrefab = isEnemy ? enemyRoadPrefab : playerRoadPrefab;
        if (chosenPrefab == null) return segments;

        float distance = Vector3.Distance(start, end);
        int segmentCount = Mathf.CeilToInt(distance / roadSegmentSpacing);
        segmentCount = Mathf.Max(1, segmentCount);
        Vector3 previousPoint = start;
        for (int i = 1; i <= segmentCount; i++)
        {
            float t = (float)i / segmentCount;
            Vector3 currentPoint = Vector3.Lerp(start, end, t);
            GameObject seg = CreateRoadSegment(previousPoint, currentPoint, chosenPrefab);
            if (seg != null)
                segments.Add(seg);
            previousPoint = currentPoint;
        }
        return segments;
    }

    private GameObject CreateRoadSegment(Vector3 start, Vector3 end, GameObject prefab)
    {
        GameObject segment = Instantiate(prefab, start, Quaternion.identity);
        segment.transform.LookAt(end);
        return segment;
    }

    // Dual yol çiziminde, iki yarının üst üste binmemesi için offset uygulanır.
    private List<GameObject> HandleDualAttackRoad(Vector3 start, Vector3 end)
    {
        List<GameObject> segments = new List<GameObject>();
        Vector3 middle = Vector3.Lerp(start, end, 0.5f);
        Vector3 direction = (end - start).normalized;
        Vector3 offset = Vector3.Cross(direction, Vector3.up) * 0.1f; // 0.1 birim offset

        segments.AddRange(PlaceRoadSegments(start + offset, middle + offset, false));
        segments.AddRange(PlaceRoadSegments(middle - offset, end - offset, true));
        return segments;
    }

    private DrawnLinee CreateWave(Vector3 start, Vector3 end, Transform source, Transform target, Faction faction, int soldierCount)
    {
        DrawnLinee wave = new DrawnLinee();
        wave.sourceTower = source;
        wave.targetTower = target;
        // <<-- Burada source tower’ın currentFaction bilgisi esas alınıyor:
        TowersManager srcTM = source.GetComponent<TowersManager>();
        //wave.faction = (srcTM != null) ? srcTM.currentFaction : faction;
        wave.soldierCount = soldierCount;
        wave.pathPoints = new List<Vector3>() { start, end };
        return wave;
    }

    public void SpawnEnemyWave(Transform source, Transform target, int soldierCount)
    {
        Vector3 sourcePos = new Vector3(source.position.x, fixedY, source.position.z);
        Vector3 targetPos = new Vector3(target.position.x, fixedY, target.position.z);
        List<GameObject> segments = PlaceRoadSegments(sourcePos, targetPos, true);

        DrawnLinee newWave = CreateWave(sourcePos, targetPos, source, target, Faction.Enemy, soldierCount);
        activeWaves.Add(newWave);
        newWave.segments = segments;

        GameObject lineObj = new GameObject("EnemyLine");
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.SetPosition(0, sourcePos);
        lr.SetPosition(1, targetPos);

        DrawnLinee opposingWave = activeWaves.Find(w => w.faction == Faction.Player &&
                                                        w.sourceTower == target &&
                                                        w.targetTower == source);
        if (opposingWave != null)
        {
            lr.colorGradient = CreateSplitGradient(playerColor, enemyColor);
            ResolveWaveCollision(newWave, opposingWave);
        }
        else
        {
            lr.startColor = enemyColor;
            lr.endColor = enemyColor;
        }
        newWave.segments.Add(lineObj);

        StartCoroutine(SendSoldiersContinuously(newWave, true));
    }

    public Gradient CreateSplitGradient(Color color1, Color color2)
    {
        Gradient gradient = new Gradient();
        GradientColorKey[] colorKeys = new GradientColorKey[3];
        colorKeys[0] = new GradientColorKey(color1, 0f);
        colorKeys[1] = new GradientColorKey(Color.Lerp(color1, color2, 0.5f), 0.5f);
        colorKeys[2] = new GradientColorKey(color2, 1f);
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1f, 0f);
        alphaKeys[1] = new GradientAlphaKey(1f, 1f);
        gradient.SetKeys(colorKeys, alphaKeys);
        return gradient;
    }

    public void ResolveWaveCollision(DrawnLinee wave1, DrawnLinee wave2)
    {
        Debug.Log("Dalga çarpışması gerçekleşti!");
        if (wave1.soldierCount == wave2.soldierCount)
        {
            activeWaves.Remove(wave1);
            activeWaves.Remove(wave2);
            Debug.Log("Her iki dalga eşitlendi, askerler birbirini götürdü.");
        }
        else if (wave1.soldierCount > wave2.soldierCount)
        {
            int remaining = wave1.soldierCount - wave2.soldierCount;
            activeWaves.Remove(wave1);
            activeWaves.Remove(wave2);
            wave1.soldierCount = remaining;
            Debug.Log("Player dalgası kazandı, kalan asker: " + remaining);
            SpawnWave(wave1);
        }
        else
        {
            int remaining = wave2.soldierCount - wave1.soldierCount;
            activeWaves.Remove(wave1);
            activeWaves.Remove(wave2);
            wave2.soldierCount = remaining;
            Debug.Log("Enemy dalgası kazandı, kalan asker: " + remaining);
            SpawnWave(wave2);
        }
    }

    private void SpawnWave(DrawnLinee wave)
    {
        // TowersManager sourceManager = wave.sourceTower.GetComponent<TowersManager>();
        // // <<-- currentFaction üzerinden prefab seçimi yapılıyor:
        // GameObject prefabToUse = (sourceManager != null && sourceManager.currentFaction == Faction.Player) ? playerSoldierPrefab : enemySoldierPrefab;
        // if (prefabToUse == null)
        // {
        //     Debug.LogError("Soldier prefab atanmamış!");
        //     return;
        // }
        // GameObject soldierWave = Instantiate(prefabToUse, wave.sourceTower.position, Quaternion.identity);
        // Soldiers soldierScript = soldierWave.GetComponent<Soldiers>();
        // if (soldierScript != null)
        // {
        //     soldierScript.SetPath(wave.pathPoints);
        //     //soldierScript.isEnemy = !(sourceManager != null && sourceManager.currentFaction == Faction.Player);
        //     soldierScript.targetTower = wave.targetTower;
        //     soldierScript.soldierCount = wave.soldierCount;
        // }
    }

    public IEnumerator SendSoldiersContinuously(DrawnLinee wave, bool isEnemy)
    {
        float spawnDuration = 10f;
        float startTime = Time.time;
        // Eğer enemy dalgasıysa bekleme süresini 1.5 yerine 0.5 saniyeye çekiyoruz
        float spawnInterval = isEnemy ? 1.2f : 1.5f;
        while (Time.time - startTime < spawnDuration)
        {
            yield return new WaitForSeconds(spawnInterval);
            TowersManager src = wave.sourceTower.GetComponent<TowersManager>();
            TowersManager tgt = wave.targetTower.GetComponent<TowersManager>();
            if ((src != null && src._isCaptured) || (tgt != null && tgt._isCaptured))
                yield break;
            SpawnWave(wave);
        }
        // Spawn süresi dolduktan sonra dalgayı temizle
        if (activeWaves.Contains(wave))
        {
            foreach (var seg in wave.segments)
                if (seg != null) Destroy(seg);
            activeWaves.Remove(wave);
        }
    }


    // Dalga silme: Belirtilen kule tarafından oluşturulan dalgaları yok eder.
    public void DestroyWavesFromSource(Transform tower)
    {
        List<DrawnLinee> wavesToRemove = new List<DrawnLinee>();
        foreach (var wave in activeWaves)
        {
            if (wave.sourceTower == tower)
            {
                foreach (var obj in wave.segments)
                {
                    if (obj != null)
                        Destroy(obj);
                }
                wavesToRemove.Add(wave);
            }
        }
        foreach (var wave in wavesToRemove)
        {
            activeWaves.Remove(wave);
        }
        Debug.Log("Kaynak dalgaları " + tower.name + " için temizlendi.");
    }

    public void DestroyAllLinesForTower(Transform tower)
    {
        List<DrawnLinee> wavesToRemove = new List<DrawnLinee>();
        foreach (var wave in activeWaves)
        {
            if (wave.sourceTower == tower || wave.targetTower == tower)
            {
                foreach (var obj in wave.segments)
                {
                    if (obj != null)
                        Destroy(obj);
                }
                wavesToRemove.Add(wave);
            }
        }
        foreach (var wave in wavesToRemove)
        {
            activeWaves.Remove(wave);
        }
        Debug.Log($"Kule {tower.name} ile ilişkili tüm çizgiler temizlendi.");
    }
}
