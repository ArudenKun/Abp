(function ($) {
    'use strict';

    $(function () {
        var $page = $('#AuthorsPage');

        var createModal = new abp.ModalManager({
            viewUrl: $page.data('createModalUrl'),
            scriptUrl: $page.data('createScriptUrl'),
            modalClass: 'AuthorCreateModal'
        });

        var editModal = new abp.ModalManager({
            viewUrl: $page.data('editModalUrl'),
            scriptUrl: $page.data('editScriptUrl'),
            modalClass: 'AuthorEditModal'
        });

        var canUpdate = abp.auth.isGranted('TemplatePrefix.Authors.Update');
        var canDelete = abp.auth.isGranted('TemplatePrefix.Authors.Delete');

        var dataTable = $('#AuthorsTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                searching: true,
                order: [[0, 'asc']],
                ajax: abp.libs.datatables.createAjax(abp.services.app.author.getList),
                columnDefs: [
                    { title: 'Name', data: 'name' },
                    { title: 'Birth date', data: 'birthDate', dataFormat: 'date' },
                    { title: 'Short bio', data: 'shortBio' },
                    {
                        title: 'Actions',
                        rowAction: {
                            items: (function () {
                                var items = [];
                                if (canUpdate) {
                                    items.push({
                                        text: 'Edit',
                                        iconClass: 'fa fa-edit',
                                        action: function (data) {
                                            editModal.open({ id: data.record.id });
                                        }
                                    });
                                }
                                if (canDelete) {
                                    items.push({
                                        text: 'Delete',
                                        iconClass: 'fa fa-trash',
                                        confirmMessage: function (data) {
                                            return 'Are you sure you want to delete author "' + data.record.name + '"?';
                                        },
                                        action: function (data) {
                                            abp.services.app.author['delete'](data.record.id)
                                                .done(function () {
                                                    abp.notify.success('Author deleted.');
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
                    }
                ]
            })
        );

        createModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        editModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        $('#CreateAuthorButton').on('click', function (e) {
            e.preventDefault();
            createModal.open();
        });
    });

})(jQuery);
