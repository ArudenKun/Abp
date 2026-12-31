(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.AuthorCreateModal = function () {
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
                    var birthDate = formData.birthDate || '';
                    var payload = {
                        name: formData.name,
                        birthDate: birthDate && birthDate.length <= 10 ? birthDate + 'T00:00:00' : birthDate,
                        shortBio: formData.shortBio
                    };

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.author.create(payload, { abpHandleError: false })
                        .done(function (author) {
                            abp.notify.success('Author created.');
                            $form.trigger('abp-ajax-success', [author]);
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
