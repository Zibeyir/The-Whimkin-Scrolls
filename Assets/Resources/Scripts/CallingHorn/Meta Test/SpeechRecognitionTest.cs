using System.IO;
using HuggingFace.API;
using Meta.WitAi;
using Oculus.Voice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpeechRecognitionTest : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Voice Configuration")]
    [SerializeField] private AppVoiceExperience voiceExperience;

    private void Awake()
    {
        // SDK-nın event-lərini koda bağlayırıq
        voiceExperience.VoiceEvents.OnFullTranscription.AddListener(OnTranscriptionFinished);
        voiceExperience.VoiceEvents.OnError.AddListener(OnTranscriptionError);
        voiceExperience.VoiceEvents.OnRequestCreated.AddListener(OnRequestStarted);
    }

    private void Start()
    {
        startButton.onClick.AddListener(StartListening);
        stopButton.onClick.AddListener(StopListening);

        stopButton.interactable = false;
        statusText.text = "Ready to test Meta Voice";
    }

    private void StartListening()
    {
        statusText.color = Color.white;
        statusText.text = "Listening... (Talk now)";

        startButton.interactable = false;
        stopButton.interactable = true;

        // Meta Voice SDK mikrofonu aktivləşdirir
        voiceExperience.Activate();
    }

    private void StopListening()
    {
        statusText.text = "Processing voice...";
        stopButton.interactable = false;

        // Danışığı bitirdiyimizi bildiririk
        voiceExperience.Deactivate();
    }

    // Nəticə uğurlu olanda çağırılır
    private void OnTranscriptionFinished(string response)
    {
        statusText.color = Color.white;
        statusText.text = "Heard: " + response;
        startButton.interactable = true;

        Debug.Log("Full Transcription: " + response);
    }

    // Xəta baş verəndə çağırılır
    private void OnTranscriptionError(string error, string message)
    {
        statusText.color = Color.red;
        statusText.text = "Error: " + message;
        startButton.interactable = true;
        stopButton.interactable = false;

        Debug.LogError($"Wit Error: {error} - {message}");
    }

    private void OnRequestStarted(WitRequest request)
    {
        Debug.Log("Voice request sent to Wit.ai");
    }
}
