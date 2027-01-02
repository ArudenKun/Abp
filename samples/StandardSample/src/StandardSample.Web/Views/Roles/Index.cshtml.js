(function ($) {
    'use strict';

    $(function () {
        var $page = $('#RolesPage');

        var createModal = new abp.ModalManager({
            viewUrl: $page.data('createModalUrl'),
            scriptUrl: $page.data('createScriptUrl'),
            modalClass: 'RoleCreateModal'
        });

        var editModal = new abp.ModalManager({
            viewUrl: $page.data('editModalUrl'),
            scriptUrl: $page.data('editScriptUrl'),
            modalClass: 'RoleEditModal'
        });

        var canUpdate = abp.auth.isGranted('AbpIdentity.Roles.Update');
        var canDelete = abp.auth.isGranted('AbpIdentity.Roles.Delete');

        var dataTable = $('#RolesTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                searching: true,
                order: [[1, 'asc']],
                ajax: abp.libs.datatables.createAjax(abp.services.app.identityRole.getList),
                columnDefs: [
                    {
                        title: 'Actions',
                        rowAction: {
                            items: (function () {
                                var items = [];
                                if (canUpdate) {
                                    items.push({
                                        text: 'Edit',
                                        iconClass: window.appIcons.edit,
                                        action: function (data) {
                                            editModal.open({ id: data.record.id });
                                        }
                                    });
                                }
                                if (canDelete) {
                                    items.push({
                                        text: 'Delete',
                                        iconClass: window.appIcons.trash,
                                        visible: function (data) {
                                            return !data.isStatic;
                                        },
                                        confirmMessage: function (data) {
                                            return 'Are you sure you want to delete role "' +
                                                data.record.name + '"?';
                                        },
                                        action: function (data) {
                                            abp.services.app.identityRole['delete'](data.record.id)
                                                .done(function () {
                                                    abp.notify.success('Role deleted.');
                                                    dataTable.ajax.reloadEx();
                                                });
                                        }
                                    });
                                }
                                if (items.length === 0) {
                                    items.push({
                                        text: 'Actions',
                                        enabled: function () { return false; },
                                        action: function () { }
                                    });
                                }
                                return items;
                            })()
                        }
                    },
                    {
                        title: 'Role name',
                        data: 'name'
                    },
                    {
                        title: 'Static',
                        data: 'isStatic',
                        render: function (data) {
                            return data
                                ? '<span class="badge bg-warning text-dark">Static</span>'
                                : '<span class="badge bg-secondary">Dynamic</span>';
                        }
                    },
                    {
                        title: 'Default',
                        data: 'isDefault',
                        dataFormat: 'boolean'
                    },
                    {
                        title: 'Public',
                        data: 'isPublic',
                        dataFormat: 'boolean'
                    },
                    {
                        title: 'Creation time',
                        data: 'creationTime',
                        dataFormat: 'datetime'
                    }
                ].concat(abp.ui.extensions.tableColumns.get('identity.role').columns.toArray())
            })
        );

        createModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        editModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        $('#CreateRoleButton').on('click', function (e) {
            e.preventDefault();
            createModal.open();
        });
    });

})(jQuery);
