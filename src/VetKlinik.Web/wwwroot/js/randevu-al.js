// Randevu formu: hizmet seçilince o hizmeti veren hekimler, hekim ve tarih seçilince
// hekimin boş saatleri sunucudan (JSON) yüklenir. Saat seçimi gizli "Saat" alanına yazılır.
(function () {
    const form = document.getElementById("randevuFormu");
    if (!form) return;

    const hizmet = document.getElementById("HizmetId");
    const hekim = document.getElementById("VeterinerId");
    const tarih = document.getElementById("Tarih");
    const saat = document.getElementById("Saat");
    const saatKutusu = document.getElementById("saatler");
    const uzmanlikMetni = document.getElementById("hekimUzmanlik");
    let hekimler = [];
    let istekNo = 0; // hızlı seçim değişikliklerinde eski yanıt yenisinin üzerine yazmasın

    function bilgi(metin, sinif) {
        const span = document.createElement("span");
        span.className = "small " + (sinif || "text-muted");
        span.textContent = metin;
        saatKutusu.replaceChildren(span);
    }

    function uzmanlikGoster() {
        const secili = hekimler.find(h => String(h.id) === hekim.value);
        uzmanlikMetni.textContent = secili && secili.uzmanliklar.length
            ? "Uzmanlık: " + secili.uzmanliklar.join(", ")
            : "";
    }

    async function hekimleriYukle(seciliId) {
        hekim.replaceChildren(new Option(hizmet.value ? "Yükleniyor..." : "Önce hizmet seçin", ""));
        hekim.disabled = true;
        hekimler = [];
        uzmanlikGoster();
        if (!hizmet.value) return;

        const yanit = await fetch(form.dataset.hekimUrl + "?hizmetId=" + encodeURIComponent(hizmet.value));
        hekimler = yanit.ok ? await yanit.json() : [];

        hekim.replaceChildren(new Option(hekimler.length ? "— Seçin —" : "Bu hizmet için hekim yok", ""));
        for (const h of hekimler) {
            hekim.add(new Option(h.tamAd, h.id, false, String(h.id) === String(seciliId)));
        }
        // Tek hekim varsa doğrudan seçilsin
        if (hekimler.length === 1) hekim.value = hekimler[0].id;
        hekim.disabled = hekimler.length === 0;
        uzmanlikGoster();
    }

    async function saatleriYukle(seciliSaat) {
        saat.value = "";
        if (!hizmet.value || !hekim.value || !tarih.value) {
            bilgi("Hizmet, hekim ve tarih seçtiğinizde boş saatler burada listelenir.");
            return;
        }

        const no = ++istekNo;
        bilgi("Boş saatler yükleniyor...");
        const adres = form.dataset.saatUrl
            + "?veterinerId=" + encodeURIComponent(hekim.value)
            + "&hizmetId=" + encodeURIComponent(hizmet.value)
            + "&tarih=" + encodeURIComponent(tarih.value)
            + (form.dataset.haricRandevu ? "&haricRandevuId=" + encodeURIComponent(form.dataset.haricRandevu) : "");
        const yanit = await fetch(adres);
        if (no !== istekNo) return;
        if (!yanit.ok) {
            bilgi("Saatler yüklenemedi, lütfen tekrar deneyin.", "text-danger");
            return;
        }

        const veri = await yanit.json();
        if (veri.saatler.length === 0) {
            bilgi(veri.mesaj || "Bu gün için boş saat yok.", "text-danger");
            return;
        }

        saatKutusu.replaceChildren();
        for (const s of veri.saatler) {
            const dugme = document.createElement("button");
            dugme.type = "button";
            dugme.className = "btn btn-sm btn-outline-primary";
            dugme.textContent = s;
            dugme.setAttribute("aria-pressed", "false");
            dugme.addEventListener("click", () => saatSec(dugme, s));
            saatKutusu.appendChild(dugme);
            if (s === seciliSaat) saatSec(dugme, s);
        }
    }

    function saatSec(dugme, deger) {
        for (const d of saatKutusu.querySelectorAll("button")) {
            d.classList.replace("btn-primary", "btn-outline-primary");
            d.setAttribute("aria-pressed", "false");
        }
        dugme.classList.replace("btn-outline-primary", "btn-primary");
        dugme.setAttribute("aria-pressed", "true");
        saat.value = deger;
        const hata = form.querySelector('[data-valmsg-for="Saat"]');
        if (hata) hata.textContent = "";
    }

    hizmet.addEventListener("change", async () => {
        await hekimleriYukle(null);
        await saatleriYukle(null);
    });
    hekim.addEventListener("change", () => {
        uzmanlikGoster();
        saatleriYukle(null);
    });
    tarih.addEventListener("change", () => saatleriYukle(null));

    // Gizli alanlar istemci doğrulamasına girmediği için saat seçimi burada kontrol edilir
    form.addEventListener("submit", e => {
        if (!saat.value) {
            e.preventDefault();
            const hata = form.querySelector('[data-valmsg-for="Saat"]');
            if (hata) hata.textContent = "Uygun saatlerden birini seçiniz.";
        }
    });

    // Sayfa hata ile geri döndüyse veya hizmet önceden seçiliyse önceki seçimleri yeniden kur
    (async () => {
        if (!hizmet.value) return;
        await hekimleriYukle(form.dataset.seciliHekim);
        await saatleriYukle(form.dataset.seciliSaat);
    })();
})();
