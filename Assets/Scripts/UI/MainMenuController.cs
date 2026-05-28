using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sub5Hell.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string FallbackGameSceneName = "GameScene";
        private const string MenuBackgroundResource = "Sprites/main_menu_background";
        private const string MenuMusicResource = "Audio/menu";
        private const string ButtonClickResource = "Audio/button_click";
        private const float ButtonClickVolume = 0.75f;

        private readonly List<RectTransform> fogParticles = new();
        private readonly List<Image> fogImages = new();

        private CanvasGroup titleGroup;
        private RectTransform titleRoot;
        private RectTransform redGlitchText;
        private RectTransform cyanGlitchText;
        private Image titleBackLight;
        private Image fadeOverlay;
        private Image clickFlash;
        private RectTransform dripRoot;
        private GameObject creditsPage;
        private AudioClip buttonClickClip;
        private AudioSource buttonClickSource;
        private float lastButtonClickSoundTime = -1f;
        private string gameSceneName = FallbackGameSceneName;

        private void Awake()
        {
            gameSceneName = DetectGameSceneName();
            EnsureAmbientAudio();
            EnsureButtonClickAudio();
            BuildMenu();
        }

        private void OnEnable()
        {
            StartCoroutine(TitleFlickerRoutine());
            StartCoroutine(BackgroundMotionRoutine());
        }

        public void Play()
        {
            StartCoroutine(PlayRoutine());
        }

        public void Credits()
        {
            if (creditsPage == null)
            {
                return;
            }

            bool nextState = !creditsPage.activeSelf;
            creditsPage.SetActive(nextState);
            PlayButtonClickSound();
            StartCoroutine(FlashRoutine(nextState ? new Color(0.75f, 0.02f, 0.01f, 0.32f) : new Color(0f, 0f, 0f, 0.25f)));
        }

        public void Quit()
        {
            StartCoroutine(QuitRoutine());
        }

        private void BuildMenu()
        {
            GameObject canvasObject = new("MainMenuCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            AddPanel("BlackBackplate", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), new Color(0.004f, 0.003f, 0.003f, 1f), 0);

            Image background = AddPanel("MenuHallwayBackground", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), Color.white, 1).GetComponent<Image>();
            background.sprite = LoadMenuBackgroundSprite();

            AddPanel("TopCrushShadow", canvasRect, new Vector2(0f, 430f), new Vector2(1920f, 340f), new Color(0f, 0f, 0f, 0.72f), 2);
            AddPanel("BottomCrushShadow", canvasRect, new Vector2(0f, -430f), new Vector2(1920f, 360f), new Color(0f, 0f, 0f, 0.82f), 3);
            AddPanel("LeftWallShadow", canvasRect, new Vector2(-780f, 0f), new Vector2(520f, 1080f), new Color(0f, 0f, 0f, 0.55f), 4);
            AddPanel("RightWallShadow", canvasRect, new Vector2(780f, 0f), new Vector2(520f, 1080f), new Color(0f, 0f, 0f, 0.55f), 5);
            AddPanel("ScanlineOverlay", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), new Color(0f, 0f, 0f, 0.18f), 6).GetComponent<Image>().sprite = CreateScanlineSprite();

            BuildFog(canvasRect);
            BuildTitle(canvasRect);
            BuildButtons(canvasRect);

            clickFlash = AddPanel("BloodClickFlash", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), Color.clear, 40).GetComponent<Image>();
            fadeOverlay = AddPanel("FadeToBlack", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), Color.clear, 50).GetComponent<Image>();
        }

        private void BuildTitle(RectTransform parent)
        {
            titleRoot = AddPanel("TitleRoot", parent, new Vector2(0f, 265f), new Vector2(1320f, 230f), Color.clear, 20).GetComponent<RectTransform>();
            titleGroup = titleRoot.gameObject.AddComponent<CanvasGroup>();

            titleBackLight = AddPanel("TitleBackLight", titleRoot, Vector2.zero, new Vector2(1140f, 120f), new Color(0.6f, 0.02f, 0.01f, 0.16f), 0).GetComponent<Image>();
            titleBackLight.sprite = CreateSoftDiscSprite("TitleBackLightSprite", new Color(0.65f, 0.02f, 0.01f, 0.30f));

            Text title = AddText("TitleText", titleRoot, "ASCEND FROM SUB5 HELL", 108, new Color(0.72f, 0.015f, 0.01f, 1f), Vector2.zero, new Vector2(1320f, 150f), TextAnchor.MiddleCenter, 2);
            title.fontStyle = FontStyle.Bold;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 64;
            title.resizeTextMaxSize = 108;

            Text red = AddText("TitleRedGlitch", titleRoot, "ASCEND FROM SUB5 HELL", 108, new Color(1f, 0f, 0f, 0.42f), new Vector2(8f, -3f), new Vector2(1320f, 150f), TextAnchor.MiddleCenter, 3);
            Text cyan = AddText("TitleColdGhost", titleRoot, "ASCEND FROM SUB5 HELL", 108, new Color(0.28f, 0.38f, 0.42f, 0.26f), new Vector2(-7f, 3f), new Vector2(1320f, 150f), TextAnchor.MiddleCenter, 1);
            red.fontStyle = FontStyle.Bold;
            cyan.fontStyle = FontStyle.Bold;
            redGlitchText = red.rectTransform;
            cyanGlitchText = cyan.rectTransform;

        }

        private void BuildButtons(RectTransform parent)
        {
            GameObject panel = AddPanel("MenuPanel", parent, new Vector2(0f, -130f), new Vector2(470f, 330f), Color.white, 22);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            Image panelImage = panel.GetComponent<Image>();
            panelImage.sprite = CreateGradientSprite("MainMenuPanelGradient", new Color(0.012f, 0.009f, 0.007f, 0.94f), new Color(0.12f, 0.028f, 0.020f, 0.94f));

            AddPanel("MenuTopCut", panelRect, new Vector2(0f, 137f), new Vector2(380f, 3f), new Color(0.75f, 0.05f, 0.02f, 0.75f), 1);
            AddPanel("MenuBottomCut", panelRect, new Vector2(0f, -137f), new Vector2(380f, 2f), new Color(0.32f, 0.18f, 0.08f, 0.70f), 2);

            Button play = CreateMenuButton(panelRect, "PlayButton", "PLAY", new Vector2(0f, 78f));
            Button credits = CreateMenuButton(panelRect, "CreditsButton", "CREDITS", new Vector2(0f, 0f));
            Button quit = CreateMenuButton(panelRect, "QuitButton", "QUIT", new Vector2(0f, -78f));
            play.onClick.AddListener(Play);
            credits.onClick.AddListener(Credits);
            quit.onClick.AddListener(Quit);

            creditsPage = BuildCreditsPage(parent);
            dripRoot = AddPanel("BloodDrips", parent, Vector2.zero, new Vector2(1920f, 1080f), Color.clear, 24).GetComponent<RectTransform>();
        }

        private GameObject BuildCreditsPage(RectTransform parent)
        {
            GameObject page = AddPanel("CreditsPage", parent, new Vector2(620f, -130f), new Vector2(500f, 360f), new Color(0.010f, 0.006f, 0.005f, 0.94f), 23);
            RectTransform pageRect = page.GetComponent<RectTransform>();
            Image image = page.GetComponent<Image>();
            image.sprite = CreateGradientSprite("CreditsPageGradient", new Color(0.012f, 0.006f, 0.004f, 0.96f), new Color(0.13f, 0.018f, 0.012f, 0.96f));

            AddPanel("CreditsTopLine", pageRect, new Vector2(0f, 148f), new Vector2(400f, 3f), new Color(0.85f, 0.04f, 0.02f, 0.82f), 1);
            AddPanel("CreditsBottomLine", pageRect, new Vector2(0f, -148f), new Vector2(400f, 2f), new Color(0.42f, 0.18f, 0.06f, 0.74f), 2);

            Text title = AddText("CreditsTitle", pageRect, "CREDITS", 34, new Color(0.92f, 0.12f, 0.08f, 1f), new Vector2(0f, 102f), new Vector2(420f, 48f), TextAnchor.MiddleCenter, 3);
            title.fontStyle = FontStyle.Bold;

            Text names = AddText(
                "CreditsNames",
                pageRect,
                "Gabriel Zimbra\nLevy Poeys\nLuis Silva\nMateus Correa\nGuilherme Seixas",
                27,
                new Color(0.82f, 0.70f, 0.58f, 1f),
                new Vector2(0f, -20f),
                new Vector2(420f, 190f),
                TextAnchor.MiddleCenter,
                3);
            names.lineSpacing = 1.22f;
            names.fontStyle = FontStyle.Bold;

            Text hint = AddText("CreditsHint", pageRect, "CLICK CREDITS TO CLOSE", 16, new Color(0.48f, 0.38f, 0.30f, 1f), new Vector2(0f, -122f), new Vector2(420f, 32f), TextAnchor.MiddleCenter, 3);
            hint.fontStyle = FontStyle.Italic;
            page.SetActive(false);
            return page;
        }

        private Button CreateMenuButton(RectTransform parent, string name, string label, Vector2 position)
        {
            GameObject buttonObject = AddPanel(name, parent, position, new Vector2(300f, 62f), new Color(0.060f, 0.047f, 0.040f, 1f), parent.childCount);
            Image image = buttonObject.GetComponent<Image>();
            image.sprite = CreateGradientSprite(name + "Gradient", new Color(0.030f, 0.021f, 0.018f, 1f), new Color(0.15f, 0.025f, 0.018f, 1f));
            image.color = Color.white;
            image.raycastTarget = true;
            Button button = buttonObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            Text text = AddText(name + "Text", buttonObject.GetComponent<RectTransform>(), label, 30, new Color(0.78f, 0.66f, 0.52f, 1f), Vector2.zero, new Vector2(300f, 62f), TextAnchor.MiddleCenter, 1);
            text.fontStyle = FontStyle.Bold;
            MainMenuButtonFeedback feedback = buttonObject.AddComponent<MainMenuButtonFeedback>();
            feedback.Configure(text, image, this);
            return button;
        }

        private void BuildFog(RectTransform parent)
        {
            Sprite fogSprite = CreateSoftDiscSprite("MenuFogSprite", new Color(0.46f, 0.43f, 0.38f, 0.18f));
            Sprite bloodSprite = CreateSoftDiscSprite("MenuBloodMote", new Color(0.45f, 0.01f, 0.008f, 0.32f));
            for (int i = 0; i < 34; i++)
            {
                bool blood = i % 5 == 0;
                float size = blood ? Random.Range(10f, 28f) : Random.Range(95f, 260f);
                Image particle = AddPanel(blood ? "BloodParticle" : "FogParticle", parent, new Vector2(Random.Range(-980f, 980f), Random.Range(-520f, 520f)), new Vector2(size, size), Color.white, 8 + i).GetComponent<Image>();
                particle.sprite = blood ? bloodSprite : fogSprite;
                particle.color = blood ? new Color(0.45f, 0.01f, 0.008f, Random.Range(0.10f, 0.30f)) : new Color(0.34f, 0.32f, 0.28f, Random.Range(0.025f, 0.095f));
                fogParticles.Add(particle.rectTransform);
                fogImages.Add(particle);
            }
        }

        internal void TriggerButtonClickEffect(RectTransform source)
        {
            PlayButtonClickSound();
            StartCoroutine(FlashRoutine(new Color(0.80f, 0.01f, 0.005f, 0.34f)));
            if (source != null && dripRoot != null)
            {
                StartCoroutine(BloodDripRoutine(source.position));
            }
        }

        private IEnumerator PlayRoutine()
        {
            PlayButtonClickSound();
            TriggerButtonClickEffect(null);
            yield return FadeRoutine(0f, 1f, 0.55f);
            SceneManager.LoadScene(gameSceneName);
        }

        private IEnumerator QuitRoutine()
        {
            PlayButtonClickSound();
            TriggerButtonClickEffect(null);
            yield return FadeRoutine(0f, 1f, 0.35f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator TitleFlickerRoutine()
        {
            while (enabled)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 2.1f) * 0.018f;
                if (titleRoot != null)
                {
                    titleRoot.localScale = Vector3.one * pulse;
                }

                if (titleGroup != null)
                {
                    titleGroup.alpha = Random.Range(0.62f, 1f);
                }

                if (titleBackLight != null)
                {
                    Color color = titleBackLight.color;
                    color.a = Random.Range(0.10f, 0.28f);
                    titleBackLight.color = color;
                }

                if (redGlitchText != null)
                {
                    redGlitchText.anchoredPosition = new Vector2(Random.Range(3f, 12f), Random.Range(-5f, 4f));
                }

                if (cyanGlitchText != null)
                {
                    cyanGlitchText.anchoredPosition = new Vector2(Random.Range(-10f, -2f), Random.Range(-3f, 5f));
                }

                yield return new WaitForSecondsRealtime(Random.Range(0.045f, 0.17f));
            }
        }

        private IEnumerator BackgroundMotionRoutine()
        {
            while (enabled)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < fogParticles.Count; i++)
                {
                    RectTransform particle = fogParticles[i];
                    if (particle == null)
                    {
                        continue;
                    }

                    float speed = i % 5 == 0 ? 16f : 7f;
                    Vector2 pos = particle.anchoredPosition;
                    pos.x += speed * dt;
                    pos.y += Mathf.Sin(Time.unscaledTime * 0.5f + i) * dt * 9f;
                    if (pos.x > 1050f)
                    {
                        pos.x = -1050f;
                        pos.y = Random.Range(-520f, 520f);
                    }

                    particle.anchoredPosition = pos;
                    if (fogImages[i] != null)
                    {
                        Color color = fogImages[i].color;
                        color.a *= Random.Range(0.985f, 1.018f);
                        color.a = Mathf.Clamp(color.a, i % 5 == 0 ? 0.08f : 0.02f, i % 5 == 0 ? 0.35f : 0.12f);
                        fogImages[i].color = color;
                    }
                }

                yield return null;
            }
        }

        private IEnumerator BloodDripRoutine(Vector3 sourceScreenPosition)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dripRoot, sourceScreenPosition, null, out Vector2 localPosition);
            for (int i = 0; i < 5; i++)
            {
                Image drip = AddPanel("BloodDrip", dripRoot, localPosition + new Vector2(Random.Range(-110f, 110f), Random.Range(-12f, 14f)), new Vector2(Random.Range(5f, 12f), Random.Range(38f, 90f)), new Color(0.55f, 0.005f, 0.002f, 0.72f), dripRoot.childCount).GetComponent<Image>();
                StartCoroutine(FallAndFade(drip.rectTransform, drip));
            }

            yield return null;
        }

        private static IEnumerator FallAndFade(RectTransform rect, Image image)
        {
            float elapsed = 0f;
            Vector2 start = rect.anchoredPosition;
            while (elapsed < 0.9f)
            {
                elapsed += Time.unscaledDeltaTime;
                rect.anchoredPosition = start + Vector2.down * (elapsed * 125f);
                Color color = image.color;
                color.a = Mathf.Lerp(0.72f, 0f, elapsed / 0.9f);
                image.color = color;
                yield return null;
            }

            Destroy(rect.gameObject);
        }

        private IEnumerator FlashRoutine(Color color)
        {
            if (clickFlash == null)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < 0.22f)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Lerp(color.a, 0f, elapsed / 0.22f);
                clickFlash.color = color;
                yield return null;
            }

            clickFlash.color = Color.clear;
        }

        private IEnumerator FadeRoutine(float from, float to, float duration)
        {
            if (fadeOverlay == null)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(from, to, duration <= 0f ? 1f : elapsed / duration);
                fadeOverlay.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }

            fadeOverlay.color = new Color(0f, 0f, 0f, to);
        }

        private void EnsureAmbientAudio()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>(MenuMusicResource) ?? CreateAmbientLoop();
            source.loop = true;
            source.volume = 0.45f;
            source.spatialBlend = 0f;
            source.Play();
        }

        private void EnsureButtonClickAudio()
        {
            buttonClickClip = Resources.Load<AudioClip>(ButtonClickResource);
            if (buttonClickClip == null)
            {
                return;
            }

            buttonClickSource = gameObject.AddComponent<AudioSource>();
            buttonClickSource.playOnAwake = false;
            buttonClickSource.loop = false;
            buttonClickSource.spatialBlend = 0f;
        }

        private void PlayButtonClickSound()
        {
            if (buttonClickClip == null || buttonClickSource == null)
            {
                return;
            }

            if (Time.unscaledTime - lastButtonClickSoundTime < 0.08f)
            {
                return;
            }

            lastButtonClickSoundTime = Time.unscaledTime;
            buttonClickSource.PlayOneShot(buttonClickClip, ButtonClickVolume);
        }

        private static AudioClip CreateAmbientLoop()
        {
            const int sampleRate = 22050;
            const int lengthSeconds = 3;
            float[] samples = new float[sampleRate * lengthSeconds];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float hum = Mathf.Sin(t * 42f) * 0.08f + Mathf.Sin(t * 87f) * 0.035f;
                float pulse = Mathf.Sin(t * 2.4f) * 0.025f;
                samples[i] = hum + pulse;
            }

            AudioClip clip = AudioClip.Create("MainMenuProceduralAmbient", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static string DetectGameSceneName()
        {
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string name = Path.GetFileNameWithoutExtension(path);
                if (string.Equals(name, FallbackGameSceneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return name;
                }
            }

            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string name = Path.GetFileNameWithoutExtension(path);
                if (!string.IsNullOrWhiteSpace(name) && name.Contains("Game"))
                {
                    return name;
                }
            }

            return FallbackGameSceneName;
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static GameObject AddPanel(string name, Transform parent, Vector2 position, Vector2 size, Color color, int siblingIndex)
        {
            GameObject panel = new(name);
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = panel.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            panel.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
            return panel;
        }

        private static Text AddText(string name, Transform parent, string value, int fontSize, Color color, Vector2 position, Vector2 size, TextAnchor alignment, int siblingIndex)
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
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            textObject.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));
            return text;
        }

        private static Sprite CreateBackgroundSprite()
        {
            Texture2D texture = new(320, 180, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    float nx = x / 319f;
                    float ny = y / 179f;
                    float center = Mathf.Abs(nx - 0.5f);
                    float corridor = Mathf.Clamp01(1f - center * 2.85f);
                    float floorGlow = Mathf.Clamp01(1f - Mathf.Abs(ny - 0.18f) * 4.4f) * corridor;
                    float lamp = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.50f, 0.64f)) * 9.2f);
                    float noise = Mathf.PerlinNoise(x * 0.072f, y * 0.088f) * 0.13f;
                    Color color = Color.Lerp(new Color(0.004f, 0.003f, 0.003f), new Color(0.12f, 0.105f, 0.083f), floorGlow + lamp * 0.62f + noise);

                    bool wallRib = Mathf.Abs(center - (0.18f + ny * 0.20f)) < 0.006f && ny > 0.10f && ny < 0.90f;
                    bool tileCut = ny < 0.32f && (x + Mathf.RoundToInt(y * 2.1f)) % 23 == 0;
                    bool bloodSmear = ny < 0.36f && Mathf.Abs(nx - 0.47f - Mathf.Sin(y * 0.09f) * 0.03f) < 0.012f;
                    if (wallRib || tileCut)
                    {
                        color = Color.Lerp(color, new Color(0.28f, 0.25f, 0.21f), 0.45f);
                    }

                    if (bloodSmear)
                    {
                        color = Color.Lerp(color, new Color(0.50f, 0.015f, 0.01f), 0.72f);
                    }

                    float vignette = Mathf.Clamp01(center * 1.78f + Mathf.Abs(ny - 0.5f) * 0.82f);
                    texture.SetPixel(x, y, Color.Lerp(color, Color.black, vignette));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite LoadMenuBackgroundSprite()
        {
            return Resources.Load<Sprite>(MenuBackgroundResource) ?? CreateBackgroundSprite();
        }

        private static Sprite CreateScanlineSprite()
        {
            Texture2D texture = new(4, 8, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    texture.SetPixel(x, y, y % 2 == 0 ? new Color(0f, 0f, 0f, 0.36f) : Color.clear);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = "MainMenuScanlines";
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
                Color color = Color.Lerp(left, right, x / 31f);
                for (int y = 0; y < texture.height; y++)
                {
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 32f);
            sprite.name = name;
            return sprite;
        }

        private static Sprite CreateSoftDiscSprite(string name, Color color)
        {
            Texture2D texture = new(64, 64, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            Vector2 center = new(31.5f, 31.5f);
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / 31.5f;
                    Color pixel = color;
                    pixel.a *= Mathf.Clamp01(1f - distance);
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 32f);
            sprite.name = name;
            return sprite;
        }
    }

    public sealed class MainMenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        private Text label;
        private Image background;
        private MainMenuController controller;
        private RectTransform rect;
        private Vector2 basePosition;
        private Vector3 baseScale;
        private Coroutine hoverRoutine;

        public void Configure(Text buttonLabel, Image buttonBackground, MainMenuController owner)
        {
            label = buttonLabel;
            background = buttonBackground;
            controller = owner;
            rect = transform as RectTransform;
            basePosition = rect != null ? rect.anchoredPosition : Vector2.zero;
            baseScale = rect != null ? rect.localScale : Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            StartHover(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            StartHover(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            controller?.TriggerButtonClickEffect(rect);
        }

        private void StartHover(bool hover)
        {
            if (hoverRoutine != null)
            {
                StopCoroutine(hoverRoutine);
            }

            hoverRoutine = StartCoroutine(HoverRoutine(hover));
        }

        private IEnumerator HoverRoutine(bool hover)
        {
            Color labelStart = label != null ? label.color : Color.white;
            Color labelTarget = hover ? new Color(1f, 0.06f, 0.02f, 1f) : new Color(0.78f, 0.66f, 0.52f, 1f);
            Color bgStart = background != null ? background.color : Color.white;
            Color bgTarget = hover ? new Color(0.18f, 0.018f, 0.012f, 1f) : new Color(1f, 1f, 1f, 1f);
            Vector3 targetScale = hover ? baseScale * 1.055f : baseScale;
            float elapsed = 0f;

            while (elapsed < 0.18f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / 0.18f;
                if (label != null)
                {
                    label.color = Color.Lerp(labelStart, labelTarget, t);
                }

                if (background != null)
                {
                    background.color = Color.Lerp(bgStart, bgTarget, t);
                }

                if (rect != null)
                {
                    rect.localScale = Vector3.Lerp(rect.localScale, targetScale, t);
                    rect.anchoredPosition = hover ? basePosition + Random.insideUnitCircle * 2.2f : Vector2.Lerp(rect.anchoredPosition, basePosition, t);
                }

                yield return null;
            }

            if (rect != null)
            {
                rect.anchoredPosition = basePosition;
                rect.localScale = targetScale;
            }
        }
    }
}
