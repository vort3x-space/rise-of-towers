using System.Collections.Generic;
using UnityEngine;

public class Tank : MonoBehaviour
{
    [Header("Tank Özellikleri")]
    public bool isEnemy; // Düşman mı, oyuncu mu
    public Transform targetTower; // Hedef kule
    [SerializeField] private float _speed = 3f; // Tank hareket hızı (Soldier'dan farklı olabilir)
    [SerializeField] private int _damage = 20; // Tankın vereceği hasar (örneğin daha yüksek)
    [SerializeField] private List<Vector3> path = new List<Vector3>(); // Takip edilecek yol
    [SerializeField] private int currentIndex = 0; // Şu anki yol noktası

    /// <summary>
    /// Tankın yolunu ayarlar.
    /// </summary>
    public void SetPath(List<Vector3> pathPoints)
    {
        if (pathPoints == null || pathPoints.Count == 0)
        {
            Debug.LogWarning($"{gameObject.name} için yol noktaları boş! Tank yok ediliyor.");
            Destroy(gameObject);
            return;
        }
        path = new List<Vector3>(pathPoints);
        currentIndex = 0;
    }

    void Update()
    {
        if (path == null || path.Count == 0) return;
        MoveToNextPoint();
    }

    /// <summary>
    /// Tankı bir sonraki yol noktasına doğru hareket ettirir.
    /// </summary>
    private void MoveToNextPoint()
    {
        if (currentIndex < path.Count)
        {
            transform.position = Vector3.MoveTowards(transform.position, path[currentIndex], _speed * Time.deltaTime);
            if (Vector3.Distance(transform.position, path[currentIndex]) < 0.1f)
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
    /// Hedef kuleye ulaşıldığında hasar verme işlemini gerçekleştirir.
    /// </summary>
    private void OnTargetReached()
    {
        DealDamageToTower();
        Debug.Log($"{gameObject.name} hedefe ulaştı ve yok oldu!");
        Destroy(gameObject);
    }

    /// <summary>
    /// Hedef kuleye hasar verir veya iyileştirir (Soldiers'daki mantığa benzer şekilde).
    /// </summary>
    private void DealDamageToTower()
    {
        if (targetTower == null) return;
        TowersManager tower = targetTower.GetComponent<TowersManager>();
        if (tower == null) return;

        if (tower.originalFaction == Faction.Neutral && !tower._isCaptured)
        {
            tower.TakeDamage(_damage, !isEnemy);
            Debug.Log($"{gameObject.name} {targetTower.name} (Neutral) kulesine saldırdı! (-{_damage} HP)");
            return;
        }

        Faction tankFaction = isEnemy ? Faction.Enemy : Faction.Player;

        if (tower._isCaptured)
        {
            bool isFriendly = (tower.capturedByPlayer && tankFaction == Faction.Player) ||
                              (!tower.capturedByPlayer && tankFaction == Faction.Enemy);

            if (isFriendly)
            {
                tower.HealTower(_damage);
                Debug.Log($"{gameObject.name} (capture edilmiş - friendly) {targetTower.name} kulesini iyileştirdi! (+{_damage} HP)");
            }
            else
            {
                tower.TakeDamage(_damage, tankFaction == Faction.Player);
                Debug.Log($"{gameObject.name} (capture edilmiş - enemy) {targetTower.name} kulesine saldırdı! (-{_damage} HP)");
            }
        }
        else
        {
            if (tankFaction == tower.originalFaction)
            {
                tower.HealTower(_damage);
                Debug.Log($"{gameObject.name} {targetTower.name} kulesini iyileştirdi! (+{_damage} HP)");
            }
            else
            {
                tower.TakeDamage(_damage, tankFaction == Faction.Player);
                Debug.Log($"{gameObject.name} {targetTower.name} kulesine saldırdı! (-{_damage} HP)");
            }
        }
    }
}
