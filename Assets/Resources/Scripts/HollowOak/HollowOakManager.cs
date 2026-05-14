using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────
//  HollowOakManager.cs
//  "The Hollow Oak" minigame-nin əsas idarəçisi.
//
//  AXIM (GDD-yə görə):
//   1. Hollow Oak dialogu (birinci dəfə)
//   2. Hər round (7 raund):
//       Phase 1 → Renk adları ardıcıl proyeksiya edilir
//                 (öz rəngində yazılı + audio + glow + fade)
//       Phase 2 → Oyunçu yarpaqları eyni ardıcıllıqla basar
//       Düzgün → növbəti raund (yeni yarpaqlar düşür)
//       Yanlış → dayan, yenidən cəhd; 2 xəta → sequence replay
//   3. Round 7 bitəndə → First Scroll Fragment verilir
//
//  PlayerData.scrollFragments[0] = 1 → fragment qazanıldı
// ─────────────────────────────────────────────────────────────

public class HollowOakManager : MonoBehaviour
{
    // ═══════════════════════════════════════════════════════════
    //  Inspector
    // ═══════════════════════════════════════════════════════════

    [Header("━━ Data ━━")]
    public TextAsset hollowOakJson;

    [Header("━━ Proyeksiya Paneli ━━")]
    public TextMeshProUGUI projectionText;   // Renk adı burda görünür
    public CanvasGroup projectionPanel;  // Bütün projeksiyanın CanvasGroup-u
    public float wordShowDuration = 1.2f;  // Hər söz neçə saniyə görünür
    public float wordFadeDuration = 0.35f; // Fade sürəti

    [Header("━━ Yarpaqlar ━━")]
    [Tooltip("Inspector-da bütün 11 yaprağı sırayla əlavə et. colorId aşağıda təyin edilir.")]
    public List<HollowOakLeaf> allLeaves;   // 11 yarpaq (hamısı scene-də var, bəziləri inactive)

    [Tooltip("allLeaves ilə eyni sırada: hər yarpağın colorId-si. Məs: yellow, orange, red...")]
    public List<string> leafColorIds;        // Inspector-da yazılır

    [Header("━━ Status Mətni ━━")]
    public TextMeshProUGUI statusText;       // "Repeat the sequence!" / "Try again!"

    [Header("━━ Round Göstəricisi ━━")]
    public TextMeshProUGUI roundText;        // "Round 3 / 7"

    [Header("━━ Lampy Hint ━━")]
    public Button lampyHintButton;
    public Animator lampyAnimator;
    public Transform lampyHomePosition;   // Lampy-nin normal dayanacaq nöqtəsi (Inspector-dan sürüklə)
    public int maxHintsPerRound = 2;

    [Header("━━ Audio ━━")]
    public AudioSource colorAudioSource;     // Rəng pronunciation
    public AudioSource sfxAudioSource;
    public AudioClip leafCorrectClip;      // Fairy glitter
    public AudioClip leafWrongClip;
    public AudioClip roundCompleteClip;
    public AudioClip fragmentEarnedClip;

    [Header("━━ Mika Feedback ━━")]
    public AudioSource mikaFeedbackSource;
    public AudioClip[] mikaCorrectClips;
    public AudioClip[] mikaIncorrectClips;

    [Header("━━ Fragment Sequence UI ━━")]
    public CanvasGroup blurOverlay;
    public GameObject fragmentSign;
    public RectTransform fragmentIcon;       // Fragment1.png
    public Button fragmentCollectBtn;

    // ═══════════════════════════════════════════════════════════
    //  Private
    // ═══════════════════════════════════════════════════════════

    private HollowOakDatabase _db;
    private PlayerData _gameData;

    // Runtime state
    private int _roundIndex = 0;
    private int _failCount = 0;
    private int _hintsUsed = 0;
    private int _playerInputIdx = 0;  // Oyunçu sıradakı neçənciyi basacaq
    private List<string> _currentSequence = new List<string>();  // Bu raundun ardıcıllığı
    private bool _inputEnabled = false;

    // Rəng id → tərif xəritəsi
    private Dictionary<string, HollowOakColorDef> _colorMap =
        new Dictionary<string, HollowOakColorDef>();

    // Leaf id → HollowOakLeaf xəritəsi
    private Dictionary<string, HollowOakLeaf> _leafMap =
        new Dictionary<string, HollowOakLeaf>();

    // Animator hash-lar
    private static readonly int AnimHappy = Animator.StringToHash("Happy");
    private static readonly int AnimIdle = Animator.StringToHash("Idle");

    private HollowOakRoundDef CurrentRound => _db.rounds[_roundIndex];

    // ═══════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ═══════════════════════════════════════════════════════════

    private void Start()
    {
        _gameData = SaveSystem.Load();

        // UI başlanğıc
        SetStatus("");
        if (projectionPanel != null) { projectionPanel.alpha = 0; projectionPanel.gameObject.SetActive(false); }
        if (blurOverlay != null) { blurOverlay.alpha = 0; blurOverlay.gameObject.SetActive(false); }
        if (fragmentSign != null) fragmentSign.SetActive(false);
        if (fragmentIcon != null) fragmentIcon.gameObject.SetActive(false);

        // Bütün yarpaqları gizlət — raundda aktiv olacaqlar açılacaq
        foreach (var leaf in allLeaves) leaf.SetVisible(false);

        // Düymələr
        if (lampyHintButton != null)
            lampyHintButton.onClick.AddListener(OnHintRequested);
        if (fragmentCollectBtn != null)
            fragmentCollectBtn.onClick.AddListener(OnFragmentCollected);

        // JSON yüklə
        LoadData();
        BuildLeafMap();

        // Dialog → oyun başla
        DialogueManager.Instance.OnDialogueEnded = OnIntroComplete;
        DialogueManager.Instance.StartDialogue("HO_1", DialogueKey.HollowOakStart);
    }

    // ═══════════════════════════════════════════════════════════
    //  Data
    // ═══════════════════════════════════════════════════════════

    private void LoadData()
    {
        _db = JsonUtility.FromJson<HollowOakDatabase>(hollowOakJson.text);

        foreach (var c in _db.colors)
            _colorMap[c.id] = c;

        Debug.Log($"[HollowOak] {_db.colors.Count} rəng, {_db.rounds.Count} raund yükləndi.");
    }

    private void BuildLeafMap()
    {
        for (int i = 0; i < allLeaves.Count && i < leafColorIds.Count; i++)
        {
            string id = leafColorIds[i];
            allLeaves[i].colorId = id;
            allLeaves[i].OnLeafTapped = OnLeafTapped;
            _leafMap[id] = allLeaves[i];
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  Raund Başlatma
    // ═══════════════════════════════════════════════════════════

    private void OnIntroComplete()
    {
        StartRound();
    }

    private void StartRound()
    {
        _failCount = 0;
        _hintsUsed = 0;
        _inputEnabled = false;

        UpdateRoundText();
        ShowRoundLeaves();

        // Sequence hazırla
        GenerateSequence();

        // Yeni yarpaqlar düşür, sonra projeksiyon başlayır
        StartCoroutine(NewLeavesDropThenProject());
    }

    private void ShowRoundLeaves()
    {
        // Əvvəlcə hamısını gizlət
        foreach (var leaf in allLeaves)
        {
            leaf.SetVisible(false);
            leaf.SetInteractable(false);
        }

        // Bu raundda aktiv olanları göstər (yeni olanlar sonra düşür)
        List<string> newOnes = CurrentRound.newLeafColors;
        foreach (string cid in CurrentRound.availableColors)
        {
            if (!newOnes.Contains(cid) && _leafMap.ContainsKey(cid))
                _leafMap[cid].SetVisible(true);
        }
    }

    private IEnumerator NewLeavesDropThenProject()
    {
        // Yeni yarpaqlar yuxarıdan düşür
        float delay = 0f;
        foreach (string cid in CurrentRound.newLeafColors)
        {
            if (_leafMap.ContainsKey(cid))
            {
                _leafMap[cid].PlayFallAnimation(delay);
                delay += 0.2f;
            }
        }

        // Ən uzun fall animasiyasının bitməsini gözlə
        float waitTime = CurrentRound.newLeafColors.Count > 0
            ? delay + 0.9f
            : 0.4f;

        yield return new WaitForSeconds(waitTime);

        // Proyeksiyonu başlat
        StartCoroutine(ProjectionPhase());
    }

    // ═══════════════════════════════════════════════════════════
    //  Phase 1 — Proyeksiya
    // ═══════════════════════════════════════════════════════════

    private void GenerateSequence()
    {
        _currentSequence.Clear();
        List<string> pool = new List<string>(CurrentRound.availableColors);

        for (int i = 0; i < CurrentRound.sequenceLength; i++)
        {
            // Ardıcıl eyni rəng olmasm deyə əvvəlkindən fərqlisini seç
            List<string> candidates = new List<string>(pool);
            if (candidates.Count > 1 && _currentSequence.Count > 0)
                candidates.Remove(_currentSequence[_currentSequence.Count - 1]);

            string chosen = candidates[Random.Range(0, candidates.Count)];
            _currentSequence.Add(chosen);
        }

        Debug.Log($"[HollowOak] Sequence: {string.Join(" → ", _currentSequence)}");
    }

    private IEnumerator ProjectionPhase()
    {
        SetStatus("Watch carefully...");
        EnableAllLeaves(false);

        if (projectionPanel != null)
        {
            projectionPanel.gameObject.SetActive(true);
            projectionPanel.DOFade(1f, 0.3f);
        }

        yield return new WaitForSeconds(0.5f);

        foreach (string colorId in _currentSequence)
        {
            yield return StartCoroutine(ShowColorWord(colorId));
            yield return new WaitForSeconds(0.15f);
        }

        // Proyeksiya bitti
        if (projectionPanel != null)
            projectionPanel.DOFade(0f, 0.3f).OnComplete(() =>
                projectionPanel.gameObject.SetActive(false));

        yield return new WaitForSeconds(0.4f);

        // Phase 2 başla
        BeginPlayerInputPhase();
    }

    private IEnumerator ShowColorWord(string colorId)
    {
        if (!_colorMap.ContainsKey(colorId)) yield break;
        HollowOakColorDef def = _colorMap[colorId];

        // Rəngi ayarla
        if (ColorUtility.TryParseHtmlString(def.hexColor, out Color c))
            projectionText.color = c;
        else
            projectionText.color = Color.white;

        projectionText.text = def.displayName;
        projectionText.alpha = 0f;

        // Fade in
        projectionText.DOFade(1f, wordFadeDuration);

        // Audio çal
        PlayColorAudio(def.audioPath);

        // Göstər
        yield return new WaitForSeconds(wordShowDuration);

        // Fade out
        projectionText.DOFade(0f, wordFadeDuration);
        yield return new WaitForSeconds(wordFadeDuration);
    }

    // ═══════════════════════════════════════════════════════════
    //  Phase 2 — Oyunçu Input
    // ═══════════════════════════════════════════════════════════

    private void BeginPlayerInputPhase()
    {
        _playerInputIdx = 0;
        _inputEnabled = true;
        EnableAllLeaves(true);
        SetStatus("Repeat the sequence!");
    }

    private void OnLeafTapped(HollowOakLeaf leaf)
    {
        if (!_inputEnabled) return;

        string expected = _currentSequence[_playerInputIdx];

        if (leaf.colorId == expected)
        {
            // ✓ Düzgün
            leaf.PlayCorrectAnim();
            PlaySFX(leafCorrectClip);

            _playerInputIdx++;

            if (_playerInputIdx >= _currentSequence.Count)
            {
                // Bütün ardıcıllıq tamamlandı
                StartCoroutine(RoundSuccessRoutine());
            }
        }
        else
        {
            // ✗ Yanlış
            _inputEnabled = false;
            leaf.PlayWrongAnim();
            PlaySFX(leafWrongClip);
            PlayMikaIncorrect();

            _failCount++;
            StartCoroutine(WrongAnswerRoutine());
        }
    }

    private IEnumerator WrongAnswerRoutine()
    {
        EnableAllLeaves(false);
        SetStatus("Try again!");

        yield return new WaitForSeconds(1.2f);

        if (_failCount >= 2)
        {
            // 2 xəta → sequence-i yenidən göstər
            SetStatus("Watch again...");
            _failCount = 0;
            yield return new WaitForSeconds(0.4f);
            StartCoroutine(ProjectionPhase());
        }
        else
        {
            // Yenidən cəhd
            BeginPlayerInputPhase();
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  Raund Uğuru
    // ═══════════════════════════════════════════════════════════

    private IEnumerator RoundSuccessRoutine()
    {
        _inputEnabled = false;
        EnableAllLeaves(false);

        lampyAnimator?.SetTrigger(AnimHappy);
        PlayMikaCorrect();
        PlaySFX(roundCompleteClip);

        SetStatus("");

        yield return new WaitForSeconds(1.5f);

        _roundIndex++;

        if (_roundIndex >= _db.rounds.Count)
        {
            // Bütün 7 raund bitdi → Fragment
            StartCoroutine(FragmentSequence());
        }
        else
        {
            // Növbəti raund
            StartRound();
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  Lampy Hint
    // ═══════════════════════════════════════════════════════════

    private void OnHintRequested()
    {
        if (!_inputEnabled) return;
        if (_hintsUsed >= maxHintsPerRound) return;

        _hintsUsed++;
        Debug.Log($"[HollowOak] Hint {_hintsUsed}/{maxHintsPerRound}");
        StartCoroutine(LampyHintRoutine());
    }

    private IEnumerator LampyHintRoutine()
    {
        _inputEnabled = false;

        string nextColor = _currentSequence[_playerInputIdx];

        // Lampy şad animasiya (yerindən tərpənmir)
        lampyAnimator?.SetTrigger(AnimHappy);

        // Düzgün yarpaq titrəyir
        if (_leafMap.ContainsKey(nextColor))
            _leafMap[nextColor].StartHintGlow();

        // Animasiya bitənə qədər gözlə
        yield return new WaitForSeconds(2.0f);

        _inputEnabled = true;
    }

    // ═══════════════════════════════════════════════════════════
    //  Fragment Sequence — Scroll Fragment ödülü
    // ═══════════════════════════════════════════════════════════

    private IEnumerator FragmentSequence()
    {
        // GDD: HO_10 ve HO_11 oyun bittikten SONRA, fragment verilmeden ÖNCE oynar
        if (PlayerPrefs.GetInt("HollowOakCompleted", 0) == 0)
        {
            PlayerPrefs.SetInt("HollowOakCompleted", 1);
            DialogueManager.Instance.OnDialogueEnded = OnFinalDialogueComplete;
            DialogueManager.Instance.StartDialogue("HO_10", DialogueKey.None);
        }
        else
        {
            OnFinalDialogueComplete();
        }
      
        yield break;
    }

    private void OnFinalDialogueComplete()
    {
        // HO_10 nextId1=HO_11, HO_11 nextId1="" → EndDialogue → bu callback → fragment UI
        StartCoroutine(ShowFragmentUI());
    }

    private IEnumerator ShowFragmentUI()
    {
        if (blurOverlay != null)
        {
            blurOverlay.gameObject.SetActive(true);
            blurOverlay.DOFade(1f, 0.8f);
        }

        yield return new WaitForSeconds(0.8f);

        PlaySFX(fragmentEarnedClip);

        if (fragmentSign != null) fragmentSign.SetActive(true);

        // Fragment zaten kazanılmışsa icon gösterme
        bool alreadyEarned = _gameData.scrollFragments != null
                          && _gameData.scrollFragments.Count > 0
                          && _gameData.scrollFragments.Contains(1);

        if (!alreadyEarned)
        {
            if (fragmentIcon != null)
            {
                fragmentIcon.gameObject.SetActive(true);
                fragmentIcon.DOScale(1.2f, 0.6f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
            }
        }
        else
        {
            if (fragmentIcon != null) fragmentIcon.gameObject.SetActive(false);
        }
    }

    private void OnFragmentCollected()
    {
        if (fragmentIcon != null) fragmentIcon.DOKill();

        // Fragment yalnız bir dəfə
        if (_gameData.scrollFragments == null)
            _gameData.scrollFragments = new System.Collections.Generic.List<int>();

        if (!_gameData.scrollFragments.Contains(1))
        {
            _gameData.scrollFragments.Add(1);
            SaveSystem.Save(_gameData);
            Debug.Log("[HollowOak] First Scroll Fragment qazanıldı!");
        }

        if (fragmentSign != null) fragmentSign.SetActive(false);

        StartCoroutine(ReturnToMap());
    }

    private IEnumerator ReturnToMap()
    {
        yield return new WaitForSeconds(0.5f);

        if (blurOverlay != null)
            blurOverlay.DOFade(0f, 0.3f).OnComplete(() =>
                GameManager.Instance.OpenScene((int)Scenes.MAP));
        else
            GameManager.Instance.OpenScene((int)Scenes.MAP);
    }

    // ═══════════════════════════════════════════════════════════
    //  UI Helpers
    // ═══════════════════════════════════════════════════════════

    private void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
    }

    private void UpdateRoundText()
    {
        if (roundText != null)
            roundText.text = $"Round {_roundIndex + 1} / {_db.rounds.Count}";
    }

    private void EnableAllLeaves(bool state)
    {
        foreach (string cid in CurrentRound.availableColors)
            if (_leafMap.ContainsKey(cid))
                _leafMap[cid].SetInteractable(state);
    }

    // ═══════════════════════════════════════════════════════════
    //  Audio Helpers
    // ═══════════════════════════════════════════════════════════

    private void PlayColorAudio(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        string clean = System.IO.Path.ChangeExtension(path, null);
        AudioClip clip = Resources.Load<AudioClip>(clean);
        if (clip == null) { Debug.LogWarning($"[HollowOak] Audio yox: {clean}"); return; }
        colorAudioSource.Stop();
        colorAudioSource.clip = clip;
        colorAudioSource.Play();
    }

    private void PlaySFX(AudioClip clip)
    {
        if (sfxAudioSource == null || clip == null) return;
        sfxAudioSource.PlayOneShot(clip);
    }

    private void PlayMikaCorrect()
    {
        if (mikaFeedbackSource == null || mikaCorrectClips == null
            || mikaCorrectClips.Length == 0) return;
        mikaFeedbackSource.PlayOneShot(
            mikaCorrectClips[Random.Range(0, mikaCorrectClips.Length)]);
    }

    private void PlayMikaIncorrect()
    {
        if (mikaFeedbackSource == null || mikaIncorrectClips == null
            || mikaIncorrectClips.Length == 0) return;
        mikaFeedbackSource.PlayOneShot(
            mikaIncorrectClips[Random.Range(0, mikaIncorrectClips.Length)]);
    }
}