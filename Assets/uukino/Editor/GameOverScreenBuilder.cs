using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Uukino.GameOver;
using Uukino.UI;

namespace Uukino.EditorTools
{
    /// <summary>
    /// GameOverScreen.unity にゲームオーバー演出一式を組み立てる。
    /// メニュー uukino/Build Game Over Screen から何度でも作り直せる。
    /// 生成物: ステージ・主人公（倒れる役）・HUD（コメント欄用）・GameOverCanvas・TvRoom・GameOverDirector。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameOverScreenBuilder
    {
        const string ScenePath = "Assets/uukino/Scene/GameOverScreen.unity";
        const string PrefabDir = "Assets/Stage&Character/Generated/Prefabs/";
        const string HudPrefabPath = "Assets/uukino/Prefab/UI.prefab";
        const string MaterialDir = "Assets/uukino/Materials";

        static readonly Color Yellow = new Color(1f, 0.84f, 0.15f);

        static Font font;
        static Sprite roundSprite;

        [MenuItem("uukino/Build Game Over Screen")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            var scene = EditorSceneManager.GetActiveScene();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            // 前回生成したものを削除（非表示のものも含む）
            var generated = new[] { "GameOverDirector", "GameOverCanvas", "TvRoom" };
            foreach (var go in scene.GetRootGameObjects())
                if (System.Array.IndexOf(generated, go.name) >= 0) Object.DestroyImmediate(go);

            // ステージ・主人公
            var arena = FindOrCreate(PrefabDir + "Model_ShowArena.prefab", "Model_ShowArena");
            arena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            arena.transform.localScale = Vector3.one * 2f;
            var runner = FindOrCreate(PrefabDir + "Model_ArenaRunner.prefab", "Model_ArenaRunner");
            runner.transform.SetPositionAndRotation(new Vector3(4f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));

            // カメラ・ライト
            var cam = Camera.main;
            if (!cam)
            {
                cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.farClipPlane = 400f;
            cam.fieldOfView = 50f;
            cam.transform.position = new Vector3(4.6f, 0.3f, -3.4f);
            cam.transform.LookAt(new Vector3(4f, 1.05f, 0f));
            var sun = Object.FindAnyObjectByType<Light>();

            // HUD（UI プレハブ）。コメント欄と視聴者数だけを演出中に使う
            var hud = Object.FindAnyObjectByType<HudController>();
            if (!hud)
            {
                var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
                hud = ((GameObject)PrefabUtility.InstantiatePrefab(hudPrefab)).GetComponent<HudController>();
            }

            // UI 操作用
            if (!Object.FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var director = new GameObject("GameOverDirector").AddComponent<GameOverSequence>();
            director.cam = cam;
            director.sunLight = sun && sun.type == LightType.Directional ? sun : null;
            director.runner = runner.transform;
            director.runnerAnimator = runner.GetComponentInChildren<Animator>();
            director.hud = hud;

            BuildCanvas(director);
            BuildTvRoom(director);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Game Over Screen を生成しました");
        }

        static GameObject FindOrCreate(string prefabPath, string name)
        {
            var go = GameObject.Find(name);
            if (go) return go;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        // ---------------- UI ----------------

        static void BuildCanvas(GameOverSequence d)
        {
            var go = new GameObject("GameOverCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = go.transform;

            // 被弾時の赤いフラッシュ
            d.redFlash = FullImage("RedFlash", root, new Color(0.85f, 0.05f, 0.05f, 0f));

            // ---- 結果画面 ----
            var group = NewRect("ResultGroup", root);
            Stretch(group);
            d.resultGroup = group.gameObject.AddComponent<CanvasGroup>();

            FullImage("Background", group, new Color(0.045f, 0.04f, 0.075f, 1f));
            // 配信の待機画面らしい細い枠
            var frame = NewRect("Frame", group);
            Stretch(frame);
            frame.offsetMin = new Vector2(28, 28);
            frame.offsetMax = new Vector2(-28, -28);
            var frameImg = frame.gameObject.AddComponent<Image>();
            frameImg.sprite = roundSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.fillCenter = false;
            frameImg.color = new Color(Yellow.r, Yellow.g, Yellow.b, 0.35f);
            frameImg.raycastTarget = false;

            var offline = MakeText("OfflineBadge", group, "● 配信終了", 30, new Color(0.7f, 0.7f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Bold);
            Anchor(offline.rectTransform, new Vector2(0, 1), new Vector2(70, -60), new Vector2(400, 50));

            var headline = MakeText("Headline", group, "ゲームオーバー！次の配信をお待ちください", 76, Yellow, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            Anchor(headline.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(1800, 110));
            Outline(headline, new Color(0.35f, 0.08f, 0f), 5f);
            d.headline = headline.rectTransform;

            // 結果（撃破・コンボ・時間・視聴者数・スコア）
            var stats = NewRect("Stats", group);
            Anchor(stats, new Vector2(0.5f, 0.5f), new Vector2(-120, -40), new Vector2(980, 560));
            string[] labels = { "撃破数", "最大コンボ", "生存時間", "最高視聴者数", "スコア" };
            d.statRows = new CanvasGroup[labels.Length];
            d.statValues = new Text[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                bool isScore = i == labels.Length - 1;
                float y = isScore ? -440f : -i * 92f;
                var row = NewRect("Row_" + labels[i], stats);
                row.anchorMin = new Vector2(0, 1);
                row.anchorMax = new Vector2(1, 1);
                row.pivot = new Vector2(0.5f, 1);
                row.anchoredPosition = new Vector2(0, y);
                row.sizeDelta = new Vector2(0, isScore ? 110 : 80);
                d.statRows[i] = row.gameObject.AddComponent<CanvasGroup>();

                var line = NewRect("Underline", row);
                line.anchorMin = new Vector2(0, 0);
                line.anchorMax = new Vector2(1, 0);
                line.pivot = new Vector2(0.5f, 0);
                line.sizeDelta = new Vector2(0, isScore ? 4 : 2);
                var lineImg = line.gameObject.AddComponent<Image>();
                lineImg.color = new Color(Yellow.r, Yellow.g, Yellow.b, isScore ? 0.9f : 0.35f);
                lineImg.raycastTarget = false;

                var label = MakeText("Label", row, labels[i], isScore ? 56 : 42, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                StretchIn(label.rectTransform, new Vector2(20, 6), new Vector2(-20, 0));
                var value = MakeText("Value", row, "0", isScore ? 84 : 52, Yellow, TextAnchor.MiddleRight, FontStyle.BoldAndItalic);
                StretchIn(value.rectTransform, new Vector2(20, 6), new Vector2(-20, 0));
                value.rectTransform.pivot = new Vector2(1f, 0.5f);
                d.statValues[i] = value;
            }

            // ボタン
            var buttons = NewRect("Buttons", group);
            Stretch(buttons);
            d.buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();
            d.retryButton = MakeButton("RetryButton", buttons, "もう一度挑戦", 50, new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(480, 116),
                Yellow, new Color(0.12f, 0.06f, 0.02f));
            d.titleButton = MakeButton("TitleButton", buttons, "タイトルへ", 38, new Vector2(0, 0), new Vector2(64, 60), new Vector2(330, 88),
                new Color(0.12f, 0.11f, 0.18f), Yellow);
            Outline(d.titleButton.GetComponent<Image>(), new Color(Yellow.r, Yellow.g, Yellow.b, 0.8f), 3f);

            // ---- 砂嵐（コメント欄よりは奥） ----
            var noiseRt = NewRect("Static", root);
            Stretch(noiseRt);
            d.staticNoise = noiseRt.gameObject.AddComponent<RawImage>();
            d.staticNoise.raycastTarget = false;
            noiseRt.gameObject.SetActive(false);

            d.skipText = MakeText("SkipText", root, "クリックでスキップ ▶", 26, new Color(1, 1, 1, 0.8f), TextAnchor.LowerLeft, FontStyle.Bold);
            Anchor(d.skipText.rectTransform, new Vector2(0, 0), new Vector2(40, 30), new Vector2(400, 60));

            // 最前面: 暗転用
            d.blackFade = FullImage("BlackFade", root, new Color(0, 0, 0, 0));
        }

        static Button MakeButton(string name, Transform parent, string label, int size, Vector2 anchor, Vector2 pos, Vector2 sz, Color bg, Color fg)
        {
            var rt = NewRect(name, parent);
            Anchor(rt, anchor, pos, sz);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = roundSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            button.colors = colors;
            var text = MakeText("Text", rt, label, size, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform);
            if (text.TryGetComponent(out Outline o)) Object.DestroyImmediate(o);
            return button;
        }

        // ---------------- テレビの部屋 ----------------

        static void BuildTvRoom(GameOverSequence d)
        {
            var silhouette = EnsureMaterial("GameOver_Silhouette", unlit: true, new Color(0.045f, 0.02f, 0.07f));
            var screen = EnsureMaterial("GameOver_TvScreen", unlit: true, Color.white);
            var room = EnsureMaterial("GameOver_Room", unlit: false, new Color(0.13f, 0.13f, 0.16f));
            var tvMat = EnsureMaterial("GameOver_TvBody", unlit: false, new Color(0.05f, 0.05f, 0.06f));

            // 他のものが映らないよう、ステージから遠く離して置く
            var root = new GameObject("TvRoom").transform;
            root.position = new Vector3(1000f, 0f, 0f);
            d.tvRoom = root;

            Box("Floor", root, PrimitiveType.Cube, room, new Vector3(0f, -0.05f, 2f), new Vector3(14f, 0.1f, 14f));
            Box("BackWall", root, PrimitiveType.Cube, room, new Vector3(0f, 2.5f, 5.2f), new Vector3(14f, 5f, 0.1f));
            Box("TvStand", root, PrimitiveType.Cube, tvMat, new Vector3(0.4f, 0.3f, 4.3f), new Vector3(2.4f, 0.6f, 0.7f));
            d.tvBody = Box("TvBody", root, PrimitiveType.Cube, tvMat, new Vector3(0.4f, 1.32f, 4.26f), new Vector3(2.37f, 1.44f, 0.16f));
            d.tvScreen = Box("TvScreen", root, PrimitiveType.Quad, screen, new Vector3(0.4f, 1.32f, 4.17f), new Vector3(2.13f, 1.2f, 1f));
            var dot = Box("TvDot", root, PrimitiveType.Quad, screen, new Vector3(0.4f, 1.32f, 4.165f), new Vector3(0.06f, 0.06f, 1f));
            dot.gameObject.SetActive(false);
            d.tvDot = dot;

            var lightGo = new GameObject("TvLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0.4f, 1.4f, 3.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.72f, 0.8f, 1f);
            light.intensity = 6f;
            light.range = 10f;
            d.tvLight = light;

            // 黒いシルエットの男（テレビの方を向いて立っている）
            var man = new GameObject("SilhouetteMan").transform;
            man.SetParent(root, false);
            man.localPosition = new Vector3(-0.85f, 0f, 0.2f);
            man.localRotation = Quaternion.Euler(0f, 14f, 0f);
            Box("Head", man, PrimitiveType.Sphere, silhouette, new Vector3(0f, 1.68f, 0f), new Vector3(0.27f, 0.31f, 0.29f));
            Box("Neck", man, PrimitiveType.Cylinder, silhouette, new Vector3(0f, 1.5f, 0f), new Vector3(0.13f, 0.08f, 0.13f));
            Box("Torso", man, PrimitiveType.Capsule, silhouette, new Vector3(0f, 1.12f, 0f), new Vector3(0.52f, 0.42f, 0.3f));
            Box("Shoulders", man, PrimitiveType.Capsule, silhouette, new Vector3(0f, 1.41f, 0f), new Vector3(0.2f, 0.32f, 0.22f), new Vector3(0f, 0f, 90f));
            Box("LegLeft", man, PrimitiveType.Capsule, silhouette, new Vector3(-0.12f, 0.44f, 0f), new Vector3(0.19f, 0.44f, 0.19f));
            Box("LegRight", man, PrimitiveType.Capsule, silhouette, new Vector3(0.12f, 0.44f, 0f), new Vector3(0.19f, 0.44f, 0.19f));
            Box("ArmLeft", man, PrimitiveType.Capsule, silhouette, new Vector3(-0.31f, 1.1f, 0f), new Vector3(0.13f, 0.33f, 0.13f), new Vector3(0f, 0f, -6f));

            var shoulder = new GameObject("ArmRightPivot").transform;
            shoulder.SetParent(man, false);
            shoulder.localPosition = new Vector3(0.31f, 1.42f, 0f);
            shoulder.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Box("ArmRight", shoulder, PrimitiveType.Capsule, silhouette, new Vector3(0f, -0.32f, 0f), new Vector3(0.13f, 0.33f, 0.13f));
            Box("Remote", shoulder, PrimitiveType.Cube, silhouette, new Vector3(0f, -0.64f, 0.06f), new Vector3(0.06f, 0.18f, 0.05f));
            d.remoteArm = shoulder;

            root.gameObject.SetActive(false);
        }

        static Transform Box(string name, Transform parent, PrimitiveType type, Material mat, Vector3 pos, Vector3 scale, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static Material EnsureMaterial(string name, bool unlit, Color color)
        {
            if (!AssetDatabase.IsValidFolder(MaterialDir))
                AssetDatabase.CreateFolder("Assets/uukino", "Materials");
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.color = color;
            if (!unlit) mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------- ヘルパー ----------------

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static Image FullImage(string name, Transform parent, Color color)
        {
            var rt = NewRect(name, parent);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void StretchIn(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Text MakeText(string name, Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Outline(t, new Color(0, 0, 0, 0.7f), 2f);
            return t;
        }

        static void Outline(Graphic g, Color color, float dist)
        {
            var o = g.GetComponent<Outline>();
            if (!o) o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
        }
    }
}
