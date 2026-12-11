# 🐱 Kucing Mengetik

Kucing kecil yang nongkrong di desktop Windows dan **ikut ngapa-ngapain kayak kamu**.
Bisa juga diganti jadi 🐹 **hamster**.

## ⬇️ Download
**[Download KucingKetik.exe (versi terbaru)](https://github.com/ayunisay/kucing-mengetik/releases/latest/download/KucingKetik.exe)** · [semua rilis](https://github.com/ayunisay/kucing-mengetik/releases)

Cukup unduh lalu klik dua kali, tidak perlu install. Butuh Windows 10/11 (.NET Framework 4 sudah bawaan Windows).

> Karena aplikasinya tidak ditandatangani, Windows SmartScreen mungkin menampilkan *"Windows protected your PC"*.
> Klik **More info → Run anyway**. Aplikasi hanya mendeteksi *bahwa* tombol ditekan, tidak mencatat isi ketikan (lihat [Privasi](#privasi)).

## Jenis hewan & warna
Pilih lewat menu **Jenis hewan** lalu **Warna** (menu Warna hanya menampilkan warna untuk hewan yang dipilih).

| Hewan | Warna | Ciri khas |
|---|---|---|
| 🐱 Kucing | Oren, Abu-abu, Hitam, Putih | Telinga runcing, belang, ekor panjang, kumis panjang |
| 🐹 Hamster | Golden, Putih, Abu-abu, Cokelat | Telinga bulat, pipi tembem, gigi depan, ekor tidak kelihatan, kaki pendek lari kecil-kecil |

**Aksesori khas** (menu **Aksesori khas**):
- 🍀 **Semanggi di telinga:** semanggi berdaun empat terselip di telinga kanan

Di `settings.ini`: `AksSemanggi=1` (0 = mati).

Tiap hewan punya:
- **Bekal di piring:** ikan / kuaci. Sepanjang hari ada camilan kecil, penuh saat makan siang.
- **Pose tidur:** kucing meringkuk, hamster jadi bola.
- **Animasi khas:** hamster mengunyah dengan pipi menggembung.
- **Aksi santai saat berhenti jalan:** hamster lari di roda, kucing menjilat kaki.

## Aktivitas (otomatis sesuai aplikasi yang aktif)
| Kamu lagi... | Kucingnya... |
|---|---|
| Ngetik di aplikasi biasa | Mukul keyboard: tombol kiri → tangan kiri, tombol kanan → tangan kanan, Spasi → dua tangan |
| Di Antigravity / VS Code / terminal | Pakai kacamata, main laptop, wajah kena cahaya layar |
| Nonton YouTube / Netflix / VLC | Makan popcorn + minum soda, wajah kena cahaya layar warna-warni |
| Main game / emulator / layar penuh | Pegang stik, alis serius, melet, keringetan kalau lagi seru |
| Meeting / Call (Zoom, Teams, Google Meet, Webex, Skype) | Pakai headset ber-mikrofon, manggut saat ada suara, nyatet di notepad + mode **Jangan Ganggu** (tunda balon chat) |
| Desain / Menggambar (Figma, Photoshop, Krita, Canva, Paint, dll.) | Pakai topi baret seniman, megang *stylus* yang ikut gerak di atas *drawing tablet* sesuai kursor |
| Baca / Scroll (PDF reader atau scroll halaman browser) | Pakai kacamata baca, buka buku di meja, mata menyusuri teks & animasi balik halaman saat di-*scroll* |
| Ngobrol sama AI (Claude, ChatGPT, Gemini, Copilot, Perplexity, DeepSeek di aplikasi / browser, atau **Claude Code** di terminal) | Robot kecil di kiri meja. Kamu ngetik: robot mendengarkan. Tekan Enter: robot **mikir** (antena kedip, roda gigi, balon "..."). Lalu robot **menjawab** sementara kucing manggut-manggut, kadang muncul bohlam 💡. Sesekali **tos** sama robot |
| Dengerin lagu (Spotify, YouTube M/V / lirik / playlist / lofi, YouTube Music, SoundCloud, dll.) | Pakai headphone, kepala goyang, ada not musik. Bisa digabung: nonton M/V = popcorn + headphone |

**Claude Code di terminal:** dikenali dari judul jendela terminal (Claude Code menaruh ikon di depan judul terminal, berupa spinner selama bekerja), jadi fase mikir/menjawab robot ikut status Claude Code yang sebenarnya. Claude Code di dalam terminal VS Code / Antigravity tidak terdeteksi (judul jendelanya milik editor), jadi tetap mode Main laptop.

Headphone hanya dipakai kalau **benar-benar ada suara** (dibaca dari level audio Windows), jadi kalau lagu di-pause, headphone dilepas.
Tab musik tetap terdeteksi walau kamu pindah ke aplikasi lain, selama tab itu yang aktif di jendela browsernya.

Kalau kamu diam ±15 detik, kucing **turun dari meja dan jalan-jalan** di bawah layar,
lalu tidur meringkuk kalau ditinggal lama. Begitu kamu ngetik atau klik lagi, dia **lari pulang** ke meja.

Saat jalan-jalan, kadang dia **lompat ke atas jendela yang aktif** dan duduk di situ.
Jendelanya digeser → dia ikut terbawa. Jendelanya diminimize/ditutup/dimaksimalkan → dia jatuh.

## Ngikutin kursor
- Mata & wajah kucing melirik ke arah kursor mouse
- Kursor didekatkan ke kucing → muncul "!", mata & pupil membesar, ekor goyang cepat, lalu **nyakar kursor**; kalau kena, keluar ✦ dan dia senang
- Saat jalan-jalan, gerakkan kursor di dekatnya → dia **ngejar kursor**, lalu berhenti dan mendongak menatapnya (selama main sama kursor dia nggak pergi/tidur)

## Reaksi waktu & pengingat
| Waktu | Kucingnya... |
|---|---|
| Pagi (05.00–10.00) | Pertama kali kamu aktif: ngulet, menguap, bilang "Selamat pagi!". Ada cangkir kopi beruap di meja |
| Makan siang (12.00–13.00) | Bekal penuh di piring + ngingetin makan siang |
| Malam (22.00–04.00) | Pakai topi tidur, mata sayu, sering menguap, tiap 45 menit ngingetin tidur |
| Ngetik terus 1 jam | Ngulet + "istirahat dulu yuk" (diulang tiap 10 menit kalau masih lanjut) |
| Jumat mulai 15.00 | Pakai kacamata hitam 😎 |
| Ulang tahun (default 14 Desember) | Topi pesta, kue berlilin di meja, ucapan + pesta konfeti sekali di hari itu |

### Reaksi ke kamu
- **Balik setelah ≥5 menit pergi:** lompat-lompat, melambai, konfeti, hati beterbangan + balon "Kamu balik!!"
- **Ngetik super cepat (≥7 tombol/detik, ±84 WPM):** panik: mata melotot, keringat bercucuran, garis-garis cepat
- **Backspace beruntun (≥4x cepat atau ditahan):** kesal/pusing: mata `> <`, kepala geleng cepat, tanda merah di kepala
- **Tekan Enter setelah ketik panjang (≥12 ketukan):** puas: lompat kecil, mata `^ ^`, kilau `✦ ✓`
- **Ctrl+C / Ctrl+V:** kepo/kaget: mata membesar & tanda `!` biru

Tanggal ulang tahun diatur di `settings.ini`: `Ultah=14-12` (format `tanggal-bulan`).

- Pesan muncul di **balon chat** di atas kepala kucing, hanya saat kamu sedang aktif. Klik balon untuk menutup (pengingat istirahat jadi ditunda 15 menit).
- Hitungan istirahat mulai dari nol lagi kalau kamu benar-benar istirahat (diam 5 menit).
- Menu: **Pengingat istirahat** (Mati / 30 / 45 / 60 / 90 menit, ada "Coba sekarang") dan **Sapaan pagi / makan siang / malam**.
- Untuk ngecek: `KucingKetik.exe --jam=23:30 --tes-malam` (juga `--tes-pagi`, `--tes-siang`, `--tes-istirahat`,
  `--tes-sambut`, `--tes-chat`, `--tes-jumat`, `--tes-ultah`, `--tes-jendela`, `--tes-meeting`, `--tes-desain`, `--tes-baca`, `--tes-ai`, `--tes-kesal`, `--tes-puas`).

## 🎉 Momen & baterai
Menu klik kanan **Momen & baterai** (kostum hari besar on/off, reaksi baterai on/off).

| Momen | Kapan | Yang terjadi |
|---|---|---|
| Tahun Baru | 1 Januari | Topi pesta, terompet di meja, kembang api kecil, lompat-lompat + ucapan |
| Ramadan – sahur | 03.00–04.30 | Sepiring nasi + telur ceplok yang masih berasap |
| Ramadan – ngabuburit | 75 menit sebelum buka | Jam meja yang jarumnya muter, "bentar lagi buka~" |
| Ramadan – buka | `Buka` s/d 40 menit setelahnya | Kurma + es teh. Selama Ramadan tidak ada kopi pagi & ajakan makan siang |
| Lebaran | 1–2 Syawal | Peci, ketupat di meja, "Mohon maaf lahir dan batin" |
| 17 Agustus | 17 Agustus | Ikat kepala merah putih, bendera di meja, **lomba makan kerupuk** (kerupuk gantung makin habis digigit) |
| Natal | 24–26 Desember | Topi santa, pohon natal kelap-kelip |

Ucapan tiap momen muncul **sekali sehari** (Ramadan: sahur, ngabuburit & buka masing-masing sekali), ikut pengaturan **Sapaan**.
Tanggal Ramadan & Lebaran dihitung otomatis dengan kalender Umm al-Qura, yang **bisa beda 1 hari** dengan sidang isbat.
Kalau beda, isi manual di `settings.ini`:
```ini
Lebaran=2027-03-10     ; boleh beberapa tahun, pisahkan koma. Ramadan = 30 hari sebelumnya
Buka=18:05             ; jam buka puasa (maghrib) di kotamu
```

**Baterai laptop:** di bawah 20% dan tidak dicas, kucing lemas (kepala turun, mata sayu, ikon baterai merah berkedip). Begitu charger dicolok, dia kaget senang dan muncul petir kuning kecil. Di PC tanpa baterai fitur ini diam saja.

Untuk ngecek: `--tes-tahunbaru`, `--tes-sahur`, `--tes-ngabuburit`, `--tes-buka`, `--tes-lebaran`, `--tes-17an`, `--tes-natal`,
`--tes-baterai` (10 detik pura-pura lowbat, lalu pura-pura dicolok). Ucapan muncul begitu kamu mengetik.

## 💬 Chat stream (ngobrol lewat ketikan, tanpa suara)
Buat streamer yang nggak pakai mic: tekan **Ctrl+Alt+C** (atau menu **Chat ke penonton...**), ketik, lalu **Enter**.
Pesanmu muncul di **balon chat di atas kepala kucing**, dan fokus balik lagi ke aplikasi/game sebelumnya.

- Selama kamu ngetik, balon menampilkan titik-titik **"lagi ngetik..."** dan kucingnya ikut mukul keyboard
- **Esc** = batal, **↑** = isi lagi pesan terakhir, maksimal 120 huruf. Lama tampil menyesuaikan panjang pesan (4–15 detik)
- Balon chat tetap muncul walau mode OBS sedang **Jangan Ganggu**, dan ikut tergambar di jendela **Mode OBS** (jendelanya sekarang lebih tinggi, ada ruang balon di atas kucing)
- Kotak ketiknya **tidak ikut terekam** OBS / screen share (Windows 10 2004+), jadi penonton cuma lihat balon kucingnya
- Hanya teks yang kamu ketik **di kotak chat** yang ditampilkan, tidak pernah disimpan. Ketikan di aplikasi lain tetap tidak dibaca
- Ganti tombol pintas di `settings.ini`: `ChatKey=Ctrl+Shift+Enter` (kosongkan untuk mematikan). Kalau bentrok dengan aplikasi lain, muncul notifikasi di tray
- Untuk ngecek: `KucingKetik.exe --tes-chat`

### 🎭 Emote cepat
Reaksi instan tanpa ngetik (juga lewat menu klik kanan **Emote**), tetap muncul walau mode OBS sedang *Jangan Ganggu*:

| Tombol | Emote |
|---|---|
| **Ctrl+Alt+1** | Tepuk tangan, "prok prok!" |
| **Ctrl+Alt+2** | Kaget: loncat, mata melotot, "!?" |
| **Ctrl+Alt+3** | Ketawa: badan berguncang, "HAHAHA" warna-warni |
| **Ctrl+Alt+4** | Nangis kejer: mata merem, mulut meraung, sungai air mata + cipratan, sesenggukan, genangan di meja, "HUWAAA" |
| **Ctrl+Alt+5** | GG!: lompat-lompat, melambai, konfeti |

Ganti tombol dasarnya di `settings.ini`: `EmoteKey=Ctrl+Shift` (kosongkan untuk mematikan). Untuk ngecek: `KucingKetik.exe --tes-emote=3`.

### 😱 Kaget sama suara keras
Kalau suara di laptop **tiba-tiba melonjak** (ledakan, jumpscare di game), kucing loncat kaget: mata melotot, bulu berdiri, garis kejut, "!!" merah, keringat dingin, plus teriakan kecil ("HIII!", "KAGET!", "WAA!").

- Yang dihitung adalah **lonjakan** dibanding rata-rata suara ~3 detik terakhir, jadi musik keras yang terus-menerus tidak bikin kaget
- Habis kaget ada jeda 20 detik (tidak kaget terus waktu adegan tembak-tembakan)
- Tidak bereaksi saat papan scene tampil atau kucing sedang jalan-jalan
- Menu **Kaget sama suara keras**: Mati / Peka / Normal / Jarang, ada **Coba sekarang**. Di `settings.ini`: `Kaget=` (0 mati, 1 peka, 2 normal, 3 jarang)
- Tes: `--tes-kaget`

### 🪧 Papan scene (Starting soon / BRB / Ending)
Kucing memegang papan di depan meja (ikut tampil di jendela **Mode OBS**). Menu klik kanan **Papan scene**, pilih lama timer 3 / 5 / 10 / 15 menit atau tanpa timer.

| Tombol | Papan |
|---|---|
| **Ctrl+Alt+6** | **Starting soon** 5 menit: pakai headset, hitung mundur. Habis → "MULAI!" + konfeti, papan tutup sendiri |
| **Ctrl+Alt+7** | **BRB** dengan keterangan & waktu terakhir (default *Sholat dulu~*, 5 menit). Hitung mundur; habis → "sebentar lagi..." berkedip |
| **Ctrl+Alt+8** | **Ending**: senyum ^ ^, melambai, hati beterbangan |
| **Ctrl+Alt+0** | Tutup papan |

**Atur BRB:** menu **Papan scene → BRB...** membuka jendela kecil: isi **keterangan** (ada tombol cepat Sholat / Makan / Toilet / Minum)
dan **waktu** (menit, 0 = tanpa timer), lalu **Mulai BRB**. Isian terakhir diingat, jadi **Ctrl+Alt+7** langsung pakai itu tanpa membuka jendela.
Kalau keterangannya sholat, kucing pakai **peci** dan merem tenang. Selain itu dia tidur pakai topi tidur + zzz.

Selama papan tampil, kucing tidak jalan-jalan dan balon sapaan ditunda (chat stream & emote tetap jalan).
Tulisan papan lain bisa diganti di `settings.ini`: `PapanMulai=`, `PapanEnding=` (huruf otomatis mengecil kalau kepanjangan).
Untuk ngecek: `KucingKetik.exe --tes-papan=1` (2 = BRB, 3 = ending; timer 1 menit).

### 🔴 Timer live
Badge merah **● LIVE 01:23:45** di depan meja (menggantikan penghitung ketukan, ikut tampil di jendela **Mode OBS**).

- Nyalakan/matikan: **Ctrl+Alt+9** atau menu klik kanan **Timer live**.
- Otomatis **mulai** saat hitung mundur *Starting soon* habis ("MULAI!"), dan **berhenti** saat papan *Ending* dipasang. Papan Ending lalu bergantian menampilkan "sampai jumpa~" dan durasi live.
- Tiap genap 1 jam, kucing mengingatkan **minum** lewat balon (ditunda selama papan scene tampil).
- Waktu mulai disimpan di `settings.ini` (`LiveMulai=`), jadi timer tetap lanjut kalau aplikasi dibuka ulang di tengah stream (maks. 24 jam).

Untuk ngecek: `KucingKetik.exe --tes-live` (pengingat jam pertama muncul 10 detik kemudian).

### 🎪 Atraksi saat sepi (selama timer live menyala)
Kalau kamu diam lebih dari **45 detik** saat live, kucing mengisi layar dengan atraksi acak (~6 detik, lalu jeda 40–70 detik):

| Atraksi | Isi |
|---|---|
| Yo-yo | Yo-yo naik-turun, di akhir benangnya nyangkut ("eh nyangkut...") |
| Juggling | Tiga ikan kecil (hamster: biji bunga matahari) dilempar di atas kepala, ditutup "ta-da!" |
| Gelembung sabun | Meniup gelembung yang melayang lalu pecah |
| Halo penonton | Condong mendekat ke kamera sambil melambai: "halo yang nonton~" |
| Tidur ayam | Kepala terantuk-antuk, lalu kaget bangun |

- Atraksi langsung berhenti begitu kamu ngetik / gerakkan mouse, dan tidak muncul saat papan scene tampil
- Selama timer live menyala, kucing **tidak turun jalan-jalan dan tidak tidur** di meja, supaya tetap kelihatan di stream
- Tes: `--tes-atraksi` (semua atraksi bergiliran terus, tanpa perlu live)

### 🎵 Lagi muter (Spotify)
Saat Spotify (aplikasi desktop) memutar lagu, judulnya tampil di depan meja: **♪ Artis - Lagu**, berjalan kalau kepanjangan,
dengan tepi hijau menyala sebentar tiap ganti lagu. Kalau timer live juga nyala, badge LIVE di kiri dan lagu di kanan.
Matikan lewat menu klik kanan **Tampilkan lagu Spotify** (`Lagu=0` di `settings.ini`).
Judul diambil dari judul jendela Spotify, jadi Spotify versi web di browser tidak terbaca.

Untuk ngecek: `KucingKetik.exe --tes-lagu`.

## Fitur lain
- Klik kucing = dielus (mata ^ ^ + hati)
- Kedip otomatis, ekor bergoyang
- Penghitung jumlah ketukan
- Ukuran: Kecil, Sedang, Besar
- Hemat CPU: kecepatan gambar turun otomatis saat diam lama, tidur, atau disembunyikan
- Mode tembus klik, opsi jalan otomatis saat Windows mulai
- **Mode OBS (Green Screen):** menu klik kanan **Mode OBS (Green Screen)** memunculkan jendela `Kucing Ketik - OBS` dengan latar Hijau / Biru / Magenta untuk *Window Capture* + filter *Chroma Key* di OBS/streaming (tetap aktif walau kucing desktop disembunyikan)
- Transparan, selalu di atas, tidak muncul di taskbar/Alt+Tab, dan tidak mencuri fokus saat diklik

## Build & jalankan
Tidak perlu install apa-apa: memakai compiler C# bawaan Windows (.NET Framework 4).

```bat
build.bat
KucingKetik.exe
```

Geser kucing dengan drag pakai klik kiri. Menu ada di klik kanan kucing atau di ikon system tray.

## Menambah aplikasi sendiri
Menu **Aktivitas → Edit daftar aplikasi...** membuka `settings.ini`. Isi nama proses (tanpa `.exe`, pisahkan koma):

```ini
AppLaptop=myeditor
AppNonton=myplayer
AppGame=hollowknight, mygame
AppMusik=memusic
AppMeeting=discord
AppDesain=aseprite
AppBaca=sumatrapdf
AppAI=myaiapp
```

Nama proses aplikasi yang sedang aktif terlihat di baris **"Sekarang: ..."** pada menu. Perubahan langsung terbaca, tanpa restart.
Aktivitas juga bisa dikunci manual (Ngetik / Main laptop / Nonton / Main game / Meeting / Call / Desain / Baca / Ngobrol sama AI).

## Privasi
Aplikasi hanya mendeteksi *bahwa* tombol ditekan, **tidak mencatat apa yang diketik**.
Untuk menentukan aktivitas, ia membaca nama proses dan judul jendela yang aktif, tapi tidak menyimpannya.
Yang disimpan hanya pengaturan dan jumlah ketukan di `%APPDATA%\KucingKetik\settings.ini`.

Aplikasi **tidak memakai internet** sama sekali.

## Kustomisasi kode
Semua ada di `KucingKetik.cs`:
- `Palette.All`: warna per hewan (`Kind`: 0 kucing, 1 hamster)
- `Apps`: daftar aplikasi bawaan per aktivitas
- `WanderAfterSeconds`, `SleepOutSeconds`, `WalkSpeed`: perilaku jalan-jalan
- `DrawHome`, `DrawHead`, `DrawWalker`: gambar kucing (kanvas meja 260×200, kanvas jalan 220×150)

Untuk ngecek gambar: `KucingKetik.exe --snap <folder>` menyimpan pose (jalan, diam, tidur, santai, meja)
tiap hewan, semua warna, dan efek (panik, sambutan, Jumat, ultah) sebagai PNG,
dan `KucingKetik.exe --jalan` langsung menyuruh kucing jalan-jalan.
