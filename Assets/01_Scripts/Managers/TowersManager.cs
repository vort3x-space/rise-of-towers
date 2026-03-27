using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public enum Faction
{
    Player,
    Enemy,
    Neutral,
    YellowEnemy  // Yeni eklenen sarı düşman faction’ı

}

public class TowersManager : MonoBehaviour
{
    public Faction originalFaction;
    public bool _isCaptured = false;
    public bool capturedByPlayer;

    [Header("Materyaller")]
    public Material playerTowerMaterial;
    public Material playerFlagMaterial;

    public Material enemyTowerMaterial;    // Kırmızı düşman için
    public Material enemyFlagMaterial;

    public Material yellowTowerMaterial;   // Sarı düşman için
    public Material yellowFlagMaterial;


    [Header("Level & Health Ayarları")]
    public int towerLevel = 1;      // Başlangıçta level 1 (15 can)
    public int maxLevel = 3;        // Örneğin: Level 3 → 45 can
    public int healthPerLevel = 15; // Her level için can eşiği
    private int _currentHealth;     // Mevcut can
    private int _maxHealth;         // Geçerli level’e göre maksimum can

    [Header("UI Referansları")]
    [SerializeField] private GameObject _healthBarCanvas;
    [SerializeField] private Image _healthBarFill;

    [Header("Kule Modelleri")]
    [Tooltip("Listede index 0: Level 1, index 1: Level 2, index 2: Level 3 modelini tutun")]
    public List<GameObject> towerModels;

    [Header("Level Up VFX")]
    [Tooltip("Level atlama sırasında oynatılacak Particle System prefab'ı")]
    public ParticleSystem levelUpVFX;

    // Capture edilen rengin saklanması (varsayılan beyaz)
    private Color _capturedColor = Color.white;

    // Sabit tanımlı capture renkleri (hex kodlarından dönüştürülmüş)
    private Color playerCaptureColor = new Color(56 / 255f, 130 / 20f, 231 / 0f, 145 / 255f);  // #008AFF
    private Color enemyCaptureColor = new Color(231 / 0f, 34 / 138f, 23 / 255f, 145 / 255f);    // #FF1400

    void Start()
    {
        // Tag’e göre orijinal faction ayarı
        if (gameObject.CompareTag("PlayerTower"))
            originalFaction = Faction.Player;
        else if (gameObject.CompareTag("EnemyTower"))
            originalFaction = Faction.Enemy;
        else if (gameObject.CompareTag("YellowEnemyTower"))
            originalFaction = Faction.YellowEnemy;
        else if (gameObject.CompareTag("NeutralTower"))
            originalFaction = Faction.Neutral;

        InitializeTowerHealth();
    }

    /// <summary>
    /// Kule canını ve level’ını başlatır
    /// </summary>
    private void InitializeTowerHealth()
    {
        _maxHealth = towerLevel * healthPerLevel;
        _currentHealth = _maxHealth;
        UpdateHealthBar();
        UpdateTowerModel();
    }

    /// <summary>
    /// Kuleye hasar uygulandığında çalışır
    /// </summary>
    public void TakeDamage(int damage, bool attackingSideIsPlayer)
    {
        _currentHealth -= damage;
        _currentHealth = Mathf.Clamp(_currentHealth, 0, _maxHealth);
        UpdateHealthBar();

        if (_currentHealth <= 0)
        {
            bool isPlayerWinner = attackingSideIsPlayer;
            CaptureTower(isPlayerWinner);

            // Son çizgiyi uygun renge boya
            var drawer = FindObjectOfType<LineDrawer>();
            Color winnerColor;
            if (isPlayerWinner)
            {
                winnerColor = drawer.lineDrawColorPlayer;
            }
            else
            {
                // Sarı düşman mı?
                winnerColor = (originalFaction == Faction.YellowEnemy)
                    ? drawer.lineDrawColorEnemyYellow
                    : drawer.lineDrawColorEnemy;
            }

            var lastLine = drawer.LastDrawnLine;
            if (lastLine != null)
                drawer.ChangePathColor(lastLine, winnerColor);
        }
    }


    /// <summary>
    /// Kuleyi iyileştiren askerler çalıştığında can ekler; belirli eşik aşılırsa level atlar
    /// </summary>
    public void HealTower(int healAmount)
    {
        _currentHealth += healAmount;

        if (_isCaptured && towerLevel < maxLevel && _currentHealth >= towerLevel * healthPerLevel)
        {
            towerLevel++;
            _maxHealth = towerLevel * healthPerLevel;
            _currentHealth = Mathf.Clamp(_currentHealth, 0, _maxHealth);
            UpdateTowerModel();
            Debug.Log($"{gameObject.name} level atladı! Yeni level: {towerLevel}");

            if (levelUpVFX != null)
            {
                ParticleSystem effect = Instantiate(levelUpVFX, transform.position, Quaternion.identity);
                effect.Play();
                Destroy(effect.gameObject, effect.main.duration + effect.main.startLifetime.constantMax);
            }
        }
        else
        {
            _currentHealth = Mathf.Clamp(_currentHealth, 0, _maxHealth);
        }
        UpdateHealthBar();
    }

    /// <summary>
    /// Capture sırasında aktif modelin MeshRenderer'ındaki belirlenen materyal indekslerindeki renkleri günceller
    /// </summary>
    // TowersManager.cs

    public void CaptureTower(bool isPlayer)
    {
        var drawer = FindObjectOfType<LineDrawer>();
        var lastLine = drawer.LastDrawnLine;

        // 1) Yeni faction’ı belirle
        Faction newFaction;
        if (isPlayer)
            newFaction = Faction.Player;
        else if (lastLine != null && lastLine.sourceTower.CompareTag("YellowEnemyTower"))
            newFaction = Faction.YellowEnemy;
        else
            newFaction = Faction.Enemy;

        // 2) Durum, faction ve tag güncelle
        _isCaptured = true;
        capturedByPlayer = (newFaction == Faction.Player);
        originalFaction = newFaction;
        gameObject.tag = newFaction switch
        {
            Faction.Player => "PlayerTower",
            Faction.YellowEnemy => "YellowEnemyTower",
            Faction.Enemy => "EnemyTower",
            _ => gameObject.tag
        };

        // 3) Can reset ve health bar rengi
        _maxHealth = towerLevel * healthPerLevel;
        _currentHealth = _maxHealth;
        if (_healthBarFill != null)
        {
            _healthBarFill.color = newFaction switch
            {
                Faction.Player => new Color(0f, 138f / 255f, 1f, 1f),
                Faction.YellowEnemy => Color.yellow,
                Faction.Enemy => new Color(1f, 14f / 255f, 0f, 1f),
                _ => _healthBarFill.color
            };
        }
        UpdateHealthBar();

        // 4) Model & materyal güncellemesi
        UpdateTowerModel();

        // 5) Path renklerini güncelle
        Color clr = newFaction == Faction.Player
            ? drawer.lineDrawColorPlayer
            : (newFaction == Faction.YellowEnemy
                ? drawer.lineDrawColorEnemyYellow
                : drawer.lineDrawColorEnemy);

        foreach (var line in drawer.GetAllDrawnLines()
                                  .Where(l => !l.isAuto && l.targetTower == transform))
            drawer.ChangePathColor(line, clr);
        foreach (var line in drawer.GetAllDrawnLines()
                                  .Where(l => l.isAuto && l.sourceTower == transform))
            drawer.ChangePathColor(line, clr);

        // 6) Gerekliyse component ekle
        if (newFaction == Faction.Player && GetComponent<PlayerTower>() == null)
            gameObject.AddComponent<PlayerTower>();
        if (newFaction != Faction.Player && GetComponent<EnemyTower>() == null)
            gameObject.AddComponent<EnemyTower>();
    }



    /// <summary>
    /// Sağlık barını günceller
    /// </summary>
    private void UpdateHealthBar()
    {
        if (_healthBarFill != null)
        {
            _healthBarFill.fillAmount = (float)_currentHealth / _maxHealth;
        }
    }

    /// <summary>
    /// Her level için aktif modelin MeshRenderer bileşenlerini etkin/pasif hale getirir
    /// Ana obje (GameObject) kapanmaz, sadece içerisindeki mesh’ler görünür veya görünmez olur
    /// Eğer tower capture edilmişse, aktif modelin ilgili materyalleri de güncellenir
    /// </summary>
    private void UpdateTowerModel()
    {
        if (towerModels == null || towerModels.Count == 0) return;
        for (int i = 0; i < towerModels.Count; i++)
        {
            bool isActive = (i == towerLevel - 1);
            towerModels[i].SetActive(isActive);
            if (isActive && _isCaptured)
                UpdateActiveCaptureMaterials(towerModels[i], capturedByPlayer);
        }
    }

    /// <summary>
    /// Aktif modelin MeshRenderer'ındaki belirlenmiş materyal indekslerindeki (örn. bayrak ve kule gövdesi) renkleri _capturedColor ile günceller
    /// </summary>
    /// <summary>
    /// Aktif modelin MeshRenderer'ındaki bayrak ve gövde materyallerini
    /// isimlerine göre bularak günceller.
    /// </summary>
    /// <summary>
    /// Aktif modelin MeshRenderer'ındaki bayrak ve kule gövde materyallerini
    /// faction’a göre günceller.
    /// </summary>
    private void UpdateActiveCaptureMaterials(GameObject activeModel, bool isPlayer)
    {
        if (activeModel == null) return;

        // Renderer'ı al (direkt veya çocuk objeden)
        MeshRenderer renderer = activeModel.GetComponent<MeshRenderer>()
                            ?? activeModel.GetComponentInChildren<MeshRenderer>();
        if (renderer == null) return;

        // Mevcut materyalleri kopyala
        Material[] mats = renderer.materials;

        for (int i = 0; i < mats.Length; i++)
        {
            string matName = mats[i].name.ToLower();

            // Bayrak materyalini tespit et
            if (matName.Contains("flag"))
            {
                if (isPlayer)
                    mats[i] = playerFlagMaterial;
                else if (originalFaction == Faction.YellowEnemy)
                    mats[i] = yellowFlagMaterial;
                else
                    mats[i] = enemyFlagMaterial;
            }
            // Kule gövdesi materyalini tespit et
            else if (matName.Contains("tower") && !matName.Contains("door") && !matName.Contains("flag"))
            {
                if (isPlayer)
                    mats[i] = playerTowerMaterial;
                else if (originalFaction == Faction.YellowEnemy)
                    mats[i] = yellowTowerMaterial;
                else
                    mats[i] = enemyTowerMaterial;
            }
            // Diğer materyaller olduğu gibi kalır
        }

        // Güncellenmiş materyalleri renderer'a geri ata
        renderer.materials = mats;
    }


}
