using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncu kulesinin saldırı mekanizmasını yöneten sınıf
/// Belirlenen zaman aralıklarında asker gönderimini kontrol eder
/// </summary>
public class PlayerTower : MonoBehaviour
{
    [Header("Saldırı Parametreleri")]
    [SerializeField] private LineDrawer _lineDrawer;
    [SerializeField] private float _playerAttackInterval = 10f;
    private float _timer = 0f;

    [SerializeField] private Transform _enemyTower;

    void Awake()
    {
        // Inspector’da atamadıysanız bile Find ile yakalayın
        if (_lineDrawer == null)
            _lineDrawer = FindObjectOfType<LineDrawer>();
    }

    void Update()
    {
        ManageAttackTimer();
    }

    private void ManageAttackTimer()
    {
        if (!CompareTag("PlayerTower"))
            return;

        // Hala null ise daha fazla devam etmeyelim
        if (_lineDrawer == null)
        {
            Debug.LogWarning("[PlayerTower] LineDrawer referansı atanmamış!");
            return;
        }

        _timer += Time.deltaTime;
        if (_timer < _playerAttackInterval) return;
        _timer = 0f;

        foreach (DrawnLine line in _lineDrawer.GetAllDrawnLines())
        {
            if (!line.isAuto && line.sourceTower == this.transform)
            {
                _lineDrawer.SpawnPlayerSoldiers(line.targetTower, line);
            }
        }
    }

}