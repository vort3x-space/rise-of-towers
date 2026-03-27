using UnityEngine;
using System.Collections;

/// <summary>
/// Sniper kulesinin menzil kontrolünü, atış sıklığını ve hedef seçim mantığını yönetir
/// - Belirli aralıklarla menzil içindeki askerleri kontrol eder ve bir hedef tespit ederse ateş eder
/// - Eğer kule henüz capture edilmemişse tüm askerleri hedef alır
/// - Capture edildiyse; örneğin oyuncu capture ettiyse, sadece enemy askerlerine ateş eder (ve capture bonusu ile menzil artar)
/// - Kule altındaki “rangeIndicator” GameObject’i, menzili görsel olarak yansıtır
/// </summary>
public class SniperTower : MonoBehaviour
{
    [Header("Sniper Ayarları")]
    [Tooltip("Kulenin temel menzili")]
    public float range = 5f;

    [Tooltip("Capture edildikten sonra eklenen menzil (bonus)")]
    public float capturedRangeBonus = 3f;

    [Tooltip("Atış sıklığı (saniyede bir atış için cooldown süresi)")]
    public float fireRate = 1f;

    [Tooltip("Mermi prefab'ı (varsa)")]
    public GameObject bulletPrefab;

    [Tooltip("Merminin çıkış noktası (fire point)")]
    public Transform firePoint;

    [Tooltip("Kulenin altındaki menzil göstergesi (örneğin yarı saydam daire)")]
    public GameObject rangeIndicator;

    // Atış zamanlayıcısı
    private float fireTimer = 0f;

    private TowersManager towerManager;

    void Start()
    {
        towerManager = GetComponent<TowersManager>();
        UpdateRangeIndicator();
    }

    void Update()
    {
        fireTimer += Time.deltaTime;
        if (fireTimer >= fireRate)
        {
            FireAtTarget();
            fireTimer = 0f;
        }

        // Menzil göstergesini güncelle
        UpdateRangeIndicator();
    }

    /// <summary>
    /// Şu anki menzil değerini (capture bonusu dahil) döndürür
    /// </summary>
    /// <returns>Geçerli menzil</returns>
    float GetCurrentRange()
    {
        if (towerManager != null && towerManager._isCaptured)
            return range + capturedRangeBonus;
        return range;
    }

    /// <summary>
    /// Menzil içerisindeki hedefleri kontrol eder ve uygun bir askere ateş eder
    /// Capture edilmişse yalnızca rakip tarafın askerlerini hedef alır
    /// </summary>
    void FireAtTarget()
    {
        // Sahnedeki tüm askerleri alalım (performans için, soldier'lar için layer veya tag kullanılabilir)
        Soldiers[] allSoldiers = FindObjectsOfType<Soldiers>();
        foreach (Soldiers soldier in allSoldiers)
        {
            // Menzil kontrolü
            if (Vector3.Distance(soldier.transform.position, transform.position) <= GetCurrentRange())
            {
                // Eğer kule capture edilmişse, sadece rakip askerleri hedef al
                if (towerManager != null && towerManager._isCaptured)
                {
                    // Örneğin; oyuncu capture ettiyse, enemy askerleri (soldier.isEnemy == true) hedef alınır
                    bool validTarget = towerManager.capturedByPlayer ? soldier.isEnemy : !soldier.isEnemy;
                    if (!validTarget)
                        continue;
                }

                // Hedef bulundu: Mermiyi at veya direkt yok et
                Shoot(soldier);
                break;
            }
        }
    }

    /// <summary>
    /// Hedefe mermi atar. Eğer bulletPrefab tanımlıysa mermi oluşturulur,
    /// aksi halde hedef askeri direkt yok edilir
    /// </summary>
    /// <param name="targetSoldier">Ateş edilecek askeri referansı</param>
    void Shoot(Soldiers targetSoldier)
    {
        if (bulletPrefab != null && firePoint != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
            Bullet bulletScript = bullet.GetComponent<Bullet>();
            if (bulletScript != null)
            {
                bulletScript.SetTarget(targetSoldier);
            }
        }
        else
        {
            // Mermi prefab yoksa, direkt hedefi yok edelim
            Destroy(targetSoldier.gameObject);
        }
    }

    /// <summary>
    /// Kule altındaki menzil göstergesinin ölçeklenmesini, geçerli menzile göre ayarlar
    /// </summary>
    void UpdateRangeIndicator()
    {
        if (rangeIndicator != null)
        {
            float currentRange = GetCurrentRange();
            // Varsayalım rangeIndicator, merkezi (0,0) olan bir sprite; ölçek değeri menzilin iki katı (çap) olmalı
            rangeIndicator.transform.localScale = new Vector3(currentRange * 2.5f, 0.1006244f, currentRange * 2.5f);
        }
    }

    /// <summary>
    /// Editor’da seçiliyken menzili wire sphere ile gösterir
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, GetCurrentRange());
    }
}
