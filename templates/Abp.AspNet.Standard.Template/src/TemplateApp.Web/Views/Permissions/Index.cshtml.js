(function ($) {
    'use strict';

    $(function () {
        var currentProviderName = 'R';
        var $roleSelect = $('#RoleProviderSelect');
        var $userSelect = $('#UserProviderSelect');
        var $groups = $('#PermissionGroups');

        function getProviderKey() {
            return currentProviderName === 'R' ? $roleSelect.val() : $userSelect.val();
        }

        function renderGroups(groups) {
            $groups.empty();

            if (!groups || groups.length === 0) {
                $groups.append('<div class="alert alert-info">No permissions found.</div>');
                return;
            }

            groups.forEach(function (group) {
                var $card = $('<div class="card mb-3"></div>');
                var $header = $('<div class="card-header"><h6 class="m-0"></h6></div>');
                $header.find('h6').text(group.displayName || group.name);
                $card.append($header);

                var $body = $('<div class="card-body py-2"></div>');
                (group.permissions || []).forEach(function (permission) {
                    var $check = $('<div class="form-check mb-2"></div>');
                    if (permission.parentName) {
                        $check.addClass('ms-4');
                    }

                    var id = 'permission_' + permission.name.replace(/[^a-zA-Z0-9_]/g, '_');
                    var $input = $('<input type="checkbox" class="form-check-input" />')
                        .attr('id', id)
                        .attr('data-permission-name', permission.name)
                        .prop('checked', !!permission.isGranted);

                    var $label = $('<label class="form-check-label"></label>')
                        .attr('for', id)
                        .text(permission.displayName || permission.name);

                    $check.append($input).append($label);
                    if (permission.parentName) {
                        $check.css('margin-left', '1.5rem');
                    }
                    $body.append($check);
                });

                $card.append($body);
                $groups.append($card);
            });
        }

        function loadPermissions() {
            var providerKey = getProviderKey();
            if (!providerKey) {
                $groups.empty();
                return;
            }

            abp.ui.setBusy('#PermissionPanel');
            abp.services.app.permission.get(currentProviderName, providerKey)
                .done(function (result) {
                    renderGroups(result.groups);
                })
                .always(function () {
                    abp.ui.clearBusy('#PermissionPanel');
                });
        }

        $('#PermissionProviderTabs button[data-bs-toggle="tab"]').on('shown.bs.tab', function (e) {
            currentProviderName = $(e.target).attr('data-provider-name') || 'R';
            loadPermissions();
        });

        $roleSelect.on('change', function () {
            if (currentProviderName === 'R') {
                loadPermissions();
            }
        });

        $userSelect.on('change', function () {
            if (currentProviderName === 'U') {
                loadPermissions();
            }
        });

        $('#SavePermissionsButton').on('click', function () {
            var providerKey = getProviderKey();
            if (!providerKey) {
                return;
            }

            var permissions = [];
            $groups.find('input[type="checkbox"][data-permission-name]').each(function () {
                permissions.push({
                    name: $(this).attr('data-permission-name'),
                    isGranted: $(this).is(':checked')
                });
            });

            var $button = $(this);
            $button.buttonBusy(true);
            abp.ui.setBusy('#PermissionPanel');

            abp.services.app.permission.update(currentProviderName, providerKey, {
                permissions: permissions
            }).done(function () {
                abp.notify.success('Permissions saved.');
            }).always(function () {
                $button.buttonBusy(false);
                abp.ui.clearBusy('#PermissionPanel');
            });
        });

        loadPermissions();
    });

})(jQuery);
