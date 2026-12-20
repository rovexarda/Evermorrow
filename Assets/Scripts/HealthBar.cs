using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text label;          // optional
    [SerializeField] private float drainSpeed = 1.5f; // full bars per second

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        float target = (float)gm.currentHealth / gm.maxHealth;
        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, drainSpeed * Time.deltaTime);

        if (label != null) label.text = Mathf.Max(0, gm.currentHealth).ToString();
    }

    [ContextMenu("Test Damage 20")]
    void TestDamage() => GameManager.Instance.TakeDamage(20);
}