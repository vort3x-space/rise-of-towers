using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// Oyuncunun kuleleri arasında çizgi çizmesine ve asker göndermesine izin verir
/// </summary>
/// 
[System.Serializable]
public class DrawnLine
{
    public List<GameObject> segments = new List<GameObject>();
    public List<Vector3> pathPoints = new List<Vector3>();
    public Transform targetTower;
    public Transform sourceTower;
    public bool isAuto;

}

public class LineDrawer : MonoBehaviour
{
    [Header("Preview Ayarları")]
    [SerializeField] private LineRenderer _previewLine;    // EKLENDİ: fareyle çizim önizlemesi için
    [Header("Prefablar ve Referanslar")]
    [SerializeField] private GameObject _way1SegmentPrefab;  // "Way1" prefab'ı
    [SerializeField] private GameObject _way2SegmentPrefab;  // "Way2" prefab'ı
                                                             // [SerializeField] private GameObject _lineSegmentPrefab; // Çizgi segmenti prefab'ı
    [SerializeField] private GameObject _playerSoldierPrefab; // Oyuncu askeri prefab'ı
    [SerializeField] private GameObject _redEnemySoldierPrefab; // Düşman askeri prefab'ı
    [SerializeField] private GameObject _yellowEnemySoldierPrefab; // Sarı düşman askeri
    [SerializeField] private Transform _neutralTower; // Tarafsız kule 
    [SerializeField] private Transform _sniperTower; // Tarafsız kule 
    [SerializeField] private Camera _mainCamera; // Ana kamera
    [SerializeField] private Transform _playerTower; // Oyuncu kulesi
    [Header("Dynamic Enemy Towers")]
    [SerializeField] private List<Transform> _enemyTowers = new List<Transform>();
    [Header("Çizim Ayarları")]
    [SerializeField] private float _fixedY = 0.1f; // Çizginin sabit Y ekseni
    [SerializeField] private float _segmentSpacing = 0.9f; // Segmentler arasındaki mesafe
    [SerializeField] private float _minDistanceToTower = 1f; // Kulelere minimum mesafe
    [SerializeField] private List<GameObject> _segments = new(); // Çizgi segmentleri listesi
    [SerializeField] private List<Vector3> _pathPoints = new(); // Çizgi noktaları
    [SerializeField] private bool _isDrawing = false; // Çizim aktif mi?
    [SerializeField] private Vector3 _lastPosition; // Son çizilen segmentin pozisyonu

    [SerializeField] private LayerMask obstacleLayerMask;

    // Artık global segment ve path listesi yerine çizgileri saklayacağımız liste
    private List<DrawnLine> _drawnLines = new List<DrawnLine>();
    // Şu anda çizilmekte olan çizgi
    private DrawnLine _currentLine = null;
    private Transform _drawingOrigin;
    private Transform _currentTargetTower = null;
    public Transform CurrentTargetTower { get { return _currentTargetTower; } }
    [Header("Renk Ayarları")]
    [SerializeField] public Color lineDrawColorPlayer = new Color(0f, 116f / 255f, 214f / 255f, 1f);
    [SerializeField] public Color lineDrawColorEnemy = new Color(202f / 255f, 16f / 255f, 0f, 1f);
    [SerializeField] public Color lineDrawColorEnemyYellow = Color.yellow;  // Sarı düşman için

    [SerializeField] private float _cutThreshold = 0.2f; // Swipe hattına ne kadar yakınsa kesilecek
    private Vector3 _cutStart;
    private Vector3 _cutEnd;
    private bool _isCutting = false;

    void Awake()
    {
        if (_enemyTowers.Count == 0)
        {
            _enemyTowers = GameObject
                .FindGameObjectsWithTag("EnemyTower")
                .Select(go => go.transform)
                .ToList();
            _enemyTowers.AddRange(
                GameObject
                .FindGameObjectsWithTag("YellowEnemyTower")
                .Select(go => go.transform)
            );
        }
        if (_neutralTower == null)
        {
            var nt = GameObject.FindWithTag("NeutralTower");
            if (nt != null) _neutralTower = nt.transform;
        }
        if (_sniperTower == null)
        {
            var st = GameObject.FindWithTag("SniperTower");
            if (st != null) _sniperTower = st.transform;
        }
    }

    void Start()
    {
        if (_previewLine != null)
        {
            // Dünyada çalışacak şekilde ayarla
            _previewLine.useWorldSpace = true;
            // Genişlik
            _previewLine.startWidth = 0.2f;
            _previewLine.endWidth = 0.2f;
            // Renk
            _previewLine.startColor = lineDrawColorPlayer;
            _previewLine.endColor = lineDrawColorEnemy;
            // Material
            _previewLine.material = new Material(Shader.Find("Sprites/Default"));
            // Başlangıçta kapalı
            _previewLine.enabled = false;
        }
    }
    void Update()
    {
        HandleDrawing();
        HandleCutting();
        CheckForFullLineCut();
    }

    /// <summary>
    /// Çizimi yönetir ve uygun noktalara segmentler ekler
    /// </summary>
    private void HandleDrawing()
    {
        if (Input.GetMouseButtonDown(0)) StartDrawing();
        if (Input.GetMouseButton(0) && _isDrawing) ContinueDrawing();
        if (Input.GetMouseButtonUp(0) && _isDrawing) FinishDrawing();
    }

    private void HandleCutting()
    {
        // 1) Başlangıç: fareye basıldı
        if (Input.GetMouseButtonDown(1)) // sağ tuş ya da istediğiniz buton
        {
            _cutStart = GetMousePosition();
            _isCutting = true;
        }

        // 2) Bitiş: fareyi bırakınca
        if (_isCutting && Input.GetMouseButtonUp(1))
        {
            _cutEnd = GetMousePosition();
            _isCutting = false;
            PerformCut(_cutStart, _cutEnd);
        }
    }

    private void PerformCut(Vector3 a, Vector3 b)
    {
        // 1) Y eksenini sıfırla, zeminle paralel olsun
        a.y = 0f;
        b.y = 0f;

        // 2) Tüm DrawnLine’larda dolaş
        foreach (var line in _drawnLines.ToList())  // ToList() ile remove esnasında safe iterasyon
        {
            // Hangi segmentler swipe hattına yakın ise silinsin
            for (int i = line.segments.Count - 1; i >= 0; i--)
            {
                var seg = line.segments[i];
                Vector3 pos = seg.transform.position;
                pos.y = 0f;

                // noktanın a–b doğrusuna uzaklığı
                float d = DistancePointToLine(pos, a, b);
                if (d <= _cutThreshold)
                {
                    Destroy(seg);
                    line.segments.RemoveAt(i);
                    line.pathPoints.RemoveAt(i);
                }
            }

            // Eğer artık hiç segment kalmadıysa, tüm çizgiyi de sil
            if (line.segments.Count == 0)
                _drawnLines.Remove(line);
        }
    }

    /// <summary>
    /// P noktasının AB doğrusuna uzaklığını hesaplar.
    /// </summary>
    private float DistancePointToLine(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        Vector3 ap = p - a;
        float abLen2 = ab.sqrMagnitude;
        float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / abLen2);
        Vector3 closest = a + ab * t;
        return Vector3.Distance(p, closest);
    }

    /// <summary>
    /// Çizimi başlatır, yalnızca playerTower yakınında çalışır
    /// </summary>
    // 1) Çizime başlarken preview’i kurar
    private void StartDrawing()
    {
        Vector3 startPoint = GetMousePosition();
        Transform drawingOrigin = GetDrawingOrigin();
        if (Vector3.Distance(startPoint, drawingOrigin.position) < _minDistanceToTower)
        {
            _isDrawing = true;
            _currentLine = new DrawnLine();
            _drawingOrigin = drawingOrigin;

            // Gerçek segment listesi için ilk nokta
            Vector3 originPos = new Vector3(drawingOrigin.position.x, _fixedY, drawingOrigin.position.z);
            _currentLine.pathPoints.Add(originPos);
            _lastPosition = originPos;
            CreateSegment(_lastPosition, _lastPosition, lineDrawColorPlayer, _currentLine);

            // ▶ Preview LineRenderer’ı başlat
            if (_previewLine != null)
            {
                _previewLine.positionCount = 2;
                _previewLine.SetPosition(0, originPos);
                _previewLine.SetPosition(1, originPos);
                _previewLine.enabled = true;
            }
        }
    }

    /// <summary>
    /// Çizim sırasında segmentler oluşturur
    /// </summary>
    private void ContinueDrawing()
    {
        if (!_isDrawing || _currentLine == null) return;

        Vector3 cursorPos = GetMousePosition();
        Vector3 previewPos = new Vector3(cursorPos.x, _fixedY, cursorPos.z);

        if (_previewLine != null && _previewLine.enabled)
        {
            // Yalnızca iki nokta olduğu için index 1'i güncelle
            _previewLine.SetPosition(1, previewPos);
        }
    }

    /// <summary>
    /// Çizimi bitirir, yalnızca enemyTower yakınında tanımlı
    /// </summary>
    // 3) Fare bırakıldığında preview’i kapatır, gerçek düz çizgiyi oluşturur
    private void FinishDrawing()
    {
        if (!_isDrawing || _currentLine == null) return;

        // Önizlemeyi kapat
        if (_previewLine != null)
            _previewLine.enabled = false;

        // Hedefi bul
        Vector3 endPoint = GetMousePosition();
        Transform target = null;
        foreach (var enemy in _enemyTowers)
        {
            if (Vector3.Distance(endPoint, enemy.position) < _minDistanceToTower)
            {
                target = enemy;
                break;
            }
        }
        // nötr kule
        if (target == null && _neutralTower != null
            && Vector3.Distance(endPoint, _neutralTower.position) < _minDistanceToTower)
            target = _neutralTower;
        // sniper kule
        if (target == null && _sniperTower != null
            && Vector3.Distance(endPoint, _sniperTower.position) < _minDistanceToTower)
            target = _sniperTower;
        // player kule
        if (target == null
            && Vector3.Distance(endPoint, _playerTower.position) < _minDistanceToTower)
            target = _playerTower;
        if (target == null)
        {
            // Geçersizse iptal et
            foreach (var seg in _currentLine.segments) Destroy(seg);
            _currentLine = null;
            _isDrawing = false;
            return;
        }

        // ← EKLENDİ: Seviye bazlı çizgi limiti
        // Kaynak kuledeki mevcut manuel çizgi sayısını al
        var sourceMgr = _drawingOrigin.GetComponent<TowersManager>();
        int maxLines = sourceMgr != null ? sourceMgr.towerLevel : 1;
        int existing = _drawnLines.Count(l => !l.isAuto && l.sourceTower == _drawingOrigin);
        if (existing >= maxLines)
        {
            Debug.LogWarning($"{sourceMgr.gameObject.name} level {maxLines}: en fazla {maxLines} çizgiye izin veriliyor.");
            // İptal: mevcut önizlemeyi de temizle
            foreach (var seg in _currentLine.segments) Destroy(seg);
            _currentLine = null;
            _isDrawing = false;
            return;
        }

        // Aynı kaynak→hedef için eski manuel hatları sil
        var conflicts = _drawnLines
            .Where(l => !l.isAuto && l.sourceTower == _drawingOrigin && l.targetTower == target)
            .ToList();
        foreach (var old in conflicts)
            RemoveLine(old);

        // Path’i baştan oluştur
        Vector3 start = _currentLine.pathPoints[0];
        foreach (var seg in _currentLine.segments) Destroy(seg);
        _currentLine.segments.Clear();
        _currentLine.pathPoints.Clear();
        _currentLine.pathPoints.Add(start);

        // Düz çizgiyi oluştur
        Vector3 dest = new Vector3(target.position.x, _fixedY, target.position.z);
        CreateStraightLine(start, dest, _currentLine, lineDrawColorPlayer);

        // Manuel hattı hazırla
        _currentLine.isAuto = false;
        _currentLine.sourceTower = _drawingOrigin;
        _currentLine.targetTower = target;
        _drawnLines.Add(_currentLine);

        // Asker gönder
        // Asker gönder ve hemen karşı saldırıyı tetikle
        StartCoroutine(AnimateSegments(() =>
        {
            SpawnPlayerSoldiers(target, _currentLine);
            // Manuel saldırıya anında cevap
            EnemyAttack();
        }, _currentLine));

        // Çizimi kapat
        _currentLine = null;
        _isDrawing = false;
    }


    private IEnumerator RemoveAutoLinesToPlayerAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // sadece auto ve hedefi playerTower olan hatlar
        var toRemove = _drawnLines
            .Where(l => l.isAuto && l.targetTower == _playerTower)
            .ToList();

        foreach (var autoLine in toRemove)
        {
            Debug.Log($"[LineDrawer] Removing auto line to PlayerTower after delay");
            RemoveLine(autoLine);
        }
    }

    private void SplitAutoLineAtManual(DrawnLine manualLine)
    {
        // 1) Aynı hedefe giden otomatik hatları bul
        var autoLines = _drawnLines
            .Where(l => l.isAuto && l.targetTower == manualLine.targetTower)
            .ToList();

        // 2) Kesişme toleransı (biraz artırdım)
        float thresh = _segmentSpacing * 1.1f;

        foreach (var auto in autoLines)
        {
            int cutIdx = -1;

            // manuel hattın her segmentiyle karşılaştır, ilk eşleşmede kes
            foreach (var mSeg in manualLine.segments)
            {
                Vector3 mp = mSeg.transform.position;
                for (int i = 0; i < auto.segments.Count; i++)
                {
                    if (Vector3.Distance(auto.segments[i].transform.position, mp) <= thresh)
                    {
                        cutIdx = i;
                        break;
                    }
                }
                if (cutIdx >= 0) break;
            }

            // 3) Kırpma işlemi
            if (cutIdx >= 0)
            {
                // segment obj’lerini yok et
                for (int i = auto.segments.Count - 1; i >= cutIdx; i--)
                    Destroy(auto.segments[i]);

                // listeleri kısalt
                auto.segments.RemoveRange(cutIdx, auto.segments.Count - cutIdx);
                auto.pathPoints.RemoveRange(cutIdx, auto.pathPoints.Count - cutIdx);
            }
        }
    }

    /// <summary>
    /// Başlangıç ve bitiş noktaları arasında, _segmentSpacing'e göre segmentler oluşturur
    /// </summary>
    private void CreateStraightLine(Vector3 start, Vector3 end, DrawnLine line, Color color)
    {
        // 1. Yarı sabitle ve yönü al
        Vector3 a = new Vector3(start.x, 0f, start.z);
        Vector3 b = new Vector3(end.x, 0f, end.z);
        Vector3 dir = (b - a).normalized;
        float totalDist = Vector3.Distance(a, b);

        // 2. Spawn sayısını hesapla
        int count = Mathf.FloorToInt(totalDist / _segmentSpacing);

        // 3. Her bir segmenti spacing ile yerleştir
        for (int i = 0; i <= count; i++)
        {
            Vector3 pos = a + dir * (_segmentSpacing * i);
            CreateSegmentAt(pos, dir, color, line);
        }
    }

    private IEnumerator AnimateSegments(System.Action onComplete, DrawnLine line)
    {
        float animationSpeed = 0.01f;
        float riseHeight = 0.5f;

        foreach (GameObject segment in line.segments)
        {
            Vector3 originalPosition = segment.transform.position;
            Vector3 startPosition = originalPosition - new Vector3(0, riseHeight, 0);
            segment.transform.position = startPosition;
            segment.SetActive(false);
        }

        yield return new WaitForSeconds(0.05f);

        foreach (GameObject segment in line.segments)
        {
            segment.SetActive(true);
            float elapsedTime = 0f;
            Vector3 startPosition = segment.transform.position;
            Vector3 endPosition = startPosition + new Vector3(0, riseHeight, 0);

            while (elapsedTime < animationSpeed)
            {
                segment.transform.position = Vector3.Lerp(startPosition, endPosition, elapsedTime / animationSpeed);
                elapsedTime += Time.deltaTime;
                yield return null;
            }
            segment.transform.position = endPosition;
            yield return new WaitForSeconds(0.05f);
        }

        onComplete?.Invoke();
    }

    /// <summary>
    /// Fare pozisyonunu world-de belirli bir sabit Y seviyesinde alır
    /// </summary>
    private Vector3 GetMousePosition()
    {
        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0, _fixedY, 0));
        return plane.Raycast(ray, out float distance) ? ray.GetPoint(distance) : Vector3.zero;
    }

    /// <summary>
    /// Yeni bir çizgi segmenti oluşturur
    /// </summary>
    private void CreateSegment(Vector3 start, Vector3 end, Color color, DrawnLine line)
    {
        start = new Vector3(start.x, 0f, start.z);
        end = new Vector3(end.x, 0f, end.z);

        bool isYellow = line.targetTower != null && line.targetTower.CompareTag("YellowEnemyTower");
        bool isEnemy = line.targetTower != null && (line.targetTower.CompareTag("EnemyTower") || isYellow);

        GameObject prefab = isEnemy ? _way2SegmentPrefab : _way1SegmentPrefab;
        GameObject segment = Instantiate(prefab, start, Quaternion.LookRotation(end - start, Vector3.up));

        var rend = segment.GetComponent<Renderer>();
        if (rend != null)
        {
            var mats = rend.materials;
            if (mats.Length > 1)
                mats[1].color = color;
            rend.materials = mats;
        }

        line.segments.Add(segment);
        line.pathPoints.Add(start);
    }

    private void CreateSegmentAt(Vector3 position, Vector3 direction, Color color, DrawnLine line)
    {
        // 1) Prefab seçimi
        GameObject prefab = (line.targetTower != null && line.targetTower.CompareTag("EnemyTower"))
                            ? _way2SegmentPrefab
                            : _way1SegmentPrefab;

        // 2) Instantiate prefab, rotate to face `direction`
        GameObject seg = Instantiate(prefab, position, Quaternion.LookRotation(direction, Vector3.up));

        // 3) İkinci materyali boyamak (isterseniz)
        Renderer rend = seg.GetComponent<Renderer>();
        if (rend != null)
        {
            Material[] mats = rend.materials;
            if (mats.Length > 1)
                mats[1].color = color;
            rend.materials = mats;
        }

        // 4) Listeye ekle
        line.segments.Add(seg);
        line.pathPoints.Add(position);
    }

    /// <summary>
    /// Çizgiyi sıfırlar ve tüm segmentleri temizler
    /// </summary>
    private void ResetLine()
    {
        foreach (GameObject segment in _segments) Destroy(segment);
        _segments.Clear();
        _pathPoints.Clear();
        _currentTargetTower = null;
    }

    /// <summary>
    /// Verilen DrawnLine üzerindeki bütün segmentlerin 2. materyalini
    /// istenen renge çevirir.
    /// </summary>
    public void ChangePathColor(DrawnLine line, Color targetColor)
    {
        foreach (var seg in line.segments)
        {
            var rend = seg.GetComponent<Renderer>();
            if (rend == null) continue;
            var mats = rend.materials;
            if (mats.Length > 1)
            {
                mats[1].color = targetColor;
                rend.materials = mats;
            }
        }
    }

    /// <summary>
    /// Oyuncu askerlerini oluşturur ve hedef kuleye yollar
    /// </summary>
    public void SpawnPlayerSoldiers(Transform targetTower, DrawnLine line)
    {
        // Çizimin başlangıç noktası, o çizginin ilk yol noktasıdır.
        Vector3 spawnPosition = line.pathPoints.Count > 0 ? line.pathPoints[0] : _playerTower.position;
        GameObject playerSoldier = Instantiate(_playerSoldierPrefab, spawnPosition, Quaternion.identity);
        Soldiers soldierScript = playerSoldier.GetComponent<Soldiers>();
        soldierScript.SetPath(new List<Vector3>(line.pathPoints));
        soldierScript.isEnemy = false;
        soldierScript.targetTower = targetTower;
    }

    /// <summary>
    /// Düşman askerlerini gönderir ve çizginin yarısını kırmızıya çevirir
    /// </summary>
    /// <summary>
    /// Düşman askerlerini gönderir ve çizginin ikinci yarısını renklendirir
    /// </summary>
    public void EnemyAttack()
    {
        // Manuel saldırı hattını al
        DrawnLine line = _drawnLines
            .Find(l => !l.isAuto &&
                       (l.targetTower.CompareTag("EnemyTower") || l.targetTower.CompareTag("YellowEnemyTower")));
        if (line == null) return;

        // Hedef kule sarı mı?
        bool isYellowTower = line.targetTower.CompareTag("YellowEnemyTower");
        Color enemyColor = isYellowTower
                               ? lineDrawColorEnemyYellow
                               : lineDrawColorEnemy;

        // Yolun ikinci yarısını renklendir
        int halfway = line.segments.Count / 2;
        for (int i = halfway; i < line.segments.Count; i++)
        {
            var rend = line.segments[i].GetComponent<Renderer>();
            var mats = rend.materials;
            if (mats.Length > 1)
                mats[1].color = enemyColor;
            rend.materials = mats;
        }

        // Hangi prefab kullanılacak?
        GameObject prefab = isYellowTower
            ? _yellowEnemySoldierPrefab
            : _redEnemySoldierPrefab;

        // Path'i tersine çevir ve spawn pozisyonunu belirle
        var rev = new List<Vector3>(line.pathPoints);
        rev.Reverse();
        Vector3 spawnPos = rev.Count > 0
            ? rev[0]
            : line.targetTower.position;

        // Askeri spawn et
        GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
        Soldiers s = enemy.GetComponent<Soldiers>();
        s.SetPath(rev);
        s.isEnemy = true;
        // Hedef: saldırıyı başlatan kule (line.sourceTower)
        s.targetTower = line.sourceTower;
    }


    /// <summary>
    /// Tek tıklama ile tüm çizgiyi siler ve askerleri durdurur
    /// </summary>
    private void CheckForFullLineCut()
    {
        // Çizim sırasında kesmeyi engelle
        if (_isDrawing) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mousePos = GetMousePosition();
            // Tüm çizgilerdeki segmentlere bakılır
            foreach (DrawnLine line in _drawnLines)
            {
                foreach (GameObject segment in line.segments)
                {
                    if (Vector3.Distance(segment.transform.position, mousePos) < _segmentSpacing * 2)
                    {
                        RemoveLine(line);
                        return;
                    }
                }
            }
        }
    }

    // Otomatik enemy saldırısı için yeni metod:
    // LineDrawer.cs

    public void AutoEnemyAttack(Transform sourceTower)
    {
        // DEĞİŞTİRİLDİ: çağıran EnemyTower kendi transform’unu veriyor
        Transform source = sourceTower;

        Transform target = (_neutralTower != null) ? _neutralTower : _playerTower;

        DrawnLine autoLine = _drawnLines.Find(
            l => l.isAuto && l.sourceTower == source);

        if (autoLine == null)
        {
            Vector3 startPoint = new Vector3(source.position.x, _fixedY, source.position.z);
            Vector3 endPoint = new Vector3(target.position.x, _fixedY, target.position.z);

            autoLine = new DrawnLine
            {
                isAuto = true,
                sourceTower = source,
                targetTower = target
            };

            bool isYellow = source.CompareTag("YellowEnemyTower");
            Color c = isYellow
                            ? lineDrawColorEnemyYellow
                            : lineDrawColorEnemy;

            CreateStraightLine(startPoint, endPoint, autoLine, c);
            _drawnLines.Add(autoLine);
        }

        SpawnEnemySoldiers(autoLine.targetTower, autoLine);
    }



    public void SpawnEnemySoldiers(Transform targetTower, DrawnLine line)
    {
        // Kaynak kule
        Transform source = line.sourceTower;

        // Hangi prefab kullanılacak?
        bool isYellow = source.CompareTag("YellowEnemyTower");
        GameObject prefab = isYellow
            ? _yellowEnemySoldierPrefab
            : _redEnemySoldierPrefab;

        // Spawn pozisyonu
        Vector3 spawnPos;
        if (!line.isAuto && targetTower == _playerTower)
        {
            // Manuel karşı-saldırı: spawnPos = source + ters path
            spawnPos = source.position;
        }
        else
        {
            // Otomatik veya normal manuel saldırı: pathPoints[0] veya source
            spawnPos = line.pathPoints.Count > 0
                ? line.pathPoints[0]
                : source.position;
        }

        // Instantiate
        GameObject e = Instantiate(prefab, spawnPos, Quaternion.identity);
        var soldier = e.GetComponent<Soldiers>();
        soldier.isEnemy = true;
        soldier.targetTower = targetTower;

        // Path ayarı
        if (!line.isAuto && targetTower == _playerTower)
        {
            // Manuel karşı-saldırı → ters path
            var rev = new List<Vector3>(line.pathPoints);
            rev.Reverse();
            soldier.SetPath(rev);
        }
        else
        {
            // Diğer durumlar → normal path
            soldier.SetPath(new List<Vector3>(line.pathPoints));
        }
    }



    /// <summary>
    /// Tıklanan noktanın çizgiye yakın olup olmadığını kontrol eder
    /// </summary>
    private bool IsPointNearLine(Vector3 point)
    {
        foreach (GameObject segment in _segments)
        {
            if (Vector3.Distance(segment.transform.position, point) < _segmentSpacing * 2)
            {
                return true; // Tıklama çizgiye yakın
            }
        }
        return false;
    }

    /// <summary>
    /// Çizginin tüm segmentlerini kaldırır ve askerleri durdurur
    /// </summary>
    private void RemoveEntireLine()
    {
        foreach (GameObject segment in _segments)
        {
            Destroy(segment);
        }

        _segments.Clear();
        _pathPoints.Clear();
        _currentTargetTower = null;

        Debug.Log("Tüm yol kesildi, askerler artık hareket etmeyecek.");
    }

    private void RemoveLine(DrawnLine line)
    {
        foreach (GameObject seg in line.segments)
            Destroy(seg);
        _drawnLines.Remove(line);
        Debug.Log($"[LineDrawer] Auto line removed, segments destroyed");
    }
    public List<DrawnLine> GetAllDrawnLines()
    {
        return _drawnLines;
    }

    /// <summary>
    /// Fare konumuna yakın, oyuncuya ait (captured veya playerTower) kuleyi bulur.
    /// Eğer fareye yakın captured kule varsa, o kuleyi; yoksa varsayılan olarak playerTower'ı döndürür.
    /// </summary>
    private Transform GetDrawingOrigin()
    {
        TowersManager[] allTowers = FindObjectsOfType<TowersManager>();
        Vector3 mousePos = GetMousePosition();
        float closestDistance = Mathf.Infinity;
        Transform bestTower = null;

        // Oyuncu kulesi veya captured (player tarafından kontrol edilen) kuleleri kontrol ediyoruz
        foreach (TowersManager tower in allTowers)
        {
            if (tower.gameObject.CompareTag("PlayerTower") || tower.capturedByPlayer)
            {
                float d = Vector3.Distance(mousePos, tower.transform.position);
                if (d < closestDistance)
                {
                    closestDistance = d;
                    bestTower = tower.transform;
                }
            }
        }
        // Eğer mouse'a yakın bir kule bulunduysa, onu döndür; yoksa ana kuleyi döndür.
        if (bestTower != null && closestDistance < _minDistanceToTower)
            return bestTower;
        else
            return _playerTower;
    }

    public DrawnLine LastDrawnLine
    {
        get
        {
            return _drawnLines.Count > 0 ? _drawnLines[_drawnLines.Count - 1] : null;
        }
    }

}