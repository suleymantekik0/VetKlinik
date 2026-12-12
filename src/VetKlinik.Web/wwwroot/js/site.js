// Silme gibi geri alınamaz işlemler: <form data-onay="Emin misiniz?"> gönderilmeden önce onay sorulur.
// Mesaj data özniteliğinden okunur; böylece kullanıcı verisi JavaScript koduna gömülmez.
document.addEventListener("submit", function (e) {
    const mesaj = e.target instanceof HTMLFormElement ? e.target.dataset.onay : null;
    if (mesaj && !window.confirm(mesaj)) {
        e.preventDefault();
    }
});
