(function ($) {
    'use strict';

    $(function () {
        var $page = $('#BooksPage');
        var bookTypes = {
            1: 'Adventure',
            2: 'Biography',
            3: 'Dystopia',
            4: 'Classic',
            5: 'ScienceFiction'
        };

        var createModal = new abp.ModalManager({
            viewUrl: $page.data('createModalUrl'),
            scriptUrl: $page.data('createScriptUrl'),
            modalClass: 'BookCreateModal'
        });

        var editModal = new abp.ModalManager({
            viewUrl: $page.data('editModalUrl'),
            scriptUrl: $page.data('editScriptUrl'),
            modalClass: 'BookEditModal'
        });

        var canCreate = abp.auth.isGranted('TemplatePrefix.Books.Create');
        var canUpdate = abp.auth.isGranted('TemplatePrefix.Books.Update');
        var canDelete = abp.auth.isGranted('TemplatePrefix.Books.Delete');

        var dataTable = $('#BooksTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                searching: true,
                order: [[0, 'asc']],
                ajax: abp.libs.datatables.createAjax(abp.services.app.book.getList),
                columnDefs: [
                    {
                        title: 'Name',
                        data: 'name'
                    },
                    {
                        title: 'Type',
                        data: 'type',
                        render: function (data) {
                            return bookTypes[data] || data || '';
                        }
                    },
                    {
                        title: 'Publish Date',
                        data: 'publishDate',
                        dataFormat: 'date'
                    },
                    {
                        title: 'Price',
                        data: 'price',
                        render: function (data) {
                            return data === null || data === undefined
                                ? ''
                                : Number(data).toFixed(2);
                        }
                    },
                    {
                        title: 'Author',
                        data: 'authorName'
                    },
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
                                        confirmMessage: function () {
                                            return 'Are you sure you want to delete this item?';
                                        },
                                        action: function (data) {
                                            abp.ui.setBusy();
                                            abp.services.app.book['delete'](data.record.id)
                                                .done(function () {
                                                    abp.notify.success('Book deleted.');
                                                    dataTable.ajax.reloadEx();
                                                })
                                                .always(function () {
                                                    abp.ui.clearBusy();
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
                ].concat(abp.ui.extensions.tableColumns.get('templateApp.book').columns.toArray())
            })
        );

        createModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        editModal.onResult(function () {
            dataTable.ajax.reloadEx();
        });

        $('#CreateBookButton').on('click', function (e) {
            e.preventDefault();
            if (canCreate) {
                createModal.open();
            }
        });
    });

})(jQuery);
