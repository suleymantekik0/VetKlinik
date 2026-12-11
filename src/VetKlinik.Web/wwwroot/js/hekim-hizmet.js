// Yönetim > Hekim formu: yalnızca seçili kliniğin hizmetleri listelenir.
// Klinik değişince diğer kliniklerin hizmet işaretleri kaldırılır (sunucu da aynı kuralı kontrol eder).
$(function () {
    const $klinik = $("#KlinikId");

    function hizmetleriFiltrele() {
        const klinikId = String($klinik.val() || "");
        let gorunen = 0;
        $(".hizmet-secenegi").each(function () {
            const $s = $(this);
            const uygun = klinikId !== "" && String($s.data("klinik")) === klinikId;
            $s.toggleClass("d-none", !uygun);
            if (!uygun) $s.find("input").prop("checked", false);
            if (uygun) gorunen++;
        });
        $("#hizmetYokMesaji")
            .text(klinikId === "" ? "Önce klinik seçin." : "Bu klinikte tanımlı hizmet yok.")
            .toggleClass("d-none", gorunen > 0);
    }

    $klinik.on("change", hizmetleriFiltrele);
    hizmetleriFiltrele();
});
