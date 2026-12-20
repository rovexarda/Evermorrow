using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The shop of the dusk camp. It sells help for the camp, not stronger stats for the player.
// Prices grow with every purchase and start over with a new run.
public class ShopMenu : MonoBehaviour
{
    [SerializeField] private DuskMenu duskMenu;
    [SerializeField] private TowerPlacer towerPlacer;
    [SerializeField] private GameObject shopWindow;

    [Header("Archer Tower")]
    [SerializeField] private int towerWood = 25;
    [SerializeField] private int towerGold = 30;
    [SerializeField] private int extraWood = 5;       // added after every purchase
    [SerializeField] private int extraGold = 3;
    [SerializeField] private Button buyButton;
    [SerializeField] private CanvasGroup buyLook;     // faded when there is not enough wood or gold
    [SerializeField] private TMP_Text woodPriceText;  // "4/25": what you have / what it costs
    [SerializeField] private TMP_Text goldPriceText;
    [SerializeField] private TMP_Text ownedText;      // "Ready to build: 1"

    [SerializeField] private Color enoughColor = new Color32(84, 56, 48, 255);
    [SerializeField] private Color missingColor = new Color32(190, 50, 46, 255);

    void Start() => shopWindow.SetActive(false);

    void Update()
    {
        if (shopWindow.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseShop();
    }

    // Called by the Shop button
    public void OpenShop()
    {
        GameAudio.Play(a => a.buttonClick);
        shopWindow.SetActive(true);
        Refresh();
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
        GameManager gm = GameManager.Instance;
        if (!CanBuy(gm)) return;

        gm.woodCount -= towerWood;
        gm.goldCount -= towerGold;
        towerWood += extraWood;
        towerGold += extraGold;
        towerPlacer.AddTower();

        GameAudio.Play(a => a.goldBreak);
        Refresh();
        duskMenu.RefreshCamp();
    }

    bool CanBuy(GameManager gm) => gm.woodCount >= towerWood && gm.goldCount >= towerGold;

    void Refresh()
    {
        GameManager gm = GameManager.Instance;
        ShowPrice(woodPriceText, gm.woodCount, towerWood);
        ShowPrice(goldPriceText, gm.goldCount, towerGold);
        ownedText.text = towerPlacer.TowersToBuild > 0 ? $"Ready to build: {towerPlacer.TowersToBuild}" : "After the camp, press B to build it";
        buyButton.interactable = CanBuy(gm);
        buyLook.alpha = buyButton.interactable ? 1f : 0.45f;
    }

    void ShowPrice(TMP_Text label, int have, int cost)
    {
        label.text = $"{have}/{cost}";
        label.color = have >= cost ? enoughColor : missingColor;
    }
}
