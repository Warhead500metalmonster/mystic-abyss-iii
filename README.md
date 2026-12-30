# Mystic Abyss III — Aethelgard, Üçüncü Kitap

PS1 / Daggerfall havasında, üçüncü şahıs, Türkçe bir açık dünya RPG demosu (Unity 6, URP).

## Oynamak
1. [Son sürümden](../../releases/latest) **MysticAbyssLauncher.exe** dosyasını indir, boş bir klasöre koy ve aç.
2. Launcher oyunu indirir, sonraki açılışlarda da yeni sürümü kendisi kurar. Kayıtların güncellemede silinmez.

Windows, imzasız programlarda mavi bir uyarı gösterebilir ("Ek bilgi" → "Yine de çalıştır").

**Kontroller:** WASD · Fare · Shift koş · Boşluk takla · Sol Alt zıpla · Sol tık saldır (basılı tut: ağır) · Sağ tık blok / savuştur · F tekme · Q hedefe kilitlen · R büyü · E etkileşim · I J K M · G favoriler · V omuz değiştir · F5 / F9 hızlı kayıt · F10 geliştirici menüsü

**Gamepad:** tam destek, ekranda Xbox / PlayStation tuş simgeleri. RB saldır · RT ağır · LB blok · LT büyü · B takla / koş · A zıpla / etkileşim · X tekme · sağ çubuk tuşu kilitlen · View menüler

## Geliştirme
- Unity `6000.7.1f1` ile aç. Bütün sahne koddan kurulur: `Assets/Scripts`.
- Derleme: `Unity -batchmode -projectPath . -executeMethod BuildTool.Build -quit` → `Build/`
- Yeni sürüm: `Assets/Scripts/Data.cs` içindeki `VERSION` değerini artır, derle, sonra `Launcher/publish.ps1`.

## Emeği geçenler (hepsi CC0)
Poly Haven (zemin, taş, ahşap dokuları, bitkiler) · Kenney (dokular, sesler, parçacıklar, çerçeveler) · Quaternius (karakterler, kıyafetler, insan animasyonları) · System G6 (karakterler, silahlar, eşyalar) · CDmir (dev sıçan, keşiş) · Micket (kurt) · OpenGameArt bitki ve ses katkıcıları.
Ayrıntılar: `Assets/ThirdParty/Licenses`. Fontlar: Cinzel, Alegreya (SIL OFL).

## Yasal
- **Kod:** `Assets/Scripts`, `Assets/Editor` ve `Launcher` içindeki kod [MIT Lisansı](LICENSE) ile sunulur. Hiçbir garanti verilmez.
- **Görseller, modeller, sesler ve fontlar:** Bu lisansa dahil değildir, yukarıdaki kendi lisanslarıyla gelirler (CC0 ve SIL OFL).
- **Unity:** Oyun Unity ile yapıldı. Unity'nin motoru, paketleri ve `Assets/TutorialInfo` içindeki şablon dosyaları Unity'nin kendi şartlarına tabidir. Unity, Unity Technologies'in markasıdır; bu oyun onlar tarafından desteklenmez.
- **Gizlilik:** Oyuna analiz, reklam ya da hesap eklemedim. Launcher yeni sürümü GitHub'a sorar ve oradan indirir, GitHub da her site gibi IP adresini görür. Unity'nin motoru donanım bilgisi gibi istatistikleri kendi sunucularına gönderebilir ([Unity gizlilik politikası](https://unity.com/legal/privacy-policy)). Kayıtların yalnızca bilgisayarında durur.
- **Esinlenmeler:** Daggerfall ve diğer oyun adları yalnızca tarzı anlatmak için geçer, sahiplerine aittir. Bu oyunun onlarla bağlantısı yoktur.
