# Audit source Fingering — 19 November 2026

## Kode verifikasi lama dan kecepatan tarik, 12 Des 2026

Baris log lama dari jalur yang menyimpan kode metode terbungkus (mis. 268435456 = 0x10000000) kini dipetakan otomatis saat database dibuka. Kode lain yang belum dikenal tetap tampil sebagai tidak diketahui, lengkap dengan nilai heksanya. Tarik dari tanggal tertentu pada mesin yang menolak perintah rentang kini mencari bagian akhir log (pencarian biner) alih-alih membaca semuanya; ini TAFSIRAN (nomor potongan dianggap alamat) dan hanya lulus SIMULATOR. Penyebab lambatnya Revo-185BNC belum terbukti: konsol tarik kini mencatat waktu dan jumlah paket supaya bisa diukur di mesin asli.

## Semua dialek (baca) dan grafik dasbor, 9 Des 2026

Pemilik melaporkan mesin IGD (10_1) kini berjalan (TERBUKTI menurut pemilik). Fitur baca user, nama, sidik jari, dan password ditambahkan untuk 10, 11, 11_1, 11_2, 12, 12_1, 12_2, 13, 14, 14_1 dari bongkar kelas CIFxx di FKAttend.dll: hanya lulus SIMULATOR, tidak ada mesinnya. Tulis/hapus dan log admin tetap khusus 13_1. Dasbor mendapat grafik per jam, kehadiran 14 hari, jam scan pertama, cara verifikasi, dan scan per mesin.

## Dialek 10_1 (Revo-185BNC), 9 Des 2026

Daftar user 0x97 pada 10_1 berisi 8 byte per data enroll (aktif, hak, nomor backup, 0, PIN u32); sebelumnya dibaca sebagai 13_1 sehingga muncul 0 user. Susunan ini dari bongkar FKAttend.dll dan cocok dengan potongan trace mesin asli. Nama (0xE8), sidik jari dan password (0x91) hanya dari DLL: lulus SIMULATOR, belum diuji di mesin. Penyandian password HS1 belum diketahui; aplikasi hanya menampilkan kandidat. Tulis/hapus tetap khusus 13_1.

## Metode verifikasi scanlog - 7 Desember 2026

| Kode FK | Metode di riwayat | Bukti dan perlakuan |
|---|---|---|
| 1 | Fingerprint | Manual FKAttend dan 73.495 log historis Personnel. |
| 2 | Password | Manual FKAttend, 14.471 log historis Personnel dan trace Revo W-230N. Ditandai merah dan dihitung dalam rekap password. |
| 3 | RFID | Mode kartu pada manual FKAttend. Berlaku untuk mesin FK yang mendukung kartu. |
| 4, 6 | Fingerprint + password | Dua urutan verifikasi gabungan menurut manual FKAttend. Keduanya ditandai merah dan dihitung dalam rekap password. |
| 5, 7 | Fingerprint + RFID | Dua urutan verifikasi gabungan dengan kartu menurut manual FKAttend. |
| 9 | Wajah (FK) | Konversi kode `0x32000000` menjadi 9 ditemukan pada decoder log FKAttend lama; belum dicocokkan dengan scan wajah dari mesin fisik. |
| 0, kosong, kode atau sumber yang belum dipetakan | Tidak diketahui | Tetap masuk total log pada rekap. |

Jenis verifikasi diambil dari setiap transaksi scanlog. Kolom **Password** di menu **Pegawai** membaca data pendaftaran password per mesin dan PIN. Pegawai yang mempunyai password tetap bisa menghasilkan transaksi fingerprint.

- **Personnel.** Menu Unduh Scanlog memiliki kolom `Verify` ([panduan operasional, hlm. 25](https://bkpsdm.denpasarkota.go.id/public/uploads/download/download_193107110755_PetunjukTeknisdanPanduanOperasionalAbsensiElektronik.pdf#page=28)). Rekap audit migrasi setempat di `handover-artifacts/audit/mig_check.log` membandingkan `att_log.verifymode` dengan `punch.verify_mode` pada 87.966 baris dan mencatat 73.495 kode 1 serta 14.471 kode 2. Pencocokan hash dan atribut pada audit tersebut menunjukkan nilai mentah ikut bermigrasi. File SQL asal yang dirujuk skrip berada di drive B: yang tidak terpasang saat audit ini.
- **Unduh FK/TCP.** `Hub.Pull` membuka sesi, membaca info dialek dan jumlah log, lalu memakai `ReadAll` atau pembacaan rentang (dengan fallback saring lokal). Entri C48/CIF13_1 W-230N memakai byte 43 (`0x2B`, indeks nol) untuk kode metode yang disimpan rewrite. Layout B20 memakai VerifyMode 32-bit berkode dari DLL lama; rewrite kini menormalkan kode fingerprint/password/kartu/kombinasi dan kode 9. Fixture `RealTraceRecordC48` berisi rekaman hasil tangkapan W-230N yang memuat kode 2. `inout_mode` menyimpan status masuk/keluar dan `work_code` disimpan terpisah.
- **Pemetaan.** [Manual FKAttend, GetGeneralLogData, hlm. 21](https://nkinternet.com/wp-content/uploads/2024/06/fkattend_manual.pdf#page=25) mencatat 1 fingerprint, 2 password, 3 kartu, 4/6 kombinasi fingerprint dan password, serta 5/7 kombinasi fingerprint dan kartu. Kode 3–7 bersumber dari SDK. Data historis yang tersedia hanya memuat 1 dan 2. [Spesifikasi W-230N](https://fingerspot.com/product/category/mesin-absensi-sidik-jari-fingerprint/compare) menyebut fingerprint dan PIN serta tidak mencantumkan pembaca RFID. [API cloud Fingerspot](https://developer.fingerspot.io/docs/en/getting-started/#attlog-real-time-attendance-event) memakai ruang kode berbeda untuk 4 dan 6.
- **Riwayat dan rekap.** Pemetaan dihitung saat membaca log FK atau impor Personnel. Kode mentah tetap terlihat dan ikut CSV. Kode kosong, nol, tak dikenal, serta sumber yang belum dipetakan tampil sebagai **Tidak diketahui**. Persentase per PIN membagi jumlah transaksi yang melibatkan password dengan semua transaksi pada filter pegawai, mesin dan tanggal. Jumlah metode yang tidak diketahui juga ditampilkan.
- **Cakupan verifikasi.** Bukti kode berasal dari log historis, trace perangkat yang sudah ada, parser SDK dan dokumentasi. API cloud memakai kode berbeda (4=wajah, 6=vein), yang hanya diterapkan untuk baris protokol cloud. Pemetaan model wajah FK berbasis konversi SDK lama dan belum diuji dengan scan wajah fisik. Dukungan tetap terbatas pada layout FK yang dikenal aplikasi.

## Versi 1.3.0 - log admin dan pulihkan sidik jari

Bongkar kelas CIF13_1 di FKAttend.dll: super log = status 7 + perintah 0xA3, rekaman 72 byte; tulis template jari = 0x98 dengan rekaman 0x674 byte (jalur StringID). SetRealTimeInfo dan Get/SetVerifyMode hanya fungsi kosong untuk 13_1, jadi tidak dibuat. Label data produk adalah TAFSIRAN urutan SDK. Fitur baru hanya lulus SIMULATOR; asumsi bahwa rekaman hasil baca bisa ditulis balik apa adanya belum terbukti di mesin.

## Versi 1.2.1 - perbaikan metode verifikasi C48

Pemilik melaporkan scan jari tampil sebagai password. Parser C48 (dialek 13_1) mengambil metode dari byte 43; yang benar VerifyMode 32-bit di offset 44 (0x10000000 = fingerprint), sepola dengan B20. Byte 43 kini disimpan sebagai status in/out (TAFSIRAN). Baris lama diperbaiki otomatis saat database dibuka. Menunggu konfirmasi pemilik dengan scan di mesin asli. Keterangan byte 43 pada bagian di bawah sudah tidak berlaku.

## Versi 1.2.0 - 7 Desember 2026

Record password dari mesin asli (dialek 13_1) berisi 0 pada byte jenis (offset 32), bukan 10, sehingga sebelumnya ditolak. Setelah diterima, HS3760 di offset 52 cocok dan pemilik mengonfirmasi password terbaca. Kolom password digabung ke tabel Pegawai. Installer Windows kini memakai .NET 10 Runtime sistem. Catatan di bawah yang menyebut dekripsi belum terkonfirmasi berlaku untuk versi sebelumnya; format HS4720 lama tetap belum terkonfirmasi.

## Tambahan fitur password user — 21 November 2026

Versi 1.1.0 menambah tab PASSWORD USER dan penarikan baca-saja untuk dialek `13_1`. Data enroll 10 disimpan dalam tabel `device_password` per mesin+PIN pada database SQLCipher dan ikut backup/restore penuh. Skema ditambahkan otomatis ketika membuka database lama. Versi 1.1.1 menambah pembacaan HS4720 lama berdasarkan ekspor `FKHS4720_PassDecrypt` dan konversi HS4720→HS3760 di DLL; hasil empat-byte hanya diterima bila sisa field kosong. Format ini belum terkonfirmasi dari sample perangkat fisik.

Record CIF13_1 didekripsi dengan algoritma HS3760 yang ditemukan pada `FKPwdEncDec.dll` aplikasi lama. Header PIN/jenis dan panjang 84 byte diperiksa; hasil diterima hanya bila berupa 1–8 digit. Snapshot ASCII dari rewrite sebelumnya tetap dibaca sebagai kandidat lama. UI menyamarkan password sampai diminta, menyediakan detail mentah yang dibuka secara sengaja, dan menandai data lama bila pembacaan ulang gagal. Payload user/enroll tidak ditulis ke log pekerjaan ini. Tidak ada ekspor password ke CSV/XLSX.

Tes baru memakai simulator untuk memverifikasi tidak ada perintah tulis/hapus/atur jam, communication key dipakai, rahasia tidak masuk log, pembacaan campuran/ulang, penghapusan password/user pada snapshot, isolasi per mesin, migrasi DB lama, pencarian/paginasi, dan backup/restore terenkripsi. Format ASCII pada simulator adalah fixture pengujian, bukan bukti encoding password pada perangkat asli.

## Audit awal

Lingkup: source C# Core/App, alur vault/backup, protokol FK, tes simulator, dan packaging. Audit statis dan tes otomatis; tidak menghubungi mesin presensi kantor.

## Temuan yang diperbaiki

| Prioritas | Temuan | Perbaikan dan verifikasi |
|---|---|---|
| Tinggi | Sandi mesin tercetak di ringkasan tambah-user; hex trace login/enroll dapat mengungkap communication key, sandi, atau biometrik. | Hapus sandi dari ringkasan, sembunyikan TX/RX mentah untuk login dan enroll. Tes memeriksa trace dan hasil pekerjaan. |
| Tinggi | Kunci unik template hanya PIN+nomor backup sehingga mesin kedua bisa menimpa cadangan sidik jari mesin pertama. | Migrasi tabel menjadi PIN+mesin+nomor backup; verifikasi cadangan difilter per mesin. Tes mempertahankan data lama dan kedua mesin setelah membuka ulang database. |
| Sedang | Live monitoring mengabaikan communication key dan memakai Dictionary lintas task; pembatalan dapat melewatkan pelepasan semaphore. | Gunakan konfigurasi koneksi yang sama, ConcurrentDictionary, dan jalankan finally meskipun token dibatalkan. Tes live memakai communication key bukan nol. |
| Sedang | Nilai putaran PBKDF2 dan struktur vault dari file tidak divalidasi sebelum derivasi. | Batasi ukuran file/putaran/panjang payload, tolak file terpotong dan tambahan byte. Tes input rusak dan putaran ekstrem. |
| Sedang | Ukuran data/jumlah rekaman mesin tidak dibatasi sebelum alokasi memori. | Batas 64 MiB per transfer sesuai indeks blok 16-bit, 1 juta log dan 100 ribu user. Tes ukuran transfer negatif/ekstrem. |
| Sedang | Restart memakai shell dan kehilangan argumen --data. | Jalankan executable langsung dengan ArgumentList dan teruskan direktori data. |
| Rendah | README menyebut akun bawaan, lokasi DB lama, serta dokumentasi di folder induk yang tidak tersedia. | README baru menjelaskan setup terenkripsi, lokasi data, packaging dan batas bukti. |
| Sedang | Hanya .deb tersedia, dependensi runtime Linux belum lengkap; belum ada pipeline macOS/RPM. | Build native Linux DEB/RPM dan macOS Intel/ARM64, tes SQLCipher per host, verifikasi paket, DMG dan checksum. |

## Validasi

- Baseline Windows: 82 tes lulus sebelum perubahan.
- Tes regresi tambahan: vault rusak, kerahasiaan trace, batas transfer, migrasi cadangan lintas mesin. Hasil akhir dan validasi native dicatat di `BUILD-RESULTS.md` setelah pipeline selesai.
- Pemeriksaan advisory `dotnet list src/Fingering.App package --vulnerable --include-transitive --format json` tidak melaporkan paket rentan pada saat audit. Ini hanya berdasarkan advisory NuGet yang tersedia.
- Dependensi dan packaging mengacu pada [Avalonia Linux deployment](https://docs.avaloniaui.net/docs/deployment/linux), [Avalonia macOS deployment](https://docs.avaloniaui.net/docs/deployment/macos/), serta [runner GitHub](https://docs.github.com/en/actions/reference/runners/github-hosted-runners).

## Risiko dan batas yang masih ada

- Kompatibilitas perangkat asli, khususnya perintah tulis/hapus dan format enroll, membutuhkan pengujian pada perangkat uji dengan izin pemilik. Simulator tidak menggantikan itu.
- Pemindahan dua file database saat menerapkan restore belum menjadi transaksi filesystem tunggal; listrik mati/crash di tengah pemindahan memerlukan pemulihan dari folder `cadangan/sebelum-restore-*`. Ini memerlukan desain pemulihan crash tersendiri.
- Konfirmasi dan pencadangan sebelum hapus log tidak dapat membekukan mesin; scan baru yang masuk di sela backup dan perintah hapus berpotensi tidak tercadangkan. Jalankan hanya saat mesin tidak menerima presensi.
- `--password` untuk ekspor headless terlihat di argumen proses/shell history. Gunakan UI untuk ekspor jika perlu menjaga sandi dari pengguna lain pada host yang sama.
- DMG belum ditandatangani Developer ID/notarized. Paket RPM diverifikasi strukturnya pada Ubuntu; instalasi nyata di Fedora/RHEL dan GUI macOS di perangkat pengguna tetap perlu uji penerimaan.
- Source tidak menyertakan dokumen protokol/handover lama; klaim bukti perangkat terdahulu tidak dapat diverifikasi ulang dari salinan ini.
