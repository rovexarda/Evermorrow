using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class Sheep : MonoBehaviour
{
    [SerializeField] private int health = 3;   // knife hits needed
    [SerializeField] private GameObject deathEffect;

    [Header("Meat")]
    [SerializeField, Range(0f, 1f)] private float twoMeatChance = 0.2f;
    [SerializeField, Range(0f, 1f)] private float threeMeatChance = 0.05f;   // otherwise 1 meat

    private SpriteRenderer spriteRenderer;

    // Runs when the component is added in the Editor
    void Reset()
    {
        var area = GetComponent<CircleCollider2D>();
        area.isTrigger = true;                 // the player can still walk through
        area.offset = new Vector2(0f, 0.35f);
        area.radius = 0.5f;
    }

    void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

    public void TakeHit(Vector2 attackerPosition)
    {
        if (health <= 0) return;

        health--;
        if (health > 0) GameAudio.Play(a => a.sheepHit);
        else
        {
            GameAudio.Play(a => a.sheepDie);
            if (GameManager.Instance != null) GameManager.Instance.CollectResource("Meat", RollMeat() + 2 * Perks.Rank(PerkId.ButchersHaul));
        }

        StopAllCoroutines();
        StartCoroutine(health > 0 ? Flash() : Die());

        if (health > 0) GetComponent<SheepMovement>().FleeFrom(attackerPosition);
    }

    int RollMeat()
    {
        float roll = Random.value;
        if (roll < threeMeatChance) return 3;
        return roll < threeMeatChance + twoMeatChance ? 2 : 1;
    }

    IEnumerator Flash()
    {
        spriteRenderer.color = new Color(1f, 0.4f, 0.4f);
        yield return new WaitForSeconds(0.12f);
        spriteRenderer.color = Color.white;
    }

    IEnumerator Die()
    {
        spriteRenderer.color = new Color(1f, 0.4f, 0.4f);

        if (deathEffect != null)
        {
            GameObject effect = Instantiate(deathEffect, transform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        yield return new WaitForSeconds(0.1f);   // vanish while the cloud covers the sheep
        Destroy(gameObject);
    }
}
