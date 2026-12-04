# 🐱 Kucing Mengetik

Kucing kecil yang nongkrong di desktop Windows dan **ikut ngapa-ngapain kayak kamu**.
Bisa juga diganti jadi 🐹 **hamster** atau 🦊 **fox**.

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
| 🦊 Fox | Merah, Arktik, Perak, Fennec | Telinga tinggi (Fennec: sangat lebar), moncong putih, hidung hitam, ekor tebal berujung putih |

Tiap hewan punya:
- **Bekal di piring:** ikan / kuaci / buah beri. Sepanjang hari ada camilan kecil, penuh saat makan siang.
- **Pose tidur:** kucing meringkuk, hamster jadi bola, fox melingkar dengan ekor menutupi dagu.
- **Animasi khas:** hamster mengunyah dengan pipi menggembung, fox **menerkam** kursor yang dikejarnya.
- **Aksi santai saat berhenti jalan:** hamster lari di roda, fox mengendus tanah, kucing menjilat kaki.

## Aktivitas (otomatis sesuai aplikasi yang aktif)
| Kamu lagi... | Kucingnya... |
|---|---|
| Ngetik di aplikasi biasa | Mukul keyboard: tombol kiri → tangan kiri, tombol kanan → tangan kanan, Spasi → dua tangan |
| Di Antigravity / VS Code / terminal | Pakai kacamata, main laptop, wajah kena cahaya layar |
| Nonton YouTube / Netflix / VLC | Makan popcorn + minum soda, wajah kena cahaya layar warna-warni |
| Main game / emulator / layar penuh | Pegang stik, alis serius, melet, keringetan kalau lagi seru |
| Dengerin lagu (Spotify, YouTube M/V / lirik / playlist / lofi, YouTube Music, SoundCloud, dll.) | Pakai headphone, kepala goyang, ada not musik. Bisa digabung: nonton M/V = popcorn + headphone |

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
- **Disembunyikan ≥10 menit:** sesekali **ngintip** dari tepi kanan layar; klik kepalanya untuk memunculkan lagi

Tanggal ulang tahun diatur di `settings.ini`: `Ultah=14-12` (format `tanggal-bulan`).

- Pesan muncul di **balon chat** di atas kepala kucing, hanya saat kamu sedang aktif. Klik balon untuk menutup (pengingat istirahat jadi ditunda 15 menit).
- Hitungan istirahat mulai dari nol lagi kalau kamu benar-benar istirahat (diam 5 menit).
- Menu: **Pengingat istirahat** (Mati / 30 / 45 / 60 / 90 menit, ada "Coba sekarang") dan **Sapaan pagi / makan siang / malam**.
- Untuk ngecek: `KucingKetik.exe --jam=23:30 --tes-malam` (juga `--tes-pagi`, `--tes-siang`, `--tes-istirahat`,
  `--tes-sambut`, `--tes-jumat`, `--tes-ultah`, `--tes-jendela`, `--tes-intip`).

## Fitur lain
- Klik kucing = dielus (mata ^ ^ + hati)
- Kedip otomatis, ekor bergoyang
- Penghitung jumlah ketukan
- Ukuran: Kecil, Sedang, Besar
- Hemat CPU: kecepatan gambar turun otomatis saat diam lama, tidur, atau disembunyikan
- Mode tembus klik, opsi jalan otomatis saat Windows mulai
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
```

Nama proses aplikasi yang sedang aktif terlihat di baris **"Sekarang: ..."** pada menu. Perubahan langsung terbaca, tanpa restart.
Aktivitas juga bisa dikunci manual (Ngetik / Main laptop / Nonton / Main game).

## Privasi
Aplikasi hanya mendeteksi *bahwa* tombol ditekan, **tidak mencatat apa yang diketik**.
Untuk menentukan aktivitas, ia membaca nama proses dan judul jendela yang aktif, tapi tidak menyimpannya.
Yang disimpan hanya pengaturan dan jumlah ketukan di `%APPDATA%\KucingKetik\settings.ini`.

## Kustomisasi kode
Semua ada di `KucingKetik.cs`:
- `Palette.All`: warna per hewan (`Kind`: 0 kucing, 1 hamster, 2 fox)
- `Apps`: daftar aplikasi bawaan per aktivitas
- `WanderAfterSeconds`, `SleepOutSeconds`, `WalkSpeed`: perilaku jalan-jalan
- `DrawHome`, `DrawHead`, `DrawWalker`: gambar kucing (kanvas meja 260×200, kanvas jalan 220×150)

Untuk ngecek gambar: `KucingKetik.exe --snap <folder>` menyimpan pose (jalan, diam, tidur, santai, meja)
tiap hewan, semua warna, dan efek (panik, sambutan, Jumat, ultah, ngintip) sebagai PNG,
dan `KucingKetik.exe --jalan` langsung menyuruh kucing jalan-jalan.
