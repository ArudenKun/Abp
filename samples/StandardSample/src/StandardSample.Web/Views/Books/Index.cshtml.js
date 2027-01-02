(function ($) {
    'use strict';

    $(function () {
        var l = abp.localization.getResource('StandardSample');
        var bookService = abp.services.app.book;
        var createModal = new abp.ModalManager(abp.appPath + 'Books/CreateModal');
        var editModal = new abp.ModalManager(abp.appPath + 'Books/EditModal');
        var canEdit = abp.auth.isGranted('StandardSample.Books.Edit');
        var canDelete = abp.auth.isGranted('StandardSample.Books.Delete');

        var dataTable = $('#BooksTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                order: [[1, 'asc']],
                searching: false,
                scrollX: true,
                ajax: abp.libs.datatables.createAjax(bookService.getList),
                columnDefs: [
                    {
                        title: l('Actions'),
                        rowAction: {
                            items: [
                                {
                                    text: l('Edit'),
                                    iconClass: window.appIcons.edit,
                                    visible: canEdit,
                                    action: function (data) {
                                        editModal.open({ id: data.record.id });
                                    }
                                },
                                {
                                    text: l('Delete'),
                                    iconClass: window.appIcons.trash,
                                    visible: canDelete,
                                    confirmMessage: function (data) {
                                        return l('BookDeletionConfirmationMessage', data.record.name);
                                    },
                                    action: function (data) {
                                        bookService['delete'](data.record.id).then(function () {
                                            abp.notify.success(l('DeletedSuccessfully'));
                                            dataTable.ajax.reload();
                                        });
                                    }
                                }
                            ]
                        }
                    },
                    { title: l('Name'), data: 'name' },
                    { title: l('AuthorName'), data: 'authorName' },
                    {
                        title: l('Type'),
                        data: 'type',
                        render: function (data) {
                            return l('Enum:BookType.' + data);
                        }
                    },
                    { title: l('PublishDate'), data: 'publishDate', dataFormat: 'datetime' },
                    { title: l('Price'), data: 'price' },
                    { title: l('CreationTime'), data: 'creationTime', dataFormat: 'datetime' }
                ].concat(abp.ui.extensions.tableColumns.get(abp.utils.toCamelCase('StandardSample') + '.book').columns.toArray())
            })
        );

        createModal.onResult(function () {
            abp.notify.success(l('CreatedSuccessfully'));
            dataTable.ajax.reload();
        });
        editModal.onResult(function () {
            abp.notify.success(l('SavedSuccessfully'));
            dataTable.ajax.reload();
        });

        $('#NewBookButton').on('click', function (e) {
            e.preventDefault();
            createModal.open();
        });

        $('#ExportBooksToExcelButton').on('click', function (e) {
            e.preventDefault();
            bookService.getDownloadToken().then(function (result) {
                window.location.href = abp.appPath + 'api/app/book/as-excel-file?downloadToken=' + encodeURIComponent(result.token);
            });
        });
    });

})(jQuery);
