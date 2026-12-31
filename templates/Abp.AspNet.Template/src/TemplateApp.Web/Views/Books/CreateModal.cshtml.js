(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.BookCreateModal = function () {
        return {
            initModal: function (modalManager) {
                var $form = modalManager.getForm();
                if (!$form || !$form.length) {
                    return;
                }

                abp.validation.bindForm($form);

                $form.on('submit', function (e) {
                    e.preventDefault();

                    if (!abp.validation.validateClient($form)) {
                        return;
                    }

                    var formData = $form.serializeFormToObject(true);
                    var publishDate = formData.publishDate || '';
                    var payload = {
                        name: formData.name,
                        type: parseInt(formData.type, 10),
                        publishDate: publishDate && publishDate.length <= 10 ? publishDate + 'T00:00:00' : publishDate,
                        price: parseFloat(formData.price),
                        authorId: formData.authorId || null,
                        extraProperties: abp.objectExtensions.serializeForm($form, 'TemplateApp', 'Book')
                    };

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.book.create(payload, { abpHandleError: false })
                        .done(function (book) {
                            abp.notify.success('Book created.');
                            $form.trigger('abp-ajax-success', [book]);
                        })
                        .fail(function (error) {
                            abp.validation.handleError($form, error);
                        })
                        .always(function () {
                            $submitButton.buttonBusy(false);
                        });
                });

                $form.find('[name="PublishDate"]').val(new Date().toISOString().slice(0, 10));
            }
        };
    };

})(jQuery);
