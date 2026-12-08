using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;
    public static bool KalkanAcik = false;

    [Header("Hareket Ayarlarý")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Oyun Alaný Sýnýrlarý")]
    [SerializeField] private Vector2 minSinir = new Vector2(-16f, -18f);
    [SerializeField] private Vector2 maxSinir = new Vector2(16f, 18f);

    [Header("Kýlýç Saldýrý ve Kombo Ayarlarý")]
    [SerializeField] private int birinciVurusHasari = 20;
    [SerializeField] private int ikinciVurusHasari = 35;
    [SerializeField] private float saldiriEnerjiBedeli = 10f;
    [SerializeField] private float komboZamanPenceresi = 0.85f;
    [SerializeField] private float vuruslarArasiMinSure = 0.25f;
    [SerializeField] private float saldiriMenzili = 1.1f;
    [SerializeField] private float saldiriMesafesi = 0.8f;

    [Header("Saldýrý Aný Yavaþlama Ayarlarý")]
    [Range(0f, 1f)]
    [SerializeField] private float saldiriHizCarpani = 0.35f;
    [SerializeField] private float saldiriYavaslamaSuresi = 0.35f;

    [Header("Kalkan (Guard) Ayarlarý")]
    [Range(0f, 1f)]
    [SerializeField] private float kalkanHizCarpani = 0.4f;
    [SerializeField] private float kalkanEnerjiTuketimi = 15f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Vector2 hareketYonu;

    private int komboAdimi = 0;
    private float sonSaldiriZamani = -10f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        KalkanAcik = false;
    }

    void Update()
    {
        hareketYonu.x = Input.GetAxisRaw("Horizontal");
        hareketYonu.y = Input.GetAxisRaw("Vertical");
        hareketYonu = hareketYonu.normalized;

        bool saldiriAktif = (Time.time - sonSaldiriZamani) < saldiriYavaslamaSuresi;

        // Sað týk basýlý tutulduðu sürece kalkaný aktif tut
        if (Input.GetMouseButton(1) && !saldiriAktif)
        {
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.mevcutEnerji > 1f)
                {
                    KalkanAcik = true;
                    GameManager.Instance.mevcutEnerji -= kalkanEnerjiTuketimi * Time.deltaTime;
                }
                else
                {
                    KalkanAcik = false;
                }
            }
            else
            {
                KalkanAcik = true;
            }
        }
        else
        {
            KalkanAcik = false;
        }

        // Hem saldýrý anýnda hem de kalkan açýkken karakterin yönünü kilitle
        if (!saldiriAktif && !KalkanAcik)
        {
            if (hareketYonu.x > 0)
                spriteRenderer.flipX = false;
            else if (hareketYonu.x < 0)
                spriteRenderer.flipX = true;
        }

        bool kosuyorMu = hareketYonu.sqrMagnitude > 0.01f;
        animator.SetBool("isGuarding", KalkanAcik);
        animator.SetBool("isRunning", kosuyorMu && !KalkanAcik);

        if (KalkanAcik)
        {
            komboAdimi = 0;
            return;
        }

        if (komboAdimi > 0 && (Time.time - sonSaldiriZamani) > komboZamanPenceresi)
        {
            komboAdimi = 0;
        }

        if (Input.GetMouseButtonDown(0))
        {
            SaldiriYap();
        }
    }

    void FixedUpdate()
    {
        bool saldiriAktif = (Time.time - sonSaldiriZamani) < saldiriYavaslamaSuresi;

        float guncelHiz = moveSpeed;
        if (KalkanAcik)
            guncelHiz = moveSpeed * kalkanHizCarpani;
        else if (saldiriAktif)
            guncelHiz = moveSpeed * saldiriHizCarpani;

        Vector2 yeniKonum = rb.position + hareketYonu * guncelHiz * Time.fixedDeltaTime;
        yeniKonum.x = Mathf.Clamp(yeniKonum.x, minSinir.x, maxSinir.x);
        yeniKonum.y = Mathf.Clamp(yeniKonum.y, minSinir.y, maxSinir.y);
        rb.MovePosition(yeniKonum);
    }

    // Saldýrganýn konumuna göre darbenin ön taraftan gelip gelmediðini kontrol eder
    public bool KalkanEngellediMi(Vector2 saldirganKonumu)
    {
        if (!KalkanAcik) return false;

        Vector2 fark = saldirganKonumu - (Vector2)transform.position;
        if (fark.sqrMagnitude < 0.001f) return true;

        // Karakterin baktýðý yön vektörü (flipX false ise saða, true ise sola bakar)
        Vector2 bakisYonu = spriteRenderer.flipX ? Vector2.left : Vector2.right;

        // Nokta çarpýmý > 0 ise saldýrgan karakterin baktýðý ön yarý kürededir
        return Vector2.Dot(bakisYonu, fark.normalized) > 0f;
    }

    private void SaldiriYap()
    {
        if (Time.time - sonSaldiriZamani < vuruslarArasiMinSure) return;

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.mevcutEnerji < saldiriEnerjiBedeli)
            {
                Debug.Log("Yetersiz Enerji! Dinlenmen gerekiyor.");
                return;
            }
            GameManager.Instance.mevcutEnerji -= saldiriEnerjiBedeli;
        }

        sonSaldiriZamani = Time.time;

        if (komboAdimi == 0)
        {
            komboAdimi = 1;
            animator.ResetTrigger("Attack2");
            animator.SetTrigger("Attack1");
            VurusAlaniniKontrolEt(birinciVurusHasari);
        }
        else if (komboAdimi == 1)
        {
            komboAdimi = 0;
            animator.ResetTrigger("Attack1");
            animator.SetTrigger("Attack2");
            VurusAlaniniKontrolEt(ikinciVurusHasari);
        }
    }

    private void VurusAlaniniKontrolEt(int hasar)
    {
        float yonCarpani = spriteRenderer.flipX ? -1f : 1f;
        Vector2 vurusMerkezi = (Vector2)transform.position + new Vector2(yonCarpani * saldiriMesafesi, 0f);

        Collider2D[] vurulanNesneler = Physics2D.OverlapCircleAll(vurusMerkezi, saldiriMenzili);

        foreach (Collider2D nesne in vurulanNesneler)
        {
            if (nesne.CompareTag("Enemy"))
            {
                Debug.Log(nesne.name + " hedefine " + hasar + " kýlýç hasarý verildi!");
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        float yonCarpani = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        Vector2 vurusMerkezi = (Vector2)transform.position + new Vector2(yonCarpani * saldiriMesafesi, 0f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(vurusMerkezi, saldiriMenzili);
    }
}