(function ($) {
    'use strict';

    $(function () {
        var l = abp.localization.getResource('StandardSample');
        var authorService = abp.services.app.author;
        var createModal = new abp.ModalManager(abp.appPath + 'Authors/CreateModal');
        var editModal = new abp.ModalManager(abp.appPath + 'Authors/EditModal');
        var canEdit = abp.auth.isGranted('StandardSample.Authors.Edit');
        var canDelete = abp.auth.isGranted('StandardSample.Authors.Delete');

        var dataTable = $('#AuthorsTable').DataTable(
            abp.libs.datatables.normalizeConfiguration({
                serverSide: true,
                processing: true,
                paging: true,
                order: [[1, 'asc']],
                searching: false,
                scrollX: true,
                ajax: abp.libs.datatables.createAjax(authorService.getList),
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
                                        return l('AuthorDeletionConfirmationMessage', data.record.name);
                                    },
                                    action: function (data) {
                                        authorService['delete'](data.record.id).then(function () {
                                            abp.notify.success(l('DeletedSuccessfully'));
                                            dataTable.ajax.reload();
                                        });
                                    }
                                }
                            ]
                        }
                    },
                    { title: l('Name'), data: 'name' },
                    { title: l('BirthDate'), data: 'birthDate', dataFormat: 'datetime' },
                    { title: l('ShortBio'), data: 'shortBio' },
                    { title: l('CreationTime'), data: 'creationTime', dataFormat: 'datetime' }
                ]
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

        $('#NewAuthorButton').on('click', function (e) {
            e.preventDefault();
            createModal.open();
        });

        $('#ExportAuthorsToExcelButton').on('click', function (e) {
            e.preventDefault();
            authorService.getDownloadToken().then(function (result) {
                window.location.href = abp.appPath + 'api/app/author/as-excel-file?downloadToken=' + encodeURIComponent(result.token);
            });
        });
    });

})(jQuery);
