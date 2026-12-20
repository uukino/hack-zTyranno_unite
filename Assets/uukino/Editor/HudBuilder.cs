using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Uukino.UI;

namespace Uukino.EditorTools
{
    /// <summary>
    /// UI.unity の Canvas「UI」の下にバトルHUDを組み立てる。
    /// メニュー uukino/Build Battle HUD から何度でも作り直せる（Canvas直下の子は削除して再生成）。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HudBuilder
    {
        const string ScenePath = "Assets/uukino/Scene/UI.unity";

        static Font font;
        static Sprite roundSprite, knobSprite;

        static readonly Color Panel = new Color(0.05f, 0.04f, 0.12f, 0.72f);
        static readonly Color BarBack = new Color(0.08f, 0.08f, 0.1f, 0.9f);
        static readonly Color Yellow = new Color(1f, 0.86f, 0.15f);
        static readonly Color Red = new Color(0.93f, 0.2f, 0.24f);
        static readonly Color Orange = new Color(1f, 0.6f, 0.1f);
        static readonly Color Cyan = new Color(0.25f, 0.75f, 1f);

        [MenuItem("uukino/Build Battle HUD")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }

            InitResources();

            var canvasGo = GameObject.Find("UI");
            if (canvasGo == null || !canvasGo.TryGetComponent(out Canvas canvas))
            {
                Debug.LogError("Canvas 'UI' が見つかりません");
                return;
            }
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasGo.transform;
            for (int i = root.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.GetChild(i).gameObject);

            var hud = canvasGo.GetComponent<HudController>();
            if (!hud) hud = canvasGo.AddComponent<HudController>();

            BuildLife(root, hud);
            BuildTime(root, hud);
            BuildStock(root, hud);
            BuildCombo(root, hud);
            BuildComments(root, hud);
            BuildWeapon(root, hud);
            BuildSkill(root, hud);

            EditorUtility.SetDirty(hud);
            EditorSceneManager.MarkSceneDirty(canvasGo.scene);
            EditorSceneManager.SaveScene(canvasGo.scene);
            Debug.Log("Battle HUD を生成しました");
        }

        // ---------------- 各パーツ ----------------

        // 左上: 体力
        static void BuildLife(Transform root, HudController hud)
        {
            var g = Rect("Life", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(560, 120));

            var heart = Text("Heart", g, "♥", 96, Red, TextAnchor.MiddleCenter, FontStyle.Normal);
            Place(heart.rectTransform, new Vector2(0, 1), new Vector2(0, 8), new Vector2(100, 100));

            var label = Text("Label", g, "HP", 36, Color.white, TextAnchor.LowerLeft, FontStyle.BoldAndItalic);
            Place(label.rectTransform, new Vector2(0, 1), new Vector2(110, -4), new Vector2(70, 50));

            hud.hpText = Text("Value", g, "<size=34>85</size>/100", 26, Color.white, TextAnchor.LowerLeft, FontStyle.BoldAndItalic);
            Place(hud.hpText.rectTransform, new Vector2(0, 1), new Vector2(170, -4), new Vector2(260, 50));

            hud.hpFill = Bar("HPBar", g, new Vector2(105, -62), new Vector2(420, 30), new Color(0.27f, 0.88f, 0.35f));
            HudController.SetBar(hud.hpFill, 0.85f);
        }

        // 上中央: タイマー / スコア / LIVE
        static void BuildTime(Transform root, HudController hud)
        {
            var g = Rect("Time", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(680, 230));

            var timerBg = Image("TimerPanel", g, roundSprite, Panel, Vector2.zero, new Vector2(240, 96));
            Place(timerBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(240, 96));
            var tLabel = Text("Label", timerBg.transform, "TIME", 20, Yellow, TextAnchor.UpperCenter, FontStyle.BoldAndItalic);
            Place(tLabel.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(200, 28));
            hud.timerText = Text("Value", timerBg.transform, "03:00", 60, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            Place(hud.timerText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(240, 72));

            var scoreBg = Image("ScorePanel", g, roundSprite, Panel, Vector2.zero, Vector2.zero);
            Place(scoreBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -104), new Vector2(560, 64));
            Row(scoreBg.gameObject, 14);
            Text("ScoreLabel", scoreBg.transform, "SCORE", 32, Yellow, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            hud.scoreText = Text("ScoreValue", scoreBg.transform, "12,450", 42, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            Text("Separator", scoreBg.transform, "  |  ", 42, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Text("KOLabel", scoreBg.transform, "K.O.", 32, Red, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            hud.koText = Text("KOValue", scoreBg.transform, "128", 42, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);

            // LIVE バッジと観客数
            var audience = Rect("Audience", g, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(560, 40));
            Row(audience.gameObject, 12);
            var live = Image("LiveBadge", audience, roundSprite, Red, Vector2.zero, Vector2.zero);
            var liveLayout = live.gameObject.AddComponent<LayoutElement>();
            liveLayout.preferredWidth = 100;
            var liveText = Text("Text", live.transform, "● LIVE", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(liveText.rectTransform);
            Text("Label", audience, "観客数", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            hud.liveViewerText = Text("Value", audience, "1,248,730", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
        }

        // 子を中央揃えで横に並べる（Text の幅は文字数に合わせて自動）
        static void Row(GameObject go, float spacing)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = spacing;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
        }

        // 右上: アリーナゲージ
        static void BuildStock(Transform root, HudController hud)
        {
            var g = Rect("ArenaStock", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -28), new Vector2(520, 100), new Vector2(1, 1));
            var label = Text("Label", g, "ARENA STOCK", 30, Color.white, TextAnchor.LowerRight, FontStyle.BoldAndItalic);
            Place(label.rectTransform, new Vector2(1, 1), new Vector2(-120, -4), new Vector2(300, 50), new Vector2(1, 1));
            hud.stockText = Text("Value", g, "72%", 38, Color.white, TextAnchor.LowerRight, FontStyle.BoldAndItalic);
            Place(hud.stockText.rectTransform, new Vector2(1, 1), new Vector2(0, -2), new Vector2(110, 52), new Vector2(1, 1));
            hud.stockFill = Bar("StockBar", g, new Vector2(0, -62), new Vector2(480, 30), Orange, new Vector2(1, 1));
            HudController.SetBar(hud.stockFill, 0.72f);
        }

        // 右: コンボ
        static void BuildCombo(Transform root, HudController hud)
        {
            var g = Rect("Combo", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -150), new Vector2(380, 210), new Vector2(1, 1));
            g.localRotation = Quaternion.Euler(0, 0, 8f);
            hud.comboRoot = g.gameObject;
            hud.comboCountText = Text("Count", g, "32", 150, Yellow, TextAnchor.LowerCenter, FontStyle.BoldAndItalic);
            Place(hud.comboCountText.rectTransform, new Vector2(0.5f, 1), new Vector2(30, 10), new Vector2(300, 160));
            AddOutline(hud.comboCountText, new Color(0.15f, 0.05f, 0f), 4f);
            var label = Text("Label", g, "HIT COMBO", 44, Color.white, TextAnchor.UpperCenter, FontStyle.BoldAndItalic);
            Place(label.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -145), new Vector2(380, 60));
            AddOutline(label, Color.black, 3f);
        }

        // 右中央: コメント欄
        static void BuildComments(Transform root, HudController hud)
        {
            var panel = Image("CommentPanel", root, roundSprite, new Color(0.03f, 0.03f, 0.06f, 0.65f), Vector2.zero, Vector2.zero);
            Place(panel.rectTransform, new Vector2(1, 0.5f), new Vector2(-24, -150), new Vector2(380, 420), new Vector2(1, 0.5f));

            var icon = Image("ViewerIcon", panel.transform, knobSprite, Color.white, Vector2.zero, Vector2.zero);
            Place(icon.rectTransform, new Vector2(0, 1), new Vector2(22, -16), new Vector2(28, 28));
            hud.viewerText = Text("ViewerCount", panel.transform, "1,248,730", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            Place(hud.viewerText.rectTransform, new Vector2(0, 1), new Vector2(62, -10), new Vector2(300, 40));

            var line = Image("Divider", panel.transform, null, new Color(1, 1, 1, 0.25f), Vector2.zero, Vector2.zero);
            Place(line.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(350, 2));

            var list = Rect("CommentList", panel.transform, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            list.offsetMin = new Vector2(14, 12);
            list.offsetMax = new Vector2(-14, -66);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            hud.commentList = list;

            // テンプレート（非表示）。HudController.AddComment がこれを複製する
            var template = CommentRow(list, "Template", "コメント", new Color(0.6f, 0.6f, 0.6f));
            template.SetActive(false);
            hud.commentTemplate = template;
            hud.maxComments = 6;

            string[] initial = { "やばすぎるww", "無双きたー！", "かっけぇ！！", "もう無理だろこれ…", "最高の見世物だ！", "うおおおお！！" };
            Color[] colors =
            {
                new Color(0.93f, 0.33f, 0.36f), new Color(0.38f, 0.62f, 0.95f), new Color(0.62f, 0.42f, 0.95f),
                new Color(0.78f, 0.36f, 0.88f), new Color(0.95f, 0.58f, 0.35f), new Color(0.35f, 0.6f, 0.95f),
            };
            for (int i = 0; i < initial.Length; i++) CommentRow(list, "Comment", initial[i], colors[i]);
        }

        static GameObject CommentRow(Transform parent, string name, string message, Color avatarColor)
        {
            var row = Rect(name, parent, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 48));
            var avatar = Image("Avatar", row, knobSprite, avatarColor, Vector2.zero, Vector2.zero);
            Place(avatar.rectTransform, new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(38, 38), new Vector2(0, 0.5f));
            var msg = Text("Message", row, message, 26, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            var rt = msg.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(54, 0);
            rt.offsetMax = new Vector2(0, 0);
            msg.horizontalOverflow = HorizontalWrapMode.Overflow;
            return row.gameObject;
        }

        // 左下: 武器
        static void BuildWeapon(Transform root, HudController hud)
        {
            var panel = Image("Weapon", root, roundSprite, Panel, Vector2.zero, Vector2.zero);
            Place(panel.rectTransform, new Vector2(0, 0), new Vector2(40, 40), new Vector2(380, 110), new Vector2(0, 0));

            var accent = Image("Accent", panel.transform, null, Red, Vector2.zero, Vector2.zero);
            Place(accent.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(380, 5), new Vector2(0, 0));

            // ナイフのアイコン（刃と柄の矩形を傾けて表現）
            var icon = Rect("Icon", panel.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(75, 0), new Vector2(110, 20));
            icon.localRotation = Quaternion.Euler(0, 0, 40f);
            var blade = Image("Blade", icon, roundSprite, new Color(0.88f, 0.92f, 0.98f), Vector2.zero, Vector2.zero);
            Place(blade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(76, 16));
            var guard = Image("Guard", icon, null, new Color(0.3f, 0.3f, 0.35f), Vector2.zero, Vector2.zero);
            Place(guard.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-22, 0), new Vector2(6, 26));
            var handle = Image("Handle", icon, roundSprite, new Color(0.45f, 0.25f, 0.15f), Vector2.zero, Vector2.zero);
            Place(handle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-42, 0), new Vector2(36, 12));

            hud.weaponText = Text("Name", panel.transform, "KNIFE", 48, Color.white, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            Place(hud.weaponText.rectTransform, new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(220, 80), new Vector2(0, 0.5f));
        }

        const float SkillX = 85f, AttackX = -85f, SpecialX = -255f;
        static readonly Color Purple = new Color(0.85f, 0.3f, 1f);

        // 下中央: 通常技（左）とスキル（右）のクールタイムリング
        static void BuildSkill(Transform root, HudController hud)
        {
            hud.attackCooldownFill = CooldownGauge("Attack", root, AttackX, "／", "L");
            hud.skillCooldownFill = CooldownGauge("Skill", root, SkillX, "@", "Q");
            BuildSpecial(root, hud);
        }

        // 通常技の左: スペシャルゲージ ＋ 武器表示の上の「Special OK！」
        static void BuildSpecial(Transform root, HudController hud)
        {
            hud.specialFill = CooldownGauge("Special", root, SpecialX, "★", "SP", Purple);
            hud.specialFill.fillAmount = 0f;

            var ok = Rect("SpecialOK", root, new Vector2(0, 0), new Vector2(0, 0), new Vector2(230, 225), new Vector2(380, 80), new Vector2(0.5f, 0.5f));
            var bg = Image("Back", ok, roundSprite, new Color(0.35f, 0.05f, 0.45f, 0.85f), Vector2.zero, Vector2.zero);
            Stretch(bg.rectTransform);
            var outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = Orange;
            outline.effectDistance = new Vector2(3, -3);
            var label = Text("Label", ok, "Special OK！", 52, Yellow, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            Stretch(label.rectTransform);
            AddOutline(label, new Color(0.6f, 0.1f, 0f, 1f), 3f);
            hud.specialReadyRoot = ok.gameObject;
        }

        /// <summary>
        /// 既存の UI プレハブにスペシャルゲージと「Special OK！」を追加する（あれば作り直す）。
        /// </summary>
        [MenuItem("uukino/Add Special Gauge To UI Prefab")]
        public static void AddSpecialGaugeToPrefab()
        {
            const string prefabPath = "Assets/uukino/Prefab/UI.prefab";
            InitResources();
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var hud = root.GetComponent<HudController>();
                foreach (var n in new[] { "Special", "SpecialOK" })
                {
                    var old = root.transform.Find(n);
                    if (old) Object.DestroyImmediate(old.gameObject);
                }
                BuildSpecial(root.transform, hud);
                var attack = root.transform.Find("Attack");
                if (attack) hud.specialFill.transform.parent.SetSiblingIndex(attack.GetSiblingIndex());
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("UI.prefab にスペシャルゲージを追加しました");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// 既存の UI プレハブ（Assets/uukino/Prefab/UI.prefab）に通常技ゲージを追加する。
        /// Skill は手を加えず右へずらし、左に同じ見た目の Attack を置く。
        /// </summary>
        [MenuItem("uukino/Add Attack Gauge To UI Prefab")]
        public static void AddAttackGaugeToPrefab()
        {
            const string prefabPath = "Assets/uukino/Prefab/UI.prefab";
            InitResources();
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var hud = root.GetComponent<HudController>();
                var old = root.transform.Find("Attack");
                if (old) Object.DestroyImmediate(old.gameObject);

                var skill = root.transform.Find("Skill") as RectTransform;
                if (skill) skill.anchoredPosition = new Vector2(SkillX, skill.anchoredPosition.y);

                hud.attackCooldownFill = CooldownGauge("Attack", root.transform, AttackX, "／", "L");
                if (skill) hud.attackCooldownFill.transform.parent.SetSiblingIndex(skill.GetSiblingIndex());
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("UI.prefab に通常技ゲージを追加しました");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // クールタイムリング + キー表示。フィル側の Image を返す
        static Image CooldownGauge(string name, Transform root, float x, string icon, string keyLabel, Color? fillColor = null)
        {
            var g = Rect(name, root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 70), new Vector2(130, 130), new Vector2(0.5f, 0));

            var ringBack = Image("RingBack", g, knobSprite, new Color(0.05f, 0.05f, 0.1f, 0.85f), Vector2.zero, Vector2.zero);
            Stretch(ringBack.rectTransform);
            var fill = Image("Cooldown", g, knobSprite, fillColor ?? Yellow, Vector2.zero, Vector2.zero);
            Stretch(fill.rectTransform);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            fill.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 1f;

            var inner = Image("Inner", g, knobSprite, new Color(0.08f, 0.12f, 0.3f), Vector2.zero, Vector2.zero);
            Place(inner.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));
            var iconText = Text("Icon", inner.transform, icon, 72, Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(iconText.rectTransform);
            AddOutline(iconText, new Color(0.7f, 0.9f, 1f, 0.6f), 2f);

            var key = Image("Key", g, roundSprite, Color.white, Vector2.zero, Vector2.zero);
            Place(key.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -50), new Vector2(42, 42), new Vector2(0.5f, 0));
            var keyText = Text("Text", key.transform, keyLabel, keyLabel.Length > 1 ? 22 : 30, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(keyText.rectTransform);
            Object.DestroyImmediate(keyText.GetComponent<Outline>());
            return fill;
        }

        // ---------------- ヘルパー ----------------

        static void InitResources()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? (anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f));
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Image Image(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite == roundSprite) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        // 背景 + 横方向フィルのゲージ。フィル側の Image を返す
        static Image Bar(string name, Transform parent, Vector2 pos, Vector2 size, Color fillColor, Vector2? anchor = null)
        {
            var a = anchor ?? new Vector2(0, 1);
            var back = Image(name, parent, roundSprite, BarBack, Vector2.zero, Vector2.zero);
            Place(back.rectTransform, a, pos, size, a);
            var area = Rect("FillArea", back.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            area.offsetMin = new Vector2(4, 4);
            area.offsetMax = new Vector2(-4, -4);
            // 角丸を保つため Filled ではなく Sliced のまま、右端アンカーで長さを変える（HudController.SetBar）
            var fill = Image("Fill", area, roundSprite, fillColor, Vector2.zero, Vector2.zero);
            Stretch(fill.rectTransform);
            return fill;
        }

        static Text Text(string name, Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 50));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            AddOutline(t, new Color(0, 0, 0, 0.8f), 2f);
            return t;
        }

        static void AddOutline(Graphic g, Color color, float dist)
        {
            var o = g.GetComponent<Outline>();
            if (!o) o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
        }
    }
}
