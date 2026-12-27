#!/usr/bin/env bash
# Çalışan API'yi uçtan uca dener. Kullanım: bash scripts/smoke-test.sh
# Önce "docker compose up" ile sistemi başlat.
set -u
cd "$(dirname "$0")/.."
BASE="${BASE:-http://localhost:8080}"
set -a; source .env; set +a
STAMP="$(date +%s)"
PASS=0; FAIL=0; BODY=""; CODE=""; CACHE=""
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT

# call METHOD PATH TOKEN JSON
call() {
  local args=(-s -X "$1" "$BASE$2" -o "$TMP/body" -D "$TMP/head" -w '%{http_code}')
  [ -n "${3:-}" ] && args+=(-H "Authorization: Bearer $3")
  if [ -n "${4:-}" ]; then
    printf '%s' "$4" > "$TMP/req"
    args+=(-H 'Content-Type: application/json' --data-binary "@$TMP/req")
  fi
  : > "$TMP/body"
  CODE="$(curl "${args[@]}")"
  BODY="$(cat "$TMP/body")"
  CACHE="$(tr -d '\r' < "$TMP/head" | sed -n 's/^[Xx]-[Cc]ache: //p')"
}
check() { # açıklama, beklenen, gelen
  if [ "$2" = "$3" ]; then PASS=$((PASS+1)); echo "  OK    $1"
  else FAIL=$((FAIL+1)); echo "  HATA  $1 (beklenen: $2, gelen: $3) $BODY"; fi
}
has()  { case "$BODY" in *"$1"*) echo var;; *) echo yok;; esac; }
id()   { printf '%s' "$BODY" | sed -E 's/^\{"id":([0-9]+).*/\1/'; }
token(){ printf '%s' "$BODY" | sed -E 's/.*"token":"([^"]+)".*/\1/'; }

echo "Kayıt ve giriş"
A="ali$STAMP@example.com"; B="ayse$STAMP@example.com"
call POST /api/auth/signup "" "{\"name\":\"Ali\",\"email\":\"$A\",\"password\":\"Oyuncu_1\"}"; check "Kayıt" 201 "$CODE"
A_ID="$(id)"
check "Yanıtta şifre bilgisi yok" yok "$(has assword)"
call POST /api/auth/signup "" "{\"name\":\"Ali\",\"email\":\"$A\",\"password\":\"Oyuncu_1\"}"; check "Aynı e-posta reddedilir" 409 "$CODE"
call POST /api/auth/signup "" '{"name":"X","email":"bozuk","password":"1"}'; check "Geçersiz veri reddedilir" 400 "$CODE"
call POST /api/auth/signup "" "{\"name\":\"Ayse\",\"email\":\"$B\",\"password\":\"Oyuncu_1\"}"
call POST /api/auth/login "" "{\"email\":\"$A\",\"password\":\"yanlis\"}"; check "Yanlış şifre" 401 "$CODE"
call POST /api/auth/login "" "{\"email\":\"$A\",\"password\":\"Oyuncu_1\"}"; check "Giriş" 200 "$CODE"; TA="$(token)"
call POST /api/auth/login "" "{\"email\":\"$B\",\"password\":\"Oyuncu_1\"}"; TB="$(token)"
call POST /api/auth/login "" "{\"email\":\"$ADMIN_EMAIL\",\"password\":\"$ADMIN_PASSWORD\"}"; check "Admin girişi" 200 "$CODE"; TADMIN="$(token)"

echo "Yetkilendirme"
call POST /api/gamecharacters "" '{"name":"Golge","class":"Rogue"}'; check "Token yoksa ekleme yapılamaz" 401 "$CODE"
call GET /api/users "$TA"; check "Oyuncu kullanıcı listesini göremez" 403 "$CODE"
call GET /api/users "$TADMIN"; check "Admin kullanıcı listesini görür" 200 "$CODE"

echo "Karakter"
call POST /api/gamecharacters "$TA" '{"name":"Golge","class":"Rogue"}'; check "Karakter ekleme" 201 "$CODE"; CH="$(id)"
call GET "/api/gamecharacters/$CH"; check "Karakter okuma" 200 "$CODE"
call PUT "/api/gamecharacters/$CH" "$TB" '{"name":"Calinti","class":"Rogue","level":5}'; check "Başkasının karakteri değiştirilemez" 403 "$CODE"
call PUT "/api/gamecharacters/$CH" "$TA" '{"name":"Golge","class":"Rogue","level":5}'; check "Karakter güncelleme" 200 "$CODE"

echo "Eşya ve cache"
ITEM="{\"name\":\"Hancer$STAMP\",\"type\":\"Weapon\",\"rarity\":\"Epic\",\"price\":300,\"isForSale\":true,\"gameCharacterId\":$CH}"
call GET /api/inventoryitems/shop; call GET /api/inventoryitems/shop; check "İkinci istek Redis'ten gelir" HIT "$CACHE"
call POST /api/inventoryitems "$TB" "$ITEM"; check "Başkasının karakterine eşya eklenemez" 403 "$CODE"
call POST /api/inventoryitems "$TA" "$ITEM"; check "Eşya ekleme" 201 "$CODE"; IT="$(id)"
call GET /api/inventoryitems/shop; check "Eklemeden sonra cache temizlenir" MISS "$CACHE"; check "Yeni eşya mağazada" var "$(has "Hancer$STAMP")"
call GET /api/inventoryitems/shop; check "Cache yeniden dolar" HIT "$CACHE"
call PUT "/api/inventoryitems/$IT" "$TA" "{\"name\":\"Hancer$STAMP\",\"type\":\"Weapon\",\"rarity\":\"Epic\",\"price\":777,\"isForSale\":true}"; check "Eşya güncelleme" 200 "$CODE"
call GET /api/inventoryitems/shop; check "Güncellemeden sonra cache temizlenir" MISS "$CACHE"; check "Yeni fiyat görünür" var "$(has '"price":777')"
call GET "/api/inventoryitems?gameCharacterId=$CH"; check "Karakterin envanteri" var "$(has "Hancer$STAMP")"

echo "Seviye yükseltme"
call POST "/api/inventoryitems/$IT/upgrade" "$TB"; check "Başkasının eşyası yükseltilemez" 403 "$CODE"
call POST "/api/inventoryitems/$IT/upgrade" "$TA"; check "Seviye 0 -> 1" var "$(has '"upgradeLevel":1,')"
call GET /api/inventoryitems/shop; check "Yükseltmeden sonra cache temizlenir" MISS "$CACHE"
for _ in 2 3 4 5 6 7 8 9 10; do call POST "/api/inventoryitems/$IT/upgrade" "$TA"; done
check "Seviye 10'a çıkar" var "$(has '"upgradeLevel":10,')"
call POST "/api/inventoryitems/$IT/upgrade" "$TA"; check "10'dan sonra reddedilir" 400 "$CODE"

echo "Silme (soft delete)"
call GET /api/inventoryitems/shop
call DELETE "/api/inventoryitems/$IT" "$TA"; check "Eşya silme" 204 "$CODE"
call GET "/api/inventoryitems/$IT"; check "Silinen eşya bulunamaz" 404 "$CODE"
call GET /api/inventoryitems/shop; check "Silmeden sonra cache temizlenir" MISS "$CACHE"; check "Silinen eşya mağazada yok" yok "$(has "Hancer$STAMP")"
call POST /api/inventoryitems "$TA" "$ITEM"; IT2="$(id)"
call DELETE "/api/gamecharacters/$CH" "$TA"; check "Karakter silme" 204 "$CODE"
call GET "/api/inventoryitems/$IT2"; check "Karakterin eşyası da silinir" 404 "$CODE"

echo "Oturum"
call POST /api/auth/logout "$TB"; check "Çıkış" 204 "$CODE"
call POST /api/gamecharacters "$TB" '{"name":"Hayalet","class":"Mage"}'; check "Çıkıştan sonra eski token çalışmaz" 401 "$CODE"
call PUT "/api/users/$A_ID" "$TADMIN" '{"name":"Ali","role":"Admin"}'; check "Admin rol değiştirir" 200 "$CODE"
call GET /api/users "$TA"; check "Rol değişince yeniden giriş gerekir" 401 "$CODE"
call DELETE "/api/users/$A_ID" "$TADMIN"; check "Admin kullanıcı siler" 204 "$CODE"
call POST /api/auth/login "" "{\"email\":\"$A\",\"password\":\"Oyuncu_1\"}"; check "Silinen kullanıcı giremez" 401 "$CODE"

echo; echo "Başarılı: $PASS  Hatalı: $FAIL"
[ "$FAIL" -eq 0 ]
