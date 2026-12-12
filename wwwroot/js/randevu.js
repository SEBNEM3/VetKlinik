// Randevu formu: Hizmet + tarih değişince REST API'den uygun hekim ve saatleri getirir.
$(function () {
    var $kutu = $('#uygunSaatler');
    if ($kutu.length === 0) return;

    var seciliVet = String($kutu.data('secili-veteriner') || '');
    var seciliSaat = String($kutu.data('secili-saat') || '');
    var haricRandevu = $kutu.data('haric-randevu') || '';

    // Hata özeti boşsa gizle
    if ($('#hataOzeti li').filter(function () { return $(this).text().trim() !== ''; }).length === 0) {
        $('#hataOzeti').hide();
    }

    function guvenli(s) { return $('<div>').text(s).html(); }

    function secimiGoster() {
        if (seciliVet && seciliSaat && seciliVet !== '0') {
            var ad = $kutu.find('[data-vet="' + seciliVet + '"]').first().data('vet-ad') || '';
            $('#seciliBilgi').html('Seçilen: <strong>' + guvenli(ad) + '</strong> — <strong>' + guvenli(seciliSaat) + '</strong>');
        } else {
            $('#seciliBilgi').text('Henüz saat seçilmedi.');
        }
    }

    function saatleriGetir() {
        var hizmetId = $('#HizmetId').val();
        var tarih = $('#Tarih').val();
        if (!hizmetId || hizmetId === '0' || !tarih) {
            $kutu.html('<span class="text-muted">Hizmet ve tarih seçiniz.</span>');
            return;
        }
        $kutu.html('<span class="text-muted">Yükleniyor...</span>');

        var params = { hizmetId: hizmetId, tarih: tarih };
        if (haricRandevu) params.haricRandevuId = haricRandevu;

        $.getJSON('/api/veterinerler/uygun', params)
            .done(function (liste) {
                if (liste.length === 0) {
                    $kutu.html('<div class="alert alert-warning mb-0">Bu tarihte bu hizmet için boş saat yok. Lütfen başka bir gün seçin.</div>');
                    return;
                }
                var html = '';
                var seciliHalaUygun = false;
                liste.forEach(function (v) {
                    html += '<div class="mb-2"><div class="fw-bold mb-1">' + guvenli(v.veterinerAdi) + '</div>';
                    v.saatler.forEach(function (s) {
                        var aktif = String(v.veterinerId) === seciliVet && s === seciliSaat;
                        if (aktif) seciliHalaUygun = true;
                        html += '<button type="button" class="btn btn-sm saat-btn ' + (aktif ? 'btn-vet' : 'btn-outline-vet') + '"' +
                                ' data-vet="' + v.veterinerId + '" data-vet-ad="' + guvenli(v.veterinerAdi) + '" data-saat="' + s + '">' + s + '</button>';
                    });
                    html += '</div>';
                });
                $kutu.html(html);
                if (!seciliHalaUygun) { seciliVet = ''; seciliSaat = ''; $('#VeterinerId').val(0); $('#Saat').val(''); }
                secimiGoster();
            })
            .fail(function (xhr) {
                var mesaj = (xhr.responseJSON && xhr.responseJSON.mesaj) || 'Saatler alınamadı.';
                $kutu.html('<div class="alert alert-danger mb-0">' + guvenli(mesaj) + '</div>');
            });
    }

    // Saat butonuna tıklayınca gizli alanları doldur
    $kutu.on('click', '.saat-btn', function () {
        $kutu.find('.saat-btn').removeClass('btn-vet').addClass('btn-outline-vet');
        $(this).removeClass('btn-outline-vet').addClass('btn-vet');
        seciliVet = String($(this).data('vet'));
        seciliSaat = String($(this).data('saat'));
        $('#VeterinerId').val(seciliVet);
        $('#Saat').val(seciliSaat);
        secimiGoster();
    });

    // Saat seçilmeden gönderilmesin (istemci tarafı kontrol)
    $('#randevuFormu').on('submit', function (e) {
        if (!$('#Saat').val() || $('#VeterinerId').val() === '0') {
            e.preventDefault();
            alert('Lütfen listeden bir hekim ve saat seçin.');
        }
    });

    $('#HizmetId, #Tarih').on('change', saatleriGetir);
    saatleriGetir();
});
