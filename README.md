# Fingering — Penarik Presensi Fingerspot

Fingering adalah **rewrite aplikasi desktop penarik presensi dari mesin Fingerspot Revo**, dibangun dengan C#, Avalonia UI, dan .NET 10. Aplikasi memakai protokol FK lewat TCP, menyimpan presensi secara lokal dalam database terenkripsi, dan mengekspor rekap Excel.

Proyek independen milik illustricious, tidak berafiliasi dengan produsen Fingerspot. Implementasi sebelumnya menggunakan Go (`presensi-hub`).

## Fitur

- Uji koneksi, tarik seluruh log/rentang tanggal, sinkronisasi data baru, pantau jumlah log.
- Kelola pegawai/shift, hitung keterlambatan/lupa absen, ekspor XLSX.
- Deteksi metode verifikasi pada log FK yang dikenali: fingerprint, password, kartu, kombinasi dan kode wajah. Filter **Presensi** menurut metode, PIN/nama, mesin dan tanggal; buka **Rekap Password** untuk ringkasan per PIN. Kode cloud dipetakan terpisah sesuai protokol.
- Tarik data password user (dialek FK `13_1` dan `10_1` terbukti; `10`-`14_1` lain dari bongkar DLL) di kolom **Password** menu **Pegawai**. Password user didekripsi, disamarkan sampai diminta, dan ditampilkan bersama pencarian PIN/nama serta status baca.
- Database SQLCipher, kunci acak 256 bit, login dan kode pemulihan melalui vault AES-GCM.
- Backup `.fingbak` terenkripsi dengan sandi terpisah, migrasi database lama.
- Operasi hapus log/user dinonaktifkan secara bawaan, dengan pencadangan dan konfirmasi.

Saat pertama dibuka, buat ID dan sandi melalui setup. **Simpan kode pemulihan** yang ditampilkan. Instalasi baru tidak memiliki akun login bawaan.

Data berada di direktori ApplicationData pengguna, subfolder `illustricious/Fingering`: `%APPDATA%` pada Windows, `~/.config` pada Linux, `~/Library/Application Support` pada macOS. Gunakan `--data <folder>` untuk lokasi lain. Data presensi, sidik jari, sandi, vault dan backup tidak dimasukkan ke Git.

## Password user

1. Buka **PEGAWAI**, pilih mesin pada **Password dari mesin**, lalu tekan **TARIK PASSWORD**. Penarikan hanya membaca data mesin.
2. Kolom **PASSWORD** disamarkan; tekan **LIHAT** per baris. **DETAIL** menampilkan diagnosis dan data mentah bila dibuka secara sengaja.

Record 84 byte didekripsi dengan HS3760 (dan format HS4720 lama) dari `FKPwdEncDec.dll`. Dekripsi HS3760 sudah dicocokkan pemilik pada mesin asli (7 Desember 2026); format HS4720 lama belum. Hasil disimpan per mesin dalam database terenkripsi dan tidak ikut ekspor presensi.

Installer Windows sudah membawa runtime .NET; tidak perlu memasang .NET.

## Build dan tes

Tampilan tab baru dengan data contoh:

![Tabel pegawai dengan kolom password, data contoh](docs/password-user-table.png)

Prasyarat: .NET SDK 10. Semua paket rilis menyertakan runtime .NET.

```powershell
dotnet test tests/Fingering.Tests -c Release
dotnet build src/Fingering.App -c Release
powershell -ExecutionPolicy Bypass -File publish.ps1 -Rid linux-x64 -Deb
```

Build paket native dari root repository:

```bash
# Ubuntu 22.04+, dengan rpm, desktop-file-utils, xvfb dan dependensi Avalonia
bash installer/linux/package.sh

# macOS: jalankan sesuai arsitektur host
bash installer/macos/package.sh osx-x64
bash installer/macos/package.sh osx-arm64
```

Workflow [Build packages](.github/workflows/build.yml) menjalankan tes, build dan verifikasi pada Windows x64/ARM64, Linux serta macOS setiap push ke `main`, pull request, tag `v*`, atau pemanggilan manual. Paket rilis tersedia di [GitHub Releases](https://github.com/illustricious/Fingering-Penarik-Presensi/releases). Hasil setiap build juga tersedia di tab **Actions → Build packages → Artifacts**:

| Target | Hasil |
|---|---|
| Windows Intel/AMD x64 | `Fingering-1.5.0-win-x64-setup.exe` (installer) |
| Windows ARM64 | `Fingering-1.5.0-win-arm64-setup.exe` (installer) |
| Linux x64 | `fingering_1.5.0_amd64.deb`, `fingering-1.5.0-1.x86_64.rpm` |
| Mac Apple Silicon | `Fingering-1.5.0-osx-arm64.dmg` |
| Mac Intel | `Fingering-1.5.0-osx-x64.dmg` |

Setiap artifact paket menyertakan checksum SHA-256. Versi mengikuti `src/Fingering.App/Fingering.App.csproj`. DMG memakai tanda tangan **ad-hoc**, belum Developer ID/notarized; Gatekeeper dapat meminta persetujuan untuk aplikasi unduhan. Notarization memerlukan akun/sertifikat Apple Developer pemilik proyek.

Untuk merilis versi baru, ubah versi aplikasi dan tabel paket, lalu push tag `v<versi>` atau jalankan workflow manual dengan `publish_release=true`. Release hanya dipublikasikan setelah seluruh job berhasil dan checksum keenam paket cocok. Release yang sudah ada tidak ditimpa otomatis.

## Batas bukti dan keamanan

Login, info, jumlah log dan pembacaan seluruh log pernah dilaporkan bekerja pada Revo W-230N di implementasi sebelumnya. Bukti mentah dan dokumen protokol lama tidak disertakan dalam salinan source ini. Tes memakai simulator: lulus tes membuktikan konsistensi implementasi, **bukan kompatibilitas semua mesin Fingerspot**. Operasi tulis/hapus pada mesin produksi harus mendapat izin dan pencadangan.

Proteksi sheet/sandi tulis XLSX mencegah pengubahan biasa, bukan enkripsi isi workbook. Gunakan kanal aman untuk membagikan ekspor presensi.

Lihat [AUDIT.md](AUDIT.md) untuk temuan dan risiko tersisa. Seluruh hak source tetap milik pemilik proyek; belum ada lisensi open-source yang ditetapkan.
