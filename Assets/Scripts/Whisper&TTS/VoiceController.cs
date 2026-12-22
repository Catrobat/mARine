using UnityEngine;
using System.Threading.Tasks;

// Required namespaces from the Whisper package
using Whisper;
using Whisper.Utils;

public class VoiceController : MonoBehaviour
{
    // --- Public Events ---
    // Other scripts can subscribe to these events to get results
    public event System.Action<string> OnTranscriptionReceived;

    // --- Inspector References ---
    [Tooltip("The WhisperManager component for transcription.")]
    public WhisperManager whisperManager;
    
    [Tooltip("The MicrophoneRecord component for recording audio.")]
    public MicrophoneRecord microphoneRecord;

    private void Awake()
    {
        if (microphoneRecord == null)
        {
            Debug.LogError("VoiceController: MicrophoneRecord reference is missing.");
            return;
        }

        // Subscribe to the event that fires when the microphone has finished recording
        microphoneRecord.OnRecordStop += HandleRecordingStopped;
    }

    private void OnDestroy()
    {
        // Always unsubscribe from events when the object is destroyed
        if (microphoneRecord != null)
            microphoneRecord.OnRecordStop -= HandleRecordingStopped;
    }

    /// <summary>
    /// Call this method from other scripts to start listening for voice input.
    /// </summary>
    public void StartListening()
    {
        if (microphoneRecord == null)
        {
            Debug.LogError("VoiceController: Cannot start listening; MicrophoneRecord is missing.");
            return;
        }

        if (!microphoneRecord.IsRecording)
        {
            Debug.Log("VoiceController: Starting to listen...");
            microphoneRecord.StartRecord();
        }
    }

    /// <summary>
    /// Call this method from other scripts to manually stop listening.
    /// </summary>
    public void StopListening()
    {
        if (microphoneRecord == null) return;

        if (microphoneRecord.IsRecording)
        {
            Debug.Log("VoiceController: Manually stopping listening.");
            microphoneRecord.StopRecord();
        }
    }

    /// <summary>
    /// This method is called automatically when the MicrophoneRecord stops.
    /// </summary>
    private async void HandleRecordingStopped(AudioChunk recordedAudio)
    {
        if (whisperManager == null)
        {
            Debug.LogError("VoiceController: WhisperManager reference is missing.");
            return;
        }

        Debug.Log("VoiceController: Recording stopped. Processing transcription...");

        try
        {
            // Asynchronously get the transcription from Whisper
            var result = await whisperManager.GetTextAsync(
                recordedAudio.Data,
                recordedAudio.Frequency,
                recordedAudio.Channels);

            if (this == null) return;

            if (result != null)
            {
                string transcription = result.Result;
                Debug.Log($"VoiceController: Transcription received: \"{transcription}\"");

                // Fire the event with the final transcription text.
                OnTranscriptionReceived?.Invoke(transcription);
            }
            else
            {
                Debug.LogError("VoiceController: Transcription failed.");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"VoiceController: Transcription threw an exception: {ex.Message}");
        }
    }

    // --- BONUS: AI and TTS Placeholder ---
    /*
    private async Task GetAnswerFromAI(string userQuestion)
    {
        // 1. Send 'userQuestion' to your OpenAI Chat API wrapper.
        // string aiResponse = await openAIChat.Ask(userQuestion);

        // 2. Log the response.
        // Debug.Log($"AI Response: {aiResponse}");

        // 3. Send the AI response to your TTS script to be spoken aloud.
        // openAITTS.StartTTS(aiResponse);
    }
    */
}
