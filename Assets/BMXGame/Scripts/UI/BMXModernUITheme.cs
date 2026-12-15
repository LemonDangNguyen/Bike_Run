using UnityEngine;
using UnityEngine.UI;

namespace BMXGame.UI
{
    /// <summary>
    /// High-DPI Anti-Aliased 9-Slice Vector UI Sprite & Design System Generator.
    /// Reproduces the exact Modern Dark-Glassmorphism + Neon-Border aesthetic from the Pro Portrait Mockups
    /// (zero sharp 1980s rectangles, smooth anti-aliased rounded corners, pills, circles, subtle gradients).
    /// </summary>
    public static class BMXModernUITheme
    {
        // --- Core Palette (Matched to Portrait Pro Mockup v2.0) ---
        public static readonly Color BgDeep = new Color(0.051f, 0.075f, 0.133f, 0.96f);        // #0D1322
        public static readonly Color CardSurface = new Color(0.078f, 0.114f, 0.192f, 0.94f);   // #141D31
        public static readonly Color CardDark = new Color(0.055f, 0.082f, 0.145f, 0.92f);      // #0E1525
        public static readonly Color CardGlass = new Color(0.082f, 0.122f, 0.210f, 0.78f);     // Translucent glass
        public static readonly Color BorderSubtle = new Color(0.180f, 0.255f, 0.390f, 0.85f);  // #2E4163
        public static readonly Color NavBarBg = new Color(0.043f, 0.063f, 0.114f, 0.98f);      // #0B101D

        public static readonly Color AccentCyan = new Color(0.118f, 0.784f, 1.000f, 1f);       // #1EC8FF
        public static readonly Color AccentBlue = new Color(0.176f, 0.494f, 0.980f, 1f);       // #2D7EFA
        public static readonly Color AccentEmerald = new Color(0.063f, 0.745f, 0.506f, 1f);    // #10BE81
        public static readonly Color AccentAmber = new Color(0.969f, 0.647f, 0.098f, 1f);      // #F7A519
        public static readonly Color AccentOrange = new Color(0.976f, 0.451f, 0.086f, 1f);     // #F97316
        public static readonly Color AccentPurple = new Color(0.569f, 0.278f, 0.965f, 1f);     // #9147F6
        public static readonly Color AccentPink = new Color(0.925f, 0.255f, 0.588f, 1f);       // #EC4196
        public static readonly Color AccentRed = new Color(0.937f, 0.267f, 0.267f, 1f);        // #EF4444

        public static readonly Color TextPrimary = new Color(0.965f, 0.976f, 0.996f, 1f);
        public static readonly Color TextSecondary = new Color(0.640f, 0.725f, 0.855f, 1f);
        public static readonly Color TextMuted = new Color(0.430f, 0.505f, 0.630f, 1f);

        private static Sprite _roundedCard;
        private static Sprite _roundedOutline;
        private static Sprite _pillFilled;
        private static Sprite _pillOutline;
        private static Sprite _circleFilled;
        private static Sprite _gradientButton;
        private static Sprite _feverGlowFrame;
        private static Font _cleanFont;

        public static Font CleanFont
        {
            get
            {
                if (_cleanFont != null) return _cleanFont;
                string[] candidates = { "Segoe UI", "Roboto", "Helvetica Neue", "Arial" };
                foreach (string fName in candidates)
                {
                    try
                    {
                        Font f = Font.CreateDynamicFontFromOSFont(fName, 28);
                        if (f != null) { _cleanFont = f; return _cleanFont; }
                    }
                    catch { }
                }
                _cleanFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _cleanFont;
            }
        }

        public static Sprite RoundedCard => _roundedCard != null ? _roundedCard : (_roundedCard = CreateRoundedRectSprite(128, 26f, 0f, false));
        public static Sprite RoundedOutline => _roundedOutline != null ? _roundedOutline : (_roundedOutline = CreateRoundedRectSprite(128, 26f, 3.2f, false));
        public static Sprite PillFilled => _pillFilled != null ? _pillFilled : (_pillFilled = CreateRoundedRectSprite(96, 46f, 0f, false));
        public static Sprite PillOutline => _pillOutline != null ? _pillOutline : (_pillOutline = CreateRoundedRectSprite(96, 46f, 3.0f, false));
        public static Sprite CircleFilled => _circleFilled != null ? _circleFilled : (_circleFilled = CreateCircleSprite(96));
        public static Sprite GradientButton => _gradientButton != null ? _gradientButton : (_gradientButton = CreateRoundedRectSprite(128, 26f, 0f, true));
        public static Sprite FeverGlowFrame => _feverGlowFrame != null ? _feverGlowFrame : (_feverGlowFrame = CreateFeverFrameSprite(256));

        /// <summary>
        /// Creates a modern glassmorphism card with rounded corners + crisp neon/subtle outline border.
        /// </summary>
        public static RectTransform CreateCard(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size,
            Color fillCol, Color borderCol, Vector2? anchor = null, Vector2? pivot = null, bool pill = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            if (anchor.HasValue) { rt.anchorMin = anchor.Value; rt.anchorMax = anchor.Value; }
            if (pivot.HasValue) rt.pivot = pivot.Value;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.sprite = pill ? PillFilled : RoundedCard;
            bg.type = Image.Type.Sliced;
            bg.color = fillCol;
            bg.raycastTarget = false;

            if (borderCol.a > 0.01f)
            {
                GameObject bd = new GameObject("Border");
                bd.transform.SetParent(rt, false);
                RectTransform brt = bd.AddComponent<RectTransform>();
                brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
                Image bImg = bd.AddComponent<Image>();
                bImg.sprite = pill ? PillOutline : RoundedOutline;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderCol;
                bImg.raycastTarget = false;
            }

            return rt;
        }

        public static Button CreateModernButton(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size,
            Color bgCol, Color borderCol, string label, int fontSize, UnityEngine.Events.UnityAction onClick,
            bool pill = false, TextAnchor align = TextAnchor.MiddleCenter, Color? textCol = null, Vector2? anchor = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            if (anchor.HasValue) { rt.anchorMin = anchor.Value; rt.anchorMax = anchor.Value; }
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = pill ? PillFilled : GradientButton;
            img.type = Image.Type.Sliced;
            img.color = bgCol;

            if (borderCol.a > 0.01f)
            {
                GameObject bd = new GameObject("Border");
                bd.transform.SetParent(rt, false);
                RectTransform brt = bd.AddComponent<RectTransform>();
                brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
                Image bImg = bd.AddComponent<Image>();
                bImg.sprite = pill ? PillOutline : RoundedOutline;
                bImg.type = Image.Type.Sliced;
                bImg.color = borderCol;
                bImg.raycastTarget = false;
            }

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.88f, 1f);
            cb.disabledColor = new Color(0.55f, 0.58f, 0.65f, 0.65f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);

            if (!string.IsNullOrEmpty(label))
            {
                CreateText("Label", rt, label, fontSize, align, textCol ?? TextPrimary, Vector2.zero, size - new Vector2(18f, 8f), true);
            }
            return btn;
        }

        public static Text CreateText(string name, RectTransform parent, string content, int fontSize, TextAnchor align,
            Color color, Vector2 anchoredPos, Vector2 size, bool bold = true, Vector2? anchor = null, Vector2? pivot = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            if (anchor.HasValue) { rt.anchorMin = anchor.Value; rt.anchorMax = anchor.Value; }
            if (pivot.HasValue) rt.pivot = pivot.Value;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.AddComponent<Text>();
            txt.font = CleanFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.lineSpacing = 1.15f;
            txt.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(0f, -2f);
            return txt;
        }

        public static Image CreateProgressBar(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size,
            Color trackCol, Color fillCol, float initialFill, out RectTransform fillPreviewRt, Color? previewCol = null)
        {
            RectTransform track = CreateCard(name, parent, anchoredPos, size, trackCol, new Color(1f, 1f, 1f, 0.08f), pill: true);

            fillPreviewRt = null;
            if (previewCol.HasValue)
            {
                GameObject pv = new GameObject("PreviewFill");
                pv.transform.SetParent(track, false);
                fillPreviewRt = pv.AddComponent<RectTransform>();
                fillPreviewRt.anchorMin = new Vector2(0f, 0f);
                fillPreviewRt.anchorMax = new Vector2(Mathf.Clamp01(initialFill + 0.06f), 1f);
                fillPreviewRt.offsetMin = new Vector2(3f, 3f);
                fillPreviewRt.offsetMax = new Vector2(-3f, -3f);
                Image pvImg = pv.AddComponent<Image>();
                pvImg.sprite = PillFilled;
                pvImg.type = Image.Type.Sliced;
                pvImg.color = previewCol.Value;
                pvImg.raycastTarget = false;
            }

            GameObject fl = new GameObject("Fill");
            fl.transform.SetParent(track, false);
            RectTransform frt = fl.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(Mathf.Clamp01(initialFill), 1f);
            frt.offsetMin = new Vector2(3f, 3f);
            frt.offsetMax = new Vector2(-3f, -3f);

            Image fillImg = fl.AddComponent<Image>();
            fillImg.sprite = PillFilled;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillCol;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        public static GameObject CreateRedDot(RectTransform parent, Vector2 anchoredPos, string badgeText = "!")
        {
            GameObject dot = new GameObject("RedDot");
            dot.transform.SetParent(parent, false);
            RectTransform rt = dot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(34f, 34f);

            Image img = dot.AddComponent<Image>();
            img.sprite = CircleFilled;
            img.color = AccentRed;
            img.raycastTarget = false;

            if (!string.IsNullOrEmpty(badgeText))
            {
                CreateText("DotTxt", rt, badgeText, 18, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(30f, 30f), true);
            }
            return dot;
        }

        // =========================================================================
        // ANTI-ALIASED PROCEDURAL 9-SLICE SPRITE GENERATORS (Crisp Vector Quality)
        // =========================================================================
        private static Sprite CreateRoundedRectSprite(int size, float radius, float strokeThickness, bool verticalGradient)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 2f);
            float innerHalf = half - r - 1f;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                float grad = verticalGradient ? Mathf.Lerp(0.84f, 1.08f, v) : 1.0f;
                float topGloss = (verticalGradient && v > 0.88f) ? Mathf.Lerp(0f, 0.14f, (v - 0.88f) / 0.12f) : 0f;

                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - innerHalf;
                    float py = Mathf.Abs(y + 0.5f - half) - innerHalf;
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - r;

                    float alpha;
                    if (strokeThickness > 0.01f)
                    {
                        // Smooth anti-aliased outline stroke
                        float outerA = Mathf.Clamp01(0.5f - dist);
                        float innerA = Mathf.Clamp01(0.5f - (dist + strokeThickness));
                        alpha = Mathf.Clamp01(outerA - innerA);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.5f - dist);
                    }

                    float lum = Mathf.Clamp01(grad + topGloss);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, alpha));
                }
            }
            tex.Apply();

            float b = Mathf.Min(r + 4f, half - 2f);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite CreateCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float r = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateFeverFrameSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                float ny = Mathf.Abs(((float)y / (size - 1)) * 2f - 1f);
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(((float)x / (size - 1)) * 2f - 1f);
                    float edge = Mathf.Max(nx, ny);
                    float glow = Mathf.Pow(Mathf.InverseLerp(0.76f, 1.0f, edge), 2.2f);
                    tex.SetPixel(x, y, new Color(1f, 0.55f, 0.12f, glow * 0.85f));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
