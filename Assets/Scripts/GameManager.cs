using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Çift Kaynak Yönetimi (Görev 2)")]
    public int maxCan = 100;
    public int mevcutCan = 100;
    public float maxEnerji = 100f;
    public float mevcutEnerji = 100f;

    [Header("Toplanan Malzemeler")]
    public int odunSayisi = 0;
    public int altinSayisi = 0;

    [Header("3 Aþamalý Görev Zinciri (Görev 6)")]
    public int aktifGorevAdimi = 1;
    public int gerekenOdun = 3;
    public int gerekenAltin = 2;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        GorevDurumunuYazdir();
    }

    void Update()
    {
        if (mevcutEnerji < maxEnerji)
        {
            mevcutEnerji += 10f * Time.deltaTime;
            mevcutEnerji = Mathf.Clamp(mevcutEnerji, 0f, maxEnerji);
        }
    }

    public void KaynakTopla(string tur, int miktar)
    {
        if (tur == "Odun") odunSayisi += miktar;
        else if (tur == "Altin") altinSayisi += miktar;
        else if (tur == "Et")
        {
            mevcutCan = Mathf.Min(mevcutCan + miktar, maxCan);
            Debug.Log("Et yendi! Mevcut Can: " + mevcutCan);
            return;
        }

        Debug.Log($"Toplandý -> Odun: {odunSayisi}/{gerekenOdun}, Altýn: {altinSayisi}/{gerekenAltin}");

        if (aktifGorevAdimi == 1 && odunSayisi >= gerekenOdun && altinSayisi >= gerekenAltin)
        {
            aktifGorevAdimi = 2;
            GorevDurumunuYazdir();
        }
    }

    // Düþman saldýrýlarý ve oklar gibi yönü belli olan hasarlar için
    public void HasarAl(int hasar, Vector2 saldirganKonumu)
    {
        if (PlayerController.Instance != null && PlayerController.Instance.KalkanEngellediMi(saldirganKonumu))
        {
            hasar = Mathf.RoundToInt(hasar * 0.2f); // Ön cepheden gelen hasarýn %80'ini engelle
            mevcutEnerji = Mathf.Max(0f, mevcutEnerji - 10f);
            Debug.Log("Kalkanla ön taraftan engellendi! Alýnan hafif hasar: " + hasar);
        }
        else if (PlayerController.KalkanAcik)
        {
            Debug.Log("Arkadan darbe aldýn! Kalkan korumadý, tam hasar: " + hasar);
        }

        CaniAzalt(hasar);
    }

    // Yer ateþi gibi yönsüz çevresel hasarlar için
    public void HasarAl(int hasar)
    {
        CaniAzalt(hasar);
    }

    private void CaniAzalt(int hasar)
    {
        mevcutCan -= hasar;
        Debug.Log("Kalan Can: " + mevcutCan);

        if (mevcutCan <= 0)
        {
            Debug.Log("Can sýfýrlandý! Sahne yeniden baþlatýlýyor...");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public bool KuleyiAktiflestir()
    {
        if (aktifGorevAdimi < 2)
        {
            Debug.Log("Kilitli! Önce 1. görevi (3 Odun, 2 Altýn) tamamlamalýsýn.");
            return false;
        }

        if (aktifGorevAdimi == 2)
        {
            aktifGorevAdimi = 3;
            GorevDurumunuYazdir();
            return true;
        }
        return false;
    }

    public void KaleyeUlas()
    {
        if (aktifGorevAdimi < 3)
        {
            Debug.Log("Kale kapýsý kilitli! Önce gözetleme kulesini aktifleþtir.");
            return;
        }

        Debug.Log("TEBRÝKLER! Tüm görevler tamamlandý ve kaleye ulaþtýn!");
    }

    private void GorevDurumunuYazdir()
    {
        string[] gorevMetinleri = {
            "GÖREV 1: Çevreden 3 Odun ve 2 Altýn topla.",
            "GÖREV 2: Gözetleme Kulesine (Tower) gidip mekanizmayý aktifleþtir.",
            "GÖREV 3: Açýlan Kale (Castle) kapýsýna ulaþ!"
        };

        for (int i = 0; i < gorevMetinleri.Length; i++)
        {
            if (i + 1 == aktifGorevAdimi)
                Debug.Log(">> AKTÝF " + gorevMetinleri[i]);
        }
    }
}