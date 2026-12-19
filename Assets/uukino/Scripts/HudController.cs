using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Uukino.UI
{
    /// <summary>
    /// バトル画面HUD（体力・タイマー・スコア・コンボ・コメント欄など）の表示を更新する。
    /// 他のスクリプトからは SetHP / AddScore / AddComment などを呼ぶ。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HudController : MonoBehaviour
    {
        [Header("体力")]
        public Image hpFill;
        public Text hpText;
        public int maxHP = 100;
        public int hp = 100;

        [Header("タイマー")]
        public Text timerText;
        public float timeLimit = 180f;
        public bool timerRunning = true;

        [Header("スコア / 撃破数")]
        public Text scoreText;
        public Text koText;

        [Header("アリーナゲージ")]
        public Image stockFill;
        public Text stockText;

        [Header("コンボ")]
        public GameObject comboRoot;
        public Text comboCountText;
        public float comboKeepTime = 3f;

        [Header("視聴者 / コメント欄")]
        public Text viewerText;
        public Text liveViewerText;
        public RectTransform commentList;
        public GameObject commentTemplate;
        public int maxComments = 6;

        [Header("武器 / スキル")]
        public Text weaponText;
        public Image skillCooldownFill;

        [Header("デモ用の自動コメント")]
        public bool autoComments = true;
        public float autoCommentInterval = 2.5f;
        public string[] autoCommentLines =
        {
            "やばすぎるww", "無双きたー！", "かっけぇ！！", "もう無理だろこれ…", "最高の見世物だ！", "うおおおお！！", "まだいける！", "囲まれてるぞ！",
        };

        public float TimeLeft { get; private set; }
        public int Score { get; private set; }
        public int KO { get; private set; }
        public int Combo { get; private set; }
        public int Viewers { get; private set; } = 1248730;

        static readonly Color[] AvatarColors =
        {
            new Color(0.93f, 0.33f, 0.36f), new Color(0.38f, 0.62f, 0.95f), new Color(0.62f, 0.42f, 0.95f),
            new Color(0.78f, 0.36f, 0.88f), new Color(0.95f, 0.58f, 0.35f), new Color(0.35f, 0.75f, 0.55f),
        };

        readonly Queue<GameObject> comments = new Queue<GameObject>();
        float comboTimer;
        float autoCommentTimer;
        float skillCooldown, skillCooldownMax = 1f;

        void Start()
        {
            TimeLeft = timeLimit;
            if (commentTemplate) commentTemplate.SetActive(false);
            if (commentList)
                foreach (Transform c in commentList)
                    if (c.gameObject != commentTemplate) comments.Enqueue(c.gameObject);
            SetHP(hp);
            SetStock(0.72f);
            Combo = 0;
            if (comboRoot) comboRoot.SetActive(false);
            RefreshTexts();
        }

        void Update()
        {
            if (timerRunning && TimeLeft > 0f)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                UpdateTimerText();
            }

            if (Combo > 0)
            {
                comboTimer -= Time.deltaTime;
                if (comboTimer <= 0f) ResetCombo();
            }

            if (skillCooldownFill)
            {
                skillCooldown = Mathf.Max(0f, skillCooldown - Time.deltaTime);
                skillCooldownFill.fillAmount = 1f - skillCooldown / skillCooldownMax;
            }

            if (autoComments && autoCommentLines.Length > 0)
            {
                autoCommentTimer -= Time.deltaTime;
                if (autoCommentTimer <= 0f)
                {
                    autoCommentTimer = autoCommentInterval * Random.Range(0.5f, 1.5f);
                    AddComment(autoCommentLines[Random.Range(0, autoCommentLines.Length)]);
                    SetViewers(Viewers + Random.Range(10, 500));
                }
            }
        }

        // ---------- 公開API ----------

        public void SetHP(int value)
        {
            hp = Mathf.Clamp(value, 0, maxHP);
            float r = maxHP > 0 ? (float)hp / maxHP : 0f;
            if (hpFill)
            {
                SetBar(hpFill, r);
                hpFill.color = r > 0.5f ? new Color(0.27f, 0.88f, 0.35f) : r > 0.25f ? new Color(0.98f, 0.78f, 0.2f) : new Color(0.95f, 0.25f, 0.25f);
            }
            if (hpText) hpText.text = $"<size=34>{hp}</size>/{maxHP}";
        }

        public void Damage(int amount) => SetHP(hp - amount);

        public void AddScore(int amount)
        {
            Score += amount;
            RefreshTexts();
        }

        /// <summary>敵を倒したときに呼ぶ。撃破数・コンボ・スコアを加算する。</summary>
        public void AddKO(int scorePerKO = 100)
        {
            KO++;
            Combo++;
            comboTimer = comboKeepTime;
            Score += scorePerKO;
            RefreshTexts();
        }

        public void ResetCombo()
        {
            Combo = 0;
            RefreshTexts();
        }

        public void SetStock(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (stockFill) SetBar(stockFill, ratio);
            if (stockText) stockText.text = Mathf.RoundToInt(ratio * 100) + "%";
        }

        /// <summary>ゲージの長さを 0〜1 で設定する（Fill の右端アンカーを動かす）。</summary>
        public static void SetBar(Image fill, float ratio)
        {
            if (!fill) return;
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            // 長さ0付近で角丸スプライトが潰れないよう、ほぼ空なら非表示
            fill.enabled = ratio > 0.01f;
        }

        public void SetViewers(int count)
        {
            Viewers = count;
            string s = count.ToString("N0");
            if (viewerText) viewerText.text = s;
            if (liveViewerText) liveViewerText.text = s;
        }

        public void SetWeapon(string weaponName)
        {
            if (weaponText) weaponText.text = weaponName;
        }

        /// <summary>スキル使用時に呼ぶ。指定秒数のクールダウン表示を始める。</summary>
        public void StartSkillCooldown(float seconds)
        {
            skillCooldownMax = Mathf.Max(0.01f, seconds);
            skillCooldown = skillCooldownMax;
        }

        public void AddComment(string message)
        {
            if (!commentList || !commentTemplate) return;
            var go = Instantiate(commentTemplate, commentList);
            go.SetActive(true);
            go.name = "Comment";
            var texts = go.GetComponentsInChildren<Text>(true);
            if (texts.Length > 0) texts[texts.Length - 1].text = message;
            var avatar = go.transform.Find("Avatar");
            if (avatar && avatar.TryGetComponent(out Image img)) img.color = AvatarColors[Random.Range(0, AvatarColors.Length)];
            comments.Enqueue(go);
            while (comments.Count > maxComments) Destroy(comments.Dequeue());
        }

        // ---------- 内部 ----------

        void RefreshTexts()
        {
            if (scoreText) scoreText.text = Score.ToString("N0");
            if (koText) koText.text = KO.ToString();
            if (comboRoot) comboRoot.SetActive(Combo >= 2);
            if (comboCountText) comboCountText.text = Combo.ToString();
            SetViewers(Viewers);
            UpdateTimerText();
        }

        void UpdateTimerText()
        {
            if (!timerText) return;
            int t = Mathf.CeilToInt(TimeLeft);
            timerText.text = $"{t / 60:00}:{t % 60:00}";
            timerText.color = TimeLeft <= 30f ? new Color(1f, 0.35f, 0.3f) : Color.white;
        }
    }
}
