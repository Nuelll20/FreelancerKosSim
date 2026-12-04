# Struktur Folder `Assets/_Project/` — Freelancer Kos Simulator

Struktur ini memisahkan wilayah kerja 3 peran (Programmer, 3D Artist & Lighting, UI/UX + Designer & Audio) agar semua bisa bekerja paralel di Git tanpa merge conflict pada `.unity` scene maupun prefab.

## Pembagian Wilayah Kerja

| Folder | Pemilik Utama | Isi & Aturan |
|---|---|---|
| `Code/` | **Peran 1 (Lead Programmer)** | Semua script C# (`Runtime/` & `Editor/`) dan Assembly Definition (`.asmdef`). |
| `Art/` | **Peran 2 (3D Artist & Lighting)** | Model `.fbx`/`.blend`, Texture, Material, Baked Lighting URP, Animasi. |
| `UI/` | **Peran 3 (UI/UX & Designer)** | Sprite, Icon, Font, Theme, dan Prefab Canvas UI. |
| `Audio/` | **Peran 3 (Audio)** | BGM, SFX, dan AudioMixer. |
| `ScriptableObjects/` | **Peran 1 (Schema) & Peran 3 (Data)** | Asset `.asset` untuk Config (`GameBalanceConfig`, `PlayerMovementConfig`), Lowongan 3 bidang (`Jobs/`), `Skills/`, `YoFood/`, dan Event. |
| `Prefabs/Gameplay/` | **Peran 1 (Programmer)** | `PlayerRig`, `GameSystems` (`GameTimeManager`, `PlayerStatsManager`, `YoFoodDeliveryService`). |
| `Prefabs/Greybox/` | **Peran 1 (Programmer)** | Kamar & props placeholder agar gameplay bisa langsung dites. |
| `Prefabs/Props/` | **Peran 1 (Root) & Peran 2 (Visual Child)** | Pola **Root Logic + Child Visual**: `Interactable` & `Collider` ada di Root; Peran 2 cukup ganti child `Visual` dengan model final (Laptop, Pintu Kos, Kasur, Properti Tambahan). |
| `Prefabs/UI/` | **Peran 3 (UI/UX)** | Prefab HUD, Laptop UI (CV/Lowongan/Interview/Project), HP HUD (YoFood/Pesan/Tagihan). |
| `Scenes/Dev_Programmer/` | **Peran 1 (Programmer)** | Sandbox testing greybox (`Dev_KosGreybox.unity`). |
| `Scenes/Dev_Art/` | **Peran 2 (3D Artist)** | Sandbox modeling kamar kos & bake lighting URP. |
| `Scenes/Dev_UI/` | **Peran 3 (UI/UX)** | Sandbox layout Canvas & resolusi mobile. |
| `Scenes/Main/` | **Integrasi (Koordinasi Tim)** | Scene final (`MainMenu`, `KosGameplay`). |

## 5 Titik Interaksi MVP v1.0
1. **Meja / Laptop** (`LaptopInteractable`) — Pause waktu & FPP, pintu masuk CV, Lowongan, Interview, dan Project/Side Mission.
2. **HP HUD** (`PhoneHudInteractable`) — Tombol HP di HUD, pause waktu & FPP, pesan YoFood & cek/bayar Tagihan Kos 14 hari.
3. **Pintu Kos** (`KosDoorInteractable`) — Ambil & makan pesanan YoFood yang tiba, sekaligus batas kamar untuk MVP v1.0.
4. **Kasur** (`BedInteractable`) — Tidur, pulihkan Energy/Mood, ganti hari (07:00), dan cek jatuh tempo tagihan 14 hari.
5. **Properti Tambahan** (`RoomPropInteractable`) — Sudut Santai (Dispenser/Cermin/dll) untuk boost Energy/Mood harian.

## Aturan Anti-Conflict Git
1. Jalankan `git lfs install` satu kali setelah clone repo.
2. Selalu commit file `.meta` bersamaan dengan aset/folder aslinya.
3. Kerjakan eksperimen di `Scenes/Dev_<Peran>/`, lalu integrasikan lewat **Prefab** ke `Scenes/Main/`.
4. Gunakan branch terpisah per fitur (`feat/fase1-fpp`, `art/kos-greybox`, `ui/hud-mobile`).
