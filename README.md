# Mystic Abyss III — Aethelgard, Üçüncü Kitap

PS1 / Daggerfall havasında, Türkçe bir açık dünya RPG demosu (Unity 6, URP).

## Oynamak
1. [Son sürümden](../../releases/latest) **MysticAbyssLauncher.exe** dosyasını indir, boş bir klasöre koy ve aç.
2. Launcher oyunu indirir, sonraki açılışlarda da yeni sürümü kendisi kurar. Kayıtların güncellemede silinmez.

Windows, imzasız programlarda mavi bir uyarı gösterebilir ("Ek bilgi" → "Yine de çalıştır").

**Kontroller:** WASD · Fare · Shift koş · Ctrl eğil · Sol tık saldır · Sağ tık blok · R büyü · E etkileşim / eşya taşı · I J M · X otomatik yürü · V kamera · F5 / F9 hızlı kayıt

## Geliştirme
- Unity `6000.7.1f1` ile aç. Bütün sahne koddan kurulur: `Assets/Scripts`.
- Derleme: `Unity -batchmode -projectPath . -executeMethod BuildTool.Build -quit` → `Build/`
- Yeni sürüm: `Assets/Scripts/Data.cs` içindeki `VERSION` değerini artır, derle, sonra `Launcher/publish.ps1`.

## Emeği geçenler (hepsi CC0)
Poly Haven (zemin, taş, ahşap dokuları, bitkiler) · Kenney (dokular, sesler) · System G6 (karakterler, silahlar, eşyalar) · CDmir (dev sıçan, keşiş) · Micket (kurt) · OpenGameArt bitki ve ses katkıcıları.
Ayrıntılar: `Assets/ThirdParty/Licenses`. Fontlar: Cinzel, Alegreya (SIL OFL).
