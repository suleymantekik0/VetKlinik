// jQuery Validation, sayıları varsayılan olarak "750.50" biçiminde bekler.
// Uygulama tr-TR kültüründe çalıştığı için "750,50" (virgüllü) girişleri de kabul edilsin.
(function ($) {
    if (!$ || !$.validator) return;

    function sayiyaCevir(deger) {
        // Binlik ayırıcı noktaları kaldır, ondalık virgülü noktaya çevir: "1.250,50" -> 1250.50
        return parseFloat(String(deger).replace(/\./g, "").replace(",", "."));
    }

    $.validator.methods.number = function (value, element) {
        // Nokta yalnızca binlik ayırıcı olabilir ("1.250"); "750.50" sunucuda 75050 okunacağı için reddedilir
        return this.optional(element) || /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        const sayi = sayiyaCevir(value);
        return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
    };
})(window.jQuery);
