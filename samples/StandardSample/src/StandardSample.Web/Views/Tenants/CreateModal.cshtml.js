(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.TenantCreateModal = function () {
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

                    var payload = {
                        name: $form.find('[name="Name"]').val(),
                        adminEmailAddress: $form.find('[name="AdminEmailAddress"]').val(),
                        adminPassword: $form.find('[name="AdminPassword"]').val(),
                        extraProperties: abp.objectExtensions.serializeForm(
                            $form,
                            'TenantManagement',
                            'Tenant'
                        )
                    };

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.tenant
                        .create(payload, { abpHandleError: false })
                        .done(function (tenant) {
                            $form.trigger('abp-ajax-success', [tenant]);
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
