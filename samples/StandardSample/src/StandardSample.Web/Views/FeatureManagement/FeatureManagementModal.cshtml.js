(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    abp.modals.FeatureManagementModal = function () {
        return {
            initModal: function (modalManager) {
                var $form = modalManager.getForm();
                if (!$form || !$form.length) {
                    return;
                }

                var l = abp.localization.getResource('StandardSample');
                var lf = abp.localization.getResource('AbpFeatureManagement');
                var featureService = abp.services.app.feature;

                function getProviderName() {
                    return $form.find('#ProviderName').val();
                }

                function getProviderKey() {
                    var providerKey = $form.find('#ProviderKey').val();
                    return providerKey ? providerKey : undefined;
                }

                function findFeatureInput($tab, featureName) {
                    return $tab
                        .find('[data-feature-input="true"]')
                        .filter(function () {
                            return $(this).attr('data-feature-name') === featureName;
                        });
                }

                function checkParents($tab, $input) {
                    var parentName = $input.attr('data-parent-name');
                    if (!parentName) {
                        return;
                    }

                    var $parent = findFeatureInput($tab, parentName);
                    if (!$parent.length) {
                        return;
                    }

                    if ($parent.attr('data-feature-type') === 'toggle') {
                        $parent.prop('checked', true);
                    }

                    checkParents($tab, $parent);
                }

                function uncheckChildren($tab, $input) {
                    var featureName = $input.attr('data-feature-name');
                    if (!featureName) {
                        return;
                    }

                    $tab
                        .find('[data-feature-input="true"]')
                        .filter(function () {
                            return $(this).attr('data-parent-name') === featureName;
                        })
                        .each(function () {
                            var $child = $(this);
                            if ($child.attr('data-feature-type') === 'toggle') {
                                $child.prop('checked', false);
                            }
                            uncheckChildren($tab, $child);
                        });
                }

                $form.find('.tab-pane').each(function () {
                    var $tab = $(this);
                    $tab.find('input[type="checkbox"][data-feature-input="true"]').each(function () {
                        var $checkbox = $(this);
                        $checkbox.on('change', function () {
                            if ($checkbox.is(':checked')) {
                                checkParents($tab, $checkbox);
                            } else {
                                uncheckChildren($tab, $checkbox);
                            }
                        });
                    });

                    $tab.find('[data-feature-input="true"]').not('input[type="checkbox"]').each(function () {
                        var $element = $(this);
                        $element.on('change', function () {
                            checkParents($tab, $element);
                        });
                    });
                });

                $form.on('submit', function (e) {
                    e.preventDefault();

                    var features = [];
                    $form.find('[data-feature-input="true"]').each(function () {
                        var $input = $(this);
                        if ($input.attr('data-feature-disabled') === 'true') {
                            return;
                        }

                        var type = $input.attr('data-feature-type');
                        var value = type === 'toggle'
                            ? ($input.is(':checked') ? 'True' : 'False')
                            : $input.val();

                        features.push({
                            name: $input.attr('data-feature-name'),
                            value: value
                        });
                    });

                    var $submitButton = $form.find('button[type="submit"]');
                    $submitButton.buttonBusy(true);

                    featureService
                        .update(getProviderName(), getProviderKey(), { features: features })
                        .done(function () {
                            $form.trigger('abp-ajax-success', [getProviderKey() || '']);
                        })
                        .always(function () {
                            $submitButton.buttonBusy(false);
                        });
                });

                $('#ResetToDefaults').on('click', function (e) {
                    e.preventDefault();

                    var $resetButton = $(this);
                    abp.message.confirm(
                        lf('AreYouSureToResetToDefault'),
                        function (confirmed) {
                            if (!confirmed) {
                                return;
                            }

                            $resetButton.buttonBusy(true);
                            featureService['delete'](getProviderName(), getProviderKey())
                                .done(function () {
                                    $form.get(0).reset();
                                    $form.trigger('abp-ajax-success', [getProviderKey() || '']);
                                })
                                .always(function () {
                                    $resetButton.buttonBusy(false);
                                });
                        }
                    );
                });
            }
        };
    };
})(jQuery);
