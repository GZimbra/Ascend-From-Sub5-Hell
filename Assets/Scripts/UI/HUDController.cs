using System.Collections;
using Sub5Hell.Core;
using Sub5Hell.Items;
using Sub5Hell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Sub5Hell.UI
{
    /// <summary>
    /// Attach to the gameplay HUD Canvas. Updates HP, item slots, ammo dots, messages and hit shake.
    /// Text fields can be TextMeshProUGUI or legacy UI Text because values are assigned by reflection.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        private const float HudScale = 0.78f;

        [Header("HP")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Graphic sigmaPointsLabel;
        [SerializeField] private Image healthFill;
        [SerializeField] private RectTransform healthBarRoot;

        [Header("Items")]
        [SerializeField] private Image iceSlot;
        [SerializeField] private Image gwashaSlot;
        [SerializeField] private Image coconutSlot;
        [SerializeField] private Text itemChecklistLabel;
        [SerializeField] private Color emptySlotColor = new(0.13f, 0.10f, 0.08f, 0.88f);
        [SerializeField] private Color collectedSlotColor = new(1f, 0.58f, 0.16f, 1f);

        [Header("Ammo")]
        [SerializeField] private HammerThrow hammerThrow;
        [SerializeField] private Image[] hammerAmmoDots;
        [SerializeField] private Color ammoEmptyColor = new(0.18f, 0.12f, 0.10f, 0.9f);
        [SerializeField] private Color ammoReadyColor = new(1f, 0.80f, 0.42f, 1f);

        [Header("Message")]
        [SerializeField] private Graphic messageLabel;
        [SerializeField] private CanvasGroup messageGroup;
        [SerializeField] private float messageSeconds = 5.5f;
        [SerializeField] private string startMessage = "COLLECT THE 3 RELICS TO ASCEND TO GANDY'S HEAVEN.";

        private Coroutine messageRoutine;
        private Coroutine hpShakeRoutine;
        private bool subscribedToItems;
        private bool hasIce;
        private bool hasGwasha;
        private bool hasCoconut;
        private RectTransform horrorHudRoot;
        private Text ammoCounterLabel;
        private Text objectiveLabel;
        private Sprite ammoSprite;

        private void Awake()
        {
            if (playerHealth == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
                hammerThrow = player != null ? player.GetComponent<HammerThrow>() : hammerThrow;
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += OnHealthChanged;
                playerHealth.Damaged += OnDamaged;
            }

            if (hammerThrow != null)
            {
                hammerThrow.AmmoChanged += OnAmmoChanged;
            }

            if (ItemCollectionTracker.Instance != null)
            {
                SubscribeToItems();
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= OnHealthChanged;
                playerHealth.Damaged -= OnDamaged;
            }

            if (hammerThrow != null)
            {
                hammerThrow.AmmoChanged -= OnAmmoChanged;
            }

            if (ItemCollectionTracker.Instance != null)
            {
                ItemCollectionTracker.Instance.ItemCollected -= OnItemCollected;
                ItemCollectionTracker.Instance.AllItemsCollected -= OnAllItemsCollected;
            }

            subscribedToItems = false;
        }

        private void Start()
        {
            SubscribeToItems();
            EnsureItemChecklist();
            EnsureHorrorHudFrame();
            ApplyCompactScale();
            OnHealthChanged(playerHealth != null ? playerHealth.CurrentHealth : 100, playerHealth != null ? playerHealth.MaxHealth : 100);
            OnAmmoChanged(hammerThrow != null ? hammerThrow.Ammo : 5, hammerThrow != null ? hammerThrow.MaxAmmo : 5);
            SyncItemState();
            if (messageGroup != null)
            {
                messageGroup.alpha = 0f;
            }

            ShowMessage(startMessage);
        }

        private void SubscribeToItems()
        {
            if (subscribedToItems || ItemCollectionTracker.Instance == null)
            {
                return;
            }

            ItemCollectionTracker.Instance.ItemCollected += OnItemCollected;
            ItemCollectionTracker.Instance.AllItemsCollected += OnAllItemsCollected;
            subscribedToItems = true;
        }

        /// <summary>
        /// Shows a timed HUD message.
        /// </summary>
        public void ShowMessage(string text)
        {
            if (messageRoutine != null)
            {
                StopCoroutine(messageRoutine);
            }

            messageRoutine = StartCoroutine(MessageRoutine(text));
        }

        private void OnHealthChanged(int current, int max)
        {
            SetText(sigmaPointsLabel, $"HP {current}/{max}");
            if (healthFill != null)
            {
                float percent = max <= 0 ? 0f : current / (float)max;
                healthFill.fillAmount = percent;
                healthFill.color = percent < 0.32f
                    ? new Color(1f, 0.08f, 0.03f, 1f)
                    : new Color(1f, 0.70f, 0.22f, 1f);
            }

        }

        private void OnDamaged()
        {
            if (healthBarRoot == null)
            {
                return;
            }

            if (hpShakeRoutine != null)
            {
                StopCoroutine(hpShakeRoutine);
            }

            hpShakeRoutine = StartCoroutine(ShakeRoutine(healthBarRoot, 0.18f, 8f));
        }

        private void OnAmmoChanged(int current, int max)
        {
            if (hammerAmmoDots != null)
            {
                for (int i = 0; i < hammerAmmoDots.Length; i++)
                {
                    if (hammerAmmoDots[i] != null)
                    {
                        hammerAmmoDots[i].color = i < current ? ammoReadyColor : ammoEmptyColor;
                    }
                }
            }

            if (ammoCounterLabel != null)
            {
                ammoCounterLabel.text = $"MUNICAO {current}/{max}";
            }
        }

        private void OnItemCollected(ItemType item)
        {
            if (item == ItemType.PedacoDeGelo)
            {
                hasIce = true;
            }
            else if (item == ItemType.Gwasha)
            {
                hasGwasha = true;
            }
            else if (item == ItemType.AguaDeCoco)
            {
                hasCoconut = true;
            }

            RefreshItemMarkers();
        }

        private void OnAllItemsCollected()
        {
            ShowMessage("ALL 3 ARTIFACTS COLLECTED. THE EXIT IS UNLOCKED.");
        }

        private void SetSlot(Image slot, bool collected)
        {
            if (slot != null)
            {
                slot.color = collected ? collectedSlotColor : emptySlotColor;
            }
        }

        private void SyncItemState()
        {
            ItemCollectionTracker tracker = ItemCollectionTracker.Instance;
            hasIce = tracker != null && tracker.Has(ItemType.PedacoDeGelo);
            hasGwasha = tracker != null && tracker.Has(ItemType.Gwasha);
            hasCoconut = tracker != null && tracker.Has(ItemType.AguaDeCoco);
            RefreshItemMarkers();
        }

        private void RefreshItemMarkers()
        {
            SetSlot(iceSlot, hasIce);
            SetSlot(gwashaSlot, hasGwasha);
            SetSlot(coconutSlot, hasCoconut);

            if (itemChecklistLabel != null)
            {
                itemChecklistLabel.text =
                    $"ARTIFACTS\n{Mark(hasIce)} ICE\n{Mark(hasGwasha)} GWASHA\n{Mark(hasCoconut)} COCONUT WATER";
                itemChecklistLabel.color = hasIce && hasGwasha && hasCoconut
                    ? collectedSlotColor
                    : new Color(0.94f, 0.82f, 0.72f, 1f);
            }

            if (objectiveLabel != null)
            {
                objectiveLabel.text = hasIce && hasGwasha && hasCoconut
                    ? "EXIT UNLOCKED"
                    : "COLLECT THE 3 ARTIFACTS";
                objectiveLabel.color = hasIce && hasGwasha && hasCoconut
                    ? collectedSlotColor
                    : new Color(0.92f, 0.62f, 0.36f, 1f);
            }
        }

        private void EnsureItemChecklist()
        {
            if (itemChecklistLabel != null)
            {
                return;
            }

            GameObject labelObject = new("ItemChecklist");
            labelObject.transform.SetParent(transform, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-40f, -86f);
            rect.sizeDelta = new Vector2(340f, 150f);

            itemChecklistLabel = labelObject.AddComponent<Text>();
            itemChecklistLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            itemChecklistLabel.fontSize = 22;
            itemChecklistLabel.alignment = TextAnchor.UpperLeft;
            itemChecklistLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            itemChecklistLabel.verticalOverflow = VerticalWrapMode.Overflow;
            itemChecklistLabel.raycastTarget = false;
        }

        private void EnsureHorrorHudFrame()
        {
            if (horrorHudRoot != null || transform.Find("HorrorHudRoot") != null)
            {
                return;
            }

            GameObject rootObject = AddHudPanel("HorrorHudRoot", transform, new Vector2(-590f, 410f), new Vector2(480f, 138f), Color.white, transform.childCount);
            horrorHudRoot = rootObject.GetComponent<RectTransform>();
            horrorHudRoot.localScale = Vector3.one * HudScale;
            Image rootImage = rootObject.GetComponent<Image>();
            rootImage.sprite = CreateGradientSprite("HudRootGradient", new Color(0.018f, 0.013f, 0.010f, 0.96f), new Color(0.13f, 0.055f, 0.025f, 0.96f));
            AddHudPanel("HudOuterStroke", horrorHudRoot, Vector2.zero, new Vector2(492f, 150f), new Color(0.50f, 0.26f, 0.08f, 0.72f), 0);
            AddHudPanel("HudDivider", horrorHudRoot, new Vector2(-126f, 0f), new Vector2(2f, 104f), new Color(0.82f, 0.42f, 0.12f, 0.58f), 2);
            AddHudPanel("HudHotLine", horrorHudRoot, new Vector2(82f, 59f), new Vector2(282f, 2f), new Color(1f, 0.55f, 0.12f, 0.75f), 3);

            Image portraitFrame = AddHudPanel("PlayerFaceFrame", horrorHudRoot, new Vector2(-183f, 0f), new Vector2(104f, 104f), new Color(0.11f, 0.02f, 0.025f, 1f), 3).GetComponent<Image>();
            portraitFrame.sprite = CreateGradientSprite("PortraitFrameGradient", new Color(0.055f, 0.015f, 0.018f, 1f), new Color(0.2f, 0.04f, 0.045f, 1f));

            GameObject portraitObject = AddHudPanel("PlayerFace", horrorHudRoot, new Vector2(-183f, 0f), new Vector2(82f, 82f), Color.white, 4);
            Image portrait = portraitObject.GetComponent<Image>();
            portrait.sprite = GetPlayerPortraitSprite();
            portrait.preserveAspect = true;
            portrait.color = Color.white;

            if (sigmaPointsLabel is Text hpText)
            {
                hpText.transform.SetParent(horrorHudRoot, false);
                hpText.rectTransform.anchoredPosition = new Vector2(80f, 34f);
                hpText.rectTransform.sizeDelta = new Vector2(270f, 30f);
                hpText.fontSize = 22;
                hpText.alignment = TextAnchor.MiddleLeft;
                hpText.color = new Color(1f, 0.78f, 0.42f, 1f);
            }

            if (healthBarRoot != null)
            {
                healthBarRoot.SetParent(horrorHudRoot, false);
                healthBarRoot.anchoredPosition = new Vector2(82f, -9f);
                healthBarRoot.sizeDelta = new Vector2(282f, 22f);
                Image healthBackground = healthBarRoot.GetComponent<Image>();
                if (healthBackground != null)
                {
                    healthBackground.color = new Color(0.035f, 0.012f, 0.014f, 1f);
                    healthBackground.sprite = CreateGradientSprite("HealthBackGradient", new Color(0.020f, 0.014f, 0.010f, 1f), new Color(0.10f, 0.045f, 0.020f, 1f));
                }

                if (healthFill != null)
                {
                    healthFill.rectTransform.anchorMin = new Vector2(0f, 0f);
                    healthFill.rectTransform.anchorMax = new Vector2(1f, 1f);
                    healthFill.rectTransform.sizeDelta = Vector2.zero;
                    healthFill.sprite = CreateGradientSprite("HealthFillGradient", new Color(0.75f, 0.08f, 0.02f, 1f), new Color(1f, 0.70f, 0.16f, 1f));
                }
            }

            if (itemChecklistLabel is Text checklistText)
            {
                GameObject checklistFrame = AddHudPanel("ItemListFrame", transform, new Vector2(630f, 382f), new Vector2(350f, 162f), Color.white, transform.childCount);
                RectTransform checklistFrameRect = checklistFrame.GetComponent<RectTransform>();
                checklistFrameRect.localScale = Vector3.one * HudScale;
                checklistFrame.GetComponent<Image>().sprite = CreateGradientSprite("ItemListGradient", new Color(0.018f, 0.014f, 0.010f, 0.94f), new Color(0.11f, 0.052f, 0.025f, 0.94f));
                AddHudPanel("ItemListStroke", checklistFrameRect, Vector2.zero, new Vector2(362f, 174f), new Color(0.50f, 0.26f, 0.08f, 0.78f), 0);
                objectiveLabel = CreateHudText("ObjectiveLabel", checklistFrameRect, "COLLECT THE 3 ARTIFACTS", 16, new Vector2(8f, 54f), new Vector2(290f, 24f), TextAnchor.MiddleLeft);

                checklistText.transform.SetParent(checklistFrameRect, false);
                checklistText.fontSize = 19;
                checklistText.alignment = TextAnchor.UpperLeft;
                checklistText.horizontalOverflow = HorizontalWrapMode.Wrap;
                RectTransform checklistRect = checklistText.rectTransform;
                checklistRect.anchoredPosition = new Vector2(4f, -18f);
                checklistRect.sizeDelta = new Vector2(304f, 106f);
                checklistText.color = new Color(0.94f, 0.82f, 0.72f, 1f);
            }

            HideLegacyItemSlots();

            GameObject ammoFrame = AddHudPanel("AmmoFrame", transform, new Vector2(-610f, -434f), new Vector2(396f, 78f), Color.white, transform.childCount);
            RectTransform ammoFrameRect = ammoFrame.GetComponent<RectTransform>();
            ammoFrameRect.localScale = Vector3.one * HudScale;
            ammoFrame.GetComponent<Image>().sprite = CreateGradientSprite("AmmoFrameGradient", new Color(0.018f, 0.014f, 0.010f, 0.94f), new Color(0.11f, 0.052f, 0.025f, 0.94f));
            AddHudPanel("AmmoFrameStroke", ammoFrameRect, Vector2.zero, new Vector2(408f, 90f), new Color(0.50f, 0.26f, 0.08f, 0.78f), 0);
            ammoCounterLabel = CreateHudText("AmmoCounter", ammoFrameRect, "MUNICAO 0/0", 20, new Vector2(-105f, 20f), new Vector2(190f, 28f), TextAnchor.MiddleLeft);

            ammoSprite = CreateAmmoSprite();
            EnsureAmmoDots(ammoFrameRect);
            for (int i = 0; i < hammerAmmoDots.Length; i++)
            {
                if (hammerAmmoDots[i] == null)
                {
                    continue;
                }

                hammerAmmoDots[i].transform.SetParent(ammoFrameRect, false);
                RectTransform dotRect = hammerAmmoDots[i].rectTransform;
                dotRect.anchoredPosition = new Vector2(-126f + i * 26f, -18f);
                dotRect.sizeDelta = new Vector2(15f, 26f);
                hammerAmmoDots[i].sprite = ammoSprite;
                hammerAmmoDots[i].preserveAspect = true;
            }
        }

        private void ApplyCompactScale()
        {
            RectTransform minimap = transform.Find("Minimap") as RectTransform;
            if (minimap != null)
            {
                minimap.localScale = Vector3.one * HudScale;
            }

            if (messageLabel is Text messageText)
            {
                messageText.fontSize = 24;
                messageText.rectTransform.sizeDelta = new Vector2(680f, 52f);
            }
        }

        private void EnsureAmmoDots(RectTransform ammoFrameRect)
        {
            if (hammerAmmoDots != null && hammerAmmoDots.Length > 0)
            {
                return;
            }

            int maxAmmo = hammerThrow != null ? hammerThrow.MaxAmmo : 12;
            hammerAmmoDots = new Image[maxAmmo];
            for (int i = 0; i < hammerAmmoDots.Length; i++)
            {
                hammerAmmoDots[i] = AddHudPanel($"HammerAmmo_{i}", ammoFrameRect, Vector2.zero, new Vector2(18f, 30f), ammoReadyColor, ammoFrameRect.childCount).GetComponent<Image>();
            }
        }

        private void HideLegacyItemSlots()
        {
            if (iceSlot != null)
            {
                iceSlot.gameObject.SetActive(false);
            }

            if (gwashaSlot != null)
            {
                gwashaSlot.gameObject.SetActive(false);
            }

            if (coconutSlot != null)
            {
                coconutSlot.gameObject.SetActive(false);
            }
        }

        private Sprite GetPlayerSprite()
        {
            SpriteRenderer renderer = playerHealth != null
                ? playerHealth.GetComponentInChildren<SpriteRenderer>()
                : null;
            return renderer != null ? renderer.sprite : CreateBlockSprite("FallbackPlayerFace", Color.white, Color.red);
        }

        private Sprite GetPlayerPortraitSprite()
        {
            Sprite portrait = Resources.Load<Sprite>("Sprites/davidgandy_ui_portrait");
            return portrait != null ? portrait : GetPlayerSprite();
        }

        private Text CreateHudText(string name, Transform parent, string value, int fontSize, Vector2 position, Vector2 size, TextAnchor alignment)
        {
            GameObject textObject = new(name);
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = textObject.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = new Color(0.94f, 0.82f, 0.72f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject AddHudPanel(string name, Transform parent, Vector2 position, Vector2 size, Color color, int siblingOffset)
        {
            GameObject panel = new(name);
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = panel.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            panel.transform.SetSiblingIndex(Mathf.Clamp(siblingOffset, 0, parent.childCount - 1));
            return panel;
        }

        private static Sprite CreateBlockSprite(string name, Color body, Color border)
        {
            Texture2D texture = new(16, 16, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int x = 0; x < texture.width; x++)
            {
                for (int y = 0; y < texture.height; y++)
                {
                    bool edge = x < 2 || y < 2 || x > texture.width - 3 || y > texture.height - 3;
                    texture.SetPixel(x, y, edge ? border : body);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateGradientSprite(string name, Color left, Color right)
        {
            Texture2D texture = new(32, 8, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int x = 0; x < texture.width; x++)
            {
                Color color = Color.Lerp(left, right, x / (float)(texture.width - 1));
                for (int y = 0; y < texture.height; y++)
                {
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateAmmoSprite()
        {
            Texture2D texture = new(8, 16, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int x = 0; x < texture.width; x++)
            {
                for (int y = 0; y < texture.height; y++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            Color shell = Color.white;
            for (int y = 1; y < 15; y++)
            {
                int inset = y > 11 ? y - 11 : 0;
                for (int x = 1 + inset; x < 7 - inset; x++)
                {
                    texture.SetPixel(x, y, shell);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            sprite.name = "HudAmmo";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static string Mark(bool collected)
        {
            return collected ? "[OK]" : "[--]";
        }

        private IEnumerator MessageRoutine(string text)
        {
            SetText(messageLabel, text);
            if (messageGroup == null)
            {
                yield break;
            }

            messageGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(messageSeconds);
            float elapsed = 0f;
            while (elapsed < 0.3f)
            {
                elapsed += Time.unscaledDeltaTime;
                messageGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / 0.3f);
                yield return null;
            }

            messageGroup.alpha = 0f;
        }

        private static IEnumerator ShakeRoutine(RectTransform target, float duration, float amplitude)
        {
            Vector2 origin = target.anchoredPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                target.anchoredPosition = origin + Random.insideUnitCircle * amplitude;
                yield return null;
            }

            target.anchoredPosition = origin;
        }

        private static void SetText(Graphic textGraphic, string value)
        {
            if (textGraphic == null)
            {
                return;
            }

            System.Reflection.PropertyInfo property = textGraphic.GetType().GetProperty("text");
            property?.SetValue(textGraphic, value);
        }
    }
}
