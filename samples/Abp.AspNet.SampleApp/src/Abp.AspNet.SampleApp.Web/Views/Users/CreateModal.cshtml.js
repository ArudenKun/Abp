(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.UserCreateModal = function () {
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

                    var roleNames = [];
                    $form.find('.role-checkbox:checked').each(function () {
                        roleNames.push($(this).val());
                    });

                    var payload = {
                        userName: $form.find('[name="UserName"]').val(),
                        name: $form.find('[name="Name"]').val(),
                        surname: $form.find('[name="Surname"]').val(),
                        email: $form.find('[name="Email"]').val(),
                        phoneNumber: $form.find('[name="PhoneNumber"]').val(),
                        isActive: $form.find('[name="IsActive"]').is(':checked'),
                        lockoutEnabled: $form.find('[name="LockoutEnabled"]').is(':checked'),
                        roleNames: roleNames,
                        extraProperties: abp.objectExtensions.serializeForm($form, 'Identity', 'User')
                    };

                    var password = $form.find('[name="Password"]').val();
                    if (password) {
                        payload.password = password;
                    }

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.identityUser.create(payload, { abpHandleError: false })
                        .done(function (user) {
                            abp.notify.success('User created.');
                            $form.trigger('abp-ajax-success', [user]);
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
