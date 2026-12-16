// Ret/iptal penceresi: tıklanan düğmenin data-ret-* özniteliklerinden formun adresini,
// başlığını ve randevu özetini doldurur. (Bootstrap'in "show.bs.modal" olayı tetikleyen düğmeyi verir.)
(function () {
    const modal = document.getElementById("retModal");
    if (!modal) return;

    const form = document.getElementById("retFormu");
    const neden = document.getElementById("retNeden");

    modal.addEventListener("show.bs.modal", function (e) {
        const dugme = e.relatedTarget;
        if (!dugme) return;
        form.action = dugme.dataset.retUrl;
        document.getElementById("retModalBaslik").textContent = dugme.dataset.retBaslik;
        document.getElementById("retGonder").textContent = dugme.dataset.retBaslik;
        document.getElementById("retOzet").textContent = dugme.dataset.retOzet;
        neden.value = "";
    });

    modal.addEventListener("shown.bs.modal", () => neden.focus());
})();
