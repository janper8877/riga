using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class Pet : MonoBehaviour
{
    [Header("Stats")]
    public int hunger = 50;
    public int happiness = 50;
    public int health = 50;

    [Header("UI")]
    public TMP_Text statsText;
    public Image petImage;

    [Header("Sprites")]
    public Sprite happySprite;
    public Sprite normalSprite;
    public Sprite sadSprite;
    public Sprite crySprite;
    public Sprite deadSprite;
    public Sprite coffinSprite;
    public Sprite eatSprite;
    public Sprite playSprite;
    public Sprite careSprite;
    public Sprite outfit_banana;
    public Sprite randomSprite;

    [Header("Random Events")]
    public TMP_Text speechText;
    [TextArea] public string[] randomMessages;
    public float randomInterval = 30f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip happy;
    public AudioClip dead;
    public AudioClip eat;
    public AudioClip talk;
    public AudioClip care;

    // --- Stan wewnętrzny ---
    private enum PetState { Happy, Normal, Sad, Cry, Dead, Coffin }
    private PetState currentState;

    private float statTimer = 0f;
    private float randomTimer = 0f;

    // Priorytet wyświetlania sprite'ów (wyższy = ważniejszy)
    private enum SpriteOverride { None = 0, Eat = 1, Banana = 2, Play = 3, Care = 4}
    private SpriteOverride activeOverride = SpriteOverride.None;

    void Start()
    {
        ClampStats();
        UpdateUI();
        RefreshSprite();
    }

    void Update()
    {
        statTimer += Time.deltaTime;
        if (statTimer >= 1f)
        {
            statTimer = 0f;
            hunger = Mathf.Max(0, hunger - 1);
            happiness = Mathf.Max(0, happiness - 1);
            if (hunger < 20) health = Mathf.Max(0, health - 1);
            ClampStats();
            UpdateUI();
            // Sprite aktualizujemy tylko gdy nie ma override'u
            if (activeOverride == SpriteOverride.None)
                RefreshSprite();
        }

        randomTimer += Time.deltaTime;
        if (randomTimer >= randomInterval)
        {
            randomTimer = 0f;
            StartCoroutine(RandomEventRoutine());
        }
    }

    // --- Akcje gracza ---

    public void Feed()
    {
        hunger = Mathf.Min(100, hunger + 20);
        ClampStats();
        UpdateUI();
        ShakePet();
        Play3Sec(eat, 1.2f, 1f);
        StartCoroutine(ShowOverrideSprite(eatSprite, SpriteOverride.Eat, 1.0f));
    }

    public void WearBanana()
    {
        ShakePet();
        StartCoroutine(ShowOverrideSprite(outfit_banana, SpriteOverride.Banana, 1.5f));
    }

    public void Care()
    {
        health = Mathf.Min(100, health + 20);
        ClampStats();
        UpdateUI();
        ShakePet();
        Play3Sec(care, 1f, 0.8f);
        if (activeOverride == SpriteOverride.None) RefreshSprite();
        StartCoroutine(ShowOverrideSprite(careSprite, SpriteOverride.Care, 0.7f));
    }

    public void Play()
    {
        happiness = Mathf.Min(100, happiness + 20);
        hunger = Mathf.Max(0, hunger - 5);
        ClampStats();
        UpdateUI();
        ShakePet();
        Play3Sec(happy, 0.3f, 1.0f);
        if (activeOverride == SpriteOverride.None) RefreshSprite();
        StartCoroutine(ShowOverrideSprite(playSprite, SpriteOverride.Play, 1.0f));
    }

    // --- Sprite i stan ---

    // Główna logika: jaki sprite powinien być teraz
    void RefreshSprite()
    {
        if (petImage == null) return;

        PetState newState = CalculateState();
        petImage.sprite = StateToSprite(newState);

        if (newState != currentState)
        {
            currentState = newState;
            if (currentState == PetState.Happy) PlaySound(null);
            if (currentState == PetState.Coffin) PlaySound(dead);
        }
    }

    PetState CalculateState()
    {
        if (health <= 0) return PetState.Coffin;
        int avg = (hunger + happiness + health) / 3;
        if (avg > 70) return PetState.Happy;
        if (avg > 50) return PetState.Normal;
        if (avg > 35) return PetState.Sad;
        if (avg > 25) return PetState.Cry;
        if (avg > 15) return PetState.Dead;
        return PetState.Coffin;
    }

    Sprite StateToSprite(PetState state) => state switch
    {
        PetState.Happy => happySprite,
        PetState.Normal => normalSprite,
        PetState.Sad => sadSprite,
        PetState.Cry => crySprite,
        PetState.Dead => deadSprite,
        _ => coffinSprite,
    };

    // Tymczasowy sprite z priorytetem – wyższy priorytet wygrywa
    IEnumerator ShowOverrideSprite(Sprite sprite, SpriteOverride priority, float duration)
    {
        if (priority < activeOverride) yield break; // coś ważniejszego już gra

        activeOverride = priority;
        petImage.sprite = sprite;
        yield return new WaitForSeconds(duration);

        // Wracamy tylko jeśli nikt nas nie zastąpił
        if (activeOverride == priority)
        {
            activeOverride = SpriteOverride.None;
            RefreshSprite();
        }
    }

    // --- Losowe zdarzenia ---

    IEnumerator RandomEventRoutine()
    {
        if (speechText == null || randomMessages.Length == 0) yield break;

        Sprite saved = petImage.sprite;
        //petImage.sprite = randomSprite;
        speechText.text = randomMessages[Random.Range(0, randomMessages.Length)];
        
        Play3Sec(talk, 1f, 2f);

        yield return new WaitForSeconds(3f);

        speechText.text = "";
        // Wróć do właściwego sprite'a (uwzględniając override)
        if (activeOverride == SpriteOverride.None)
            RefreshSprite();
        // jeśli override aktywny – zostaje, on sam się wyczyści
    }

    // --- UI ---

    void UpdateUI()
    {
        if (statsText != null)
            statsText.text = $"Hunger: {hunger}\nHappiness: {happiness}\nHealth: {health}";
    }

    void ClampStats()
    {
        hunger = Mathf.Clamp(hunger, 0, 100);
        happiness = Mathf.Clamp(happiness, 0, 100);
        health = Mathf.Clamp(health, 0, 100);
    }

    // --- Audio ---

    public void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null) return;
        audioSource.PlayOneShot(clip);
    }

    public void Play3Sec(AudioClip clip, float startTime, float duration)
    {
        if (clip == null || audioSource == null) return;
        audioSource.clip = clip;
        audioSource.time = startTime;
        audioSource.Play();
        Invoke(nameof(StopSound), duration);
    }

    void StopSound() => audioSource.Stop();

    // --- Animacje ---

    public void ShakePet(float duration = 0.3f, float strength = 5f)
    {
        StartCoroutine(ShakeRoutine(duration, strength));
    }

    IEnumerator ShakeRoutine(float duration, float strength)
    {
        Vector3 origin = petImage.rectTransform.anchoredPosition;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            petImage.rectTransform.anchoredPosition = origin + new Vector3(
                Random.Range(-strength, strength),
                Random.Range(-strength, strength), 0);
            yield return null;
        }
        petImage.rectTransform.anchoredPosition = origin;
    }
}
