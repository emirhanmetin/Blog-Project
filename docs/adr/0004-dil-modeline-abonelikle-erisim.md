# ADR-0004 — Dil modeline API anahtarıyla değil abonelikle erişim

**Durum:** Kabul edildi · **Tarih:** Ağustos 2026

## Bağlam

Blogdaki yazılar hakkında soru cevaplayan bir sohbet botu eklenecekti. Bir
dil modeline erişmenin normal yolu API anahtarı almak ve HTTP ile çağırmaktır.

Bu projede iki kısıt vardı:

1. **Ek fatura doğmamalı.** Proje bir staj/portfolyo işi; kullanım başına
   ücretlendirilen bir anahtarın açıkta kalması veya kötüye kullanılması
   doğrudan para kaybı demek.
2. **Bot, model olmadan da çalışmalı.** Modelin kullanılamadığı bir anda
   sitenin bir köşesinin hata vermesi kabul edilebilir değil.

## Seçenekler

**A. API anahtarı ile doğrudan HTTP.** Standart yol. Anahtar bir sır olarak
saklanır, kullanım ücretlendirilir.

**B. `claude` komut satırı aracını alt süreç olarak çalıştırmak.** Araç
makinedeki **abonelik oturumunu** kullanır; API anahtarı istemez.

**C. Botu tamamen kural tabanlı yapmak.** Dil modeli hiç kullanılmaz, yalnızca
hazır sorular ve arama.

## Karar

**B seçildi, C ise yedek katman olarak korundu.**

Bir soru sırayla üç katmana sunulur, ilk cevap veren kazanır:

| Katman | Ne yapar | Süre | Model |
|---|---|---|---|
| Hazır sorular | Cevap doğrudan veritabanından gelir | ~5 ms | yok |
| Dil modeli | İlgili yazılar aranıp bağlam olarak verilir | ~7 sn | var |
| Arama yedeği | Model yoksa arama sonucu gösterilir | ~20 ms | yok |

## Gerekçe

Sıralama bilinçlidir: **bot önce modelsiz çalışır hale getirildi, model
sonradan eklendi.** Bunun sonucu şudur: sağlayıcı bir gün cevap veremediğinde
ortaya çıkan davranış, baştan beri kullanılan ve test edilen davranıştır —
sonradan yazılmış, hiç denenmemiş bir hata yolu değil.

Aboneliğin API anahtarına tercih edilmesi bir maliyet kararıydı, ama bu karar
kodda **zorlanmadıkça** bir temenniden ibaret kalırdı. İki koruma eklendi:

1. Alt sürecin ortamından `ANTHROPIC_API_KEY`, `ANTHROPIC_AUTH_TOKEN` ve
   `ANTHROPIC_BASE_URL` **silinir**. Bunlar tanımlıysa CLI onları abonelik
   oturumuna *tercih eder* — yani makinede duran bir anahtar, farkında
   olmadan ücretli yola geçilmesine yol açardı.
2. İlk çağrıdan önce oturumun gerçekten bir abonelik oturumu olduğu
   doğrulanır. Doğrulanamazsa model **hiç çağrılmaz**, bot yedek katmanla
   çalışır.

## Güvenlik

`claude` kabuk yeteneği olan bir ajandır ve sunucuda çalışır. Bu, hafife
alınacak bir şey değil; üç önlem katmanlı uygulanır:

- Tüm araçlar kapatılır (`--tools ""`) — model dosya okuyamaz, komut çalıştıramaz.
- Makineye özel yapılandırma devre dışı bırakılır (`--safe-mode`).
- Süreç boş bir çalışma dizininde başlatılır.

Ayrıca **kullanıcı metni komut satırına hiç yazılmaz**, yalnızca stdin ile
geçer. Komut satırına yazılsaydı, kullanıcı girdisi kabuk enjeksiyonu için bir
yüzey olurdu.

Bot yalnızca **okur**: yorum yazma, giriş yapma veya içerik üretme gibi yan
etkili hiçbir işlem yapamaz.

## Sonuçlar

**İyi:**
- Çalıştırmanın ek maliyeti yok.
- Bot hiçbir koşulda hata ekranı göstermiyor; model isteğe bağlı bir
  iyileştirme.
- Model erişimi bir arayüzün arkasında (`IChatCompletionClient`), sağlayıcı
  değiştirmek `Blog.Application`'a dokunmuyor.

**Kötü / kabul edilen:**
- **Ölçeklenmez.** Alt süreç başlatmak bir HTTP çağrısından pahalıdır ve
  eşzamanlılık sınırlıdır. Gerçek trafiği olan bir üründe bu yol tercih
  edilmezdi; burada trafik bilinen ve düşük.
- Docker imajında `claude` **kurulu değildir**, bu yüzden `docker compose up`
  ile bot dil modeli olmadan çalışır. Bu, README'de açıkça yazılıdır.
- Sunucuda kabuk yeteneği olan bir araç çalıştırmak, yukarıdaki önlemlere
  rağmen sıfır riskli değildir.

**Ne zaman gözden geçirilmeli:** Proje gerçek trafik alırsa veya birden fazla
sunucuya dağıtılırsa, A seçeneğine (API anahtarı + HTTP) geçilmelidir.
`IChatCompletionClient` arayüzü bu geçişi tek bir sınıf değişikliğine indirir.
