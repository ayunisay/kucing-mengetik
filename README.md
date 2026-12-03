# 🐱 Kucing Mengetik

Kucing kecil yang nongkrong di desktop Windows dan **ikut ngetik** setiap kamu menekan tombol keyboard.

## Fitur
- Tombol sisi kiri keyboard → tangan kiri, sisi kanan → tangan kanan, **Spasi** → dua tangan
- Klik mouse → tangan kanan ikut mukul (bisa dimatikan)
- Ekor goyang lebih kencang dan mata melirik ke keyboard saat ngetik cepat
- Kedip otomatis, dan tidur (Zzz) kalau nganggur 25 detik
- Penghitung jumlah ketukan
- Warna: Oren, Abu-abu, Hitam, Putih
- Ukuran: Kecil, Sedang, Besar
- Mode tembus klik, dan opsi jalan otomatis saat Windows mulai
- Transparan, selalu di atas, tidak muncul di taskbar atau Alt+Tab

## Build & jalankan
Tidak perlu install apa-apa: memakai compiler C# bawaan Windows (.NET Framework 4).

```bat
build.bat
KucingKetik.exe
```

Geser kucing dengan klik kiri lalu drag. Menu ada di klik kanan kucing atau di ikon system tray.

## Privasi
Aplikasi hanya mendeteksi *bahwa* tombol ditekan, **tidak mencatat apa yang diketik**.
Yang disimpan hanya pengaturan dan jumlah ketukan di `%APPDATA%\KucingKetik\settings.ini`.

## Kustomisasi
Semua ada di `KucingKetik.cs`:
- `Palette.All`: tambah atau ubah warna kucing
- `SleepAfterSeconds`: lama nganggur sebelum tidur
- `DrawHead`, `DrawPaw`, `DrawScene`: bentuk kucing (kanvas 260×200)
