// Yönetim > Klinik çalışma saatleri formu (jQuery)
// - "Kapalı" işaretlenen günün saat kutuları devre dışı kalır
// - Gönderimden önce istemci tarafı doğrulama: açık günlerde iki saat de dolu ve kapanış > açılış
//   (aynı kural sunucuda CalismaSaatiSatiri.Validate ve KlinikServisi içinde de kontrol edilir)
$(function () {
    const $form = $("#calismaSaatleriFormu");
    const $hataKutusu = $("#istemciHatalari");

    function satiriGuncelle($satir) {
        const kapali = $satir.find(".kapali-kutusu").is(":checked");
        $satir.find(".saat-girdi").prop("disabled", kapali).toggleClass("is-invalid", false);
        $satir.toggleClass("table-light text-muted", kapali);
    }

    $(".saat-satiri").each(function () { satiriGuncelle($(this)); });
    $form.on("change", ".kapali-kutusu", function () { satiriGuncelle($(this).closest("tr")); });

    // Pazartesi satırını Salı-Cuma satırlarına kopyala
    $("#haftaIciniKopyala").on("click", function () {
        const $satirlar = $(".saat-satiri");
        const $pzt = $satirlar.eq(0);
        $satirlar.slice(1, 5).each(function () {
            const $s = $(this);
            $s.find(".kapali-kutusu").prop("checked", $pzt.find(".kapali-kutusu").is(":checked"));
            $s.find(".acilis").val($pzt.find(".acilis").val());
            $s.find(".kapanis").val($pzt.find(".kapanis").val());
            satiriGuncelle($s);
        });
    });

    $form.on("submit", function (e) {
        const hatalar = [];
        $(".saat-satiri").each(function () {
            const $s = $(this);
            if ($s.find(".kapali-kutusu").is(":checked")) return;

            const gun = $s.data("gun-adi");
            const $acilis = $s.find(".acilis"), $kapanis = $s.find(".kapanis");
            const acilis = $acilis.val(), kapanis = $kapanis.val();
            $acilis.toggleClass("is-invalid", !acilis);
            $kapanis.toggleClass("is-invalid", !kapanis);

            if (!acilis || !kapanis) {
                hatalar.push(gun + ": açılış ve kapanış saati girilmelidir.");
            } else if (acilis >= kapanis) { // "HH:mm" biçiminde metin karşılaştırması yeterli
                $kapanis.addClass("is-invalid");
                hatalar.push(gun + ": kapanış saati açılıştan sonra olmalıdır.");
            }
        });

        if (hatalar.length > 0) {
            e.preventDefault();
            $hataKutusu.html($("<ul class='mb-0'>").append(hatalar.map(h => $("<li>").text(h))))
                       .removeClass("d-none");
            $hataKutusu[0].scrollIntoView({ behavior: "smooth", block: "center" });
        } else {
            $hataKutusu.addClass("d-none").empty();
        }
    });
});
