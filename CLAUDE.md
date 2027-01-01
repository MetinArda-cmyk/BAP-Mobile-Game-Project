# BAP Mobile Game Project

Türkçe konuşanlar için İngilizce öğreten Unity mobil oyunu. Unity 6000.3.9f1, URP, uGUI, TextMeshPro. Ekip Türkçe konuşur.

## Kesin kural: script yok

**C# script'lerini (`Assets/Scripts/**/*.cs`) asla değiştirme ve yeni script ekleme.** Her iş içerikle yapılır: ders JSON'ları, sahne (`.unity`) dosyaları, asset'ler, `.meta` içe aktarma ayarları, ProjectSettings. Script'leri davranışı anlamak için okumak serbesttir. Bir şey script olmadan yapılamıyorsa bunu söyle, kendin ekleme.

## Seviye tasarımı: GDD

- Seviyelerin kaynağı GDD 13.1 "Tam Seviyeler" bölümüdür: [Docs/GDD_Bolumler.md](Docs/GDD_Bolumler.md). Bir seviye üzerinde çalışmadan önce ilgili bölümü oku.
- Asıl kaynak Notion'daki "Bölümler" sayfasıdır. Docs dosyası güncel değilse Notion'dan yenilenir.
- **Bilinçli GDD sapmaları.** Bunları "düzeltme":
  - Classroom 1: "Find the chair" görevi kaldırıldı. Sandalye görseli ve tıklama alanı sahnede kapalı.
  - Airport 2: Ece gizli. GDD'de bu seviyede yok.
  - Café 1: Kasa arka planında vitrin olmadığı için sandviç/pizza/salata/makarna test vitrini kasiyerin sağında duruyor ("Find the sandwich" buna bağlı).
  - Yurt arka planları: Yurt 1 resepsiyon ("erkek yurdu"), Yurt 2 asansörlü kat ("Level 3 Part 2 Background"), Yurt 3 lobi ("erkek yurdu"). "erkek yurdu dış cephe" bilerek kullanılmıyor.

## Nerede ne var

| Ne | Yer |
| --- | --- |
| Seviye sahneleri | `Assets/Scenes/StageScenes/<Ünite>Scenes/` (Airport, Classroom, Dormitory, LostProperty, CampusCafe, CareerEvent, DormRoom, ClothesShop, Kanlica, Polonezkoy, EventsOffice, Palace, CommonRoom, StudentHouse, Market) |
| Ders içerikleri | `Assets/Resources/Lessons/<Ünite>/*.json` (sahnedeki `SequencedLessonManager.lessonJsonFile` ile bağlı) |
| Arka planlar | `Assets/Resources/Bg Images/` |
| Karakterler | `Assets/Resources/Chracters/` (klasör adı bu yazımla) |
| NPC portre atlası | `Assets/Resources/Chracters/Portraits/NpcPortraits.png` + `NpcPortraits.asset` (TMP Sprite Asset) |
| Seviye haritası | `Assets/Scenes/MenuScenes/MainMenuScene.unity` → `StoryLevelSelectManager.levels` + `StoryLevelButton.levelIndex` |
| Build sahneleri | `ProjectSettings/EditorBuildSettings.asset` |

Haritada 55 seviye var (index 0–54, GDD 13.1.1–13.1.15). Eski "Kafede Sipariş" sahnesi (`DialogueScene.unity`) Build Settings'te duruyor ama haritanın `levels` listesinde yok. GDD'nin parçası değil.

## Ders JSON kuralları (SequencedLessonData)

- Adım türleri: `dialogue`, `point_click`, `matching`.
- Doğru "diyalog cevabı seçme" sorusundan sonra James'in cevabı bir sonraki diyalog turu olarak gösterilir.
- Anlatım satırları `speaker: ""` ile düz metindir. Diyalog metninde rich-text etiketi (`<i>`, `<size>` …) kullanma: daktilo efekti karakter karakter yazdığı için etiketler yarım görünür.
- İngiltere İngilizcesi ve güncel ülke adı kullanılır: "Turkey" değil "Türkiye".
- Gri "kelime desteği" notları kullanılmıyor.
- `completionMessage` biçimi: `"X COMPLETE\n\nNext: …"`.
- Eşleştirmede `customPairs[].pairId` = wordlist id, Türkçe anlamlar GDD'deki gibi. `WordMatchingGame` her sütunda en az çift sayısı kadar buton ister, yoksa tur atlanır.
- Font (LiberationSans SDF) ✓ ✗ ▸ karakterlerini içermez. Bunları metinlerde kullanma ("»" var).

## Sahne yapısı (üretilmiş seviye sahneleri)

- `Canvas` → `FullScreenBackground` → arka plan Image (AspectRatioFitter EnvelopeParent, oran 1170/2532). Bulma görevi hedefleri bu Image'ın çocuklarıdır: `ClickableObject` (`objectId` = JSON `targetObjectId`) + `ResponsiveClickTarget` (normalize konum/boyut, sol-alt orijin).
- `Safe Area` → `ScreenPanel` (`DialogueChoiceManager`, `runLessonOnStart: 0`, `animateCharacterEntrance: 0`) → TaskPanel, DialoguePanel, BlankSentencePanel (QuestionDimmer ile), ChoicePanel, FeedbackPanel, MatchingPanel, CompletionPanel, BackButton.
- Çizimi olmayan nesneler için test çizimleri `_TEST` sonekiyle adlandırılır. Gerçek görsel gelince test çizimi silinmez, kapatılır (`m_IsActive: 0`).
- SVG arka planlar: `.meta` içinde `svgType: 1` (Textured Sprite) ve `textureSize: 2048`. SVG köküne `width="1170px" height="2532px"` eklenir, yoksa doku kare olur ve görsel dikey uzar. Sprite referansı: `{fileID: 3286163911610860551, guid: <svg guid>, type: 3}`.
- James her zaman solda durur (görseli sağa bakar). NPC'ler sağda ve sola bakar. Bütün karakter SVG'leri sağa bakar; bu yüzden James dışındaki her NPC Image'ı aynalanır (`m_LocalScale.x: -1`, pivot x 0.5 — pivot kenarda olursa aynalanan görsel panelden taşar).

## Karakter gösterimi

`DialogueChoiceManager` yalnızca **bir** NPC resmini (`waiterImage`) öne çıkarıp soluklaştırabilir. Konuşmacı adı `speakerNameText`'e olduğu gibi yazılır. İki çözüm kullanılıyor:

1. **Tek NPC'li seviyeler** (Airport 1 ve 3, Classroom 1 ve 3, Yurt 1–3, Lost Property 3, Dorm Room 1–4, Polonezköy 2–4, Common Room 1): Sabit NPC Image, `waiterImage`'a bağlı. James konuşunca soluklaşır.
2. **Birden fazla NPC'li seviyeler** (Classroom 2, Lost Property 1/2/4, Café 1–3, Career 1–4, Shop 1–3, Kanlıca 1–4, Polonezköy 1, Events 1–3, Palace 1–4, Common Room 2–3, House 1–5, Market 1–5): Portreleri `speakerNameText` TMP sprite etiketleriyle çizer. Paneldeki `*Image` objeleri (JamesImage dahil) kapalıdır, `waiterImage: {fileID: 0}`.
   - JSON'da her turun `speaker` değeri: `İsim<pos=0%><sprite name="James"[ color=#999999]><pos=100%><sprite name="SonNPC"[ color=#999999]>`.
   - Konuşan parlak, diğeri `#999999` ile soluktur. Sağdaki NPC başka bir NPC konuşana kadar kalır. Anlatım satırında isim boştur.
   - `speakerNameText` ayarları: `m_spriteAsset` = NpcPortraits, `m_VerticalAlignment: 2048` (Baseline: portrelerin satırlar arasında kaymaması için), anchoredPosition y −32, kaydırma kapalı, başlangıç metni `<pos=0%><sprite name="James">`.
   - Atlas sırası: Priya, Amina, Ece, Deniz, Leyla, Zeynep, Mert (önlüklü), James, Hakan, MertCasual (önlüksüz), Selin, AminaV2 (defterli). Atlas 2048×2048, 4×3 hücre, hücre 448×634, hücreler arası 32 px boşluk (komşu karakter taşmasın diye), ekranda 400 birim yükseklik (glif `m_Scale` 0.63091). James dışındaki tüm portreler atlasta aynalıdır; Selin'in yaka kartındaki yazı düz kalacak şekilde düzeltildi. Yeni karakter eklenirse atlas PNG'si ve `NpcPortraits.asset` glif tablosu birlikte güncellenir.

Karakter–seviye eşleşmesi GDD'den gelir. Mert kafede ve Career 1'de önlüklü ("Mert V2") görünür. Ünite 7–15'te Mert önlüksüzdür (`MertCasual` portresi / `Mert.svg`). Amina V2 (not alan Amina), makale üzerinde çalıştığı Kanlıca 3 ve Polonezköy 2–3'te kullanılır.

## Çalışma notları

- Sahne YAML'ını elle değiştirdikten sonra şunları kontrol et: tekrar eden fileID, boşta kalan referans, `m_Father`/`m_Children` tutarlılığı.
- Unity editörü açıksa değişen sahneler editörde yeniden yüklenmeli (Reload).
- Kullanıcı istemedikçe commit atma.
