// Evcil hayvan ve hizmet formlarında seçilen resmi yüklemeden önce önizler ve
// boyut/tür kontrolünü istemci tarafında yapar (asıl kontrol sunucudadır: FotografDeposu).
(function () {
    const girdi = document.querySelector("input[type=file][data-onizleme]");
    if (!girdi) return;

    const kutu = document.querySelector(girdi.dataset.onizleme);
    const hata = document.getElementById(girdi.dataset.hata || "fotografHata");
    const kaldir = document.getElementById(girdi.dataset.kaldir || "FotografiKaldir");
    const enBuyuk = Number(girdi.dataset.enBuyuk);
    const izinliTurler = ["image/jpeg", "image/png", "image/webp"];
    const ilkIcerik = kutu.innerHTML;
    let onizlemeAdresi = null;

    girdi.addEventListener("change", function () {
        hata.textContent = "";
        if (onizlemeAdresi) URL.revokeObjectURL(onizlemeAdresi);
        onizlemeAdresi = null;

        const dosya = girdi.files[0];
        if (!dosya) {
            kutu.innerHTML = ilkIcerik;
            return;
        }
        if (!izinliTurler.includes(dosya.type)) {
            hata.textContent = "Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.";
        } else if (dosya.size > enBuyuk) {
            hata.textContent = "Fotoğraf en fazla 2 MB olabilir.";
        }
        if (hata.textContent) {
            girdi.value = "";
            kutu.innerHTML = ilkIcerik;
            return;
        }

        onizlemeAdresi = URL.createObjectURL(dosya);
        const resim = document.createElement("img");
        resim.src = onizlemeAdresi;
        resim.alt = "Seçilen fotoğraf";
        kutu.replaceChildren(resim);
        if (kaldir) kaldir.checked = false; // yeni fotoğraf seçildiyse "kaldır" anlamsız
    });
})();
