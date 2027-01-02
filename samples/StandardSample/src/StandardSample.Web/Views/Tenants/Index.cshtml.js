(function ($) {
    'use strict';

    $(function () {
        var l = abp.localization.getResource('StandardSample');
        var $page = $('#TenantsPage');
        var tenantService = abp.services.app.tenant;

        var createModal = new abp.ModalManager({
            viewUrl: $page.data('createModalUrl'),
            scriptUrl: $page.data('createScriptUrl'),
            modalClass: 'TenantCreateModal'
        });

        var editModal = new abp.ModalManager({
            viewUrl: $page.data('editModalUrl'),
            scriptUrl: $page.data('editScriptUrl'),
            modalClass: 'TenantEditModal'
        });

        var connectionStringModal = new abp.ModalManager({
            viewUrl: $page.data('connectionStringModalUrl'),
            scriptUrl: $page.data('connectionStringScriptUrl'),
            modalClass: 'TenantConnectionStringModal'
        });

        var featuresModal = new abp.ModalManager({
            viewUrl: $page.data('featureManagementModalUrl'),
            scriptUrl: $page.data('featureManagementScriptUrl'),
            modalClass: 'FeatureManagementModal'
        });

        var canUpdate = abp.auth.isGranted('AbpTenantManagement.Tenants.Update');
        var canDelete = abp.auth.isGranted('AbpTenantManagement.Tenants.Delete');
        var canManageConnectionStrings = abp.auth.isGranted(
            'AbpTenantManagement.Tenants.ManageConnectionStrings'
        );
        var canManageFeatures = abp.auth.isGranted(
            'AbpTenantManagement.Tenants.ManageFeatures'
        );

        var dataTable = $('#TenantsTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                searching: true,
                order: [[1, 'asc']],
                ajax: abp.libs.datatables.createAjax(tenantService.getList),
                columnDefs: [
                    {
                        title: l('Actions'),
                        rowAction: {
                            items: (function () {
                                var items = [];
                                if (canUpdate) {
                                    items.push({
                                        text: l('Edit'),
                                        iconClass: window.appIcons.edit,
                                        action: function (data) {
                                            editModal.open({ id: data.record.id });
                                        }
                                    });
                                }
                                if (canManageConnectionStrings) {
                                    items.push({
                                        text: l('Tenants:ConnectionStrings'),
                                        iconClass: 'fa fa-database',
                                        action: function (data) {
                                            connectionStringModal.open({ id: data.record.id });
                                        }
                                    });
                                }
                                if (canManageFeatures) {
                                    items.push({
                                        text: l('Features'),
                                        iconClass: 'fa fa-cog',
                                        action: function (data) {
                                            featuresModal.open({
                                                providerName: 'T',
                                                providerKey: data.record.id,
                                                providerKeyDisplayName: data.record.name
                                            });
                                        }
                                    });
                                }
                                if (canDelete) {
                                    items.push({
                                        text: l('Delete'),
                                        iconClass: window.appIcons.trash,
                                        confirmMessage: function (data) {
                                            return l('Tenants:DeleteConfirmation', data.record.name);
                                        },
                                        action: function (data) {
                                            tenantService['delete'](data.record.id).then(function () {
                                                abp.notify.success(l('Tenants:Deleted'));
                                                dataTable.ajax.reload();
                                            });
                                        }
                                    });
                                }
                                if (items.length === 0) {
                                    items.push({
                                        text: l('Actions'),
                                        enabled: function () { return false; },
                                        action: function () { }
                                    });
                                }
                                return items;
                            })()
                        }
                    },
                    {
                        title: l('Name'),
                        data: 'name'
                    }
                ]
            })
        );

        createModal.onResult(function () {
            abp.notify.success(l('Tenants:Created'));
            dataTable.ajax.reload();
        });

        editModal.onResult(function () {
            abp.notify.success(l('Tenants:Updated'));
            dataTable.ajax.reload();
        });

        featuresModal.onResult(function () {
            abp.notify.success(l('SavedSuccessfully'));
        });

        $('#CreateTenantButton').on('click', function (e) {
            e.preventDefault();
            createModal.open();
        });
    });
})(jQuery);
