Fingering adalah rewrite aplikasi desktop penarik presensi Fingerspot Revo menggunakan Avalonia dan .NET 10.

Versi 1.5.0:

- Menu **Pantau**: daftar pegawai yang belum presensi pada hari tertentu (bisa disalin) dan penanda anomali (scan ganda, dua mesin berdekatan, di luar jam, dan ganti dari jari ke password pada jam yang tak biasa).
- Kode metode verifikasi lama yang tersimpan mentah (mis. 268435456) dipetakan otomatis; tooltip presensi bergaya neobrutalism dan menampilkan kode hex.
- Tarik log mencatat waktu dan jumlah paket. Mesin dialek `10_1` membaca log berurutan sehingga tarik baru tetap membaca seluruh log; sampel awal tidak lagi dibaca dua kali.

- Mesin dialek `10_1` (mis. Revo-185BNC) kini bisa membaca user, nama, sidik jari, dan password.
- Fitur baca yang sama untuk dialek `10` sampai `14_1`, disusun dari `FKAttend.dll`.
- Grafik di dasbor: presensi per jam, kehadiran 14 hari, jam datang, cara verifikasi, dan scan per mesin.
- Paket Windows sekarang berupa installer (x64 dan ARM64), bukan EXE portable.

**Yang terbukti di mesin fisik hanya dialek `13_1` dan `10_1`; dialek lain baru diuji dengan simulator.** Tulis/hapus user, pulihkan sidik jari, dan log admin tetap khusus `13_1`.

Pilih paket sesuai OS dan arsitektur:

| Platform | File |
|---|---|
| Windows Intel/AMD 64-bit | `Fingering-1.5.0-win-x64-setup.exe` |
| Windows ARM64 (mis. Snapdragon) | `Fingering-1.5.0-win-arm64-setup.exe` |
| Ubuntu/Debian x64 | `fingering_1.5.0_amd64.deb` |
| Fedora/RHEL x64 | `fingering-1.5.0-1.x86_64.rpm` |
| Mac Intel | `Fingering-1.5.0-osx-x64.dmg` |
| Mac Apple Silicon | `Fingering-1.5.0-osx-arm64.dmg` |

Runtime .NET disertakan. Di Windows, jalankan installer (butuh hak admin). Pada macOS, buka DMG lalu seret Fingering ke Applications. Saat pertama dibuka, buat ID/sandi sendiri dan simpan kode pemulihan.

Build diuji pada runner native Windows x64/ARM64, Linux x64, dan Mac Intel/Apple Silicon, termasuk tes SQLCipher dan simulator protokol FK. DEB diuji instalasi dan pembukaan GUI melalui Xvfb; RPM diverifikasi payload dan executable; DMG diverifikasi signatures, checksum, dan executable dari mounted image.

Lihat `AUDIT.md` untuk batas bukti dan risiko tersisa. `SHA256SUMS.txt` memuat checksum keenam paket.

DMG menggunakan signing ad-hoc, belum Developer ID/notarized Apple. Installer Windows belum ditandatangani Authenticode. Tes otomatis memakai simulator. Instalasi RPM pada Fedora/RHEL masih perlu uji penerimaan.
