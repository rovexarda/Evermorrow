using UnityEngine;
using UnityEngine.UI;

// The half clock that hangs from the top of the screen. The hand swings from the left to the right during a day or
// a night, the sun or the moon rides on it, and everything it has passed turns dark.
// It is drawn into a small texture, so the turning hand keeps the big pixels of the other pictures.
[RequireComponent(typeof(RawImage))]
public class HalfClock : MonoBehaviour
{
    [SerializeField] private Texture2D dayFace;       // these four need Read/Write in their import settings
    [SerializeField] private Texture2D nightFace;
    [SerializeField] private Texture2D sun;
    [SerializeField] private Texture2D moon;

    private const int FaceRadius = 40;
    private const int HandLength = 37;
    private const int TipLength = 8;
    private const float BallDistance = 22f;           // of the sun and the moon from the middle
    private const int Steps = 240;                    // positions of the hand

    private static readonly Color32 Ink = new Color32(22, 28, 46, 255);
    private static readonly Color32 HandColor = new Color32(255, 250, 235, 255);
    private static readonly Color32 TipColor = new Color32(216, 67, 74, 255);
    private static readonly Color32 HubColor = new Color32(210, 154, 58, 255);
    private static readonly Color32 HubLight = new Color32(242, 209, 92, 255);
    private static readonly Color32 PassedColor = new Color32(30, 22, 32, 255);

    private Texture2D picture;
    private Color32[] pixels, day, night, sunPixels, moonPixels;
    private int width, height, ballSize;
    private float middle;
    private int shownStep = -1;
    private bool shownNight;

    void Awake()
    {
        width = dayFace.width;
        height = dayFace.height;
        middle = (width - 1) / 2f;
        ballSize = sun.width;
        day = dayFace.GetPixels32();
        night = nightFace.GetPixels32();
        sunPixels = sun.GetPixels32();
        moonPixels = moon.GetPixels32();
        pixels = new Color32[day.Length];
        picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        GetComponent<RawImage>().texture = picture;
    }

    void OnDestroy() => Destroy(picture);

    // passed: how much of the day or night is over, 0 to 1
    public void Show(bool isNight, float passed)
    {
        int step = Mathf.RoundToInt(Mathf.Clamp01(passed) * Steps);
        if (step == shownStep && isNight == shownNight) return;
        shownStep = step;
        shownNight = isNight;

        (isNight ? night : day).CopyTo(pixels, 0);
        float angle = Mathf.PI * step / Steps;        // 0 = left, half = straight down, Pi = right
        DarkenPassed(angle);

        var direction = new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle));   // y goes down
        DrawLine(direction, 0, HandLength + 1, 2.1f, Ink);
        DrawLine(direction, 0, HandLength - TipLength, 1.1f, HandColor);
        DrawLine(direction, HandLength - TipLength, HandLength, 1.1f, TipColor);
        DrawBall(direction * BallDistance, isNight ? moonPixels : sunPixels);
        DrawHub();

        picture.SetPixels32(pixels);
        picture.Apply(false);
    }

    void DarkenPassed(float angle)
    {
        for (int y = 0; y <= FaceRadius; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = x - middle, dy = y + 0.5f;
                if (dx * dx + dy * dy > FaceRadius * FaceRadius || Mathf.Atan2(dy, -dx) > angle) continue;
                int i = Index(x, y);
                pixels[i] = Color32.Lerp(pixels[i], PassedColor, 0.78f);
            }
    }

    void DrawLine(Vector2 direction, float from, float to, float halfWidth, Color32 color)
    {
        for (int y = 0; y <= FaceRadius; y++)
            for (int x = 0; x < width; x++)
            {
                var point = new Vector2(x - middle, y + 0.5f);
                float along = Vector2.Dot(point, direction);
                float beside = Mathf.Abs(point.x * direction.y - point.y * direction.x);
                if (along >= from && along <= to && beside <= halfWidth && point.magnitude <= FaceRadius) pixels[Index(x, y)] = color;
            }
    }

    void DrawBall(Vector2 centre, Color32[] ball)
    {
        int left = Mathf.RoundToInt(middle + centre.x) - ballSize / 2, top = Mathf.RoundToInt(centre.y) - ballSize / 2;
        for (int y = 0; y < ballSize; y++)
            for (int x = 0; x < ballSize; x++)
            {
                Color32 color = ball[(ballSize - 1 - y) * ballSize + x];
                float dx = left + x - middle, dy = top + y + 0.5f;
                if (color.a > 0 && dy > 0f && dx * dx + dy * dy <= FaceRadius * FaceRadius) pixels[Index(left + x, top + y)] = color;
            }
    }

    void DrawHub()
    {
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < width; x++)
            {
                float distance = new Vector2(x - middle, y + 0.5f).magnitude;
                if (distance <= 6.2f) pixels[Index(x, y)] = distance > 4.8f ? Ink : distance > 2.6f ? HubColor : HubLight;
            }
    }

    // y counts from the top here, texture rows count from the bottom
    int Index(int x, int y) => (height - 1 - y) * width + x;
}
