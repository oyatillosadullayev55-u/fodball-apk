<div align="center">

# ⚽ Football Legends

**Unity 6 da yozilgan 3D futbol o'yini — Figma dizayni asosida**

![Unity](https://img.shields.io/badge/Unity-6.6-000000?style=flat-square&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-9.0-512BD4?style=flat-square&logo=csharp&logoColor=white)
![UI Toolkit](https://img.shields.io/badge/UI-Toolkit-2F80ED?style=flat-square)
![Platform](https://img.shields.io/badge/Android%20%7C%20Windows-F5C518?style=flat-square&labelColor=0B1530)
[![Core tests](https://github.com/oyatillosadullayev55-u/fodball-apk/actions/workflows/core-checks.yml/badge.svg)](https://github.com/oyatillosadullayev55-u/fodball-apk/actions/workflows/core-checks.yml)
![APK](https://img.shields.io/badge/APK-18.5%20MB-27C281?style=flat-square&logo=android&logoColor=white)

<a href="https://github.com/oyatillosadullayev55-u/fodball-apk/releases/latest/download/FootballLegends.apk">
  <img src="https://img.shields.io/badge/%E2%AC%87%20%20APK%20YUKLAB%20OLISH-F5C518?style=for-the-badge&logo=android&logoColor=0B1530&labelColor=F5C518" alt="APK yuklab olish" height="46">
</a>

[📱 APK](#-android-apk) ·
[Skrinshotlar](#-skrinshotlar) ·
[Imkoniyatlar](#-imkoniyatlar) ·
[Boshqaruv](#-boshqaruv) ·
[Ishga tushirish](#-ishga-tushirish) ·
[Arxitektura](#-arxitektura)

<br>

<img src="docs/screenshots/02-match.jpg" alt="11 ga 11 match" width="100%">

</div>

> **Hech qanday tashqi asset yo'q.** Stadion, futbolchilar, to'p, maysa va ovozlar to'liq koddan
> quriladi. Sahnaga hech narsa qo'yish shart emas — **Play** bosilganda o'yin o'zi ishga tushadi.

## 📱 Android APK

| | |
| :--- | :--- |
| **Hajmi** | 18,5 MB |
| **Talab** | Android 8.0+ (API 26), 64-bit (ARM64) telefon |
| **Ekran** | yotiq (landscape) |
| **Internet** | kerak emas — progress telefonda saqlanadi |

**[⬇ FootballLegends.apk ni yuklab olish](https://github.com/oyatillosadullayev55-u/fodball-apk/releases/latest/download/FootballLegends.apk)** ·
[barcha versiyalar](https://github.com/oyatillosadullayev55-u/fodball-apk/releases)

**O'rnatish:** APK faylni telefonga ko'chiring → oching → *"Noma'lum manbalardan o'rnatish"* ga ruxsat bering → **Install**.

APK'ni o'zingiz yig'ish: Unity'da **Tools → Football Legends → Build Android APK** → `Builds/Android/FootballLegends.apk`.

<details>
<summary><b>APK nega kichik?</b></summary>

<br>

| Qism | Hajmi |
| :--- | ---: |
| Unity dvigateli (`libunity.so`) | ~18 MB* |
| O'yin kodi (IL2CPP, `libil2cpp.so`) | ~15 MB* |
| O'yin ma'lumotlari (rasmlar, UI, sahna) | ~2,5 MB |

<sub>* siqilmagan hajm; APK ichida siqilib, jami 18,5 MB bo'ladi.</sub>

- Grafika (stadion, maysa, to'p, futbolchilar) va ovozlar **fayl emas** — o'yin ochilganda koddan yasaladi.
- Ishlatilmagan kod va Unity modullari olib tashlanadi (*Managed Stripping: High*, *Strip Engine Code*).
- IL2CPP hajm uchun optimallashtirilgan, faqat ARM64, assetlar LZ4HC bilan siqilgan.

</details>

> [!NOTE]
> APK Unity'ning debug kaliti bilan imzolangan — telefonga to'g'ridan-to'g'ri o'rnatish uchun.
> Google Play'ga yuklash uchun o'z kalitingiz bilan **App Bundle (.aab)** yig'ish kerak.

## 🆕 v1.1 — yangi

- **UI to'liq koddan chizilgan:** 24 ta vektor ikonka (`Painter2D`), gradient fonlar, yorug'lik effektlari — bitta ham PNG ikonka yo'q.
- **Splash ekran:** aylanuvchi to'p, logotip va yuklanish chizig'i.
- **Silliq o'tishlar:** ekranlar paydo bo'lishida fade + slide animatsiyasi.
- **Telefon "chuqurchasi" (notch):** UI xavfsiz hudud (*safe area*) ichida qoladi.
- **Tezroq:** statik batching, GPU instancing, moslashuvchan soya va tomoshabinlar zichligi — match ~54 FPS, penalti ~60 FPS (o'rtacha noutbuk).
- Ingichka, dizaynga mos scroll chiziqlari; telefonda birinchi ishga tushishda o'rta sifat.

## 📸 Skrinshotlar

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/00-splash.jpg" alt="Splash"></td>
    <td width="50%"><img src="docs/screenshots/07-team.jpg" alt="My Team"></td>
  </tr>
  <tr>
    <td align="center"><b>Splash</b><br><sub>koddan chizilgan logotip va to'p</sub></td>
    <td align="center"><b>My Team</b><br><sub>sxema, tarkib va zaxira</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/01-home.jpg" alt="Bosh menyu"></td>
    <td width="50%"><img src="docs/screenshots/03-penalty.jpg" alt="Penalti"></td>
  </tr>
  <tr>
    <td align="center"><b>Bosh menyu</b><br><sub>Figma 01 — Home Dashboard</sub></td>
    <td align="center"><b>Penalti</b><br><sub>sakrovchi darvozabon, kuch va aniqlik</sub></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/06-tactics.jpg" alt="Taktika"></td>
    <td><img src="docs/screenshots/04-store.jpg" alt="Do'kon"></td>
  </tr>
  <tr>
    <td align="center"><b>Tactics Board</b><br><sub>sxema, mentalitet, presetlar</sub></td>
    <td align="center"><b>Store</b><br><sub>paketlar va kunlik bonus</sub></td>
  </tr>
</table>

<sub>Skrinshotlar tayyor Windows build'idan avtomatik olingan (`-fl-smoketest`).</sub>

## ✨ Imkoniyatlar

<table>
<tr>
<td width="50%" valign="top">

### ⚽ Match
- 22 o'yinchi, jamoa AI'si va 4 ta sxema
- Ikki taym, aut, burchak, darvozadan zarba
- Faul, jarima to'pi va penalti
- Zaryadlanadigan zarba, pas, uzun pas, skill
- Gol takrori kamerasi va tribuna bayrami
- Minimap, sharh lentasi, to'liq statistika

</td>
<td width="50%" valign="top">

### 🏟️ Klub
- Tarkib almashtirish va *Auto lineup*
- Futbolchilarni kuchaytirish va mashg'ulot
- Paketlar va transfer bozori
- Yutuqlar, karyera, XP va darajalar
- UCL finali va chempionlik ekrani
- Progress qurilmada saqlanadi

</td>
</tr>
</table>

## 🎨 Figma → Unity

Dizayn: **[Football Legends — Game UI](https://www.figma.com/design/1XljObIX43IYoCNyajn8CF/Football-Legends-%E2%80%94-Game-UI)**

| Figma kadri | Unity | Fayl |
| :--- | :--- | :--- |
| 01 — Home Dashboard | Bosh menyu | `UI/HomeScreen.cs` |
| 02 / 05 — My Team, Squad Builder | Tarkib va kuchaytirish | `UI/ClubScreens.cs` |
| 03 — Tournaments · Transfer Market | Turnirlar, transferlar | `UI/ProgressScreens.cs` · `UI/ClubScreens.cs` |
| 04 — Live Match HUD | Match HUD | `UI/MatchScreen.cs` |
| 06 — Store | Do'kon | `UI/ClubScreens.cs` |
| 07 — Achievements | Yutuqlar | `UI/ProgressScreens.cs` |
| 08 — Player Career | Karyera | `UI/ProgressScreens.cs` |
| 09 — Training Center | Mashg'ulot | `UI/ProgressScreens.cs` |
| 10 — Game Settings | Sozlamalar | `UI/ProgressScreens.cs` |
| 11 — Tactics Board | Taktika | `UI/ClubScreens.cs` |

UI — **UI Toolkit**, 1920×1080 asosida masshtablanadi. Dizayn tokenlari
[`Theme.uss`](Assets/FootballLegends/Resources/UI/Theme.uss) da:

| Token | Rang | Qayerda |
| :--- | :--- | :--- |
| Fon | `#050B1A` | ekran foni |
| Panel | `#0B1530` | kartalar va panellar |
| Oltin | `#F5C518` | asosiy tugmalar, aksentlar |
| Ko'k | `#2F80ED` | ikkinchi darajali tugmalar |
| Yashil | `#27C281` | muvaffaqiyat, mashg'ulot |

## 🎮 Boshqaruv

| Harakat | ⌨️ Klaviatura | 🎮 Gamepad | 📱 Telefon |
| :--- | :---: | :---: | :---: |
| Yurish | <kbd>W</kbd><kbd>A</kbd><kbd>S</kbd><kbd>D</kbd> | chap stik | joystick |
| Sprint | <kbd>Shift</kbd> | RT / RB | SPRINT |
| Zarba *(ushlab turing)* / Tackle | <kbd>J</kbd> / <kbd>Space</kbd> | B | SHOOT / TACKLE |
| Pas / almashtirish | <kbd>K</kbd> | A | PASS / SWITCH |
| Uzun pas | <kbd>L</kbd> | X | LOB |
| Skill | <kbd>I</kbd> | Y | SKILL |
| Pauza | <kbd>Esc</kbd> | Start | ⏸ |

Penaltida: nishonni sichqoncha yoki barmoq bilan oling, bosib turing (kuch), qo'yib yuboring.

## 🚀 Ishga tushirish

1. **Unity Hub** orqali **Unity 6.6** ([loyiha versiyasi](ProjectSettings/ProjectVersion.txt) — `6000.6.11f1`) o'rnating. APK uchun **Android Build Support** modulini (OpenJDK, SDK & NDK bilan) ham qo'shing.
2. Unity Hub → **Add → Add project from disk** → shu papka.
3. **Play** bosing.

### Build

| Platforma | Qanday |
| :--- | :--- |
| Windows | **Tools → Football Legends → Build Windows** → `Builds/Windows/FootballLegends.exe` |
| Android | **Tools → Football Legends → Build Android APK** → `Builds/Android/FootballLegends.apk` |

Tayyor build'ni avtomatik tekshirish — ekranlarni ochadi, skrinshot va xatolar logini yozadi, o'zi yopiladi:

```bash
Builds/Windows/FootballLegends.exe -fl-smoketest Logs/smoketest
```

## 🏗 Arxitektura

```text
Assets/FootballLegends/
├── Scripts/Core/       sof C# o'yin yadrosi (UnityEngine'siz)
│                       MatchEngine · MatchAi · BallPhysics · PenaltyEngine · GameState
├── Scripts/Runtime/    Unity qatlami
│   ├── App.cs            kirish nuqtasi, saqlov, sifat sozlamasi
│   ├── View/             stadion, GPU instancing tomoshabinlar, futbolchi rigi, kamera
│   ├── UI/               Figma ekranlari (UI Toolkit), router, HUD
│   ├── Input/            klaviatura + gamepad + sensor
│   └── Audio/            koddan sintez qilingan ovozlar
├── Editor/             testlar, build va avtomatlashtirish menyusi
├── Resources/          Theme.uss, rasmlar, shader material'lari
└── Tests/EditMode/     NUnit testlari
```

| Qaror | Nega |
| :--- | :--- |
| `Core` — `noEngineReferences: true` | O'yin qoidalari Unity'siz kompilyatsiya qilinadi va testlanadi |
| Qat'iy qadam (1/120 s) | O'yin tezligi FPS'ga bog'liq emas |
| Seed'li tasodif | Testlarda o'yin aynan takrorlanadi |
| Hodisalar (`MatchEngine.Event`) | Ovoz va effektlar dvigatelga aralashmaydi |
| Shader material'lari `Resources`da | Build'da shaderlar tushib qolmaydi |

## Progressni tiklash

Ilova avval asosiy saqlovni tekshiradi. JSON buzilgan yoki tarkib yaroqsiz bo‘lsa, oxirgi yaroqli zaxirani o‘qiydi. Ikkalasi ham qurilmaning PlayerPrefs xotirasida turadi. Ilova ma’lumotlari o‘chirilsa, zaxira ham o‘chadi. Reset ikkala nusxani ham boshlang‘ich holatga qaytaradi.

### Saqlov bilan bog‘liq muammolarni tekshirish

| Holat | Kutilgan natija |
| --- | --- |
| Asosiy saqlov yaroqli | O‘yin asosiy saqlovdan ochiladi. |
| Asosiy saqlov buzilgan, zaxira yaroqli | Zaxira yuklanadi va `RecoveredFromBackup` qiymati `true` bo‘ladi. |
| Ikkala nusxa ham yaroqsiz | O‘yin boshlang‘ich tarkib bilan ochiladi. |
| Yozish paytida istisno chiqdi | `SaveFailed` belgisi yoqiladi. O‘yin davom etadi, lekin o‘zgarishlar saqlanmagan bo‘lishi mumkin. |

[GameState](Assets/FootballLegends/Scripts/Core/GameState.cs) saqlov va tajriba ballarini boshqaradi. [PlayerPrefsStore](Assets/FootballLegends/Scripts/Runtime/App.cs) qurilmadagi asosiy va zaxira nusxalarni saqlaydi.

## 🧪 Testlar

- Unity'da: **Tools → Football Legends → Run EditMode Tests** yoki **Window → General → Test Runner**.
- Unity'siz (.NET 8 SDK): `dotnet test Tools/CoreTests`

[GitHub Actions](.github/workflows/core-checks.yml) o‘yin yadrosi va EditMode testlarini .NET 8 orqali tekshiradi. [Saqlovni tiklash testlari](Assets/FootballLegends/Tests/EditMode/SaveRecoveryTests.cs) yaroqsiz JSON, yozish xatosi va Reset holatlarini tekshiradi.

Android qurilmada tekshirish uchun o‘yinni oching, biror sozlamani o‘zgartiring, ilovani yoping va qayta oching. Sozlama saqlanganini tekshiring. Grafika, sensor boshqaruv va qurilmadagi saqlovni alohida sinang. **Reset** ikkala nusxani ham yangilagani uchun undan faqat sinov profilida foydalaning.

## 📝 Eslatma

- Norasmiy loyiha: klub va futbolchi nomlari namuna sifatida ishlatilgan.
- Do'konda haqiqiy to'lov yo'q — kunlik demo bonus bor.


<div align="center">

**Muallif:** [Oyatillo Sadullayev](https://github.com/oyatillosadullayev55-u)

</div>
