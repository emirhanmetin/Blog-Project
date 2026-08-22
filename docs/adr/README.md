# Mimari karar kayıtları

Kod **ne yaptığını** gösterir; bu klasör **neden öyle yaptığını** kaydeder.

Her kayıt aynı iskeleti izler: hangi bağlamda karar verildi, hangi seçenekler
değerlendirildi, hangisi neden seçildi ve kabul edilen olumsuz sonuçlar
neler. Son bölüm en önemlisidir — bir kararın bedeli yazılı değilse, o karar
gerçekten verilmemiş demektir.

| # | Karar | Özet |
|---|---|---|
| [0001](0001-katmanli-mimari.md) | Katmanlı mimari, CQRS değil | Okuma/yazma ayrışması yok; MediatR dolaylılık ekler, kazanç getirmezdi |
| [0002](0002-repository-ve-unit-of-work.md) | Repository + Unit of Work | `DbContext`'i doğrudan kullanmak `Blog.Application`'ı EF Core'a bağlardı |
| [0003](0003-yetkilendirme-servis-katmaninda.md) | Sahiplik kontrolü servis katmanında | Kural, girişe değil koruduğu işleme bağlı olmalı |
| [0004](0004-dil-modeline-abonelikle-erisim.md) | Abonelikle model erişimi | Ek fatura doğmaması bir temenni değil, kodda zorlanan bir kısıt |
| [0005](0005-soft-delete.md) | Soft delete | Yorum-yazı ilişkisi bozulmasın, silme geri alınabilsin |

## Yeni kayıt eklerken

Sıradaki numarayı al, dosya adını `NNNN-kisa-baslik.md` yap ve yukarıdaki
tabloya bir satır ekle. Verilmiş bir kararı değiştirirken eski kaydı silme:
durumunu "Değiştirildi (bkz. ADR-XXXX)" yap. Kararların tarihçesi de bilgidir.
