# Baskı Planlayıcısı

Küçük baskı atölyelerinin farklı ölçülerdeki dikdörtgen baskı işlerini (poster vb.) standart kâğıt tabakalarına
yerleştirmesine ve iki sıralama yönteminin malzeme kullanımını karşılaştırmasına yardım eden, yerelde çalışan tek
kullanıcılı bir portföy projesi.

> Bu depo bağımsız bir portföy projesidir. Hiçbir gerçek işletmenin deposuna, API'sine, veritabanına veya müşteri
> verisine erişmez. `samples/` altındaki CSV'ler **sentetik demo verileridir**; gerçek sipariş değildir.

## Teknolojiler ve yapı

```
backend/                     .NET 9 çözümü (BaskiPlanlayici.sln)
  src/BaskiPlanlayici.Domain          Yerleştirme algoritması ve metrikler — hiçbir dış bağımlılık yok
  src/BaskiPlanlayici.Application     CSV doğrulama, parçalara açma, iki yöntemle planlama, kayıt senaryoları
  src/BaskiPlanlayici.Infrastructure  EF Core 9 + PostgreSQL (Npgsql), migration'lar, repository
  src/BaskiPlanlayici.Api             ASP.NET Core Minimal API (http://localhost:5080)
  tests/BaskiPlanlayici.Tests         xUnit testleri (algoritma, CSV, karşılaştırma, demo verileri)
frontend/                    Next.js 16 App Router + TypeScript + Tailwind CSS (http://localhost:3000)
samples/                     İki sentetik demo CSV'si
docker-compose.yml           PostgreSQL 17 (localhost:5440)
```

Bağımlılık yönü: `Api → Infrastructure → Application → Domain`. Yerleştirme algoritması (`SheetPlacer`) yalnızca
`Domain` içindedir; API veya veritabanı olmadan bir konsol uygulamasından ya da testten doğrudan çağrılabilir.

## Kurulum ve çalıştırma

Gereksinimler: .NET 9 SDK, Node.js 20.9+ ve npm, Docker (PostgreSQL için).

```powershell
# 1) Veritabanı (localhost:5440; başka port için BASKI_DB_PORT ve appsettings.json)
docker compose up -d

# 2) Backend API (ilk açılışta migration'ları otomatik uygular)
cd backend
dotnet run --project src/BaskiPlanlayici.Api        # http://localhost:5080

# 3) Frontend (ayrı terminalde)
cd frontend
npm install
npm run dev                                          # http://localhost:3000
```

Frontend `/api/*` isteklerini Next.js rewrite'ı ile backend'e iletir. Backend farklı bir adresteyse
`BACKEND_URL=http://host:port` ortam değişkeniyle başlatın. Veritabanı bağlantısı
`backend/src/BaskiPlanlayici.Api/appsettings.json` içindeki `ConnectionStrings:Planner` ayarındadır
(varsayılan değerler `docker-compose.yml` ile aynıdır ve yalnızca yerel kullanım içindir).

Testler ve build:

```powershell
cd backend;  dotnet test
cd frontend; npm run lint; npm run build
```

Migration'ı elle uygulamak veya yenisini eklemek için (araç `backend/.config/dotnet-tools.json` içinde):

```powershell
cd backend
dotnet tool restore
dotnet ef database update -p src/BaskiPlanlayici.Infrastructure -s src/BaskiPlanlayici.Api
```

## Canlıya alma (Neon + Render + Vercel)

Vercel yalnızca Next.js frontend'ini çalıştırır. .NET API ve PostgreSQL ayrı servislerde barındırılır:

| Parça | Servis | Not |
|---|---|---|
| PostgreSQL | [Neon](https://neon.tech) | Ücretsiz plan |
| .NET API | [Render](https://render.com) (Docker) | Ücretsiz planda boşta kalınca uyur; ilk istek 30–60 sn sürebilir |
| Next.js | [Vercel](https://vercel.com) | `frontend/` klasörü |

1. **Neon:** Yeni proje oluşturun. Panelde verilen `postgresql://…?sslmode=require` bağlantı adresini kopyalayın.
   Tablo, API ilk açıldığında otomatik oluşturulur.
2. **Render:** New → Blueprint → bu GitHub deposunu seçin. `render.yaml`, API'yi `backend/Dockerfile` ile kurar.
   İstendiğinde `DATABASE_URL` değerine Neon adresini yapıştırın (`Cors__Origins__0` boş bırakılabilir).
   Kurulum bitince `https://<servis>.onrender.com/api/health` adresi `{"status":"ok"}` döndürmelidir.
3. **Vercel:** Add New → Project → bu depoyu içe aktarın. **Root Directory** olarak `frontend` seçin ve
   Environment Variables bölümüne `BACKEND_URL = https://<servis>.onrender.com` ekleyin (sonunda `/` olmadan).
   Deploy edin. `BACKEND_URL` build sırasında okunur; değiştirirseniz yeniden deploy edin.

API ayarları (ortam değişkeni):

| Değişken | Açıklama |
|---|---|
| `DATABASE_URL` | `postgresql://kullanici:parola@host/veritabani?sslmode=require` biçimi; verilirse `ConnectionStrings:Planner` yerine kullanılır |
| `PORT` | Dinlenecek port (Render otomatik verir; verilmezse imaj 8080 kullanır) |
| `Features__AllowDelete` | `false` ise plan silme API'de kapanır ve arayüzde “Sil” düğmesi gizlenir. `render.yaml` bunu `false` yapar |

Uygulamada kimlik doğrulama olmadığından canlı adresi bilen herkes plan oluşturup kaydedebilir; bu yüzden canlı
demoda silme kapalıdır. Docker imajını yerelde denemek için:

```powershell
docker build -f backend/Dockerfile -t baski-planlayici-api .
```

## Demo adımları

1. **Yeni Plan** ekranında “Demo 1 · Sıralama farkı” düğmesine basın. 6 sipariş okunur; tablo ve doğrulama sonucu görünür.
2. Tabaka ayarlarını varsayılan bırakın: **700 × 1000 mm, kenar payı 10 mm, kesim boşluğu 5 mm**.
3. “Planı oluştur” → **Plan Sonucu** ekranı açılır. Önizlemede yöntemler arasında geçiş yapın; sağda karşılaştırma
   tablosu, tasarruf özeti ve yerleştirilemeyen parçalar listelenir.
4. Plan adını girip “Kaydet” deyin → plan kalıcı adresine (`/planlar/{id}`) taşınır.
5. **Kayıtlı Planlar** ekranından planı yeniden açın. “Yazdırılabilir görünüm” seçili yöntemin tabakalarını ve her
   posterin ölçü/konum tablosunu verir; tarayıcıda “PDF olarak kaydet” ile PDF alınabilir.
6. Aynı adımları “Demo 2 · Aynı sonuç” ile tekrarlayın. Hatalı veri davranışını görmek için CSV içeriğini sayfadaki
   düzenleyicide bozun (ör. bir genişliği `abc` yapın) ve “Değişiklikleri doğrula”ya basın.

### Demo verilerinde gözlenen sonuçlar (700 × 1000 mm, pay 10 mm, boşluk 5 mm)

| Veri seti | Yöntem | Tabaka | Toplam kâğıt | Fire | Yerleştirilemeyen |
|---|---|---|---|---|---|
| `demo-siralama-farki.csv` (23 parça) | Karşılaştırma | 7 | 4,90 m² | %48,3 | 1 |
| | Önerilen | 6 | 4,20 m² | %39,7 | 1 |
| `demo-ayni-sonuc.csv` (15 parça) | Karşılaştırma | 6 | 4,20 m² | %37,6 | 0 |
| | Önerilen | 6 | 4,20 m² | %37,6 | 0 |

Demo 1'de önerilen yöntem **%14,29** daha az kâğıt kullanır. `DEMO-A-06` (900 × 600 mm, döndürme kapalı)
kullanılabilir alana (680 × 980 mm) yalnızca döndürülerek sığabildiği için iki yöntemde de “yerleştirilemedi” olarak
raporlanır; kalan 22 parça normal planlanır. Demo 2'de siparişler CSV'de zaten büyükten küçüğe sıralı olduğundan iki
yöntem aynı yerleşimi üretir. Bu sonuçlar `PlanningServiceTests` içinde otomatik doğrulanır.

## CSV biçimi

```csv
orderNumber,widthMm,heightMm,quantity,allowRotation
ORNEK-001,500,700,2,true
ORNEK-002,300,400,4,false
```

- Başlıklar zorunludur; sıra ve büyük/küçük harf önemsizdir. Ayraç virgül ya da noktalı virgül olabilir
  (noktalı virgüllü dosyalarda `12,5` gibi ondalık virgül de kabul edilir). Çift tırnaklı alanlar desteklenir.
- `widthMm`, `heightMm`: 0'dan büyük, en fazla 10 000 mm. `quantity`: 1–500 tam sayı. Toplam en fazla 2 000 parça.
- `allowRotation`: `true/false`, `evet/hayır`, `1/0`.
- Aynı sipariş numarası iki satırda kullanılamaz (her parçanın tek bir siparişe bağlanabilmesi için).
- Hatalar satır numarası (başlık = 1. satır) ve sütun adıyla Türkçe gösterilir; hatalı satır kaldıkça plan oluşturulmaz.
  Doğrulama sunucuda yapılır ve hesaplama/kaydetme sırasında yeniden uygulanır.

## Yerleştirme yaklaşımı

Kod: `backend/src/BaskiPlanlayici.Domain/Placement/`.

1. **Parçalara açma.** Her sipariş satırı `quantity` kadar ayrı parçaya açılır (`SP-1#1`, `SP-1#2`…). Her parça sipariş
   numarasını ve CSV'deki sırasını (`Sequence`) taşır.
2. **Ön kontrol.** Boş bir tabakanın kullanılabilir alanına (tabaka − 2 × kenar payı) hiçbir izinli yönde sığmayan
   parçalar baştan ayrılır ve gerekçesiyle raporlanır (“alandan büyük” ya da “döndürülürse sığardı ama izin kapalı”).
   Bu parçalar planlamayı kilitlemez.
3. **Tabaka seçimi — First Fit.** Parçalar verilen sırayla işlenir. Açık tabakalar oluşturulma sırasıyla denenir; parça
   sığdığı ilk tabakaya konur, hiçbirine sığmazsa yeni tabaka açılır.
4. **Tabaka içi konum — MaxRects + Bottom-Left.** Her tabakanın boş alanı maksimal dikdörtgenler listesiyle izlenir.
   Aday konumlar arasından en üstteki, eşitlikte en soldaki seçilir. `allowRotation` açıksa iki yön de denenir;
   konumlar eşitse döndürülmemiş yön tercih edilir. Döndürme izni kapalı parçalar hiçbir koşulda döndürülmez.
5. **Kesim boşluğu — şişirilmiş dikdörtgen.** Her parça `(genişlik + boşluk) × (yükseklik + boşluk)` boyutunda bir kutu
   olarak, `(kullanılabilir genişlik + boşluk) × (kullanılabilir yükseklik + boşluk)` boyutundaki alana yerleştirilir.
   Kutular çakışmadığı sürece komşu posterler arasında en az “boşluk” kadar mesafe kalır; son satır/sütundaki fazladan
   boşluk alanın da aynı miktarda büyütülmesiyle dengelendiği için poster asla kenar payına taşmaz.
6. **Determinizm.** Rastgelelik, saat veya hash sırası kullanılmaz; tüm eşitlikler sabit kurallarla bozulur
   (Y, sonra X, sonra döndürülmemiş yön; sıralamada CSV sırası). Ölçüler `decimal` ile hesaplanır, kayan nokta hatası
   oluşmaz. Aynı girdi her zaman aynı çıktıyı üretir.

Tüm hesaplar milimetre (alanlar mm²) üzerinden yapılır; arayüz alanları m² olarak gösterir.

## Karşılaştırma yöntemi

Aynı sipariş grubu iki kez planlanır. İki çalıştırma **aynı `SheetPlacer` algoritmasını, aynı tabaka ölçülerini ve
aynı kuralları** kullanır; tek fark parçaların algoritmaya veriliş sırasıdır:

| Yöntem | Sıra |
|---|---|
| Karşılaştırma | CSV sırası |
| Önerilen | Parça alanına göre büyükten küçüğe; eşit alanlarda CSV sırası korunur (kararlı sıralama) |

Böylece aradaki fark yalnızca sıralama tercihinin etkisini gösterir. Önerilen yöntemin her veri setinde daha az kâğıt
kullanacağı varsayılmaz: daha kötü sonuç verirse arayüz bunu açıkça “daha fazla kâğıt kullandı” diye gösterir.

## Metrik formülleri

| Metrik | Formül |
|---|---|
| Kullanılan tabaka | Oluşturulan tabaka sayısı |
| Toplam kâğıt alanı | tabaka sayısı × tabaka genişliği × tabaka yüksekliği (kenar payları dahil tam tabaka) |
| Yerleştirilen poster alanı | Σ (yerleştirilen her parçanın genişliği × yüksekliği) |
| Tahmini fire oranı | (toplam tabaka alanı − yerleştirilen poster alanı) / toplam tabaka alanı. Tabaka yoksa **“Hesaplanamadı”** |
| Yerleştirilemeyen parça | Kullanılabilir alana sığmayan parça sayısı |
| Malzeme tasarrufu | (karşılaştırma kâğıt alanı − önerilen kâğıt alanı) / karşılaştırma kâğıt alanı × 100 |

Malzeme tasarrufu yalnızca iki yöntem **tam olarak aynı parça kümesini** (parça kimlikleriyle) yerleştirdiyse
gösterilir. Kümeler farklıysa farklı miktarda poster basan iki planı karşılaştırmak yanıltıcı olacağından yüzde
gösterilmez ve kullanıcıya nedeni açıklanır. Mevcut kurallarda sığmama kararı sıralamadan bağımsız verildiği için
kümeler pratikte hep aynıdır; kontrol, ileride tabaka sınırı gibi kurallar eklendiğinde de doğru kalması için vardır.

## API

| Uç nokta | Açıklama |
|---|---|
| `GET /api/samples`, `GET /api/samples/{id}` | Sentetik demo CSV listesi / içeriği |
| `GET /api/template.csv` | CSV şablonu |
| `POST /api/orders/parse` | `{ csvContent }` → okunan siparişler ve satır hataları |
| `POST /api/plans/calculate` | `{ csvContent, settings }` → iki yöntemin sonucu (kaydetmez) |
| `POST /api/plans` | `{ name, csvContent, settings }` → planı yeniden hesaplayıp kaydeder |
| `GET /api/plans`, `GET /api/plans/{id}`, `DELETE /api/plans/{id}` | Kayıtlı planlar |

Kayıtlı plan tablosu (`saved_plans`) ayarları sütun olarak; CSV içeriğini, okunan siparişleri ve iki yöntemin tüm
sonuçlarını (`orders`, `result` — `jsonb`) saklar. Kaydederken sonuç sunucuda yeniden hesaplanır; algoritma
deterministik olduğu için ekranda görülenle aynıdır.

## Bilinen sınırlamalar

- Algoritma sezgiseldir (First Fit + MaxRects/Bottom-Left); en az tabaka sayısını garanti etmez.
- Tabakalar arasında geri dönüş/yeniden düzenleme yapılmaz; bir parça yerleştirildikten sonra taşınmaz.
- Kesimin giyotin (boydan boya) kesimle yapılabilirliği garanti edilmez; yerleşim serbest dikdörtgen yerleşimidir.
- Taşma payı (bleed), kayıt işaretleri, kâğıt lif yönü ve baskı makinesinin tutma payı ayrıca modellenmez
  (gerekirse kenar payı/boşluk değerleriyle yaklaşık karşılanabilir).
- Yalnızca 0° ve 90° döndürme desteklenir. Tek planda tek kâğıt boyutu ve tek malzeme kullanılır.
- Bir planda en fazla 2 000 parça; dosya boyutu en fazla 1 MB.
- Kaydedilmemiş sonuç tarayıcı sekmesinin `sessionStorage`'ında tutulur; sekme kapanınca kaybolur.
- Kimlik doğrulama yoktur; uygulama tek kullanıcılı kullanım için tasarlanmıştır. Canlı demoda adresi bilen herkes
  plan kaydedebilir (silme `Features__AllowDelete=false` ile kapatılır).
- Render ücretsiz planında API boşta uyuduğu için ilk istek zaman aşımına uğrayabilir; sayfayı yenilemek yeterlidir.
- PDF çıktısı tarayıcının yazdırma özelliğiyle alınır; sunucu tarafında PDF üretilmez.

## Gelecek sürüme bırakılanlar

- Rulo (sürekli bobin) planlaması
- Farklı malzemeleri aynı çalışmada gruplama
- Kargo tarihine göre önceliklendirme
- Çok kullanıcılı erişim ve yetkilendirme
- E-ticaret entegrasyonu
