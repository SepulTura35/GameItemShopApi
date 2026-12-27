# Oyun İçi Eşya Mağazası API

Oyuncuların karakter oluşturduğu, karakterlerine eşya eklediği, eşyaları mağazada satışa çıkardığı ve seviyesini yükselttiği bir ASP.NET Core Web API projesi.

**Kullanılanlar:** .NET 10, Entity Framework Core (Code-First), SQL Server 2022, Redis, JWT, Swagger, Docker

## Çalıştırma

Tek gereken [Docker Desktop](https://www.docker.com/products/docker-desktop/). Windows, macOS ve Linux'ta aynı komutlar çalışır.

```bash
git clone https://github.com/SepulTura35/GameItemShopApi.git
cd GameItemShopApi
cp .env.example .env
docker compose up --build
```

Sonra <http://localhost:8080/swagger> adresini aç. Veritabanı, tablolar ve örnek veriler ilk açılışta kendiliğinden oluşur.

**Apple Silicon Mac (M1 ve sonrası):** SQL Server'ın ARM sürümü olmadığı için Docker Desktop > Settings > General altında "Use Rosetta for x86_64/amd64 emulation" seçeneği açık olmalı.

| İşlem | Komut |
|---|---|
| Durdur | `docker compose down` |
| Veritabanıyla birlikte sıfırla | `docker compose down -v` |
| Uçtan uca test (sistem açıkken) | `bash scripts/smoke-test.sh` |

`.env` içindeki `SA_PASSWORD` değerini sonradan değiştirirsen veritabanını da sıfırlaman gerekir.

## Giriş yapma

1. `POST /api/auth/login` ucuna `.env` dosyasındaki admin bilgilerini gönder (ya da `signup` ile yeni oyuncu oluştur).
2. Dönen `token` değerini kopyala.
3. Swagger'da **Authorize** düğmesine basıp yapıştır.

## Veri modeli

```mermaid
erDiagram
    User ||--o{ GameCharacter : "sahip olur"
    GameCharacter ||--o{ InventoryItem : "taşır"
    User {
        int Id PK
        string Name
        string Email
        bytes PasswordSalt
        bytes PasswordHash
        string Role
        bool Ok
    }
    GameCharacter {
        int Id PK
        string Name
        string Class
        int Level
        bool Ok
        int UserId FK
    }
    InventoryItem {
        int Id PK
        string Name
        string Type
        string Rarity
        int Price
        int UpgradeLevel
        bool IsForSale
        bool Ok
        int GameCharacterId FK
    }
```

## Uçlar

| Metot | Adres | Kim | Açıklama |
|---|---|---|---|
| POST | `/api/auth/signup` | Herkes | Kayıt ol |
| POST | `/api/auth/login` | Herkes | Giriş yap, JWT al |
| POST | `/api/auth/logout` | Giriş yapan | Oturumu kapat |
| GET | `/api/users` | Admin | Kullanıcıları listele |
| PUT | `/api/users/{id}` | Admin | Ad ve rol güncelle |
| DELETE | `/api/users/{id}` | Admin | Kullanıcıyı sil |
| GET | `/api/gamecharacters` | Herkes | Karakterleri listele |
| GET | `/api/gamecharacters/{id}` | Herkes | Tek karakter |
| POST | `/api/gamecharacters` | Giriş yapan | Karakter oluştur |
| PUT | `/api/gamecharacters/{id}` | Sahibi, Admin | Karakter güncelle |
| DELETE | `/api/gamecharacters/{id}` | Sahibi, Admin | Karakter sil |
| GET | `/api/inventoryitems/shop` | Herkes | Satıştaki eşyalar (**Redis cache**) |
| GET | `/api/inventoryitems` | Herkes | Tüm eşyalar, `?gameCharacterId=` ile filtre |
| GET | `/api/inventoryitems/{id}` | Herkes | Tek eşya |
| POST | `/api/inventoryitems` | Karakterin sahibi, Admin | Eşya ekle |
| PUT | `/api/inventoryitems/{id}` | Sahibi, Admin | Eşya güncelle |
| POST | `/api/inventoryitems/{id}/upgrade` | Sahibi, Admin | **Özel işlem:** seviyeyi 1 artır (en fazla 10) |
| DELETE | `/api/inventoryitems/{id}` | Sahibi, Admin | Eşya sil |

## Nasıl çalışıyor

- **Şifreler:** Her kullanıcıya rastgele salt üretilir, şifre PBKDF2 (SHA-256) ile hash'lenir. Açık şifre hiçbir yerde saklanmaz.
- **Oturum:** Girişte JWT üretilir ve oturum kimliği Redis'e yazılır. Çıkışta, rol değişiminde veya kullanıcı silinince bu kayıt kaldırılır ve token süresi dolmadan geçersiz olur.
- **Soft delete:** `DELETE` satırı silmez, `Ok = false` yapar. EF Core global filtresi bu satırları tüm sorgulardan gizler.
- **Cache:** Mağaza listesi Redis'te 5 dakika tutulur. Listeyi etkileyen her ekleme, güncelleme, yükseltme ve silmede temizlenir. Yanıttaki `X-Cache` başlığı verinin Redis'ten (`HIT`) mi SQL Server'dan (`MISS`) mı geldiğini gösterir.

## Klasörler

| Klasör | İçerik |
|---|---|
| `Controllers` | HTTP uçları |
| `Models` | Veritabanı tabloları (Entity) |
| `DTOs` | Dışarıyla alınıp verilen veri sınıfları |
| `Data` | DbContext, migration'lar ve ilk veriler |
| `Services` | Şifreleme, token, oturum ve cache |
| `scripts` | Uçtan uca test betiği |
