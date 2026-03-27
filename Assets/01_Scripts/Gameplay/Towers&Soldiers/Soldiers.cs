using System.Collections.Generic;
using UnityEngine;

public class Soldiers : MonoBehaviour
{
    [Header("Asker Özellikleri")]
    public bool isEnemy; // Askerin düşman olup olmadığını belirler
    public Transform targetTower; // Hedef kule referansı
    [SerializeField] private float _speed = 5f; // Askerin hareket hızı
    [SerializeField] private int _damage = 10; // Kuleye vereceği hasar miktarı
    [SerializeField] private List<Vector3> path = new(); // Askerin takip edeceği yol noktaları
    [SerializeField] private int currentIndex = 0; // Askerin takip ettiği mevcut yol noktası
    [SerializeField] private float _rotationSpeed = 10f; // Dönüş hızı

    private Animator animator;
    private bool isDying = false; // Dying durumunda hareketi durdurmak için

    /// <summary>
    /// Askerin takip edeceği yolu ayarlar.
    /// </summary>
    public void SetPath(List<Vector3> pathPoints)
    {
        if (pathPoints == null || pathPoints.Count == 0)
        {
            Debug.LogWarning($"{gameObject.name} için yol noktaları boş! Asker yok ediliyor.");
            Destroy(gameObject);
            return;
        }
        path = new List<Vector3>(pathPoints);
        currentIndex = 0;
    }

    void Start()
    {
        animator = GetComponent<Animator>();
        if (animator != null)
        {
            // Koşma animasyonunu başlatıyoruz.
            animator.SetBool("Running", true);
        }
    }

    void Update()
    {
        if (isDying) return;
        if (path == null || path.Count == 0) return;
        MoveToNextPoint();
    }

    /// <summary>
    /// Askeri bir sonraki yol noktasına doğru hareket ettirir ve o yöne dönmesini sağlar.
    /// </summary>
    private void MoveToNextPoint()
    {
        if (currentIndex < path.Count)
        {
            Vector3 targetPos = path[currentIndex];
            // Hedefe doğru yönü hesaplıyoruz.
            Vector3 direction = targetPos - transform.position;
            if (direction != Vector3.zero)
            {
                // Prefabınızın arka dönük gelme sorunu varsa, 180° ekleyerek düzeltiyoruz.
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                Quaternion desiredRotation = targetRotation * Quaternion.Euler(0, 0, 0);
                transform.rotation = Quaternion.Lerp(transform.rotation, desiredRotation, Time.deltaTime * _rotationSpeed);
            }
            // Hedef noktaya doğru ilerleme.
            transform.position = Vector3.MoveTowards(transform.position, targetPos, _speed * Time.deltaTime);
            if (Vector3.Distance(transform.position, targetPos) < 0.1f)
            {
                currentIndex++;
            }
        }
        else
        {
            OnTargetReached();
        }
    }

    /// <summary>
    /// Asker hedef kuleye ulaştığında çağrılır.
    /// </summary>
    private void OnTargetReached()
    {
        DealDamageToTower(); // Hedef kuleye hasar ver
        if (animator != null)
        {
            animator.SetBool("Running", false);
        }
        Debug.Log($"{gameObject.name} hedefe ulaştı ve yok oldu!");
        Destroy(gameObject);
    }

    /// <summary>
    /// Hedef kuleye ulaşıldığında, eğer kule dost ise iyileştirme, düşman ise hasar verme işlemini yapar.
    /// </summary>
    private void DealDamageToTower()
    {
        if (targetTower == null) return;
        TowersManager tower = targetTower.GetComponent<TowersManager>();
        if (tower == null) return;

        // Orijinal olarak Neutral ve capture edilmemişse, her zaman hasar ver.
        if (tower.originalFaction == Faction.Neutral && !tower._isCaptured)
        {
            tower.TakeDamage(_damage, !isEnemy); // Eğer isEnemy true ise, !isEnemy false
                                                 // Bu durumda düşmana hasar veriliyor.
        }
        else
        {
            Faction soldierFaction = isEnemy ? Faction.Enemy : Faction.Player;
            if (tower._isCaptured)
            {
                bool isFriendly = (tower.capturedByPlayer && soldierFaction == Faction.Player) ||
                                  (!tower.capturedByPlayer && soldierFaction == Faction.Enemy);
                if (isFriendly)
                {
                    tower.HealTower(_damage);
                }
                else
                {
                    tower.TakeDamage(_damage, soldierFaction == Faction.Player);
                }
            }
            else
            {
                if (soldierFaction == tower.originalFaction)
                {
                    tower.HealTower(_damage);
                }
                else
                {
                    tower.TakeDamage(_damage, soldierFaction == Faction.Player);
                }
            }
        }
    }

    /// <summary>
    /// Karşıt taraftan askerle çarpışma anında, her iki tarafın da dying animasyonunu tetikler.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        Soldiers otherSoldier = other.GetComponent<Soldiers>();
        if (otherSoldier != null && otherSoldier.isEnemy != this.isEnemy)
        {
            // Henüz dying durumunda olmayan askerler için dying animasyonunu tetikle.
            if (!isDying && !otherSoldier.isDying)
            {
                TriggerDyingAnimation();
                otherSoldier.TriggerDyingAnimation();
            }
        }
    }

    /// <summary>
    /// Dying animasyonunu tetikler ve belirli bir süre sonra askeri sahneden kaldırır.
    /// </summary>
    public void TriggerDyingAnimation()
    {
        isDying = true;
        if (animator != null)
        {
            animator.SetTrigger("Die");
            animator.SetBool("Running", false);
        }
        // Çarpışma sonrası tekrar tetiklenmeyi önlemek için collider'ı kapatıyoruz.
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }
        Destroy(gameObject, 2f);
    }
}
