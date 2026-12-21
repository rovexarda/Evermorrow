using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The shop of the dusk camp. It sells help for the camp, not stronger stats for the player.
// Buying a tower opens the placement screen at once; it is paid when it is built, so cancelling is free.
// Prices grow with every purchase and start over with a new run.
public class ShopMenu : MonoBehaviour
{
    [SerializeField] private DuskMenu duskMenu;
    [SerializeField] private TowerPlacer towerPlacer;
    [SerializeField] private GameObject shopWindow;

    [Header("Archer Tower")]
    [SerializeField] private int towerWood = 25;
    [SerializeField] private int towerGold = 30;
    [SerializeField] private float priceGrowth = 1.5f;   // the next tower costs this many times more, rounded up
    [SerializeField] private Button buyButton;
    [SerializeField] private CanvasGroup buyLook;     // faded when there is not enough wood or gold
    [SerializeField] private TMP_Text woodPriceText;  // "4/25": what you have / what it costs
    [SerializeField] private TMP_Text goldPriceText;

    [SerializeField] private Color enoughColor = new Color32(84, 56, 48, 255);
    [SerializeField] private Color missingColor = new Color32(190, 50, 46, 255);

    private int openedFrame;

    void Start() => shopWindow.SetActive(false);

    void Update()
    {
        // not with the same key press that cancelled the placement
        if (shopWindow.activeSelf && Time.frameCount != openedFrame && Input.GetKeyDown(KeyCode.Escape)) CloseShop();
    }

    // Called by the Shop button
    public void OpenShop()
    {
        GameAudio.Play(a => a.buttonClick);
        ShowShop();
    }

    // Called by the close button of the shop
    public void CloseShop()
    {
        GameAudio.Play(a => a.buttonClick);
        shopWindow.SetActive(false);
    }

    // Called by the Buy button
    public void BuyTower()
    {
        if (!CanBuy(GameManager.Instance)) return;

        GameAudio.Play(a => a.buttonClick);
        shopWindow.SetActive(false);
        duskMenu.ShowCamp(false);
        towerPlacer.Begin(OnPlacementDone);
    }

    void OnPlacementDone(bool built)
    {
        if (built)
        {
            GameManager gm = GameManager.Instance;
            gm.woodCount -= towerWood;
            gm.goldCount -= towerGold;
            float growth = Perks.Has(PerkId.MasterBuilder) ? 1.3f : priceGrowth;
            towerWood = Mathf.CeilToInt(towerWood * growth);
            towerGold = Mathf.CeilToInt(towerGold * growth);
            GameAudio.Play(a => a.goldBreak);
        }

        duskMenu.ShowCamp(true);
        ShowShop();
    }

    void ShowShop()
    {
        openedFrame = Time.frameCount;
        shopWindow.SetActive(true);

        GameManager gm = GameManager.Instance;
        ShowPrice(woodPriceText, gm.woodCount, towerWood);
        ShowPrice(goldPriceText, gm.goldCount, towerGold);
        buyButton.interactable = CanBuy(gm);
        buyLook.alpha = buyButton.interactable ? 1f : 0.45f;
    }

    bool CanBuy(GameManager gm) => gm.woodCount >= towerWood && gm.goldCount >= towerGold;

    void ShowPrice(TMP_Text label, int have, int cost)
    {
        label.text = $"{have}/{cost}";
        label.color = have >= cost ? enoughColor : missingColor;
    }
}
