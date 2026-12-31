var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    var datatables = abp.utils.createNamespace(abp, 'libs.datatables');

    /* RECORD-ACTIONS EXTENSION ***********************************************/

    (function () {
        if (!$.fn.dataTable || !$.fn.dataTableExt) {
            return;
        }

        var getVisibilityValue = function (visibilityField, record, tableInstance) {
            if (visibilityField === undefined) {
                return true;
            }

            if (typeof visibilityField === 'function') {
                return visibilityField(record, tableInstance);
            }

            return visibilityField;
        };

        var htmlEncode = function (html) {
            return $('<div/>').text(html === undefined || html === null ? '' : html).html();
        };

        var createDropdownItem = function (record, fieldItem, tableInstance) {
            if (fieldItem.divider) {
                if (typeof fieldItem.divider === 'function') {
                    return $(fieldItem.divider(record, tableInstance));
                }

                if (fieldItem.divider === true) {
                    return $('<li><hr class="dropdown-divider"></li>');
                }

                return $(fieldItem.divider);
            }

            var $li = $('<li/>');
            var $a = $('<a/>').addClass('dropdown-item');

            if (fieldItem.displayNameHtml) {
                $a.html(typeof fieldItem.text === 'function' ? fieldItem.text(record, tableInstance) : fieldItem.text);
            } else {
                if (fieldItem.icon) {
                    $a.append($('<i>').addClass('fa fa-' + fieldItem.icon + ' me-1'));
                } else if (fieldItem.iconClass) {
                    $a.append($('<i>').addClass(fieldItem.iconClass + ' me-1'));
                }

                $a.append(htmlEncode(typeof fieldItem.text === 'function'
                    ? fieldItem.text(record, tableInstance)
                    : fieldItem.text));
            }

            if (fieldItem.action) {
                $a.on('click', function (e) {
                    e.preventDefault();

                    if ($(this).closest('li').hasClass('disabled')) {
                        return;
                    }

                    var invoke = function () {
                        fieldItem.action({ record: record, table: tableInstance });
                    };

                    if (fieldItem.confirmMessage) {
                        var message = typeof fieldItem.confirmMessage === 'function'
                            ? fieldItem.confirmMessage({ record: record, table: tableInstance })
                            : fieldItem.confirmMessage;
                        abp.message.confirm(message).done(function (accepted) {
                            if (accepted) {
                                invoke();
                            }
                        });
                    } else {
                        invoke();
                    }
                });
            }

            $a.appendTo($li);
            return $li;
        };

        var createButtonDropdown = function (record, field, tableInstance) {
            if (field.items.length === 1 && getVisibilityValue(field.items[0].visible, record, tableInstance)) {
                var firstItem = field.items[0];
                var $button = $('<button type="button" class="btn btn-primary btn-sm abp-action-button"></button>');

                if (firstItem.displayNameHtml) {
                    $button.html(typeof firstItem.text === 'function' ? firstItem.text(record, tableInstance) : firstItem.text);
                } else {
                    if (firstItem.icon) {
                        $button.append($('<i>').addClass('fa fa-' + firstItem.icon + ' me-1'));
                    } else if (firstItem.iconClass) {
                        $button.append($('<i>').addClass(firstItem.iconClass + ' me-1'));
                    }

                    $button.append(htmlEncode(typeof firstItem.text === 'function'
                        ? firstItem.text(record, tableInstance)
                        : firstItem.text));
                }

                if (firstItem.enabled && !firstItem.enabled({ record: record, table: tableInstance })) {
                    $button.addClass('disabled');
                }

                if (firstItem.action) {
                    $button.on('click', function (e) {
                        e.preventDefault();

                        if ($(this).hasClass('disabled')) {
                            return;
                        }

                        var invoke = function () {
                            firstItem.action({ record: record, table: tableInstance });
                        };

                        if (firstItem.confirmMessage) {
                            var message = typeof firstItem.confirmMessage === 'function'
                                ? firstItem.confirmMessage({ record: record, table: tableInstance })
                                : firstItem.confirmMessage;
                            abp.message.confirm(message).done(function (accepted) {
                                if (accepted) {
                                    invoke();
                                }
                            });
                        } else {
                            invoke();
                        }
                    });
                }

                return $button;
            }

            var $container = $('<div/>').addClass('dropdown').addClass('abp-action-button');
            var $dropdownButton = $('<button/>');

            if (field.icon) {
                $dropdownButton.append($('<i>').addClass('fa fa-' + field.icon + ' me-1'));
            } else if (field.iconClass) {
                $dropdownButton.append($('<i>').addClass(field.iconClass + ' me-1'));
            } else {
                $dropdownButton.append($('<i>').addClass('fa fa-cog me-1'));
            }

            if (field.text) {
                $dropdownButton.append(htmlEncode(typeof field.text === 'function'
                    ? field.text(record, tableInstance)
                    : field.text));
            } else {
                $dropdownButton.append(htmlEncode('Actions'));
            }

            $dropdownButton
                .addClass('btn btn-primary btn-sm dropdown-toggle')
                .attr('data-bs-toggle', 'dropdown')
                .attr('aria-haspopup', 'true')
                .attr('aria-expanded', 'false');

            if (field.cssClass) {
                $dropdownButton.addClass(field.cssClass);
            }

            var isDisabled = true;
            var $dropdownItemsContainer = $('<ul/>').addClass('dropdown-menu');

            for (var i = 0; i < field.items.length; i++) {
                var fieldItem = field.items[i];
                if (!getVisibilityValue(fieldItem.visible, record, tableInstance)) {
                    continue;
                }

                isDisabled = false;
                var $dropdownItem = createDropdownItem(record, fieldItem, tableInstance);

                if (fieldItem.enabled && !fieldItem.enabled({ record: record, table: tableInstance })) {
                    $dropdownItem.addClass('disabled');
                }

                $dropdownItem.appendTo($dropdownItemsContainer);
            }

            if ($dropdownItemsContainer.find('li').length > 0) {
                $dropdownItemsContainer.appendTo($container);
            }

            if (isDisabled) {
                $dropdownButton.attr('disabled', 'disabled');
                $dropdownButton.appendTo($container);

                if (window.bootstrap && window.bootstrap.Tooltip) {
                    $container.attr('title', 'No actions available');
                    new window.bootstrap.Tooltip($container[0], { container: 'body' });
                }
            } else {
                $dropdownButton.prependTo($container);

                if (window.bootstrap && window.bootstrap.Dropdown) {
                    new window.bootstrap.Dropdown($dropdownButton[0], {
                        popperConfig: function (defaultBsPopperConfig) {
                            defaultBsPopperConfig.strategy = 'fixed';
                            return defaultBsPopperConfig;
                        }
                    });
                }
            }

            return $container;
        };

        var createRowAction = function (record, field, tableInstance) {
            if (field.items && field.items.length > 0) {
                return createButtonDropdown(record, field, tableInstance);
            }

            if (field.element) {
                var $element = $(field.element);
                $element.data(record);
                if (getVisibilityValue(field.visible, record, tableInstance)) {
                    return $element.clone(true);
                }
                return '';
            }

            throw 'DTE#1: Cannot create row action. Either set element or items fields!';
        };

        var renderRowActions = function (tableInstance, nRow, aData) {
            var columns;
            var tableApi = null;

            if (typeof tableInstance.api === 'function') {
                tableApi = tableInstance.api();
            }

            if (tableInstance.aoColumns) {
                columns = tableInstance.aoColumns;
            } else if (typeof tableInstance.fnSettings === 'function') {
                columns = tableInstance.fnSettings().aoColumns;
            } else if (tableApi) {
                var settings = tableApi.settings();
                if (settings && settings.length === 1) {
                    columns = settings[0].aoColumns;
                }
            }

            if (!columns) {
                return;
            }

            for (var colIndex = 0; colIndex < columns.length; colIndex++) {
                var column = columns[colIndex];
                if (!column.rowAction) {
                    continue;
                }

                var $cell = $(nRow).children('td').eq(colIndex);
                if (!$cell.length) {
                    continue;
                }

                var $action = createRowAction(aData, column.rowAction, tableInstance);
                if ($action === '') {
                    if (tableApi) {
                        tableApi.column(colIndex).visible(false, false);
                    }
                    continue;
                }

                if ($cell.find('.abp-action-button').length === 0) {
                    $cell.empty().append($action);
                }
            }
        };

        var existingRowCallback = $.fn.dataTable.defaults.fnRowCallback;
        $.extend(true, $.fn.dataTable.defaults, {
            fnRowCallback: function (nRow, aData, iDisplayIndex, iDisplayIndexFull) {
                if (existingRowCallback) {
                    existingRowCallback.call(this, nRow, aData, iDisplayIndex, iDisplayIndexFull);
                }
                renderRowActions(this, nRow, aData, iDisplayIndex, iDisplayIndexFull);
            }
        });

        var defaultDelayForProcessingIndicator = 500;
        var existingPreDrawCallback = $.fn.dataTable.defaults.fnPreDrawCallback;
        $.extend(true, $.fn.dataTable.defaults, {
            fnPreDrawCallback: function (settings) {
                if (existingPreDrawCallback) {
                    existingPreDrawCallback.call(this, settings);
                }

                var $tableWrapper = $(settings.nTableWrapper);
                var $processing = $tableWrapper.find('.dataTables_processing');
                var timeoutHandles = {};
                var cancelHandles = {};

                $tableWrapper.on('processing.dt', function (e, processingSettings, processing) {
                    if ((processingSettings.oInit.processingDelay !== undefined && processingSettings.oInit.processingDelay < 1) ||
                        defaultDelayForProcessingIndicator < 1) {
                        return;
                    }

                    var key = processingSettings.nTableWrapper.id;

                    if (processing) {
                        $processing.hide();
                        var delay = processingSettings.oInit.processingDelay === undefined
                            ? defaultDelayForProcessingIndicator
                            : processingSettings.oInit.processingDelay;
                        cancelHandles[key] = false;
                        timeoutHandles[key] = window.setTimeout(function () {
                            if (!cancelHandles[key]) {
                                $processing.show();
                            }
                        }, delay);
                    } else {
                        window.clearTimeout(timeoutHandles[key]);
                        cancelHandles[key] = true;
                        $processing.hide();
                    }
                });
            }
        });

        if ($.fn.dataTable.Api && $.fn.dataTable.Api.register) {
            $.fn.dataTable.Api.register('ajax.reloadEx()', function (callback, resetPaging) {
                var table = this;
                if (callback || resetPaging) {
                    table.ajax.reload(callback, resetPaging);
                    return;
                }

                table.ajax.reload(function (data) {
                    if (data && data.data && data.data.length <= 0 && table.page.info().pages > 0) {
                        table.page(table.page.info().pages - 1).draw(false);
                    }
                }, false);
            });
        }
    })();

    /* AJAX ADAPTER **********************************************************/

    datatables.createAjax = function (serverMethod, inputAction, responseCallback, cancelPreviousRequest) {
        responseCallback = responseCallback || function (result) {
            return {
                recordsTotal: result.totalCount,
                recordsFiltered: result.totalCount,
                data: result.items
            };
        };

        var promise = null;

        return function (requestData, callback, settings) {
            var input = typeof inputAction === 'function'
                ? inputAction(requestData, settings)
                : (typeof inputAction === 'object' && inputAction)
                    ? $.extend(true, {}, inputAction)
                    : {};

            if (!input) {
                input = {};
            }

            if (settings.oInit.paging !== false) {
                input.maxResultCount = requestData.length;
                input.skipCount = requestData.start;
            }

            if (requestData.order && requestData.order.length > 0) {
                input.sorting = '';
                for (var i = 0; i < requestData.order.length; i++) {
                    var orderingField = requestData.order[i];
                    if (requestData.columns[orderingField.column] && requestData.columns[orderingField.column].data) {
                        input.sorting += requestData.columns[orderingField.column].data + ' ' + orderingField.dir;
                        if (i < requestData.order.length - 1) {
                            input.sorting += ',';
                        }
                    }
                }
            }

            if (settings.oInit.searching !== false) {
                if (requestData.search && requestData.search.value !== '') {
                    input.filter = requestData.search.value;
                } else {
                    input.filter = null;
                }
            }

            if (callback) {
                if (cancelPreviousRequest && promise && promise.jqXHR) {
                    promise.jqXHR.abort();
                }

                var currentPromise = serverMethod(input);
                promise = currentPromise;

                currentPromise.always(function () {
                    if (promise === currentPromise) {
                        promise = null;
                    }
                }).then(function (result) {
                    if (promise === currentPromise || promise === null) {
                        callback(responseCallback(result));
                    }
                });
            }
        };
    };

    /* CONFIGURATION NORMALIZER **********************************************/

    datatables.normalizeConfiguration = function (configuration) {
        configuration = configuration || {};
        configuration.columnDefs = configuration.columnDefs || [];

        if (configuration.scrollX === undefined) {
            configuration.scrollX = datatables.defaultConfigurations.scrollX;
        }

        if (configuration.responsive === undefined) {
            configuration.responsive = datatables.defaultConfigurations.responsive;
        }

        for (var i = 0; i < configuration.columnDefs.length; i++) {
            var column = configuration.columnDefs[i];

            if (column.targets === undefined || column.targets === null) {
                column.targets = i;
            }

            if (!column.render && column.dataFormat) {
                var render = datatables.defaultRenderers[column.dataFormat];
                if (render) {
                    column.render = render;
                }
            }

            if (!column.render && $.fn.dataTable && $.fn.dataTable.render && $.fn.dataTable.render.text) {
                column.render = $.fn.dataTable.render.text();
            } else if (!column.render) {
                column.render = function (value) {
                    return value === undefined || value === null ? '' : String(value);
                };
            }

            if (column.rowAction) {
                column.data = null;
                column.orderable = false;
                column.defaultContent = '';
                if (column.autoWidth === undefined) {
                    column.autoWidth = false;
                }
            }
        }

        configuration.language = datatables.defaultConfigurations.language();

        if (!configuration.dom) {
            configuration.dom = datatables.defaultConfigurations.dom;
        }

        return configuration;
    };

    /* DEFAULT RENDERERS *****************************************************/

    datatables.defaultRenderers = datatables.defaultRenderers || {};

    datatables.defaultRenderers['boolean'] = function (value) {
        return value
            ? '<i class="fa fa-check"></i>'
            : '<i class="fa fa-times"></i>';
    };

    datatables.defaultRenderers['date'] = function (value) {
        if (!value) {
            return value;
        }
        return abp.clock.normalizeToLocaleString(value, {
            year: 'numeric',
            month: '2-digit',
            day: '2-digit'
        });
    };

    datatables.defaultRenderers['time'] = function (value) {
        if (!value) {
            return value;
        }
        return abp.clock.normalizeToLocaleString(value, {
            hour: '2-digit',
            minute: '2-digit',
            second: '2-digit'
        });
    };

    datatables.defaultRenderers['datetime'] = function (value) {
        if (!value) {
            return value;
        }
        return abp.clock.normalizeToLocaleString(value);
    };

    /* DEFAULT CONFIGURATIONS ************************************************/

    datatables.defaultConfigurations = datatables.defaultConfigurations || {};
    datatables.defaultConfigurations.scrollX = true;
    datatables.defaultConfigurations.responsive = true;

    datatables.defaultConfigurations.language = function () {
        return {
            info: 'Showing _START_ to _END_ of _TOTAL_ entries',
            infoFiltered: '(filtered from _MAX_ total entries)',
            infoEmpty: 'Showing 0 to 0 of 0 entries',
            search: 'Search:',
            processing: 'Processing...',
            loadingRecords: 'Loading...',
            lengthMenu: 'Show _MENU_ entries',
            emptyTable: 'No data available in table',
            paginate: {
                first: 'First',
                last: 'Last',
                previous: 'Previous',
                next: 'Next'
            }
        };
    };

    datatables.defaultConfigurations.dom =
        '<"dataTable_filters row"f>rt<"row dataTable_footer"<"col-auto"l><"col-auto me-auto"i><"col-auto"p>>';

})(jQuery);
