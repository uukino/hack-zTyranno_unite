using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Uukino.Title;

namespace Uukino.EditorTools
{
    /// <summary>
    /// TitleScreen.unity にタイトル演出一式（敵軍団・カメラ・UI・TitleSequence）を組み立てる。
    /// メニュー uukino/Build Title Screen から何度でも作り直せる。
    /// 既存の Model_ShowArena / Model_ArenaRunner / Main Camera / Directional Light はそのまま使う。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TitleScreenBuilder
    {
        const string ScenePath = "Assets/uukino/Scene/TitleScreen.unity";
        const string PrefabDir = "Assets/Stage&Character/Generated/Prefabs/";

        static Font font;

        [MenuItem("uukino/Build Title Screen")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            var scene = EditorSceneManager.GetActiveScene();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 前回生成したものを削除
            foreach (var n in new[] { "TitleDirector", "GuardArmy", "TitleCanvas" })
            {
                var old = GameObject.Find(n);
                if (old) Object.DestroyImmediate(old);
            }

            // ステージ・主人公（無ければプレハブから置く）
            var arena = FindOrCreate("Model_ShowArena");
            arena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            arena.transform.localScale = Vector3.one * 2f;

            var runner = FindOrCreate("Model_ArenaRunner");
            runner.transform.SetPositionAndRotation(new Vector3(-14f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));

            // 敵軍団（6列 x 9人）
            var guardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "Model_ArenaGuard.prefab");
            var army = new GameObject("GuardArmy").transform;
            var rng = new System.Random(7);
            const int rows = 6, cols = 9;
            const float spacing = 2.2f;
            var armyCenter = new Vector3(26f, 0f, 0f);
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(guardPrefab, army);
                g.name = $"Guard_{r}_{c}";
                float jx = (float)(rng.NextDouble() - 0.5) * 0.7f;
                float jz = (float)(rng.NextDouble() - 0.5) * 0.7f;
                var pos = armyCenter + new Vector3((r - (rows - 1) / 2f) * spacing + jx, 0f, (c - (cols - 1) / 2f) * spacing + jz);
                float yaw = -90f + (float)(rng.NextDouble() - 0.5) * 16f;
                g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }

            // カメラ
            var cam = Camera.main;
            if (!cam)
            {
                cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.farClipPlane = 400f;
            cam.fieldOfView = 50f;
            var center = new Vector3(4f, 0f, 0f);
            float a = 240f * Mathf.Deg2Rad;
            cam.transform.position = center + new Vector3(Mathf.Cos(a) * 40f, 30f, Mathf.Sin(a) * 40f);
            cam.transform.LookAt(center);

            // UI
            var ui = BuildCanvas(out var titleGroup, out var pressStart, out var skip, out var white, out var top, out var bottom);

            // 演出の司令塔
            var director = new GameObject("TitleDirector").AddComponent<TitleSequence>();
            director.cam = cam;
            director.runner = runner.transform;
            director.runnerAnimator = runner.GetComponentInChildren<Animator>();
            director.guardRoot = army;
            director.titleGroup = titleGroup;
            director.pressStartText = pressStart;
            director.skipText = skip;
            director.whiteFade = white;
            director.letterboxTop = top;
            director.letterboxBottom = bottom;
            director.stageCenter = center;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Title Screen を生成しました");
        }

        static GameObject FindOrCreate(string prefabName)
        {
            var go = GameObject.Find(prefabName);
            if (go) return go;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + prefabName + ".prefab");
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        static GameObject BuildCanvas(out CanvasGroup titleGroup, out Text pressStart, out Text skip, out Image white,
            out RectTransform top, out RectTransform bottom)
        {
            var go = new GameObject("TitleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = go.transform;

            // シネマ風の上下黒帯（演出中のみ）
            top = Box("LetterboxTop", root, Color.black, new Vector2(0, 1), new Vector2(1, 1), 120f, new Vector2(0.5f, 1)).rectTransform;
            bottom = Box("LetterboxBottom", root, Color.black, new Vector2(0, 0), new Vector2(1, 0), 120f, new Vector2(0.5f, 0)).rectTransform;

            skip = MakeText("SkipText", root, "クリックでスキップ ▶", 26, new Color(1, 1, 1, 0.8f), TextAnchor.LowerRight, FontStyle.Bold);
            Anchor(skip.rectTransform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(400, 60));

            // タイトル
            var groupRt = NewRect("TitleGroup", root);
            Stretch(groupRt);
            titleGroup = groupRt.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            titleGroup.blocksRaycasts = false;

            var band = Box("TitleBand", groupRt, new Color(0.05f, 0.03f, 0.12f, 0.55f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), 300f, new Vector2(0.5f, 0.5f));
            band.rectTransform.anchoredPosition = new Vector2(0, 150);

            var title = MakeText("Title", groupRt, "ARENA SHOWDOWN", 150, new Color(1f, 0.84f, 0.15f), TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 175), new Vector2(1800, 200));
            Outline(title, new Color(0.35f, 0.08f, 0f), 6f);
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);
            shadow.effectDistance = new Vector2(8, -10);

            var sub = MakeText("Subtitle", groupRt, "― 観客を沸かせろ！ ―", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Anchor(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1400, 70));

            pressStart = MakeText("PressStart", groupRt, "クリックしてスタート", 56, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Anchor(pressStart.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(1200, 90));
            Outline(pressStart, new Color(0, 0, 0, 0.85f), 3f);

            // 最前面: ホワイトアウト用
            white = Box("WhiteFade", root, new Color(1, 1, 1, 0), Vector2.zero, Vector2.one, 0f, new Vector2(0.5f, 0.5f));
            Stretch(white.rectTransform);
            return go;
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

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // 横いっぱいの帯（anchorMin/Max の x は 0〜1、高さ height）
        static Image Box(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, float height, Vector2 pivot)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0, height);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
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
