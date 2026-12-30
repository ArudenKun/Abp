var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.modals = abp.modals || {};

    function CallbackList() {
        var callbacks = [];

        return {
            add: function (callback) {
                callbacks.push(callback);
            },

            triggerAll: function (thisObj, argumentList) {
                for (var i = 0; i < callbacks.length; i++) {
                    callbacks[i].apply(thisObj, argumentList);
                }
            }
        };
    }

    abp.ModalManager = function (options) {
        if (typeof options === 'string') {
            options = { viewUrl: options };
        }

        options = options || {};

        var _options = options;
        var _$modalContainer = null;
        var _$modal = null;
        var _$form = null;
        var _bootstrapModal = null;
        var _modalId = 'Abp_Modal_' + Math.floor(Math.random() * 1000000) + new Date().getTime();
        var _modalObject = null;
        var _publicApi = null;
        var _args = {};
        var _onOpenCallbacks = new CallbackList();
        var _onCloseCallbacks = new CallbackList();
        var _onResultCallbacks = new CallbackList();

        function removeContainer() {
            if (_$modalContainer) {
                _$modalContainer.remove();
            }
            _$modalContainer = null;
            _$modal = null;
            _$form = null;
            _bootstrapModal = null;
            _modalObject = null;
        }

        function createContainer() {
            removeContainer();
            _$modalContainer = $('<div id="' + _modalId + '"></div>');
            var existingModals = $('[id^="Abp_Modal_"]');
            if (existingModals.length) {
                existingModals.last().after(_$modalContainer);
            } else {
                $('body').prepend(_$modalContainer);
            }
            return _$modalContainer;
        }

        function hideModal() {
            if (!_bootstrapModal || !_$modal) {
                return;
            }

            _bootstrapModal.hide();
        }

        function initAndShowModal() {
            _$modal = _$modalContainer.find('.modal').first();
            if (!_$modal.length) {
                abp.log.error('Modal content does not contain a .modal element: ' + _options.viewUrl);
                removeContainer();
                return;
            }

            _$form = _$modalContainer.find('form').first();
            if (_$form.length) {
                var ajaxFormAttr = _$form.attr('data-ajax-form');
                var ajaxFormLegacyAttr = _$form.attr('data-ajaxForm');
                if (ajaxFormAttr !== 'false' && ajaxFormLegacyAttr !== 'false') {
                    _$form.abpAjaxForm();
                }

                if (_$form.attr('data-check-form-on-close') !== 'false') {
                    _$form.needConfirmationOnUnsavedClose(_$modal);
                }

                _$form.on('abp-ajax-success', function (e, result) {
                    _publicApi.setResult(result);
                    hideModal();
                });
            } else {
                _$form = null;
            }

            var modalElement = _$modal[0];
            modalElement.setAttribute('tabindex', '-1');

            if (window.bootstrap && window.bootstrap.Modal) {
                _bootstrapModal = new window.bootstrap.Modal(modalElement, { backdrop: 'static' });
            } else if ($.fn.modal) {
                _bootstrapModal = {
                    show: function () { _$modal.modal({ backdrop: 'static' }); },
                    hide: function () { _$modal.modal('hide'); }
                };
            }

            _$modal.data('abp-modal-instance', _bootstrapModal);

            _$modal.on('hidden.bs.modal', function () {
                removeContainer();
                _onCloseCallbacks.triggerAll(_publicApi, []);
            });

            _$modal.on('shown.bs.modal', function () {
                var modalBackdrop = $('.modal-backdrop').last();
                if (modalBackdrop.length) {
                    var zIndex = parseInt(_$modal.css('z-index'), 10);
                    if (!isNaN(zIndex)) {
                        modalBackdrop.css('z-index', zIndex - 1);
                    }
                }

                _onOpenCallbacks.triggerAll(_publicApi, []);

                var focusElement = null;
                if (!_options.focusElement) {
                    focusElement = _$modal.find('input:not([type=hidden]):first');
                } else if (typeof _options.focusElement === 'function') {
                    focusElement = $(_options.focusElement.call(_publicApi));
                } else {
                    focusElement = $(_options.focusElement);
                }

                if (focusElement && focusElement.length) {
                    focusElement.focus();
                    if (focusElement.is('input') && focusElement[0].setSelectionRange) {
                        try {
                            var value = focusElement.val() || '';
                            focusElement[0].setSelectionRange(value.length, value.length);
                        } catch (e) {
                            // Some input types (for example date/number) do not support selection ranges.
                        }
                    }
                }
            });

            var modalClass = _options.modalClass ? abp.modals[_options.modalClass] : null;
            if (modalClass) {
                _modalObject = new modalClass();
                if (_modalObject.initModal) {
                    _modalObject.initModal(_publicApi, _args);
                } else if (_modalObject.init) {
                    _modalObject.init(_publicApi, _args);
                }
            }

            var modalCount = $('.modal').length;
            var zIndex = parseInt(_$modal.css('z-index'), 10);
            if (!isNaN(zIndex)) {
                _$modal.css('z-index', zIndex + modalCount - 1);
            }

            if (_bootstrapModal) {
                _bootstrapModal.show();
            }
        }

        function open(args) {
            _args = args || {};

            var argsWithoutFunctions = {};
            for (var key in _args) {
                if (Object.prototype.hasOwnProperty.call(_args, key) && typeof _args[key] !== 'function') {
                    argsWithoutFunctions[key] = _args[key];
                }
            }

            var container = createContainer();

            $.ajax({
                url: _options.viewUrl,
                type: 'GET',
                data: argsWithoutFunctions,
                dataType: 'html'
            }).done(function (html) {
                container.html(html);

                if (_options.scriptUrl) {
                    abp.ResourceLoader.loadScript(_options.scriptUrl, function () {
                        initAndShowModal();
                    });
                } else {
                    initAndShowModal();
                }
            }).fail(function (jqXHR) {
                removeContainer();
                var responseJson = abp.ajax.getResponseJson(jqXHR);
                var error = responseJson && responseJson.error
                    ? responseJson.error
                    : abp.ajax.defaultError;
                abp.ajax.showError(error);
            });
        }

        _publicApi = {
            open: open,

            reopen: function () {
                open(_args);
            },

            close: function () {
                if (!_modalObject || !_modalObject.canClose || _modalObject.canClose(_publicApi)) {
                    hideModal();
                }
            },

            hide: hideModal,

            getModalId: function () {
                return _modalId;
            },

            getModal: function () {
                return _$modal;
            },

            getForm: function () {
                return _$form;
            },

            getArgs: function () {
                return _args;
            },

            getOptions: function () {
                return _options;
            },

            setResult: function () {
                _onResultCallbacks.triggerAll(_publicApi, arguments);
            },

            onOpen: function (callback) {
                _onOpenCallbacks.add(callback);
                return _publicApi;
            },

            onClose: function (callback) {
                _onCloseCallbacks.add(callback);
                return _publicApi;
            },

            onResult: function (callback) {
                _onResultCallbacks.add(callback);
                return _publicApi;
            }
        };

        return _publicApi;
    };

    abp.modal = {
        create: function (options) {
            return new abp.ModalManager(options);
        },

        open: function (options, args) {
            var manager = new abp.ModalManager(options);
            manager.open(args);
            return manager;
        }
    };

    abp.dom = abp.dom || {};
    abp.dom.initializers = abp.dom.initializers || {};

    abp.dom.initializers.initializeForms = function ($forms, validate) {
        if (!$forms || !$forms.length) {
            return;
        }

        $forms.each(function () {
            var $form = $(this);

            if (validate === true && $.validator && $.validator.unobtrusive) {
                $.validator.unobtrusive.parse($form);
            }

            var confirmText = $form.attr('data-confirm');
            if (confirmText) {
                $form.on('submit', function (e) {
                    if (!$form.data('abp-confirmed')) {
                        e.preventDefault();
                        abp.message.confirm(confirmText).done(function (accepted) {
                            if (accepted) {
                                $form.data('abp-confirmed', true);
                                $form.trigger('submit');
                                $form.data('abp-confirmed', false);
                            }
                        });
                    }
                });
            }

            var ajaxFormAttr = $form.attr('data-ajax-form');
            var ajaxFormLegacyAttr = $form.attr('data-ajaxForm');
            if (ajaxFormAttr === 'true' || ajaxFormLegacyAttr === 'true') {
                $form.abpAjaxForm();
            }
        });
    };

})(jQuery);
