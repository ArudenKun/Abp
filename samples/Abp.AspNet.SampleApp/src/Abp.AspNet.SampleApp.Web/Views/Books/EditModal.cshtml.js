(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.BookEditModal = function () {
        return {
            initModal: function (modalManager, args) {
                var $form = modalManager.getForm();
                if (!$form || !$form.length) {
                    return;
                }

                abp.validation.bindForm($form);

                var bookId = (args && args.id) || $form.find('[name="Id"]').val();

                $form.on('submit', function (e) {
                    e.preventDefault();

                    if (!abp.validation.validateClient($form)) {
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

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.book.update(bookId, payload, { abpHandleError: false })
                        .done(function (book) {
                            abp.notify.success('Book updated.');
                            $form.trigger('abp-ajax-success', [book]);
                        })
                        .fail(function (error) {
                            abp.validation.handleError($form, error);
                        })
                        .always(function () {
                            $submitButton.buttonBusy(false);
                        });
                });
            }
        };
    };

})(jQuery);
