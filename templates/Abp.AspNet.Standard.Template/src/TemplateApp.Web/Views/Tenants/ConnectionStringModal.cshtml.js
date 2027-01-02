(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.TenantConnectionStringModal = function () {
        return {
            initModal: function (modalManager) {
                var $form = modalManager.getForm();
                if (!$form || !$form.length) {
                    return;
                }

                var l = abp.localization.getResource('TemplatePrefix');
                var tenantId = (modalManager.getArgs() && modalManager.getArgs().id) ||
                    $form.find('[name="Id"]').val();

                $form.on('submit', function (e) {
                    e.preventDefault();

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    abp.services.app.tenant
                        .updateDefaultConnectionString(
                            tenantId,
                            $form.find('[name="DefaultConnectionString"]').val()
                        )
                        .done(function () {
                            abp.notify.success(l('Tenants:ConnectionStringSaved'));
                            $form.trigger('abp-ajax-success', []);
                        })
                        .always(function () {
                            $submitButton.buttonBusy(false);
                        });
                });

                $('#DeleteTenantConnectionStringButton').on('click', function (e) {
                    e.preventDefault();
                    abp.message.confirm(
                        l('AreYouSureToDelete'),
                        function (confirmed) {
                            if (!confirmed) {
                                return;
                            }

                            abp.services.app.tenant
                                .deleteDefaultConnectionString(tenantId)
                                .done(function () {
                                    abp.notify.success(
                                        l('Tenants:ConnectionStringRemoved')
                                    );
                                    $form.trigger('abp-ajax-success', []);
                                });
                        }
                    );
                });
            }
        };
    };
})(jQuery);
