(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.RoleCreateModal = function () {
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
                        isDefault: $form.find('[name="IsDefault"]').is(':checked'),
                        isPublic: $form.find('[name="IsPublic"]').is(':checked'),
                        extraProperties: abp.objectExtensions.serializeForm($form, 'Identity', 'Role')
                    };

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.identityRole.create(payload, { abpHandleError: false })
                        .done(function (role) {
                            abp.notify.success('Role created.');
                            $form.trigger('abp-ajax-success', [role]);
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
