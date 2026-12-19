using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Uukino.Title
{
    /// <summary>
    /// タイトル画面の演出。
    /// 1. ステージを見下ろしながら周る → 2. プレイヤーのアップ → 3. 敵軍団をパン →
    /// 4. 両者が接近しズーム＆ホワイトアウト → 5. タイトル（背景は見下ろし周回）。
    /// 演出中にクリックするとスキップ、タイトル表示中にクリックするとゲーム開始。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class TitleSequence : MonoBehaviour
    {
        [Header("シーン参照")]
        public Camera cam;
        public Transform runner;
        public Animator runnerAnimator;
        public Transform guardRoot;

        [Header("UI")]
        public CanvasGroup titleGroup;
        public Text pressStartText;
        public Text skipText;
        public Image whiteFade;
        public RectTransform letterboxTop, letterboxBottom;

        [Header("遷移")]
        public string nextSceneName = "BobGameScene";

        [Header("カットの長さ（秒）")]
        public float cut1Duration = 5f;
        public float cut2Duration = 3.5f;
        public float cut3Duration = 4f;
        public float cut4Duration = 3.2f;

        [Header("動き")]
        public Vector3 stageCenter = new Vector3(4f, 0f, 0f);
        [Tooltip("演出中、敵軍団がじりじり前進する速さ (m/s)")]
        public float guardMarchSpeed = 0.8f;
        public float runnerChargeSpeed = 5f;
        public float guardChargeSpeed = 4f;
        [Tooltip("タイトル画面の背景で周回する速さ (度/秒)")]
        public float titleOrbitSpeed = 6f;

        Transform[] guards;
        Animator[] guardAnimators;
        Vector3[] guardHomePos;
        Quaternion[] guardHomeRot;
        Vector3 runnerHomePos;
        Quaternion runnerHomeRot;

        enum Phase { Intro, Title, Starting }
        Phase phase;
        bool skipRequested;
        bool guardsMarching;
        float titleOrbitAngle = 250f;

        static readonly int IdleState = Animator.StringToHash("Idle");
        static readonly int GestureState = Animator.StringToHash("StageGesture");
        static readonly int SprintState = Animator.StringToHash("Sprint");
        static readonly int RunState = Animator.StringToHash("Run");
        static readonly int IsRunningParam = Animator.StringToHash("IsRunning");

        void Awake()
        {
            if (!cam) cam = Camera.main;
            int n = guardRoot ? guardRoot.childCount : 0;
            guards = new Transform[n];
            guardAnimators = new Animator[n];
            guardHomePos = new Vector3[n];
            guardHomeRot = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                guards[i] = guardRoot.GetChild(i);
                guardAnimators[i] = guards[i].GetComponentInChildren<Animator>();
                guardHomePos[i] = guards[i].position;
                guardHomeRot[i] = guards[i].rotation;
            }
            if (runner)
            {
                runnerHomePos = runner.position;
                runnerHomeRot = runner.rotation;
                if (!runnerAnimator) runnerAnimator = runner.GetComponentInChildren<Animator>();
            }
        }

        IEnumerator Start()
        {
            SetAlpha(whiteFade, 0f);
            if (titleGroup) titleGroup.alpha = 0f;
            SetLetterbox(true);
            ResetActors(standing: false);
            phase = Phase.Intro;

            yield return Intro();

            // スキップ時・通常終了時どちらも、白い画面の裏で配置を戻してタイトルへ
            ResetActors(standing: true);
            EnterTitle();
            yield return Fade(whiteFade, 1f, 0f, 1.2f);
        }

        void Update()
        {
            bool clicked = Clicked();
            if (phase == Phase.Intro)
            {
                if (clicked) skipRequested = true;
                if (guardsMarching)
                    foreach (var g in guards) g.position += Vector3.left * (guardMarchSpeed * Time.deltaTime);
            }
            else if (phase == Phase.Title)
            {
                titleOrbitAngle += titleOrbitSpeed * Time.deltaTime;
                PlaceOrbitCamera(titleOrbitAngle, 34f, 19f, 50f);
                if (pressStartText)
                {
                    var c = pressStartText.color;
                    c.a = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
                    pressStartText.color = c;
                }
                if (clicked) StartCoroutine(StartGame());
            }
        }

        // ---------------- 演出 ----------------

        IEnumerator Intro()
        {
            guardsMarching = true;
            SetGuardAnim(RunState, 0.6f);
            PlayRunner(IdleState);

            // 1. ステージを見下ろしながら周る
            yield return Cut(cut1Duration, t =>
            {
                PlaceOrbitCamera(Mathf.Lerp(235f, 290f, t), 32f, 20f, 50f);
            });
            if (skipRequested) { yield return SkipFlash(); yield break; }

            // 2. プレイヤーのアップ（決めポーズ → 待機）
            PlayRunner(GestureState);
            float gestureEnd = 1.3f;
            float elapsed = 0f;
            yield return Cut(cut2Duration, t =>
            {
                elapsed += Time.deltaTime;
                if (elapsed > gestureEnd) { PlayRunner(IdleState, 0.3f); gestureEnd = float.MaxValue; }
                Vector3 fwd = runner.forward, side = runner.right;
                float dist = Mathf.Lerp(4.6f, 3.6f, t);
                cam.fieldOfView = 40f;
                cam.transform.position = runner.position + fwd * dist + Vector3.up * 1.5f + side * 0.4f;
                cam.transform.LookAt(runner.position + Vector3.up * 1.35f);
            });
            if (skipRequested) { yield return SkipFlash(); yield break; }

            // 3. 敵軍団を映す（主人公の背中越しにパン）
            yield return Cut(cut3Duration, t =>
            {
                Vector3 fwd = runner.forward, side = runner.right;
                Vector3 army = GuardCenter();
                float e = Smooth(t);
                cam.fieldOfView = 45f;
                cam.transform.position = runner.position - fwd * 3.2f + Vector3.up * 2.4f;
                // カメラから見て左 → 右へパン
                Vector3 look = army - side * Mathf.Lerp(12f, -12f, e) + Vector3.up * 1.2f;
                cam.transform.LookAt(look);
            });
            if (skipRequested) { yield return SkipFlash(); yield break; }

            // 4. 両者が接近。カメラはズームしてホワイトアウト
            guardsMarching = false;
            PlayRunner(SprintState, 0.1f);
            SetGuardAnim(SprintState, 1f);
            float runnerX = runner.position.x;
            float frontX = FrontGuardX();
            float meetX = runnerX + (frontX - runnerX) * runnerChargeSpeed / (runnerChargeSpeed + guardChargeSpeed);
            Vector3 meet = new Vector3(meetX, 1.2f, stageCenter.z);
            yield return Cut(cut4Duration, t =>
            {
                float gap = FrontGuardX() - runner.position.x;
                if (gap > 1.2f)
                {
                    runner.position += Vector3.right * (runnerChargeSpeed * Time.deltaTime);
                    foreach (var g in guards) g.position += Vector3.left * (guardChargeSpeed * Time.deltaTime);
                }
                cam.transform.position = meet + new Vector3(0f, 1.4f, -16f);
                cam.transform.LookAt(meet);
                cam.fieldOfView = Mathf.Lerp(55f, 14f, t * t);
                SetAlpha(whiteFade, Mathf.InverseLerp(0.45f, 0.85f, t));
            }, allowSkip: false);
            SetAlpha(whiteFade, 1f);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator SkipFlash()
        {
            yield return Fade(whiteFade, whiteFade ? whiteFade.color.a : 0f, 1f, 0.25f);
        }

        void EnterTitle()
        {
            phase = Phase.Title;
            guardsMarching = false;
            SetLetterbox(false);
            if (skipText) skipText.gameObject.SetActive(false);
            PlaceOrbitCamera(titleOrbitAngle, 34f, 19f, 50f);
            StartCoroutine(FadeGroup(titleGroup, 0f, 1f, 1.5f));
        }

        IEnumerator StartGame()
        {
            phase = Phase.Starting;
            yield return Fade(whiteFade, 0f, 1f, 0.6f);
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
                SceneManager.LoadScene(nextSceneName);
            else
            {
                Debug.LogWarning($"シーン '{nextSceneName}' が Build Settings にないため読み込めません");
                yield return Fade(whiteFade, 1f, 0f, 0.6f);
                phase = Phase.Title;
            }
        }

        // ---------------- ヘルパー ----------------

        /// <summary>duration 秒かけて update(0→1) を毎フレーム呼ぶ。スキップ要求で中断。</summary>
        IEnumerator Cut(float duration, Action<float> update, bool allowSkip = true)
        {
            float t = 0f;
            update(0f);
            while (t < duration)
            {
                if (allowSkip && skipRequested) yield break;
                yield return null;
                t += Time.deltaTime;
                update(Mathf.Clamp01(t / duration));
            }
        }

        void PlaceOrbitCamera(float angleDeg, float radius, float height, float fov)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            cam.fieldOfView = fov;
            cam.transform.position = stageCenter + new Vector3(Mathf.Cos(a) * radius, height, Mathf.Sin(a) * radius);
            cam.transform.LookAt(stageCenter);
        }

        void ResetActors(bool standing)
        {
            if (runner)
            {
                runner.SetPositionAndRotation(runnerHomePos, runnerHomeRot);
                PlayRunner(IdleState);
            }
            for (int i = 0; i < guards.Length; i++)
                guards[i].SetPositionAndRotation(guardHomePos[i], guardHomeRot[i]);
            // タイトル背景では敵は立ち止まって待機（走りアニメを止める）
            SetGuardAnim(RunState, standing ? 0f : 0.6f);
        }

        void PlayRunner(int state, float fade = 0f)
        {
            if (!runnerAnimator) return;
            // コントローラーには「IsRunning が false なら Sprint → Idle」の遷移があるため、
            // Sprint を再生するときは IsRunning も合わせて立てる（立てないと即 Idle に戻って棒立ちになる）
            runnerAnimator.SetBool(IsRunningParam, state == SprintState);
            if (fade > 0f) runnerAnimator.CrossFadeInFixedTime(state, fade);
            else runnerAnimator.Play(state, 0, 0f);
        }

        void SetGuardAnim(int state, float speed)
        {
            for (int i = 0; i < guardAnimators.Length; i++)
            {
                var a = guardAnimators[i];
                if (!a) continue;
                // 全員の足並みが揃わないように開始位置をずらす
                a.Play(state, 0, (i * 0.37f) % 1f);
                a.speed = speed;
            }
        }

        Vector3 GuardCenter()
        {
            if (guards.Length == 0) return stageCenter;
            Vector3 sum = Vector3.zero;
            foreach (var g in guards) sum += g.position;
            return sum / guards.Length;
        }

        float FrontGuardX()
        {
            float x = float.MaxValue;
            foreach (var g in guards) x = Mathf.Min(x, g.position.x);
            return guards.Length > 0 ? x : stageCenter.x;
        }

        void SetLetterbox(bool on)
        {
            if (letterboxTop) letterboxTop.gameObject.SetActive(on);
            if (letterboxBottom) letterboxBottom.gameObject.SetActive(on);
            if (skipText) skipText.gameObject.SetActive(on);
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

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

        static IEnumerator FadeGroup(CanvasGroup g, float from, float to, float duration)
        {
            if (!g) yield break;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            g.alpha = to;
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
