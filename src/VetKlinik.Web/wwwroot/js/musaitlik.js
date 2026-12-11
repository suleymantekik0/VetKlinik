// Yönetim > Hekim müsaitlik formu (jQuery)
// - Aralık satırı ekleme/silme, klinik saatlerini tek tıkla kopyalama
// - Gönderimden önce istemci tarafı doğrulama (aynı kurallar sunucuda VeterinerServisi içinde de var):
//   saatler dolu, bitiş > başlangıç, kliniğin açık saatleri içinde, aynı gündeki aralıklar çakışmıyor
$(function () {
    const $form = $("#musaitlikFormu");
    const $govde = $("#araliklar");
    const $hataKutusu = $("#istemciHatalari");
    const sablon = $("#satirSablonu").html();

    // Kliniğin çalışma saatleri: { 1: {kapali:false, acilis:"09:00", kapanis:"18:00", ad:"Pazartesi"}, ... }
    const klinik = {};
    $(".klinik-saat").each(function () {
        const $s = $(this);
        klinik[$s.data("gun")] = {
            kapali: String($s.data("kapali")) === "1",
            acilis: String($s.data("acilis")),
            kapanis: String($s.data("kapanis")),
            ad: $s.data("gun-adi")
        };
    });

    function bosMesajiGuncelle() {
        $("#bosMesaj").toggleClass("d-none", $govde.find(".aralik-satiri").length > 0);
    }

    function satirEkle(gun, baslangic, bitis) {
        const $satir = $(sablon.replace(/__i__/g, $govde.find(".aralik-satiri").length));
        if (gun !== undefined) $satir.find(".gun").val(gun);
        if (baslangic) $satir.find(".baslangic").val(baslangic);
        if (bitis) $satir.find(".bitis").val(bitis);
        $govde.append($satir);
        bosMesajiGuncelle();
        return $satir;
    }

    // Model binding Araliklar[0], [1], ... şeklinde kesintisiz sıra bekler: silmeden sonra yeniden numarala
    function yenidenNumarala() {
        $govde.find(".aralik-satiri").each(function (i) {
            $(this).find("[name]").each(function () {
                this.name = this.name.replace(/Araliklar\[\d+\]/, "Araliklar[" + i + "]");
            });
        });
    }

    $("#aralikEkle").on("click", function () {
        // Son satırın ertesi günüyle başla; kolay giriş için
        const $son = $govde.find(".aralik-satiri").last();
        const gun = $son.length ? (Number($son.find(".gun").val()) + 1) % 7 : 1;
        satirEkle(gun).find(".baslangic").trigger("focus");
    });

    $govde.on("click", ".satir-sil", function () {
        $(this).closest("tr").remove();
        yenidenNumarala();
        bosMesajiGuncelle();
    });

    $("#klinikSaatleriniKullan").on("click", function () {
        if ($govde.find(".aralik-satiri").length > 0 &&
            !confirm("Mevcut aralıklar silinip kliniğin çalışma saatleri eklenecek. Devam edilsin mi?")) return;
        $govde.empty();
        [1, 2, 3, 4, 5, 6, 0].forEach(function (gun) {
            const k = klinik[gun];
            if (k && !k.kapali) satirEkle(gun, k.acilis, k.kapanis);
        });
        bosMesajiGuncelle();
    });

    $form.on("submit", function (e) {
        const hatalar = [];
        const gunlereGore = {};
        $govde.find("input").removeClass("is-invalid");

        $govde.find(".aralik-satiri").each(function () {
            const $s = $(this);
            const gun = Number($s.find(".gun").val());
            const k = klinik[gun] || { kapali: true, ad: $s.find(".gun option:selected").text() };
            const $bas = $s.find(".baslangic"), $bit = $s.find(".bitis");
            const bas = $bas.val(), bit = $bit.val();

            if (!bas || !bit) {
                $bas.toggleClass("is-invalid", !bas);
                $bit.toggleClass("is-invalid", !bit);
                hatalar.push(k.ad + ": başlangıç ve bitiş saati girilmelidir.");
                return;
            }
            // "HH:mm" metinleri doğrudan karşılaştırılabilir
            if (bas >= bit) {
                $bit.addClass("is-invalid");
                hatalar.push(k.ad + " " + bas + "–" + bit + ": bitiş saati başlangıçtan sonra olmalıdır.");
            } else if (k.kapali) {
                $bas.add($bit).addClass("is-invalid");
                hatalar.push(k.ad + ": klinik bu gün kapalı.");
            } else if (bas < k.acilis || bit > k.kapanis) {
                $bas.add($bit).addClass("is-invalid");
                hatalar.push(k.ad + " " + bas + "–" + bit + ": klinik bu gün " + k.acilis + "–" + k.kapanis + " arası açık.");
            }
            (gunlereGore[gun] = gunlereGore[gun] || []).push({ bas: bas, bit: bit, ad: k.ad });
        });

        // Aynı gündeki aralıklar çakışmamalı
        Object.values(gunlereGore).forEach(function (liste) {
            liste.sort((a, b) => a.bas.localeCompare(b.bas));
            for (let i = 1; i < liste.length; i++) {
                if (liste[i].bas < liste[i - 1].bit) {
                    hatalar.push(liste[i].ad + ": " + liste[i - 1].bas + "–" + liste[i - 1].bit + " ve " +
                                 liste[i].bas + "–" + liste[i].bit + " aralıkları çakışıyor.");
                }
            }
        });

        if (hatalar.length > 0) {
            e.preventDefault();
            $hataKutusu.html($("<ul class='mb-0'>").append(hatalar.map(h => $("<li>").text(h))))
                       .removeClass("d-none");
            $hataKutusu[0].scrollIntoView({ behavior: "smooth", block: "center" });
        } else {
            $hataKutusu.addClass("d-none").empty();
            yenidenNumarala();
        }
    });
});
