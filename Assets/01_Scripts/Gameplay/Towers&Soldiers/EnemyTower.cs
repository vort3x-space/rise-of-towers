using UnityEngine;

/// <summary>
/// Düşman kulesinin saldırı mekanizmasını yöneten sınıf
/// Belirli zaman aralıklarında asker gönderimini kontrol eder
/// </summary>
public class EnemyTower : MonoBehaviour
{
    [Header("Saldırı Parametreleri")]
    [SerializeField] private LineDrawer _lineDrawer; // Düşmanın çizgi ve asker gönderme sistemi
    [SerializeField] private float _enemyAttackInterval = 10f; // Saldırı aralığı (saniye)
    [SerializeField] private float _timer = 0f;

    void Update()
    {
        ManageAttackTimer();
    }

    /// <summary>
    /// Saldırı zamanlayıcısını yönetir ve belirlenen sürede saldırıyı tetikler
    /// </summary>
    private void ManageAttackTimer()
    {
        // Sadece "EnemyTower" veya "YellowEnemyTower" tag’li kuleler saldıracak
        if (!(gameObject.CompareTag("EnemyTower") || gameObject.CompareTag("YellowEnemyTower")))
            return;

        // Eğer kule capture edilmişse (PlayerTower olduysa) saldırma
        var tm = GetComponent<TowersManager>();
        if (tm != null && tm._isCaptured)
            return;

        _timer += Time.deltaTime;
        if (_timer < _enemyAttackInterval)
            return;
        _timer = 0f;

        // Eğer oyuncudan gelen bir manuel yol varsa karşı saldırı, yoksa otomatik saldırı
        bool hasManual = _lineDrawer
            .GetAllDrawnLines()
            .Exists(l => !l.isAuto && l.targetTower == this.transform);

        if (hasManual)
            _lineDrawer.EnemyAttack();
        else
            _lineDrawer.AutoEnemyAttack(this.transform);
    }

}