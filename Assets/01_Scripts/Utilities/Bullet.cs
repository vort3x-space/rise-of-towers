using UnityEngine;

/// <summary>
/// Mermi hareketini ve hedefe çarptığında askeri yok etme işlemini yönetir
/// </summary>
public class Bullet : MonoBehaviour
{
    [Tooltip("Mermi hızı")]
    public float speed = 10f;

    // Hedef askeri referansı
    private Soldiers target;

    /// <summary>
    /// Mermiye hedef askeri atar
    /// </summary>
    /// <param name="targetSoldier">Hedef askeri</param>
    public void SetTarget(Soldiers targetSoldier)
    {
        target = targetSoldier;
    }

    void Update()
    {
        if (target != null)
        {
            // Mermiyi hedefe doğru hareket ettir
            transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);

            // Hedefe yeterince yaklaştıysa çarpışma gerçekleşsin
            if (Vector3.Distance(transform.position, target.transform.position) < 0.1f)
            {
                // İsteğe bağlı olarak hedefe hasar verebilir veya direkt yok edebilirsiniz
                Destroy(target.gameObject);
                Destroy(gameObject);
            }
        }
        else
        {
            // Hedef yoksa mermi sahneden kaldırılır
            Destroy(gameObject);
        }
    }
}
