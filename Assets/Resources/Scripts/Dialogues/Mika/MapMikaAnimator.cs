using UnityEngine;

public class MapMikaAnimator : MonoBehaviour
{
    [Header("Ayarlar")]
    public Animator mikaAnimator;
    public float loopTime = 7f; // Hər neçə saniyədən bir işləsin
    public string helloTriggerName = "Hello"; // Animator-dakı animasiya Trigger-inin tam adı

    private float timer = 8f;

    void Update()
    {
        // Əgər DialogueManager varsa VƏ dialoq paneli ekranda aktivdirsə (görünürsə)
        if (DialogueManager.Instance != null && DialogueManager.Instance.dialoguePanel.gameObject.activeSelf)
        {
            // Dialoq gedən vaxt taymeri sıfırda saxlayırıq. 
            // Beləliklə, dialoq bitən kimi dərhal əl yelləmir, 7 saniyə gözləyir.
            timer = 0f;
            return;
        }

        // Dialoq yoxdursa, vaxtı saymağa başlayırıq
        timer += Time.deltaTime;

        // 7 saniyə tamam olanda animasiyanı işə salırıq
        if (timer >= loopTime)
        {
            if (mikaAnimator != null)
            {
                mikaAnimator.SetTrigger(helloTriggerName);
            }

            // Növbəti 7 saniyə üçün taymeri sıfırlayırıq
            timer = 0f;
        }
    }
    public void HelloSound()
    {
        AudioManager.Instance.PlaySFX(SoundType.Hello);
    }
}
