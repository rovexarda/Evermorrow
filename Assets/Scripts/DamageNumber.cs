using UnityEngine;

// The number that pops up over an enemy when it is hit. Can be turned off in the settings.
public class DamageNumber : MonoBehaviour
{
    private const string EnabledKey = "DamageNumbers";
    private const float Life = 0.75f;
    private const float DigitWidth = 12f / 64f;   // the dark rims of two digits overlap

    private static readonly Color Normal = Color.white;
    private static readonly Color Strong = new Color(1f, 0.82f, 0.3f);
    private static readonly Color Small = new Color(0.8f, 0.86f, 0.9f);

    private SpriteRenderer[] digits;
    private Vector3 start;
    private float age, drift, size;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(EnabledKey, 1) == 1;
        set => PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
    }

    // Sword and ability hits are big (gold from 45 damage on); arrows and embers stay small
    public static void Spawn(int damage, Vector2 position, DamageSource source)
    {
        if (!Enabled || damage <= 0) return;
        Sprite[] sheet = SpriteBits.Sheet("Fx/DamageDigits");
        if (sheet.Length < 10) return;

        var number = new GameObject("DamageNumber").AddComponent<DamageNumber>();
        bool minor = source == DamageSource.Arrow || source == DamageSource.Burn;
        Color color = minor ? Small : damage >= 45 ? Strong : Normal;
        number.size = minor ? 0.75f : damage >= 45 ? 1.35f : 1.1f;
        number.drift = Random.Range(-0.3f, 0.3f);
        number.start = (Vector3)position + new Vector3(number.drift, 0f);

        string text = damage.ToString();
        number.digits = new SpriteRenderer[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            var digit = new GameObject("Digit").AddComponent<SpriteRenderer>();
            digit.transform.SetParent(number.transform, false);
            digit.transform.localPosition = new Vector3((i - (text.Length - 1) / 2f) * DigitWidth, 0f);
            digit.sprite = sheet[text[i] - '0'];
            digit.color = color;
            Fx.Layer(digit, 20 + i);
            number.digits[i] = digit;
        }
        number.Update();
    }

    // Pops up big, rises, slows down and fades
    void Update()
    {
        age += Time.deltaTime;
        if (age >= Life) { Destroy(gameObject); return; }

        float t = age / Life;
        transform.position = start + new Vector3(drift * t, 0.75f * (1f - (1f - t) * (1f - t)));
        transform.localScale = Vector3.one * (size * Mathf.Lerp(1.5f, 1f, age / 0.12f));
        float alpha = Mathf.Clamp01((1f - t) / 0.35f);
        foreach (SpriteRenderer digit in digits)
        {
            Color c = digit.color;
            c.a = alpha;
            digit.color = c;
        }
    }
}
