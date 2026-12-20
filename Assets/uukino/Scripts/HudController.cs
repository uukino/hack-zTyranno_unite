using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using R3;

namespace Uukino.UI
{
    /// <summary>
    /// バトル画面HUD（体力・タイマー・スコア・コンボ・コメント欄など）の表示を更新する。
    /// 他のスクリプトからは SetHP / AddScore / AddComment などを呼ぶ。
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HudController : MonoBehaviour
    {
        [Header("イベント購読用の変数")]
        [SerializeField] private BobPlayerManager playerManager;
        [SerializeField] private BobScoreManager scoreManager;
        [SerializeField] private BobPlayerController playerController;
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
        public Image attackCooldownFill;
        [Tooltip("スキルのクールタイム（秒）。StartSkillCooldown() を引数なしで呼ぶとこの秒数になる")]
        public float skillCooldownTime = 1f;
        [Tooltip("通常技のクールタイム（秒）。StartAttackCooldown() を引数なしで呼ぶとこの秒数になる")]
        public float attackCooldownTime = 0.5f;

        [Header("スペシャル技")]
        public Image specialFill;
        [Tooltip("ゲージが溜まったときに武器表示の上に出す「Special OK！」")]
        public GameObject specialReadyRoot;
        [Tooltip("スペシャルゲージが空から満タンになるまでの秒数")]
        public float specialChargeTime = 20f;
        [Tooltip("ON なら時間経過で自動的に溜まる。OFF なら AddSpecialCharge / SetSpecialRatio で溜める")]
        public bool autoChargeSpecial = true;
        public Color specialChargingColor = new Color(0.85f, 0.3f, 1f);
        public Color specialReadyColor = new Color(1f, 0.45f, 0.1f);

        [Header("デモ用の自動コメント")]
        public bool autoComments = true;
        public float autoCommentInterval = 2.5f;
        public string[] autoCommentLines =
        {
            "やばすぎるww", "無双きたー！", "かっけぇ！！", "もう無理だろこれ…", "最高の見世物だ！", "うおおおお！！", "まだいける！", "囲まれてるぞ！",
        };

        [Header("盛り上がり（コンボ・ピンチでコメントと観客が増える）")]
        [Tooltip("このコンボ数で盛り上がりが最大になる")]
        public int comboForMaxHeat = 15;
        [Tooltip("体力の割合がこれ以下でピンチ扱い")]
        [Range(0f, 1f)] public float lowHpThreshold = 0.3f;
        [Tooltip("盛り上がり最大時のコメント間隔（秒）")]
        public float minCommentInterval = 0.2f;
        [Tooltip("観客の増加量（人/秒）: 平常時")]
        public float baseViewerGain = 150f;
        [Tooltip("観客の増加量（人/秒）: 盛り上がり最大時")]
        public float maxViewerGain = 40000f;
        [Tooltip("盛り上がりが上がる速さ / 下がる速さ（1秒あたり）")]
        public float heatRiseSpeed = 2f, heatFallSpeed = 0.25f;
        public string[] comboCommentLines =
        {
            "コンボやばすぎ！！", "止まらねえww", "まだ繋がるのかよ！", "神プレイきた！", "コンボ伸びてる！", "88888888",
        };
        public string[] pinchCommentLines =
        {
            "HPやばいって！", "逃げて！！", "ここからが本番だろ", "耐えろ耐えろ！", "負けるな！！", "ハラハラする…",
        };

        /// <summary>現在の盛り上がり度（0〜1）。</summary>
        public float Excitement { get; private set; }

        public float TimeLeft { get; private set; }
        public int Score { get; private set; }
        public int KO { get; private set; }
        public int Combo { get; private set; }
        public int Viewers { get; private set; } = 1248730;

        /// <summary>シーン上の HUD。他のスクリプトからは HudController.Instance で参照できる。</summary>
        public static HudController Instance { get; private set; }

        /// <summary>スキルのクールタイム残り秒数（0 なら使用可能）。</summary>
        public float SkillCooldownRemaining => skillCooldown;
        /// <summary>通常技のクールタイム残り秒数（0 なら使用可能）。</summary>
        public float AttackCooldownRemaining => attackCooldown;
        public bool IsSkillReady => skillCooldown <= 0f;
        public bool IsAttackReady => attackCooldown <= 0f;

        /// <summary>スペシャルゲージが満タンになるまでの残り秒数（0 なら使用可能）。</summary>
        public float SpecialChargeRemaining => Mathf.Max(0f, specialChargeTime - specialCharge);
        /// <summary>スペシャルゲージに溜まっている秒数（0〜specialChargeTime）。</summary>
        public float SpecialChargeElapsed => specialCharge;
        /// <summary>スペシャルゲージの割合（0〜1）。</summary>
        public float SpecialRatio => specialChargeTime > 0f ? Mathf.Clamp01(specialCharge / specialChargeTime) : 1f;
        public bool IsSpecialReady => SpecialRatio >= 1f;

        static readonly Color[] AvatarColors =
        {
            new Color(0.93f, 0.33f, 0.36f), new Color(0.38f, 0.62f, 0.95f), new Color(0.62f, 0.42f, 0.95f),
            new Color(0.78f, 0.36f, 0.88f), new Color(0.95f, 0.58f, 0.35f), new Color(0.35f, 0.75f, 0.55f),
        };

        readonly Queue<GameObject> comments = new Queue<GameObject>();
        float comboTimer;
        float autoCommentTimer;
        float skillCooldown, skillCooldownMax = 1f;
        float attackCooldown, attackCooldownMax = 1f;
        float specialCharge;
        bool specialWasReady;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (playerManager != null)
                playerManager.Health.Subscribe(h => SetHP(h)).AddTo(this);

            if (scoreManager != null)
            {
                scoreManager.ReceiveScore.Subscribe(s => AddScore(s)).AddTo(this);
                scoreManager.ReceiveScore.Subscribe(_ => AddKO(0)).AddTo(this);
                scoreManager.SpecialMeter.Subscribe(value =>
                    SetSpecialRatio(scoreManager.SpecialMeterMax.Value > 0
                        ? value / (float)scoreManager.SpecialMeterMax.Value
                        : 0f)).AddTo(this);
            }

            if (playerController != null)
            {
                playerController.currentWeapon.Subscribe(weapon => SetWeapon(weapon)).AddTo(this);
                playerController.useNormalWeapon.Subscribe(cooldown => StartAttackCooldown(cooldown)).AddTo(this);
                playerController.useSkillWeapon.Subscribe(cooldown => StartSkillCooldown(cooldown)).AddTo(this);
                playerController.useSpecial.Subscribe(_ => UseSpecial()).AddTo(this);
            }

            TimeLeft = timeLimit;
            if (commentTemplate) commentTemplate.SetActive(false);
            if (commentList)
                foreach (Transform c in commentList)
                    if (c.gameObject != commentTemplate) comments.Enqueue(c.gameObject);
            SetHP(hp);
            SetStock(0.72f);
            Combo = 0;
            if (comboRoot) comboRoot.SetActive(false);
            if (specialReadyRoot) specialReadyRoot.SetActive(false);
            specialWasReady = false;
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

            // クールタイム: 残り秒数を減らし、ゲージは空 → 満タンで使用可能
            skillCooldown = Mathf.Max(0f, skillCooldown - Time.deltaTime);
            attackCooldown = Mathf.Max(0f, attackCooldown - Time.deltaTime);
            if (skillCooldownFill) skillCooldownFill.fillAmount = 1f - skillCooldown / skillCooldownMax;
            if (attackCooldownFill) attackCooldownFill.fillAmount = 1f - attackCooldown / attackCooldownMax;
            UpdateSpecial();

            UpdateExcitement();

            // 観客数: 盛り上がるほど速く増える
            viewerGainCarry += Mathf.Lerp(baseViewerGain, maxViewerGain, Excitement * Excitement) * Time.deltaTime;
            if (viewerGainCarry >= 1f)
            {
                int add = (int)viewerGainCarry;
                viewerGainCarry -= add;
                SetViewers(Viewers + add);
            }

            // コメント: 盛り上がるほど間隔が短くなる
            if (autoComments && autoCommentLines.Length > 0)
            {
                float interval = Mathf.Lerp(autoCommentInterval, minCommentInterval, Excitement);
                // 盛り上がった瞬間、平常時の長い待ち時間を引きずらないよう切り詰める
                autoCommentTimer = Mathf.Min(autoCommentTimer, interval * 1.4f) - Time.deltaTime;
                if (autoCommentTimer <= 0f)
                {
                    autoCommentTimer = interval * Random.Range(0.6f, 1.4f);
                    AddComment(PickCommentLine());
                }
            }
        }

        float viewerGainCarry;

        bool IsPinch => maxHP > 0 && hp > 0 && (float)hp / maxHP <= lowHpThreshold;

        void UpdateExcitement()
        {
            float comboHeat = comboForMaxHeat > 0 ? Mathf.Clamp01((float)Combo / comboForMaxHeat) : 0f;
            float hpHeat = 0f;
            if (IsPinch)
            {
                // ピンチに入った時点で 0.5、体力0に近づくほど 1 へ
                float r = (float)hp / maxHP;
                hpHeat = Mathf.Lerp(1f, 0.5f, lowHpThreshold > 0f ? r / lowHpThreshold : 0f);
            }
            float target = Mathf.Max(comboHeat, hpHeat);
            float speed = target > Excitement ? heatRiseSpeed : heatFallSpeed;
            Excitement = Mathf.MoveTowards(Excitement, target, speed * Time.deltaTime);
        }

        string PickCommentLine()
        {
            // 盛り上がっている状況に合ったコメントを優先して選ぶ
            if (Random.value < Excitement)
            {
                bool pinch = IsPinch && pinchCommentLines.Length > 0;
                bool combo = Combo >= 2 && comboCommentLines.Length > 0;
                if (pinch && (!combo || Random.value < 0.5f)) return pinchCommentLines[Random.Range(0, pinchCommentLines.Length)];
                if (combo) return comboCommentLines[Random.Range(0, comboCommentLines.Length)];
            }
            return autoCommentLines[Random.Range(0, autoCommentLines.Length)];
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

        /// <summary>スキル使用時に呼ぶ。skillCooldownTime 秒のクールタイムを始める。</summary>
        public void StartSkillCooldown() => StartSkillCooldown(skillCooldownTime);

        /// <summary>スキル使用時に呼ぶ。指定秒数のクールタイムを始める。</summary>
        public void StartSkillCooldown(float seconds)
        {
            skillCooldownMax = Mathf.Max(0.01f, seconds);
            skillCooldown = skillCooldownMax;
        }

        /// <summary>通常技を使ったときに呼ぶ。attackCooldownTime 秒のクールタイムを始める。</summary>
        public void StartAttackCooldown() => StartAttackCooldown(attackCooldownTime);

        /// <summary>通常技を使ったときに呼ぶ。指定秒数のクールタイムを始める。</summary>
        public void StartAttackCooldown(float seconds)
        {
            attackCooldownMax = Mathf.Max(0.01f, seconds);
            attackCooldown = attackCooldownMax;
        }

        /// <summary>スペシャル技を使うときに呼ぶ。溜まっていればゲージを空にして true を返す。</summary>
        public bool UseSpecial()
        {
            if (!IsSpecialReady) return false;
            specialCharge = 0f;
            return true;
        }

        /// <summary>ゲージを空にして、指定秒数で満タンになるように溜め直す。</summary>
        public void StartSpecialCharge(float seconds)
        {
            specialChargeTime = Mathf.Max(0.01f, seconds);
            specialCharge = 0f;
        }

        /// <summary>ゲージを指定秒数ぶん進める（撃破ボーナスなど）。マイナスで減らす。</summary>
        public void AddSpecialCharge(float seconds)
        {
            specialCharge = Mathf.Clamp(specialCharge + seconds, 0f, specialChargeTime);
        }

        /// <summary>ゲージを割合（0〜1）で直接設定する。メーター値で管理する場合は SetSpecialRatio(value / (float)max)。</summary>
        public void SetSpecialRatio(float ratio)
        {
            specialCharge = Mathf.Clamp01(ratio) * specialChargeTime;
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

        void UpdateSpecial()
        {
            if (autoChargeSpecial && specialCharge < specialChargeTime)
                specialCharge = Mathf.Min(specialChargeTime, specialCharge + Time.deltaTime);

            bool ready = IsSpecialReady;
            if (specialFill)
            {
                specialFill.fillAmount = SpecialRatio;
                specialFill.color = ready
                    ? Color.Lerp(specialReadyColor, Color.white, 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.time * 10f)))
                    : specialChargingColor;
            }

            if (specialReadyRoot)
            {
                if (ready != specialWasReady) specialReadyRoot.SetActive(ready);
                if (ready)
                {
                    // 出た瞬間に大きく → 縮んで、その後ゆっくり鼓動
                    specialReadyTimer += Time.deltaTime;
                    float pop = 1f + 0.6f * Mathf.Exp(-specialReadyTimer * 9f);
                    float beat = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
                    specialReadyRoot.transform.localScale = Vector3.one * (pop * beat);
                }
                else specialReadyTimer = 0f;
            }
            specialWasReady = ready;
        }

        float specialReadyTimer;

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
