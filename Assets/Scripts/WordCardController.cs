using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class WordCardController : MonoBehaviour
{
    [Header("Kart UI")]
    [SerializeField] RectTransform cardContainer;
    [SerializeField] GameObject cardFront;
    [SerializeField] GameObject cardBack;

    [Header("Ön Yüz")]
    [SerializeField] TextMeshProUGUI englishText;
    [SerializeField] TextMeshProUGUI pronunciationText;
    [SerializeField] TextMeshProUGUI partOfSpeechText;
    [SerializeField] Button audioButton;

    [Header("Arka Yüz")]
    [SerializeField] TextMeshProUGUI exampleText;
    [SerializeField] TextMeshProUGUI turkishText;

    [Header("İlerleme")]
    [SerializeField] TextMeshProUGUI progressText;
    [SerializeField] Button backButton;

    [Header("Swipe Ayarları")]
    [SerializeField] float swipeThreshold = 100f;    // Kaç px sürüklenince geçer
    [SerializeField] float swipeAnimDuration = 0.25f;
    [SerializeField] float cardReturnDuration = 0.15f;

    // ─── İç değişkenler ──────────────────────────────────────────────────

    List<WordEntry> wordList = new List<WordEntry>();
    int currentIndex = 0;
    bool isCardFlipped = false;
    bool isSwiping = false;

    Vector2 dragStartPos;
    Vector3 cardOriginalPos;

    void Start()
    {
        cardOriginalPos = cardContainer.localPosition;
        SetupInput();
        backButton?.onClick.AddListener(OnBackPressed);
        audioButton?.onClick.AddListener(PlayAudio);

        // Test için: File 1'i yükle
        // Gerçekte bu LevelSelectManager'dan gelecek
        LoadWordsFromFile(1);
    }

    // ─── Kelime Yükleme ───────────────────────────────────────────────────

    public void LoadWordsFromFile(int fileId)
    {
        if (WordDataLoader.Instance == null)
        {
            Debug.LogError("[WordCard] WordDataLoader bulunamadı!");
            return;
        }

        List<WordEntry> allWords = WordDataLoader.Instance.GetWordsFromFile(fileId);

        // Feedback algoritmasıyla önceliklendir
        if (PlayerWordProgress.Instance != null)
            wordList = PlayerWordProgress.Instance.GetPrioritizedWords(allWords, 10);
        else
            wordList = allWords;

        currentIndex = 0;
        ShowCurrentCard();
    }

    public void LoadWordList(List<WordEntry> words)
    {
        wordList = words;
        currentIndex = 0;
        ShowCurrentCard();
    }

    // ─── Kart Gösterimi ───────────────────────────────────────────────────

    void ShowCurrentCard()
    {
        if (wordList.Count == 0) return;

        WordEntry word = wordList[currentIndex];

        // Ön yüzü doldur
        if (englishText) englishText.text = word.english;
        if (pronunciationText) pronunciationText.text = 
            string.IsNullOrEmpty(word.pronunciation) ? "" : $"/{word.pronunciation}/";
        if (partOfSpeechText) partOfSpeechText.text = word.partOfSpeech;

        // Arka yüzü doldur
        if (exampleText) exampleText.text = word.exampleSentence;
        if (turkishText) turkishText.text = 
            string.IsNullOrEmpty(word.turkish) ? "" : word.turkish;

        // İlerleme
        if (progressText) progressText.text = $"{currentIndex + 1} / {wordList.Count}";

        // Ön yüzden başla
        ShowFront();

        // Görüldü olarak kaydet
        PlayerWordProgress.Instance?.RecordWordSeen(word.id);
    }

    void ShowFront()
    {
        isCardFlipped = false;
        if (cardFront) cardFront.SetActive(true);
        if (cardBack) cardBack.SetActive(false);
    }

    void ShowBack()
    {
        isCardFlipped = true;
        if (cardFront) cardFront.SetActive(false);
        if (cardBack) cardBack.SetActive(true);
    }

    // ─── Kart Çevirme (Tap) ───────────────────────────────────────────────

    public void OnCardTapped()
    {
        if (isSwiping) return;

        if (!isCardFlipped)
            StartCoroutine(FlipAnimation(true));
        else
            StartCoroutine(FlipAnimation(false));
    }

    IEnumerator FlipAnimation(bool toBack)
    {
        float duration = 0.15f;
        float elapsed = 0f;

        // Küçül
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            cardContainer.localScale = new Vector3(Mathf.Lerp(1f, 0f, t), 1f, 1f);
            yield return null;
        }

        // İçeriği değiştir
        if (toBack) ShowBack(); else ShowFront();

        // Büyü
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            cardContainer.localScale = new Vector3(Mathf.Lerp(0f, 1f, t), 1f, 1f);
            yield return null;
        }

        cardContainer.localScale = Vector3.one;
    }

    // ─── Swipe Input ──────────────────────────────────────────────────────

    void SetupInput()
    {
        // CardContainer'a bir EventTrigger veya ayrı bir input handler ekleyebilirsin.
        // Şimdilik Update'te touch input kullanıyoruz.
    }

    void Update()
    {
        HandleTouchInput();
    }

    void HandleTouchInput()
    {
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        switch (touch.phase)
        {
            case TouchPhase.Began:
                dragStartPos = touch.position;
                isSwiping = false;
                break;

            case TouchPhase.Moved:
                float deltaX = touch.position.x - dragStartPos.x;
                float deltaY = touch.position.y - dragStartPos.y;

                // Yatay hareket baskınsa swipe
                if (Mathf.Abs(deltaX) > Mathf.Abs(deltaY) && Mathf.Abs(deltaX) > 20f)
                {
                    isSwiping = true;
                    cardContainer.localPosition = cardOriginalPos + new Vector3(deltaX * 0.5f, 0f, 0f);
                }
                break;

            case TouchPhase.Ended:
                float swipeDelta = touch.position.x - dragStartPos.x;

                if (isSwiping && Mathf.Abs(swipeDelta) > swipeThreshold)
                {
                    if (swipeDelta > 0)
                        SwipeRight(); // Biliyorum
                    else
                        SwipeLeft();  // Bilmiyorum / Sonraki
                }
                else if (!isSwiping)
                {
                    OnCardTapped();
                }
                else
                {
                    StartCoroutine(ReturnCard());
                }

                isSwiping = false;
                break;
        }
    }

    // ─── Swipe Aksiyonları ────────────────────────────────────────────────

    void SwipeLeft()
    {
        // Sonraki kart veya "bilmiyorum"
        string wordId = wordList[currentIndex].id;
        PlayerWordProgress.Instance?.RecordWrong(wordId);
        StartCoroutine(SwipeAnimation(-1));
    }

    void SwipeRight()
    {
        // "Biliyorum" - doğru
        string wordId = wordList[currentIndex].id;
        PlayerWordProgress.Instance?.RecordCorrect(wordId);
        StartCoroutine(SwipeAnimation(1));
    }

    IEnumerator SwipeAnimation(int direction)
    {
        float targetX = direction * Screen.width * 1.2f;
        float elapsed = 0f;
        Vector3 startPos = cardContainer.localPosition;
        Vector3 endPos = new Vector3(targetX, startPos.y, 0f);

        while (elapsed < swipeAnimDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / swipeAnimDuration);
            cardContainer.localPosition = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        // Sonraki kelime
        currentIndex++;

        if (currentIndex >= wordList.Count)
        {
            OnSessionComplete();
            yield break;
        }

        // Karşı taraftan gir
        cardContainer.localPosition = new Vector3(-direction * Screen.width * 1.2f, startPos.y, 0f);
        ShowCurrentCard();

        // Ortaya gel
        elapsed = 0f;
        while (elapsed < swipeAnimDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / swipeAnimDuration);
            cardContainer.localPosition = Vector3.Lerp(cardContainer.localPosition, cardOriginalPos, t);
            yield return null;
        }

        cardContainer.localPosition = cardOriginalPos;
    }

    IEnumerator ReturnCard()
    {
        float elapsed = 0f;
        Vector3 startPos = cardContainer.localPosition;

        while (elapsed < cardReturnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / cardReturnDuration);
            cardContainer.localPosition = Vector3.Lerp(startPos, cardOriginalPos, t);
            yield return null;
        }

        cardContainer.localPosition = cardOriginalPos;
    }

    // ─── Ses ─────────────────────────────────────────────────────────────

    void PlayAudio()
    {
        if (wordList.Count == 0) return;

        WordEntry word = wordList[currentIndex];

        if (!string.IsNullOrEmpty(word.audioFile))
        {
            AudioClip clip = Resources.Load<AudioClip>($"Audio/{word.audioFile}");
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
                return;
            }
        }

        // Ses dosyası yoksa TTS — ileride entegre edilecek
        Debug.Log($"[WordCard] TTS: {word.english}");
    }

    // ─── Oturum Sonu ──────────────────────────────────────────────────────

    void OnSessionComplete()
    {
        Debug.Log("[WordCard] Oturum tamamlandı!");
        PlayerWordProgress.Instance?.DebugPrintAll();
        // İleride: SonuçPanel'i göster, ana menüye dön
    }

    public void OnBackPressed()
    {
        PlayerWordProgress.Instance?.SaveProgress();
        SceneManager.LoadScene("MainScene");
    }
}