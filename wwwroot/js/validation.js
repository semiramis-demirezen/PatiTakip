// istemci tarafi dogrulama (jQuery Validation) icin Turkce mesajlar ve ayarlar
$(function () {
    if (!$.validator) { return; }

    $.extend($.validator.messages, {
        required: 'Bu alan zorunludur.',
        email: 'Geçerli bir e-posta adresi giriniz.',
        number: 'Geçerli bir sayı giriniz.',
        digits: 'Sadece rakam giriniz.',
        url: 'Geçerli bir adres giriniz.',
        equalTo: 'Değerler birbiriyle eşleşmiyor.',
        date: 'Geçerli bir tarih giriniz.',
        maxlength: $.validator.format('En fazla {0} karakter girebilirsiniz.'),
        minlength: $.validator.format('En az {0} karakter girmelisiniz.'),
        range: $.validator.format('{0} ile {1} arasında bir değer giriniz.'),
        max: $.validator.format('En fazla {0} olabilir.'),
        min: $.validator.format('En az {0} olabilir.')
    });

    // tarih ve saat alanlari tarayici tarafindan dogrulaniyor,
    // jQuery'nin eski tarih kontrolu yerel formatlarda hata verdigi icin kapatiyoruz
    $.validator.methods.date = function () { return true; };
});
