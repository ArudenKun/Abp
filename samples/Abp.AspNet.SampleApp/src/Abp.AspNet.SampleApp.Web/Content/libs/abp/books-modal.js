(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    function submitBookForm(modalManager, $form, bookId) {
        $form.on('submit', function (e) {
            e.preventDefault();

            if ($form[0].checkValidity && !$form[0].checkValidity()) {
                $form.addClass('was-validated');
                return;
            }

            var publishDate = $form.find('[name="PublishDate"]').val();
            var payload = {
                name: $form.find('[name="Name"]').val(),
                type: parseInt($form.find('[name="Type"]').val(), 10),
                publishDate: publishDate + 'T00:00:00',
                price: parseFloat($form.find('[name="Price"]').val()),
                authorName: $form.find('[name="AuthorName"]').val()
            };

            var request = bookId
                ? abp.services.app.book.update(bookId, payload)
                : abp.services.app.book.create(payload);

            request.done(function (book) {
                abp.notify.success(bookId ? 'Book updated.' : 'Book created.');
                $form.trigger('abp-ajax-success', [book]);
            });
        });
    }

    // Note: generated proxies are available as abp.services.app.book once /Abp/ServiceProxyScript is loaded.
    abp.modals.BookCreateModal = function () {
        return {
            initModal: function (modalManager) {
                var $form = modalManager.getForm();
                if (!$form || !$form.length) {
                    return;
                }

                $form.find('[name="PublishDate"]').val(new Date().toISOString().slice(0, 10));
                submitBookForm(modalManager, $form, null);
            }
        };
    };

    abp.modals.BookEditModal = function () {
        return {
            initModal: function (modalManager, args) {
                var $form = modalManager.getForm();
                if (!$form || !$form.length) {
                    return;
                }

                var bookId = (args && args.id) || $form.find('[name="Id"]').val();
                submitBookForm(modalManager, $form, bookId);
            }
        };
    };

})(jQuery);
