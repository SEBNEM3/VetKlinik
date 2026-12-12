// Genel: silme formlarında onay sor (data-onay="mesaj")
$(document).on('submit', 'form[data-onay]', function (e) {
    if (!confirm($(this).data('onay'))) e.preventDefault();
});
