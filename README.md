# 🐱 Kucing Mengetik

Kucing kecil yang nongkrong di desktop Windows dan **ikut ngapa-ngapain kayak kamu**.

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

## Ngikutin kursor
- Mata & wajah kucing melirik ke arah kursor mouse
- Kursor didekatkan ke kucing → muncul "!", mata & pupil membesar, ekor goyang cepat, lalu **nyakar kursor**; kalau kena, keluar ✦ dan dia senang
- Saat jalan-jalan, gerakkan kursor di dekatnya → dia **ngejar kursor**, lalu berhenti dan mendongak menatapnya (selama main sama kursor dia nggak pergi/tidur)

## Reaksi waktu & pengingat
| Waktu | Kucingnya... |
|---|---|
| Pagi (05.00–10.00) | Pertama kali kamu aktif: ngulet, menguap, bilang "Selamat pagi!". Ada cangkir kopi beruap di meja |
| Makan siang (12.00–13.00) | Ada ikan di piring + ngingetin makan siang |
| Malam (22.00–04.00) | Pakai topi tidur, mata sayu, sering menguap, tiap 45 menit ngingetin tidur |
| Ngetik terus 1 jam | Ngulet + "istirahat dulu yuk" (diulang tiap 10 menit kalau masih lanjut) |

- Pesan muncul di **balon chat** di atas kepala kucing, hanya saat kamu sedang aktif. Klik balon untuk menutup (pengingat istirahat jadi ditunda 15 menit).
- Hitungan istirahat mulai dari nol lagi kalau kamu benar-benar istirahat (diam 5 menit).
- Menu: **Pengingat istirahat** (Mati / 30 / 45 / 60 / 90 menit, ada "Coba sekarang") dan **Sapaan pagi / makan siang / malam**.
- Untuk ngecek: `KucingKetik.exe --jam=23:30 --tes-malam` (juga `--tes-pagi`, `--tes-siang`, `--tes-istirahat`).

## Fitur lain
- Klik kucing = dielus (mata ^ ^ + hati)
- Kedip otomatis, ekor bergoyang
- Penghitung jumlah ketukan
- Warna: Oren, Abu-abu, Hitam, Putih · Ukuran: Kecil, Sedang, Besar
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
- `Palette.All`: warna kucing
- `Apps`: daftar aplikasi bawaan per aktivitas
- `WanderAfterSeconds`, `SleepOutSeconds`, `WalkSpeed`: perilaku jalan-jalan
- `DrawHome`, `DrawHead`, `DrawWalker`: gambar kucing (kanvas meja 260×200, kanvas jalan 220×150)

Untuk ngecek gambar: `KucingKetik.exe --snap <folder>` menyimpan pose jalan-jalan sebagai PNG,
dan `KucingKetik.exe --jalan` langsung menyuruh kucing jalan-jalan.
