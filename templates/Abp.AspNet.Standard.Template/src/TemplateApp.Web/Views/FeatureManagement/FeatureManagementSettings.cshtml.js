(function ($) {
    'use strict';

    $(function () {
        var $settings = $('#FeatureManagementSettings');
        if (!$settings.length) {
            return;
        }

        var l = abp.localization.getResource('TemplatePrefix');
        var featuresModal = new abp.ModalManager({
            viewUrl: $settings.data('featureModalUrl'),
            scriptUrl: $settings.data('featureScriptUrl'),
            modalClass: 'FeatureManagementModal'
        });

        $('#ManageHostFeatures').on('click', function (e) {
            e.preventDefault();
            featuresModal.open({
                providerName: 'T'
            });
        });

        featuresModal.onResult(function () {
            abp.notify.success(l('SavedSuccessfully'));
            window.location.reload();
        });
    });
})(jQuery);
