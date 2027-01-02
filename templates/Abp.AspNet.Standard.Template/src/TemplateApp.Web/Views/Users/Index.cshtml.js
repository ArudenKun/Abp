(function ($) {
    'use strict';

    $(function () {
        var $page = $('#UsersPage');

        var createModal = new abp.ModalManager({
            viewUrl: $page.data('createModalUrl'),
            scriptUrl: $page.data('createScriptUrl'),
            modalClass: 'UserCreateModal'
        });

        var editModal = new abp.ModalManager({
            viewUrl: $page.data('editModalUrl'),
            scriptUrl: $page.data('editScriptUrl'),
            modalClass: 'UserEditModal'
        });

        var canUpdate = abp.auth.isGranted('AbpIdentity.Users.Update');
        var canDelete = abp.auth.isGranted('AbpIdentity.Users.Delete');

        var dataTable = $('#UsersTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                searching: true,
                order: [[1, 'asc']],
                ajax: abp.libs.datatables.createAjax(abp.services.app.identityUser.getList),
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
                                            return data.userName !== 'admin';
                                        },
                                        confirmMessage: function (data) {
                                            return 'Are you sure you want to delete user "' +
                                                data.record.userName + '"?';
                                        },
                                        action: function (data) {
                                            abp.services.app.identityUser['delete'](data.record.id)
                                                .done(function () {
                                                    abp.notify.success('User deleted.');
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
                        title: 'User name',
                        data: 'userName'
                    },
                    {
                        title: 'Email',
                        data: 'email'
                    },
                    {
                        title: 'Name',
                        data: 'name'
                    },
                    {
                        title: 'Surname',
                        data: 'surname'
                    },
                    {
                        title: 'Active',
                        data: 'isActive',
                        render: function (data) {
                            return data
                                ? '<span class="badge bg-success">Active</span>'
                                : '<span class="badge bg-secondary">Passive</span>';
                        }
                    }
                ].concat(abp.ui.extensions.tableColumns.get('identity.user').columns.toArray())
            })
        );

        createModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        editModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        $('#CreateUserButton').on('click', function (e) {
            e.preventDefault();
            createModal.open();
        });
    });

})(jQuery);
