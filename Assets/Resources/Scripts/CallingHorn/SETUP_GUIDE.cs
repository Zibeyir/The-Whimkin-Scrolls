// ═══════════════════════════════════════════════════════════════════
//  CALLING HORN — QURAŞDIRMA REHBƏRİ
//  Bu fayl kod deyil, developer üçün qeyd sənədidir.
// ═══════════════════════════════════════════════════════════════════

// ──────────────────────────────────────────────────────────────────
//  1. PlayerData.cs — aşağıdakı iki sahəni ƏLAVƏ ET
// ──────────────────────────────────────────────────────────────────
/*
[System.Serializable]
public class PlayerData
{
    // ... mövcud sahələr ...

    // Calling Horn üçün (hər ikisini əlavə et):
    public bool hasSeenHornIntro   = false;   // ← artıq DialogueManager-dədir
    public int  callingHornTokens  = 0;       // ← bu yenidirdikcə əlavə et
}
*/

// ──────────────────────────────────────────────────────────────────
//  2. DialogueKey enum — HornStart artıq DialogueManager.cs-dədir ✓
// ──────────────────────────────────────────────────────────────────
/*
public enum DialogueKey
{
    None,
    OracleStart,
    WorkshopStart,
    BoilingStart,
    HornStart     // ← artıq var ✓
}
*/

// ──────────────────────────────────────────────────────────────────
//  3. CSV Dialogue — "HornIntro_01" sətirini əlavə et
//     (Mika-nın ilk dəfə izahat dialogu)
// ──────────────────────────────────────────────────────────────────
/*
  ID            | Type   | Anim    | Audio              | EN text
  HornIntro_01  | Speech | Excited | horn-EN-intro_01   | Welcome to The Calling Horn!
                                                           Listen to the phrase, then
                                                           repeat it. Let's begin! ^
  HornIntro_02  | Speech | Point   | horn-EN-intro_02   | Press the glowing Speak
                                                           button and say the phrase
                                                           out loud!
*/

// ──────────────────────────────────────────────────────────────────
//  4. Resources Qovluq Strukturu
// ──────────────────────────────────────────────────────────────────
/*
  Assets/
  └── Resources/
      └── The Calling Horn/
          └── Level1/
              ├── I am Mika.mp3
              ├── I am Mika T.png       ← doğru şəkil
              ├── I am Mika F1.png      ← yanlış şəkil 1
              ├── I am Mika F2.png      ← yanlış şəkil 2
              ├── Mika is a whimkin.mp3
              ├── ... (digər phraslar)

  ⚠️  JSON-dakı "audio" və "file" path-ları
      Resources/ qovluğuna görəlidir + extension silinir.
*/

// ──────────────────────────────────────────────────────────────────
//  5. Unity Scene Quraşdırması
// ──────────────────────────────────────────────────────────────────
/*
  Hierarchy:
  ─────────────────────────────────────────────────────────────────
  CallingHornScene
  ├── [Canvas]
  │   ├── DialoguePanel          ← mövcud DialogueManager bağlanır
  │   │
  │   ├── HornRoot               ← Horn vizual kök
  │   │   ├── HornMesh           (Animator → Horn "Play" trigger)
  │   │   ├── WaveAnim1          (SetActive ilə açılır/bağlanır)
  │   │   ├── WaveAnim2
  │   │   └── WaveAnim3
  │   │
  │   ├── ImageChoicesPanel      (başda inactive)
  │   │   ├── ImageOption1       ← ImageOptionUI komponenti
  │   │   │   ├── DisplayImage
  │   │   │   ├── CorrectOverlay (başda inactive, yaşıl checkmark)
  │   │   │   └── WrongOverlay   (başda inactive, qırmızı X)
  │   │   ├── ImageOption2
  │   │   └── ImageOption3
  │   │
  │   ├── SpeakButtonObj         ← SpeakButtonHandler komponenti
  │   │   ├── Button
  │   │   └── PulseImage         (glow ring)
  │   │
  │   ├── ReplayButton           ← Horn sesini yenidən çal
  │   │
  │   └── ProgressPanel
  │       ├── Rune1              (CallingHornManager.progressRunes[0])
  │       ├── Rune2
  │       ├── Rune3
  │       ├── Rune4
  │       └── Rune5
  │
  ├── CallingHornManagerObj
  │   └── CallingHornManager     ← bütün sahələri Inspector-dan bağla
  │
  ├── AudioSources
  │   ├── HornAudio              (hornAudioSource)
  │   └── SFXAudio               (sfxAudioSource)
  │
  └── Lampy
      └── Animator               (lampyAnimator — "Happy" / "Sad" triggerləri)

  ─────────────────────────────────────────────────────────────────
  Meta Voice SDK:
    1. Package Manager → "Voice SDK" paketini yüklə
    2. Wit.ai developer hesabında app yarat, token al
    3. Scenedə boş bir GameObject → "Wit" komponenti əlavə et
    4. App Config-ə tokeni yaz
    5. SpeakButtonHandler → witService sahəsinə sürüklə
  ─────────────────────────────────────────────────────────────────

  Lampy Animator Triggerləri:
    • "Happy" — düzgün cavab
    • "Sad"   — yanlış cavab
    • "Idle"  — normal vəziyyət

  ─────────────────────────────────────────────────────────────────
  CallingHornManager Inspector:
    callingHornJson      → The_Calling_Horn (TextAsset)
    hornAudioSource      → HornAudio
    sfxAudioSource       → SFXAudio
    tryAgainClip         → try_again.wav
    correctAnswerClip    → fanfare.wav
    wrongAnswerClip      → soft_wrong.wav
    hornAnimator         → HornMesh Animator
    waveAnim1/2/3        → WaveAnim1/2/3 GameObjects
    speakButton          → SpeakButtonObj
    replayHornButton     → ReplayButton
    imageChoicesPanel    → ImageChoicesPanel
    imageOption1/2/3     → ImageOption1/2/3
    progressRunes        → [Rune1, Rune2, Rune3, Rune4, Rune5]
    lampyAnimator        → Lampy Animator
    lampyHintPosition    → Düzgün şəkilin üzərindəki Transform
*/

// ──────────────────────────────────────────────────────────────────
//  6. Mikrofonsuz Cihaz Fallback
// ──────────────────────────────────────────────────────────────────
/*
  SpeakButtonHandler.useFallbackMode = true;
  Bu rejimdə oyunçu düyməyə basır → "mentally repeat" sayılır
  → birbaşa Step 2-yə keçir (şəkil seçimi).

  Runtime-da aktivləşdirmək üçün:
  speakButton.useFallbackMode = !SystemInfo.supportsAudioInput;
*/
