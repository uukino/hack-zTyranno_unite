using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Uukino.UI;

namespace Uukino.GameOver
{
    /// <summary>
    /// ゲームオーバー演出。
    /// 1. 主人公が倒れる（ローアングル・手持ちカメラ風の揺れ）→ 2. 砂嵐 →
    /// 3. 「ゲームオーバー！次の配信をお待ちください」と結果表示。
    /// 1〜3 の間は右のコメント欄と視聴者数を残し、視聴者が減っていく様子とコメントを流す。
    /// 4. 「タイトルへ」: カメラが引いてテレビと黒いシルエットの男が映り、男がテレビを消す → 暗転 → タイトル。
    /// 5. 「もう一度挑戦」: 砂嵐 → ゲーム画面。
    /// 1〜2 の間はクリックで結果までスキップ、結果の数字のカウント中はクリックで即表示。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class GameOverSequence : MonoBehaviour
    {
        [Header("シーン参照")]
        public Camera cam;
        public Light sunLight;
        public Transform runner;
        public Animator runnerAnimator;
        [Header("ステージ")]
        public GameObject arena;
        [Tooltip("倒れた瞬間に出す土煙（任意）")]
        public GameObject impactVfxPrefab;

        [Header("HUD（コメント欄と視聴者数だけ残す）")]
        public HudController hud;

        [Header("UI")]
        public Image redFlash;
        public RawImage staticNoise;
        public CanvasGroup resultGroup;
        public RectTransform headline;
        public CanvasGroup[] statRows;
        public Text[] statValues;
        public CanvasGroup buttonsGroup;
        public Button retryButton;
        public Button titleButton;
        public Text skipText;
        public Image blackFade;

        [Header("テレビの部屋（タイトルへ戻る演出）")]
        public Transform tvRoom;
        public Transform tvScreen;
        public Transform tvBody;
        public Transform tvDot;
        public Light tvLight;
        [Tooltip("リモコンを持つ腕（肩の位置が回転の中心）")]
        public Transform remoteArm;
        [Tooltip("引き終わったときのカメラ位置（tvRoom のローカル座標）")]
        public Vector3 roomCameraEnd = new Vector3(-0.55f, 1.72f, -1.35f);
        [Tooltip("引き終わったときの注視点（tvRoom のローカル座標）")]
        public Vector3 roomLookEnd = new Vector3(-0.25f, 1.25f, 4.17f);

        [Header("遷移先")]
        public string retrySceneName = "BobGameScene";
        public string titleSceneName = "TitleScreen";

        [Header("長さ（秒）")]
        public float collapseDuration = 3.4f;
        public float staticDuration = 1.3f;
        public float retryStaticDuration = 1.2f;
        public float pullBackDuration = 3f;

        [Header("結果が渡されなかったときの表示（テスト用）")]
        public int demoKO = 128;
        public int demoMaxCombo = 37;
        public float demoSurvivalSeconds = 154f;
        public int demoPeakViewers = 1248730;
        public int demoScore = 48200;

        [Header("視聴者数")]
        [Tooltip("最終的に最高視聴者数のこの割合まで減っていく")]
        [Range(0f, 1f)] public float viewerFloorRatio = 0.04f;
        [Tooltip("減り方の速さ（小さいほど速く減る）")]
        public float viewerDecayTime = 6f;

        [Header("コメント")]
        public string[] shockLines =
        {
            "え？", "嘘だろ…", "死んだ！？", "あっ", "うわあああ", "マジかよ", "倒れた…", "おいおいおい",
        };
        public string[] staticLines =
        {
            "放送事故ｗ", "砂嵐きた", "映像切れた？", "F5連打してる", "回線落ち？",
        };
        public string[] afterLines =
        {
            "いい見世物だった", "おつかれー", "GG", "次の挑戦者まだ？", "見応えあったわ", "また来週",
            "ここまでか…", "惜しかった！", "アーカイブ見返すわ", "神回だった", "次は誰が死ぬかな", "解散ｗ",
        };

        enum Stage { Collapse, Static, Result, Leaving }
        Stage stage;
        bool skipRequested;
        bool fastForward;
        bool leaving;

        int peakViewers;
        float viewerClock;
        Canvas hudCanvas;
        string lastComment;

        // 砂嵐
        const int NoiseW = 240, NoiseH = 135;
        Texture2D noiseTex;
        Color32[] noisePixels;
        uint rng = 2463534242u;
        AudioSource noiseAudio;

        // カメラの揺れ
        float shakeImpulse;
        float handheld = 1f;

        // 倒れるポーズ（Model_ArenaGuard_Death と同じ関節角度）
        static readonly string[] PoseBones =
        {
            "Rig/Hips/Spine/Head", "Rig/Hips/Spine/ArmLeft", "Rig/Hips/Spine/ArmRight",
            "Rig/Hips/ThighLeft", "Rig/Hips/ThighLeft/ShinLeft", "Rig/Hips/ThighRight", "Rig/Hips/ThighRight/ShinRight",
        };
        static readonly Vector3[] PoseAngles =
        {
            new Vector3(-29.2f, 0f, 18f), new Vector3(0f, 0f, -52.2f), new Vector3(55.4f, 0f, 0f),
            new Vector3(-60.7f, 0f, 0f), new Vector3(-44.6f, 0f, 0f), new Vector3(28f, 0f, 0f), new Vector3(15.4f, 0f, -30.6f),
        };
        Transform[] bones;
        Quaternion[] boneRest;

        void Awake()
        {
            if (!cam) cam = Camera.main;
            if (retryButton) retryButton.onClick.AddListener(OnRetry);
            if (titleButton) titleButton.onClick.AddListener(OnTitle);

            noiseTex = new Texture2D(NoiseW, NoiseH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                name = "StaticNoise",
            };
            noisePixels = new Color32[NoiseW * NoiseH];
            if (staticNoise) staticNoise.texture = noiseTex;

            noiseAudio = gameObject.AddComponent<AudioSource>();
            noiseAudio.clip = CreateNoiseClip();
            noiseAudio.loop = true;
            noiseAudio.playOnAwake = false;
            noiseAudio.volume = 0.35f;

            if (hud) hudCanvas = hud.GetComponent<Canvas>();
        }

        IEnumerator Start()
        {
            SetupHud();
            SetAlpha(blackFade, 0f);
            SetAlpha(redFlash, 0f);
            ShowStatic(false);
            if (resultGroup) resultGroup.gameObject.SetActive(false);
            if (tvRoom) tvRoom.gameObject.SetActive(false);
            if (skipText) skipText.gameObject.SetActive(true);

            peakViewers = GameOverResult.HasResult ? GameOverResult.PeakViewers : demoPeakViewers;
            if (hud) hud.SetViewers(peakViewers);
            StartCoroutine(AudienceRoutine());

            // 1. 主人公が倒れる
            stage = Stage.Collapse;
            yield return Collapse();

            // 2. 砂嵐
            arena.SetActive(false);
            stage = Stage.Static;
            ShowStatic(true);
            for (float t = 0f; t < staticDuration && !(skipRequested && t > 0.25f); t += Time.deltaTime)
                yield return null;
            ShowStatic(false);
            if (skipText) skipText.gameObject.SetActive(false);

            // 3. 結果表示
            stage = Stage.Result;
            yield return ShowResult();
        }

        void Update()
        {
            bool clicked = Clicked();
            if (stage == Stage.Collapse || stage == Stage.Static)
            {
                if (clicked) skipRequested = true;
            }
            else if (stage == Stage.Result && clicked)
            {
                fastForward = true;
            }

            if (staticNoise && staticNoise.isActiveAndEnabled) UpdateNoise();
        }

        // ---------------- HUD ----------------

        void SetupHud()
        {
            if (!hud) return;
            // コメント欄（視聴者数を含むパネル）以外は隠す
            Transform keep = hud.commentList ? hud.commentList.parent : null;
            foreach (Transform child in hud.transform)
                child.gameObject.SetActive(child == keep);
            hud.autoComments = false;
            hud.timerRunning = false;
            hud.autoChargeSpecial = false;
            hud.specialReadyRoot = null; // 「Special OK！」を出さない
            hud.baseViewerGain = 0f;
            hud.maxViewerGain = 0f;
            // 砂嵐より手前に出す
            if (hudCanvas) hudCanvas.sortingOrder = 20;
        }

        void HideHud()
        {
            if (hudCanvas) hudCanvas.enabled = false;
        }

        /// <summary>視聴者数を減らしつつ、場面に合ったコメントを流す。</summary>
        IEnumerator AudienceRoutine()
        {
            if (!hud) yield break;
            float nextComment = 0.5f;
            float floor = peakViewers * viewerFloorRatio;
            while (stage != Stage.Leaving)
            {
                float dt = Time.deltaTime;
                // 倒れた瞬間は見入っていて減らない → その後どんどん離脱
                if (stage != Stage.Collapse || viewerClock > 0f || Time.timeSinceLevelLoad > 1.2f)
                    viewerClock += dt;
                float target = floor + (peakViewers - floor) * Mathf.Exp(-viewerClock / Mathf.Max(0.1f, viewerDecayTime));
                // 少しだけ揺らぎを入れる
                int shown = Mathf.Max(0, Mathf.RoundToInt(target * (1f + (Mathf.PerlinNoise(Time.time * 3f, 0.3f) - 0.5f) * 0.004f)));
                if (shown < hud.Viewers) hud.SetViewers(shown);

                nextComment -= dt;
                if (nextComment <= 0f)
                {
                    string[] lines;
                    float interval;
                    switch (stage)
                    {
                        case Stage.Collapse: lines = shockLines; interval = Random.Range(0.3f, 0.6f); break;
                        case Stage.Static: lines = staticLines; interval = Random.Range(0.3f, 0.5f); break;
                        default:
                            lines = afterLines;
                            // 視聴者が減るほどコメントもまばらになる
                            float quiet = 1f - Mathf.Clamp01((hud.Viewers - floor) / Mathf.Max(1f, peakViewers - floor));
                            interval = Mathf.Lerp(0.7f, 3.2f, quiet) * Random.Range(0.7f, 1.3f);
                            break;
                    }
                    if (lines.Length > 0)
                    {
                        // 同じコメントが続かないようにする
                        string line = lines[Random.Range(0, lines.Length)];
                        if (line == lastComment && lines.Length > 1) line = lines[(System.Array.IndexOf(lines, line) + 1) % lines.Length];
                        lastComment = line;
                        hud.AddComment(line);
                    }
                    nextComment = interval;
                }
                yield return null;
            }
        }

        // ---------------- 1. 倒れる ----------------

        IEnumerator Collapse()
        {
            if (!runner || !cam)
            {
                yield return Wait(collapseDuration);
                yield break;
            }

            // アニメーターを止めて骨を直接動かす。走りなどのポーズが残らないよう直立姿勢に戻す
            if (runnerAnimator) runnerAnimator.enabled = false;
            ResetToStandingPose();
            CacheBones();

            Vector3 pivot = runner.position;
            Quaternion home = runner.rotation;
            Vector3 fwd = runner.forward;
            Vector3 axis = runner.right;                          // 前に倒れる
            Vector3 camDir = Vector3.Cross(fwd, Vector3.up);      // 倒れる方向が画面の右になる向き
            Vector3 frameCenter = pivot + fwd * 0.6f;
            Vector3 camBase = frameCenter - camDir * 3.4f + Vector3.up * 0.3f;
            cam.fieldOfView = 50f;

            float angle = 0f, pose = 0f, lift = 0f;
            bool landed = false;
            shakeImpulse = 0.6f;
            StartCoroutine(FlashRed(0.45f, 0.6f));

            float t = 0f;
            while (t < collapseDuration)
            {
                if (skipRequested) break;

                if (t < 0.3f)
                {
                    // 被弾してのけぞる
                    float e = Ease(t / 0.3f);
                    angle = Mathf.Lerp(0f, -10f, e);
                    pose = Mathf.Lerp(0f, 0.15f, e);
                }
                else if (t < 1.0f)
                {
                    // よろめいて膝が崩れる
                    float e = Ease((t - 0.3f) / 0.7f);
                    angle = Mathf.Lerp(-10f, 12f, e);
                    pose = Mathf.Lerp(0.15f, 0.5f, e);
                }
                else if (t < 1.65f)
                {
                    // 前に倒れる（重力っぽく加速）
                    float u = (t - 1.0f) / 0.65f;
                    angle = Mathf.Lerp(12f, 90f, u * u);
                    pose = Mathf.Lerp(0.5f, 1f, u);
                }
                else
                {
                    if (!landed)
                    {
                        landed = true;
                        shakeImpulse = 1f;
                        SpawnImpactVfx(pivot + fwd * 1.0f);
                    }
                    // 地面で小さく跳ねる
                    float b = (t - 1.65f) / 0.3f;
                    angle = b < 1f ? 90f - Mathf.Sin(b * Mathf.PI) * 5f : 90f;
                    pose = 1f;
                }
                lift = 0.2f * Mathf.Clamp01(angle / 90f);

                runner.SetPositionAndRotation(pivot + Vector3.up * lift, Quaternion.AngleAxis(angle, axis) * home);
                ApplyPose(pose);

                // ローアングルの手持ちカメラ。倒れる体を追って視線を下げる
                float fall = Mathf.Clamp01(angle / 90f);
                Vector3 look = Vector3.Lerp(pivot + Vector3.up * 1.05f, pivot + fwd * 0.9f + Vector3.up * 0.3f, Ease(fall));
                float push = Mathf.InverseLerp(1.8f, collapseDuration, t) * 0.5f;   // 倒れた後ゆっくり寄る
                cam.transform.position = camBase + camDir * push;
                cam.transform.LookAt(look);
                ApplyShake();

                yield return null;
                t += Time.deltaTime;
            }

            // スキップ時も倒れた状態にしておく
            runner.SetPositionAndRotation(pivot + Vector3.up * 0.2f, Quaternion.AngleAxis(90f, axis) * home);
            ApplyPose(1f);
        }

        void SpawnImpactVfx(Vector3 position)
        {
            if (!impactVfxPrefab) return;
            try
            {
                var vfx = Instantiate(impactVfxPrefab, position, Quaternion.identity);
                Destroy(vfx, 4f);
            }
            catch (System.Exception e)
            {
                // エフェクト側の不具合で演出が止まらないようにする
                Debug.LogWarning($"倒れたときのエフェクトを出せませんでした: {e.Message}");
            }
        }

        static readonly string[] StandingBones =
        {
            "Rig/Hips", "Rig/Hips/Spine", "Rig/Hips/Spine/Head",
            "Rig/Hips/Spine/ArmLeft", "Rig/Hips/Spine/ArmLeft/ForearmLeft",
            "Rig/Hips/Spine/ArmRight", "Rig/Hips/Spine/ArmRight/ForearmRight",
            "Rig/Hips/ThighLeft", "Rig/Hips/ThighLeft/ShinLeft", "Rig/Hips/ThighLeft/ShinLeft/FootLeft",
            "Rig/Hips/ThighRight", "Rig/Hips/ThighRight/ShinRight", "Rig/Hips/ThighRight/ShinRight/FootRight",
        };

        void ResetToStandingPose()
        {
            // Model_ArenaRunner の骨は回転 0 が直立姿勢
            foreach (var path in StandingBones)
            {
                var b = runner.Find(path);
                if (b) b.localRotation = Quaternion.identity;
            }
            var hips = runner.Find("Rig/Hips");
            if (hips) hips.localPosition = new Vector3(0f, 0.9f, 0f);
        }

        void CacheBones()
        {
            bones = new Transform[PoseBones.Length];
            boneRest = new Quaternion[PoseBones.Length];
            for (int i = 0; i < PoseBones.Length; i++)
            {
                bones[i] = runner.Find(PoseBones[i]);
                if (bones[i]) boneRest[i] = bones[i].localRotation;
            }
        }

        void ApplyPose(float w)
        {
            if (bones == null) return;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) bones[i].localRotation = Quaternion.Slerp(boneRest[i], Quaternion.Euler(PoseAngles[i]), w);
        }

        void ApplyShake()
        {
            float tt = Time.time;
            float hand = handheld * 0.9f;
            float kick = shakeImpulse * 5f;
            float px = (Mathf.PerlinNoise(tt * 1.3f, 0.1f) - 0.5f) * 2f * hand + (Mathf.PerlinNoise(tt * 22f, 3.3f) - 0.5f) * 2f * kick;
            float py = (Mathf.PerlinNoise(0.7f, tt * 1.1f) - 0.5f) * 2f * hand + (Mathf.PerlinNoise(5.1f, tt * 25f) - 0.5f) * 2f * kick;
            float rz = (Mathf.PerlinNoise(tt * 0.9f, 9.2f) - 0.5f) * 2f * hand * 1.5f + (Mathf.PerlinNoise(tt * 20f, 7.7f) - 0.5f) * kick;
            cam.transform.rotation *= Quaternion.Euler(px, py, rz);
            shakeImpulse = Mathf.MoveTowards(shakeImpulse, 0f, Time.deltaTime * 2.2f);
        }

        IEnumerator FlashRed(float peak, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                SetAlpha(redFlash, peak * (1f - t / duration));
                yield return null;
            }
            SetAlpha(redFlash, 0f);
        }

        // ---------------- 2. 砂嵐 ----------------

        void ShowStatic(bool on)
        {
            if (staticNoise) staticNoise.gameObject.SetActive(on);
            if (!noiseAudio) return;
            if (on && !noiseAudio.isPlaying) noiseAudio.Play();
            else if (!on) noiseAudio.Stop();
        }

        uint NextRand()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return rng;
        }

        void UpdateNoise()
        {
            // 横に流れる筋の入ったアナログ砂嵐
            int band = (int)(Time.time * 90f) % (NoiseH + 40) - 20;
            for (int y = 0; y < NoiseH; y++)
            {
                int rowBase = 50 + (int)(NextRand() % 50);
                if (Mathf.Abs(y - band) < 8) rowBase += 35;
                bool streak = NextRand() % 100 < 5;
                int streakStart = (int)(NextRand() % NoiseW), streakLen = 20 + (int)(NextRand() % 120);
                int x = 0;
                while (x < NoiseW)
                {
                    int run = 1 + (int)(NextRand() % 5);
                    int v = rowBase + (int)(NextRand() % 150) - 75;
                    for (int k = 0; k < run && x < NoiseW; k++, x++)
                    {
                        int value = v;
                        if (streak && x >= streakStart && x < streakStart + streakLen) value = 215 + (int)(NextRand() % 40);
                        byte b = (byte)Mathf.Clamp(value, 0, 255);
                        noisePixels[y * NoiseW + x] = new Color32(b, b, b, 255);
                    }
                }
            }
            noiseTex.SetPixels32(noisePixels);
            noiseTex.Apply(false);
        }

        static AudioClip CreateNoiseClip()
        {
            const int rate = 44100;
            var data = new float[rate];
            var r = new System.Random(11);
            float prev = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float white = (float)(r.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.35f + white * 0.65f;   // 少しだけ高音を丸める
                data[i] = prev * 0.6f;
            }
            var clip = AudioClip.Create("StaticNoise", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------------- 3. 結果 ----------------

        IEnumerator ShowResult()
        {
            if (!resultGroup) yield break;
            resultGroup.gameObject.SetActive(true);
            resultGroup.alpha = 1f;
            if (statRows != null) foreach (var r in statRows) if (r) r.alpha = 0f;
            if (buttonsGroup)
            {
                buttonsGroup.alpha = 0f;
                buttonsGroup.interactable = false;
                buttonsGroup.blocksRaycasts = false;
            }

            yield return Pop(headline, 0.35f);
            yield return Wait(0.25f);

            bool has = GameOverResult.HasResult;
            int ko = has ? GameOverResult.KO : demoKO;
            int combo = has ? GameOverResult.MaxCombo : demoMaxCombo;
            float time = has ? GameOverResult.SurvivalSeconds : demoSurvivalSeconds;
            int score = has ? GameOverResult.Score : demoScore;
            float[] targets = { ko, combo, time, peakViewers, score };

            int n = statValues != null ? statValues.Length : 0;
            for (int i = 0; i < n; i++)
            {
                if (statRows != null && i < statRows.Length && statRows[i]) statRows[i].alpha = 1f;
                float dur = fastForward ? 0f : (i == n - 1 ? 0.9f : 0.5f);
                for (float t = 0f; t < dur && !fastForward; t += Time.deltaTime)
                {
                    SetStat(i, targets[i] * Ease(t / dur));
                    yield return null;
                }
                SetStat(i, targets[i]);
                if (statValues[i]) StartCoroutine(Pop(statValues[i].rectTransform, 0.2f));
                if (!fastForward) yield return Wait(0.15f);
            }

            if (!fastForward) yield return Wait(0.3f);
            if (buttonsGroup)
            {
                for (float t = 0f; t < 0.4f; t += Time.deltaTime)
                {
                    buttonsGroup.alpha = t / 0.4f;
                    yield return null;
                }
                buttonsGroup.alpha = 1f;
                buttonsGroup.interactable = true;
                buttonsGroup.blocksRaycasts = true;
            }
        }

        void SetStat(int i, float v)
        {
            if (statValues == null || i >= statValues.Length || !statValues[i]) return;
            switch (i)
            {
                case 0: statValues[i].text = $"{Mathf.RoundToInt(v):N0} 体"; break;
                case 1: statValues[i].text = $"{Mathf.RoundToInt(v):N0}"; break;
                case 2:
                    int s = Mathf.FloorToInt(v);
                    statValues[i].text = $"{s / 60:00}:{s % 60:00}";
                    break;
                case 3: statValues[i].text = $"{Mathf.RoundToInt(v):N0} 人"; break;
                default: statValues[i].text = $"{Mathf.RoundToInt(v):N0}"; break;
            }
        }

        // ---------------- 4. タイトルへ ----------------

        public void OnTitle()
        {
            if (leaving) return;
            leaving = true;
            StartCoroutine(BackToTitle());
        }

        IEnumerator BackToTitle()
        {
            if (buttonsGroup) buttonsGroup.interactable = false;

            // 今の配信画面（コメント欄込み）をそのままテレビに映す
            yield return new WaitForEndOfFrame();
            var raw = ScreenCapture.CaptureScreenshotAsTexture();
            // 撮った画素は sRGB なので、sRGB テクスチャとして貼り直す（そのままだと白っぽくなる）
            var shot = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, false, false);
            shot.SetPixels32(raw.GetPixels32());
            shot.Apply(false);
            Destroy(raw);
            stage = Stage.Leaving;

            if (!tvRoom || !tvScreen)
            {
                yield return Fade(blackFade, 0f, 1f, 0.6f);
                LoadOrWarn(titleSceneName);
                yield break;
            }

            tvRoom.gameObject.SetActive(true);
            float aspect = (float)shot.width / Mathf.Max(1, shot.height);
            float h = tvScreen.localScale.y;
            tvScreen.localScale = new Vector3(h * aspect, h, 1f);
            if (tvBody) tvBody.localScale = new Vector3(h * aspect + 0.24f, tvBody.localScale.y, tvBody.localScale.z);
            var screenRenderer = tvScreen.GetComponent<Renderer>();
            var screenMat = screenRenderer.material;
            screenMat.mainTexture = shot;
            if (tvDot) tvDot.gameObject.SetActive(false);

            HideHud();
            if (resultGroup) resultGroup.gameObject.SetActive(false);
            if (sunLight) sunLight.enabled = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.03f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            // テレビ画面がちょうど画面いっぱいに映る位置から始める
            float fov = 50f;
            cam.fieldOfView = fov;
            Vector3 screenCenter = tvScreen.position;
            Vector3 toViewer = -tvScreen.forward;
            float dist = (h * 0.5f) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            Vector3 p0 = screenCenter + toViewer * dist;
            Vector3 p1 = screenCenter + toViewer * (dist + 3.4f) + Vector3.up * 0.2f;
            Vector3 p2 = tvRoom.TransformPoint(roomCameraEnd);
            Vector3 look0 = screenCenter;
            Vector3 look1 = tvRoom.TransformPoint(roomLookEnd);
            cam.transform.position = p0;
            cam.transform.LookAt(look0);

            yield return Wait(0.35f);
            for (float t = 0f; t < pullBackDuration; t += Time.deltaTime)
            {
                float e = Ease(Ease(t / pullBackDuration));
                Vector3 a = Vector3.Lerp(p0, p1, e), b = Vector3.Lerp(p1, p2, e);
                cam.transform.position = Vector3.Lerp(a, b, e);
                cam.transform.LookAt(Vector3.Lerp(look0, look1, e));
                yield return null;
            }
            cam.transform.position = p2;
            cam.transform.LookAt(look1);

            // 男がリモコンを向ける
            yield return Wait(0.4f);
            if (remoteArm)
            {
                Quaternion rest = remoteArm.localRotation;
                Quaternion raised = rest * Quaternion.Euler(-78f, 0f, 0f);
                for (float t = 0f; t < 0.55f; t += Time.deltaTime)
                {
                    remoteArm.localRotation = Quaternion.Slerp(rest, raised, Ease(t / 0.55f));
                    yield return null;
                }
                remoteArm.localRotation = raised;
            }
            yield return Wait(0.35f);

            // ブラウン管を消したときのように、白く光って横線 → 点 → 消える
            screenMat.mainTexture = Texture2D.whiteTexture;
            Vector3 full = tvScreen.localScale;
            float lightStart = tvLight ? tvLight.intensity : 0f;
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                float e = t / 0.12f;
                tvScreen.localScale = new Vector3(full.x, Mathf.Lerp(full.y, 0.015f, e * e), 1f);
                if (tvLight) tvLight.intensity = Mathf.Lerp(lightStart * 1.4f, lightStart * 0.3f, e);
                yield return null;
            }
            for (float t = 0f; t < 0.13f; t += Time.deltaTime)
            {
                float e = t / 0.13f;
                tvScreen.localScale = new Vector3(Mathf.Lerp(full.x, 0.02f, e * e), 0.015f, 1f);
                if (tvLight) tvLight.intensity = Mathf.Lerp(lightStart * 0.3f, 0f, e);
                yield return null;
            }
            tvScreen.gameObject.SetActive(false);
            if (tvLight) tvLight.intensity = 0f;
            if (tvDot)
            {
                tvDot.gameObject.SetActive(true);
                Vector3 dot = tvDot.localScale;
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    tvDot.localScale = dot * (1f - t / 0.45f);
                    yield return null;
                }
                tvDot.gameObject.SetActive(false);
            }

            yield return Wait(0.6f);
            yield return Fade(blackFade, 0f, 1f, 0.5f);
            yield return Wait(0.4f);
            LoadOrWarn(titleSceneName);
        }

        // ---------------- 5. もう一度挑戦 ----------------

        public void OnRetry()
        {
            if (leaving) return;
            leaving = true;
            StartCoroutine(Retry());
        }

        IEnumerator Retry()
        {
            if (buttonsGroup) buttonsGroup.interactable = false;
            stage = Stage.Leaving;
            HideHud();
            ShowStatic(true);
            yield return Wait(retryStaticDuration);
            SetAlpha(blackFade, 1f);
            ShowStatic(false);
            LoadOrWarn(retrySceneName);
        }

        void LoadOrWarn(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.LogWarning($"シーン '{sceneName}' が Build Settings にないため読み込めません");
        }

        // ---------------- ヘルパー ----------------

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        static IEnumerator Pop(RectTransform rt, float duration)
        {
            if (!rt) yield break;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, Ease(t / duration));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static void SetAlpha(Graphic g, float a)
        {
            if (!g) return;
            var c = g.color;
            c.a = a;
            g.color = c;
        }

        static IEnumerator Fade(Graphic g, float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                SetAlpha(g, Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            SetAlpha(g, to);
        }

        static bool Clicked()
        {
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
            var ts = Touchscreen.current;
            return ts != null && ts.primaryTouch.press.wasPressedThisFrame;
        }
    }
}
